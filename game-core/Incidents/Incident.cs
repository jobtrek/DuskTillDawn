using System;
using System.Collections.Generic;
using System.Linq;

namespace DuskTillDawn.Core;

public enum IncidentState
{
    Pending,
    Running,
    // Fixed by the player, but the room still has to get back to normal (e.g. cool down) before it counts.
    Recovering,
    Succeeded,
    Failed,
}

public enum Room
{
    Roof,
    Control,
    Servers,
}

public enum PlayerAction
{
    EnableTrafficFilter,
    UpdatePackages,
    ReplaceDisk,
    RestartCooling,
    UseExtinguisher,
    PlugCable,
    ReportEmail,
    RepairPanel,
    ResetPowerBreaker,
    ReloadWebServer,
    ReplacePart,
}

public abstract class Incident
{
    private const double RoundingMargin = 1e-9;
    private const double DefaultSlaDrainPerMinute = 0.2;
    private const double DefaultSlaRestoredOnSuccess = 5;

    protected Incident(string alert, Room room, int points, double durationSeconds, bool hasTimeLimit = true)
    {
        Alert = alert;
        Room = room;
        Points = points;
        DurationSeconds = durationSeconds;
        TimeRemaining = durationSeconds;
        HasTimeLimit = hasTimeLimit;
    }

    internal void AddTime(double seconds)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(seconds);
        DurationSeconds += seconds;
        TimeRemaining += seconds;
    }

    // Set by Game when the incident joins the night; 0 until then.
    public int Id { get; internal set; }
    public string Alert { get; }
    public Room Room { get; }
    public int Points { get; }
    public double DurationSeconds { get; private set; }
    public bool HasTimeLimit { get; }
    public double TimeRemaining { get; private set; }
    public IncidentState State { get; private set; } = IncidentState.Pending;
    private PlayerProfile? _fixedBy;

    // How much SLA the company loses per in-game minute while this incident is left running.
    public virtual double SlaDrainPerMinute => DefaultSlaDrainPerMinute;

    // A flaw nobody exploits yet: its Servers keep serving, but the company still pays a flat drain for the risk.
    public virtual bool KeepsTargetsServing => false;

    // How much SLA the company wins back when this incident is fixed in time.
    public virtual double SlaRestoredOnSuccess => DefaultSlaRestoredOnSuccess;


    public IReadOnlyList<Server> Targets { get; private set; } = [];

    // The Warning mail the inbox gets when this Incident starts; null when it sends none.
    public virtual WarningText? Warning => null;

    // The spare this Incident is fixed with; null when the fix needs none.
    public virtual ServerPart? NeededPart => null;

    protected string TargetNames(string whenNone)
    {
        return Targets.Count == 0 ? whenNone : string.Join(", ", Targets.Select(server => server.Name));
    }

    public void Hit(params Server[] servers)
    {
        Targets = servers;
    }


    public event Action<Incident>? Succeeded;

    public void Start()
    {
        if (State == IncidentState.Pending)
        {
            State = IncidentState.Running;
        }
    }

    public void Tick(double seconds)
    {
        if (State != IncidentState.Running || !HasTimeLimit)
        {
            return;
        }

        TimeRemaining -= seconds;

        if (TimeRemaining <= RoundingMargin)
        {
            TimeRemaining = 0;
            State = IncidentState.Failed;
        }
    }

    public bool Repair(PlayerProfile player, PlayerAction action)
    {
        if (State != IncidentState.Running || !IsRightAction(action))
        {
            return false;
        }

        if (NeedsRecovery)
        {
            _fixedBy = player;
            State = IncidentState.Recovering;
            return true;
        }

        Succeed(player);
        return true;
    }

    // The timer stopped at the fix, so the fast bonus is counted from that moment, not from when the room recovered.
    public bool TryFinishRecovery(ServerRoom room)
    {
        if (State != IncidentState.Recovering || _fixedBy is not { } player || !IsRecovered(room))
        {
            return false;
        }

        Succeed(player);
        return true;
    }

    /// <summary>Each incident decides which action fixes it.</summary>
    protected abstract bool IsRightAction(PlayerAction action);

    // Most fixes count at once; a few (cooling) only count once the room is back to normal.
    protected virtual bool NeedsRecovery => false;

    protected virtual bool IsRecovered(ServerRoom room)
    {
        return true;
    }

    private void Succeed(PlayerProfile player)
    {
        State = IncidentState.Succeeded;
        player.EarnPoints(PointsRule.RepairReward(Points, TimeRemaining, DurationSeconds));
        Succeeded?.Invoke(this);
    }
}
