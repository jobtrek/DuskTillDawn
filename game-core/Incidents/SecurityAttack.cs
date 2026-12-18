namespace DuskTillDawn.Core;

// Too much suspicious traffic on one Server. Fixed by turning on its firewall over SSH from the control room.
public sealed class SecurityAttack : Incident
{
    public SecurityAttack(double? durationSeconds = null)
        : base(IncidentCatalog.Get(nameof(SecurityAttack)), durationSeconds)
    {
    }

    // The flood aims at one Server; the warning never names it, the player finds it on Monitoring.
    public SecurityAttack(ServerRack rack, double? durationSeconds = null)
        : this(durationSeconds)
    {
        Hit(rack.PickRandom());
    }

    public override WarningText Warning => WarningFromData();

    protected override bool IsRightAction(PlayerAction action)
    {
        return action == PlayerAction.EnableTrafficFilter;
    }
}
