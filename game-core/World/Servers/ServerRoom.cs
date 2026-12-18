using System;

namespace DuskTillDawn.Core;

public enum HeatZone
{
    Optimal,
    Warning,
    Throttling,
    Shutdown,
}

public enum ServerStatus
{
    Running,
    OnUps,
    Rebooting,
    ShutDownByHeat,
    ShutDownCleanly,
    Crashed,
}

// The basement: room temperature at the server intakes, the battery the solar panels fill, and whether
// the servers run. Heat and battery follow the game clock; the UPS and reboots count real seconds,
// because the player has to react to them.
public sealed class ServerRoom
{
    public const double MinHeat = 18;
    public const double MaxHeat = 55;
    public const double WarningHeat = 27;
    public const double ThrottleHeat = 32;
    public const double ShutdownHeat = 45;

    public const double NormalTraffic = 40;
    public const double DdosTraffic = 130;
    // CDN shield level 1: the CDN absorbs half the attack traffic (docs/game-v1.md §9).
    private const double CdnAttackFactor = 0.5;
    // Second AC level 1: heat rises half as fast when cooling fails (docs/game-v1.md §9).
    private const double SecondAcHeatFactor = 0.5;
    public const double ReducedCapacity = 70;

    public const double LowBattery = 15;
    public const double UpsSeconds = 15;
    public const double CleanRebootSeconds = 10;
    public const double CrashRebootSeconds = 30;

    private const double HeatChangePerMinute = 0.3;
    private const double CooledHeat = 22;
    private const double HeatAtFullLoad = 6;
    private const double HeatPerExtraStage = 2;
    private const double ServersOffHeat = 24;

    private const double IdleDrainPerMinute = 0.08;
    private const double LoadDrainPerMinute = 0.1;
    private const double ExtraStageDrainShare = 0.25;
    private const double WarningDrawFactor = 1.2;
    private const double EcoDrawFactor = 0.7;
    private const double BaselineDrainPerMinute = IdleDrainPerMinute + LoadDrainPerMinute * NormalTraffic / 100;

    private const double SolarStartHour = 6;
    private const double SolarEndHour = 8;
    private const double SolarChargePerMinute = 0.5;
    private const double PowerBackBattery = 5;

    private const double ServersDownSlaDrainPerMinute = 1;

    private double _secondsLeft;

    public double Heat { get; private set; } = CooledHeat;
    public double Battery { get; private set; } = 100;
    public double Traffic { get; private set; } = NormalTraffic;
    public int Stage { get; private set; } = 1;
    public bool EcoMode { get; private set; }
    public ServerStatus Status { get; private set; } = ServerStatus.Running;

    // Seconds left on the UPS, or before a reboot finishes.
    public double SecondsLeft => _secondsLeft;

    public bool ServersServing => Status is ServerStatus.Running or ServerStatus.OnUps;

    public HeatZone Zone => Heat switch
    {
        >= ShutdownHeat => HeatZone.Shutdown,
        >= ThrottleHeat => HeatZone.Throttling,
        >= WarningHeat => HeatZone.Warning,
        _ => HeatZone.Optimal,
    };

    public ServerHealth Health => Status switch
    {
        ServerStatus.ShutDownByHeat => ServerHealth.Down,
        ServerStatus.ShutDownCleanly => ServerHealth.Down,
        ServerStatus.Crashed => ServerHealth.Down,
        ServerStatus.Rebooting => ServerHealth.Down,

        _ when Zone is HeatZone.Warning or HeatZone.Throttling => ServerHealth.Warn,
        _ => ServerHealth.Ok,
    };

    public ServerRack Rack { get; }

    public ServerRoom(Random? random = null)
    {
        Rack = new ServerRack(this, random);
    }

    public bool CanTurnOnEcoMode => Battery <= LowBattery && !EcoMode;

    public bool CanReboot => Status == ServerStatus.ShutDownByHeat && Heat < ThrottleHeat && Battery > 0;

    public double SlaDrainPerMinute => ServersServing ? 0 : ServersDownSlaDrainPerMinute;

    // 1 on a normal night; above 1 the electrical equipment works harder and faults get likelier.
    public double PowerDraw => DrainPerMinute(Traffic) / BaselineDrainPerMinute;

    public void StartNight()
    {
        Battery = 100;
        Heat = CooledHeat;
        Traffic = NormalTraffic;
        EcoMode = false;
        Status = ServerStatus.Running;
    }

    public void SetStage(int stage)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(stage, 1);
        Stage = stage;
    }

    // solarOutput: share of the full roof's power the panels give (dirt and broken panels lower it).
    public void Tick(double realSeconds, double hourOfDay, Game game, double solarOutput = 1)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(realSeconds);

        double minutes = realSeconds / GameClock.RealSecondsPerInGameMinute;
        bool coolingBroken = game.IsRunning<OverheatingServer>();
        bool backupCooling = coolingBroken && game.Upgrades.Owns(typeof(OverheatingServer));
        double attackTraffic = game.Upgrades.Owns(typeof(SecurityAttack)) ? DdosTraffic * CdnAttackFactor : DdosTraffic;
        double demand = game.IsRunning<SecurityAttack>() ? attackTraffic : NormalTraffic;

        Traffic = ServersServing ? Math.Min(demand, Capacity()) : 0;
        UpdateHeat(minutes, coolingBroken, backupCooling);
        UpdateBattery(minutes, hourOfDay, Math.Clamp(solarOutput, 0, 1));
        UpdateStatus(realSeconds);
    }

    // During the Day the battery and the heat stay as the night left them; only a reboot already started finishes.
    public void TickReboot(double realSeconds)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(realSeconds);

        if (Status == ServerStatus.Rebooting)
        {
            CountDownReboot(realSeconds);
        }
    }

    public bool TryTurnOnEcoMode()
    {
        if (!CanTurnOnEcoMode)
        {
            return false;
        }

        EcoMode = true;
        return true;
    }

    public void TurnOffEcoMode()
    {
        EcoMode = false;
    }

    public bool TryGracefulShutdown()
    {
        if (Status != ServerStatus.OnUps)
        {
            return false;
        }

        Status = ServerStatus.ShutDownCleanly;
        return true;
    }

    public bool TryReboot()
    {
        if (!CanReboot)
        {
            return false;
        }

        StartReboot(CleanRebootSeconds);
        return true;
    }

    private double Capacity()
    {
        return EcoMode || Zone == HeatZone.Throttling ? ReducedCapacity : 100;
    }

    private void UpdateHeat(double minutes, bool coolingBroken, bool backupCooling)
    {
        double target;
        if (!ServersServing)
        {
            target = ServersOffHeat;
        }
        else if (coolingBroken)
        {
            target = MaxHeat;
        }
        else
        {
            target = CooledHeat + HeatAtFullLoad * Traffic / 100 + HeatPerExtraStage * (Stage - 1);
        }

        double step = HeatChangePerMinute * minutes;
        if (backupCooling && Heat < target)
        {
            step *= SecondAcHeatFactor;
        }

        Heat = Math.Clamp(Heat < target ? Math.Min(Heat + step, target) : Math.Max(Heat - step, target), MinHeat, MaxHeat);
    }

    private double DrainPerMinute(double traffic)
    {
        double drain = (IdleDrainPerMinute + LoadDrainPerMinute * traffic / 100) * (1 + ExtraStageDrainShare * (Stage - 1));
        if (Zone == HeatZone.Warning)
        {
            drain *= WarningDrawFactor;
        }

        if (EcoMode)
        {
            drain *= EcoDrawFactor;
        }

        return drain;
    }

    private void UpdateBattery(double minutes, double hourOfDay, double solarOutput)
    {
        double change = 0;
        if (Status != ServerStatus.ShutDownCleanly && Status != ServerStatus.Crashed && Status != ServerStatus.ShutDownByHeat)
        {
            change -= DrainPerMinute(Traffic) * minutes;
        }

        if (hourOfDay >= SolarStartHour && hourOfDay < SolarEndHour)
        {
            change += SolarChargePerMinute * solarOutput * minutes;
        }

        Battery = Math.Clamp(Battery + change, 0, 100);
    }

    private void UpdateStatus(double realSeconds)
    {
        switch (Status)
        {
            case ServerStatus.Running:
                if (Heat >= ShutdownHeat)
                {
                    Status = ServerStatus.ShutDownByHeat;
                }
                else if (Battery <= 0)
                {
                    Status = ServerStatus.OnUps;
                    _secondsLeft = UpsSeconds;
                }

                break;
            case ServerStatus.OnUps:
                _secondsLeft -= realSeconds;
                if (Heat >= ShutdownHeat)
                {
                    Status = ServerStatus.ShutDownByHeat;
                }
                else if (Battery > 0)
                {
                    Status = ServerStatus.Running;
                }
                else if (_secondsLeft <= 0)
                {
                    Status = ServerStatus.Crashed;
                }

                break;
            case ServerStatus.ShutDownCleanly:
            case ServerStatus.Crashed:
                if (Battery >= PowerBackBattery)
                {
                    StartReboot(Status == ServerStatus.Crashed ? CrashRebootSeconds : CleanRebootSeconds);
                }

                break;
            case ServerStatus.Rebooting:
                CountDownReboot(realSeconds);
                break;
        }
    }

    private void CountDownReboot(double realSeconds)
    {
        _secondsLeft -= realSeconds;
        if (_secondsLeft <= 0)
        {
            Status = ServerStatus.Running;
        }
    }

    private void StartReboot(double seconds)
    {
        Status = ServerStatus.Rebooting;
        _secondsLeft = seconds;
    }
}
