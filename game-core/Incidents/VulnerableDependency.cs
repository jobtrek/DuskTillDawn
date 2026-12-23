namespace DuskTillDawn.Core;

// A Log4Shell-style flaw in a library on one Server, not exploited yet. Fixed by updating its packages over SSH.
public sealed class VulnerableDependency : Incident
{
    public VulnerableDependency(ServerRack rack, double durationSeconds = 75)
        : base("A server runs a vulnerable library", Room.Control, points: 150, durationSeconds)
    {
        Hit(rack.PickRandom());
    }

    // Says what is wrong and where, never the fix: the player has to know it.
    public override WarningText Warning => new("IT Security", "Log4Shell: critical flaw on " + TargetNames("a server"),
        $"The logging library on {TargetNames("one of our servers")} has a critical flaw (Log4Shell). Attackers can run their own code on it.");

    public override double SlaDrainPerMinute => 0.4;

    public override bool KeepsTargetsServing => true;

    protected override bool IsRightAction(PlayerAction action)
    {
        return action == PlayerAction.UpdatePackages;
    }
}
