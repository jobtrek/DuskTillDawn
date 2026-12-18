namespace DuskTillDawn.Core;

public enum PhishingStage
{
    Warning,
    Active,
    Escalated,
}

// A fake e-mail arrived. Fixed by reporting it from the control room.
// Ignored, it gets worse (docs/game-v1.md §7): no damage while it is a Warning, the SLA drains once it is
// Active, and the drain doubles once it is Escalated. Reported early, it pays the fast repair bonus.
public sealed class PhishingEmail(double? durationSeconds = null)
    : Incident(IncidentCatalog.Get(nameof(PhishingEmail)), durationSeconds)
{
    // Warning for the first fifth of its time, Escalated for the last fifth: 24 s and 96 s of the usual 2 min,
    // so a shorter one goes through every stage too.
    private const double ActiveFraction = 0.2;
    private const double EscalatedFraction = 0.8;

    public PhishingStage Stage => ((DurationSeconds - TimeRemaining) / DurationSeconds) switch
    {
        >= EscalatedFraction => PhishingStage.Escalated,
        >= ActiveFraction => PhishingStage.Active,
        _ => PhishingStage.Warning,
    };

    public override double SlaDrainPerMinute => Stage switch
    {
        PhishingStage.Escalated => base.SlaDrainPerMinute * 2,
        PhishingStage.Active => base.SlaDrainPerMinute,
        _ => 0,
    };

    protected override bool IsRightAction(PlayerAction action)
    {
        return action == PlayerAction.ReportEmail;
    }
}
