namespace DuskTillDawn.Core;

// A server cable came out. Fixed by plugging it back in the server room.
public sealed class UnpluggedCable() : Incident(IncidentCatalog.Get(nameof(UnpluggedCable)))
{
    public override WarningText Warning => WarningFromData();

    protected override bool IsRightAction(PlayerAction action)
    {
        return action == PlayerAction.PlugCable;
    }
}
