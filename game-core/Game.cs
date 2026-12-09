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

    // Placeholder until the team agrees on the number (issue #105).
    private const double SlaDrainPerClient = 0.05;

    // Placeholder until the team validates the number (issue #136).
    public const double WrongActionBusySeconds = 5;

    public Game(PlayerProfile player)
    {
        _players = [player];
    }

    public IReadOnlyList<PlayerProfile> Players => _players;
    public IReadOnlyList<Incident> Incidents => _incidents;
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

                if (_incidents[i].Targets.Count == 0)
                {
                    drain += _incidents[i].SlaDrainPerMinute;
                }
                else
                {
                    broken.UnionWith(_incidents[i].Targets);
                }
            }

            drain += broken.SelectMany(server => server.Clients).Distinct().Count() * SlaDrainPerClient;

            return drain;
        }
    }

    public bool IsRunning<T>() where T : Incident
    {
        for (var i = 0; i < _incidents.Count; i++)
        {
            if (_incidents[i] is T && _incidents[i].State == IncidentState.Running)
            {
                return true;
            }
        }

        return false;
    }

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
    public void Launch(Incident incident)
    {
        Add(incident);
        bool wasPending = incident.State == IncidentState.Pending;
        incident.Start();
        RefreshServerStatus();

        if (wasPending)
        {
            IncidentLaunched?.Invoke(incident);
        }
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

    public HardwareFailure? FailureIn(Server server)
    {
        return _incidents
            .OfType<HardwareFailure>()
            .FirstOrDefault(failure => failure.State == IncidentState.Running && failure.Server == server);
    }

    // Swapping a healthy part fixes nothing but costs nothing either: the player just sees the part was fine.
    public bool SwapPart(PlayerProfile player, Server server, ServerPart part)
    {
        if (player.IsBusy || FailureIn(server) is not { } failure || failure.Part != part)
        {
            return false;
        }

        bool fixedIt = failure.Repair(player, PlayerAction.ReplacePart);
        RefreshServerStatus();
        return fixedIt;
    }

    public BrokenDisk? DiskFailedIn(Server server)
    {
        return _incidents
            .OfType<BrokenDisk>()
            .FirstOrDefault(disk => disk.State == IncidentState.Running && disk.Targets.Contains(server));
    }

    // The dead drive sits in one Server: a spare slid into any other Server fixes nothing.
    public bool SwapDisk(PlayerProfile player, Server server)
    {
        if (player.IsBusy || DiskFailedIn(server) is not { } disk)
        {
            return false;
        }

        bool fixedIt = disk.Repair(player, PlayerAction.ReplaceDisk);
        RefreshServerStatus();
        return fixedIt;
    }

    public SecurityAttack? AttackOn(Server server)
    {
        return _incidents
            .OfType<SecurityAttack>()
            .FirstOrDefault(attack => attack.State == IncidentState.Running && attack.Targets.Contains(server));
    }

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

    public IEnumerable<SolarPanel> BrokenPanels => _incidents
        .OfType<DamagedSolarPanel>()
        .Where(c => c.State == IncidentState.Running && c.Target != null)
        .Select(c => c.Target!);

    public bool RubPanel(PlayerProfile player, SolarPanel panel, DirtPatch patch, double seconds)
    {
        if (player.IsBusy || BrokenPanels.Contains(panel))
        {
            return false;
        }

        return panel.Rub(patch, seconds);
    }

    public DamagedSolarPanel? DamageOn(SolarPanel panel)
    {
        return _incidents
            .OfType<DamagedSolarPanel>()
            .FirstOrDefault(c => c.State == IncidentState.Running && c.Target == panel);
    }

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

    // Some fixes only count once the room is back to normal (see IncidentState.Recovering); Main calls this after each room tick.
    public void FinishRecovered(ServerRoom room)
    {
        // Like Tick: once the game is lost, nothing moves and no more points are paid.
        if (IsFinished)
        {
            return;
        }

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

        if (IsFinished)
        {
            return;
        }

        // A for loop over the list keeps the tick free of allocations.
        for (var i = 0; i < _players.Count; i++)
        {
            _players[i].Tick(seconds);
        }

        for (var i = 0; i < _incidents.Count; i++)
        {
            Incident incident = _incidents[i];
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

    // A Server is Down while a running incident hits it, and back to Ok once that one is fixed or failed.
    // A flooded Server is not Down but Warn: it keeps serving, overloaded, until its traffic filter is on.
    private void RefreshServerStatus()
    {
        for (var i = 0; i < _incidents.Count; i++)
        {
            foreach (Server server in _incidents[i].Targets)
            {
                server.Status = ServerHealth.Ok;
                server.Load = Server.NormalLoad;
            }
        }

        for (var i = 0; i < _incidents.Count; i++)
        {
            if (_incidents[i].State != IncidentState.Running)
            {
                continue;
            }

            foreach (Server server in _incidents[i].Targets)
            {
                if (_incidents[i] is SecurityAttack)
                {
                    server.Load = Server.DdosLoad;
                    // Another incident that took the same Server down outweighs the flood.
                    if (server.Status != ServerHealth.Down)
                    {
                        server.Status = ServerHealth.Warn;
                    }
                }
                else
                {
                    server.Status = ServerHealth.Down;
                }
            }
        }
    }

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
