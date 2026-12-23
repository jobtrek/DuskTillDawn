namespace DuskTillDawn.Core;

// A fire broke out. Fixed with the extinguisher in the server room.
public sealed class Fire(double? durationSeconds = null) : Incident(IncidentCatalog.Get(nameof(Fire)), durationSeconds)
{
    public override WarningText Warning => WarningFromData();

    protected override bool IsRightAction(PlayerAction action)
    {
        return action == PlayerAction.UseExtinguisher;
    }
}
