namespace DuskTillDawn.Core;

// Too much suspicious traffic on one Server. Fixed by turning on its firewall over SSH from the control room.
public sealed class SecurityAttack : Incident
{
    public SecurityAttack(double durationSeconds = 60)
        : base("Too many suspicious visits!", Room.Control, points: 150, durationSeconds)
    {
    }

    // The flood aims at one Server; the warning never names it, the player finds it on Monitoring.
    public SecurityAttack(ServerRack rack, double durationSeconds = 60)
        : this(durationSeconds)
    {
        Hit(rack.PickRandom());
    }

    public override WarningText Warning => new("IT Security", "Suspicious traffic spike",
        "Someone is flooding one of our servers. Find the overloaded one on Monitoring and turn on its traffic filter from the Terminal.");

    protected override bool IsRightAction(PlayerAction action)
    {
        return action == PlayerAction.EnableTrafficFilter;
    }
}
