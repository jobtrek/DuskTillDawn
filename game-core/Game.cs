using System;
using System.Collections.Generic;
using System.Linq;

namespace DuskTillDawn.Core;

// The Incident referee: launches, repairs and fails Incidents. The night itself (clock, SLA, world, mail) is GameState's.
public sealed class Game
{
    // Three missed Incidents bankrupt the company.
    public const int MaxFailures = 3;

    private readonly List<PlayerProfile> _players;
    private readonly List<Incident> _incidents = [];
    private readonly CounterUpgrades _upgrades;
    private readonly SpareParts _spares;

    // Placeholder until the team agrees on the number (issue #105).
    private const double SlaDrainPerClient = 0.05;
    // RAID level 1: 120 s to swap the disk instead of 60 (docs/game-v1.md §9).
    private const double RaidExtraSeconds = 60;

    // Placeholder until the team validates the number (issue #136).
    public const double WrongActionBusySeconds = 5;

    public Game(PlayerProfile player, CounterUpgrades? upgrades = null, SpareParts? spares = null)
    {
        _players = [player];
        _upgrades = upgrades ?? new CounterUpgrades();
        _spares = spares ?? new SpareParts();
    }

    public IReadOnlyList<PlayerProfile> Players => _players;
    public IReadOnlyList<Incident> Incidents => _incidents;
    public CounterUpgrades Upgrades => _upgrades;
    public int Failures { get; private set; }
    public int Solved { get; private set; }

    public event Action<Incident>? IncidentSucceeded;
    public event Action<Incident>? IncidentFailed;
    public event Action<Incident>? IncidentLaunched;

    public double SlaDrainPerMinute
    {
        get
        {
            double drain = 0;
            var broken = new HashSet<Server>();
            for (var i = 0; i < _incidents.Count; i++)
            {
                if (_incidents[i].State != IncidentState.Running)
                {
                    continue;
                }

                // With 2FA a stolen password alone is useless, so phishing costs no SLA.
                if (_incidents[i] is PhishingEmail && _upgrades.Owns(typeof(PhishingEmail)))
                {
                    continue;
                }

                if (_incidents[i].Targets.Count == 0 || _incidents[i].KeepsTargetsServing)
                {
                    drain += _incidents[i].SlaDrainPerMinute;
                }
                else if (!KeepsServerUp(_incidents[i]))
                {
                    broken.UnionWith(_incidents[i].Targets);
                }
            }

            drain += broken.SelectMany(server => server.Clients).Distinct().Count() * SlaDrainPerClient;

            return drain;
        }
    }

    private IEnumerable<T> Running<T>(Func<T, bool>? match = null) where T : Incident
    {
        for (var i = 0; i < _incidents.Count; i++)
        {
            if (_incidents[i] is T incident && incident.State is IncidentState.Running && (match == null || match(incident)))
            {
                yield return incident;
            }
        }
    }

    public bool IsRunning<T>() where T : Incident => Running<T>().Any();

    public bool IsLost => Failures >= MaxFailures;
    public bool IsFinished => IsLost;

    /// <summary>Adds an incident that waits until it is launched.</summary>
    public void Add(Incident incident)
    {
        if (!_incidents.Contains(incident))
        {
            _incidents.Add(incident);
            incident.Id = _incidents.Count;
            incident.Succeeded += c =>
            {
                Solved++;
                IncidentSucceeded?.Invoke(c);
            };
        }
    }

    /// <summary>Adds an incident if needed and starts it.</summary>
    public bool Launch(Incident incident)
    {
        if (_upgrades.Stops(incident))
        {
            return false;
        }

        if (incident.State == IncidentState.Pending && KeepsServerUp(incident))
        {
            incident.AddTime(RaidExtraSeconds);
        }

        Add(incident);
        bool wasPending = incident.State == IncidentState.Pending;
        if (wasPending && incident is OverheatingServer cooling)
        {
            PickAcFault(cooling);
        }

        incident.Start();
        RefreshServerStatus();

        if (wasPending)
        {
            IncidentLaunched?.Invoke(incident);
        }

        return true;
    }

    // A player's fix reaches every incident; each one decides whether this action repairs it.
    // Guessing has a price: an action that fixes nothing while something is broken wastes the player's time.
    public bool Repair(PlayerProfile player, PlayerAction action)
    {
        if (player.IsBusy)
        {
            return false;
        }

        bool somethingWasBroken = IsRunning<Incident>();
        bool fixedSomething = false;
        foreach (Incident incident in _incidents)
        {
            if (incident.Repair(player, action))
            {
                fixedSomething = true;
            }
        }

        if (!fixedSomething && somethingWasBroken)
        {
            player.MakeBusy(WrongActionBusySeconds);
        }

        RefreshServerStatus();
        return fixedSomething;
    }

    // Renewing is the first step of the certificate fix, not a repair: it never makes the player busy, but a busy player cannot do it.
    public bool RenewCertificate(PlayerProfile player, Certificate certificate)
    {
        if (player.IsBusy)
        {
            return false;
        }

        certificate.Renew();
        return true;
    }

    // Some tools only handle one problem per use (one extinguisher, one fire): the oldest running one is fixed.
    public bool RepairOne(PlayerProfile player, PlayerAction action)
    {
        if (player.IsBusy)
        {
            return false;
        }

        for (var i = 0; i < _incidents.Count; i++)
        {
            if (_incidents[i].Repair(player, action))
            {
                RefreshServerStatus();
                return true;
            }
        }

        return false;
    }

    // Without the right spare the player can do nothing, so the Incident waits for a delivery instead of failing.
    public bool IsWaitingForSpare(Incident incident) =>
        incident.State == IncidentState.Running && incident.NeededPart is { } part && !_spares.Has(part);

    // Two parts can be dead in one Server while the first waits for a spare: the one the player can fix comes first.
    public HardwareFailure? FailureIn(Server server) =>
        Running<HardwareFailure>(failure => failure.Server == server).OrderBy(IsWaitingForSpare).FirstOrDefault();

    // Swapping a healthy part fixes nothing but costs nothing either: the player just sees the part was fine.
    public bool SwapPart(PlayerProfile player, Server server, ServerPart part)
    {
        if (player.IsBusy || FailureIn(server) is not { } failure || failure.Part != part || !_spares.Has(part))
        {
            return false;
        }

        bool fixedIt = failure.Repair(player, PlayerAction.ReplacePart);
        if (fixedIt)
        {
            _spares.Use(part);
        }

        RefreshServerStatus();
        return fixedIt;
    }

    public BrokenDisk? DiskFailedIn(Server server) =>
        Running<BrokenDisk>(disk => disk.Targets.Contains(server)).FirstOrDefault();

    // The dead drive sits in one Server: a spare slid into any other Server fixes nothing.
    public bool SwapDisk(PlayerProfile player, Server server)
    {
        if (player.IsBusy || DiskFailedIn(server) is not { } disk || !_spares.Has(ServerPart.Drive))
        {
            return false;
        }

        bool fixedIt = disk.Repair(player, PlayerAction.ReplaceDisk);
        if (fixedIt)
        {
            _spares.Use(ServerPart.Drive);
        }

        RefreshServerStatus();
        return fixedIt;
    }

    public SecurityAttack? AttackOn(Server server) =>
        Running<SecurityAttack>(attack => attack.Targets.Contains(server)).FirstOrDefault();

    // The firewall only helps on the flooded Server; turning it on elsewhere during an Incident wastes the player's time.
    public bool EnableFirewall(PlayerProfile player, Server server)
    {
        if (player.IsBusy)
        {
            return false;
        }

        if (AttackOn(server) is { } attack)
        {
            bool fixedIt = attack.Repair(player, PlayerAction.EnableTrafficFilter);
            RefreshServerStatus();
            return fixedIt;
        }

        if (IsRunning<Incident>())
        {
            player.MakeBusy(WrongActionBusySeconds);
        }

        return false;
    }

    public VulnerableDependency? VulnerabilityOn(Server server) =>
        Running<VulnerableDependency>(flaw => flaw.Targets.Contains(server)).FirstOrDefault();

    // Only the named Server's update closes the flaw; updating another one, or the desk computer, during an Incident wastes the player's time.
    public bool UpdatePackages(PlayerProfile player, Server? server)
    {
        if (player.IsBusy)
        {
            return false;
        }

        if (server != null && VulnerabilityOn(server) is { } flaw)
        {
            return flaw.Repair(player, PlayerAction.UpdatePackages);
        }

        if (IsRunning<Incident>())
        {
            player.MakeBusy(WrongActionBusySeconds);
        }

        return false;
    }

    private AcFault? _lastAcFault;

    // Never the same cause twice in a row, so the player has to read the error code each time.
    private void PickAcFault(OverheatingServer failure)
    {
        if (failure.HasRandomCause)
        {
            AcFault[] causes = [.. Enum.GetValues<AcFault>().Where(cause => cause != _lastAcFault)];
            failure.BreakBy(causes[Random.Shared.Next(causes.Length)]);
        }

        _lastAcFault = failure.Cause;
    }

    public OverheatingServer? CoolingFailure =>
        Running<OverheatingServer>().FirstOrDefault();

    // A busy player can't reach the AC, so no failure is in their hands.
    private OverheatingServer? CoolingFailureFor(PlayerProfile player) =>
        player.IsBusy ? null : CoolingFailure;

    public bool SlideFilter(PlayerProfile player, bool slideOut)
    {
        if (CoolingFailureFor(player) is not { } failure)
        {
            return false;
        }

        if (slideOut)
        {
            failure.Filter.SlideOut();
        }
        else
        {
            failure.Filter.SlideIn();
        }

        return true;
    }

    public bool RubFilter(PlayerProfile player, DirtPatch patch, double seconds)
    {
        return CoolingFailureFor(player) is { } failure && failure.Filter.Rub(patch, seconds);
    }

    public bool PullFanDebris(PlayerProfile player)
    {
        if (CoolingFailureFor(player) is not { } failure)
        {
            return false;
        }

        failure.Fan.PullDebris();
        return true;
    }

    public bool SpinFan(PlayerProfile player, double turns)
    {
        if (CoolingFailureFor(player) is not { } failure)
        {
            return false;
        }

        failure.Fan.Spin(turns);
        return true;
    }

    public bool OpenBreakerCover(PlayerProfile player)
    {
        if (CoolingFailureFor(player) is not { } failure)
        {
            return false;
        }

        failure.Breaker.OpenCover();
        return true;
    }

    public bool FlipBreaker(PlayerProfile player)
    {
        if (CoolingFailureFor(player) is not { } failure)
        {
            return false;
        }

        failure.Breaker.FlipOn();
        return true;
    }

    // Restarting an AC whose cause is still there only brings the error back: the lost time is the whole penalty.
    public bool RestartAc(PlayerProfile player)
    {
        if (CoolingFailureFor(player) is not { } failure || !failure.Repair(player, PlayerAction.RestartCooling))
        {
            return false;
        }

        RefreshServerStatus();
        return true;
    }

    public PowerBreaker PowerBreaker { get; } = new();

    // Cutting the power stops nothing by itself: the Electrical fault is only fixed once the power is back on.
    // Without a fault the lever stays locked on, so the player cannot black out a healthy basement.
    public bool ThrowPowerBreaker(PlayerProfile player)
    {
        if (player.IsBusy || (PowerBreaker.IsOn && !IsRunning<ElectricalFault>()))
        {
            return false;
        }

        PowerBreaker.Throw();
        if (PowerBreaker.IsOn)
        {
            foreach (ElectricalFault fault in _incidents.OfType<ElectricalFault>())
            {
                fault.Repair(player, PlayerAction.ResetPowerBreaker);
            }

            RefreshServerStatus();
        }

        return true;
    }

    public IEnumerable<SolarPanel> BrokenPanels =>
        Running<DamagedSolarPanel>(c => c.Target != null).Select(c => c.Target!);

    public bool RubPanel(PlayerProfile player, SolarPanel panel, DirtPatch patch, double seconds)
    {
        if (player.IsBusy || BrokenPanels.Contains(panel))
        {
            return false;
        }

        return panel.Rub(patch, seconds);
    }

    public DamagedSolarPanel? DamageOn(SolarPanel panel) =>
        Running<DamagedSolarPanel>(c => c.Target == panel).FirstOrDefault();

    // The roof has no extinguisher of its own: the player carries the server room one up the stairs.
    public bool PutOutPanel(PlayerProfile player, SolarPanel panel)
    {
        if (player.IsBusy || player.Holding != HeldItem.Extinguisher)
        {
            return false;
        }

        return DamageOn(panel)?.PutOut() ?? false;
    }

    // A wrong piece costs nothing: it just goes back to the tray. The last right piece fixes the panel.
    public bool PlacePiece(PlayerProfile player, SolarPanel panel, PanelPiece piece, PanelPiece hole)
    {
        if (player.IsBusy || DamageOn(panel) is not { } damaged || !damaged.Place(piece, hole))
        {
            return false;
        }

        if (damaged.AllPiecesPlaced)
        {
            RepairPanel(player, panel);
        }

        return true;
    }

    public bool RepairPanel(PlayerProfile player, SolarPanel panel)
    {
        if (player.IsBusy || DamageOn(panel) is not { } damaged || !damaged.Repair(player, PlayerAction.RepairPanel))
        {
            return false;
        }

        RefreshServerStatus();
        return true;
    }

    // Some fixes only count once the room is back to normal (see IncidentState.Recovering); Run calls this after each room tick.
    public void FinishRecovered(ServerRoom room)
    {
        bool finishedAny = false;
        for (var i = 0; i < _incidents.Count; i++)
        {
            if (_incidents[i].TryFinishRecovery(room))
            {
                finishedAny = true;
            }
        }

        if (finishedAny)
        {
            RefreshServerStatus();
        }
    }

    public void Tick(double seconds)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(seconds);

        // A for loop over the list keeps the tick free of allocations.
        for (var i = 0; i < _players.Count; i++)
        {
            _players[i].Tick(seconds);
        }

        for (var i = 0; i < _incidents.Count; i++)
        {
            Incident incident = _incidents[i];
            if (IsWaitingForSpare(incident))
            {
                continue;
            }

            bool wasRunning = incident.State == IncidentState.Running;

            incident.Tick(seconds);

            if (wasRunning && incident.State == IncidentState.Failed)
            {
                Failures++;
                LoseFailurePenalty(incident);
                IncidentFailed?.Invoke(incident);
            }
        }

        RefreshServerStatus();
    }

    // The night's counts stay readable for the report during the Day and start over at 20:00.
    internal void StartNight()
    {
        Failures = 0;
        Solved = 0;
    }

    // An Incident still open at 08:00 is dropped, with no failure and no points.
    internal void DropOpenIncidents()
    {
        ClearServerMarks();
        _incidents.Clear();
    }

    private void ClearServerMarks()
    {
        for (var i = 0; i < _incidents.Count; i++)
        {
            foreach (Server server in _incidents[i].Targets)
            {
                server.HitByIncident = false;
                server.Flooded = false;
            }
        }
    }

    // A Server is Down while a running incident hits it, and back to Ok once that one is fixed or failed.
    // A flooded Server is not Down but Warn: it keeps serving, overloaded, until its traffic filter is on.
    private void RefreshServerStatus()
    {
        ClearServerMarks();

        for (var i = 0; i < _incidents.Count; i++)
        {
            if (_incidents[i].State != IncidentState.Running || KeepsServerUp(_incidents[i]) || _incidents[i].KeepsTargetsServing)
            {
                continue;
            }

            foreach (Server server in _incidents[i].Targets)
            {
                if (_incidents[i] is SecurityAttack)
                {
                    server.Flooded = true;
                }
                else
                {
                    server.HitByIncident = true;
                }
            }
        }
    }

    // With RAID the other disks still hold the data, so a broken disk doesn't take its server down.
    private bool KeepsServerUp(Incident incident) => incident is BrokenDisk && _upgrades.Owns(typeof(BrokenDisk));

    // A missed incident hurts the whole company, so every player pays for it.
    private void LoseFailurePenalty(Incident incident)
    {
        int penalty = PointsRule.FailurePenalty(incident.Points);
        for (var i = 0; i < _players.Count; i++)
        {
            _players[i].LosePoints(penalty);
        }
    }
}
