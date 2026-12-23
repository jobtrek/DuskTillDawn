namespace DuskTillDawn.Core;

/// <summary>A server disk failed. Fixed by swapping it in the server room.</summary>
public sealed class BrokenDisk : Incident
{
    public BrokenDisk()
        : base("A disk is not responding", Room.Servers, points: 100, durationSeconds: 60)
    {
    }

    // The failed disk sits in one Server, picked at random in the rack.
    public BrokenDisk(ServerRack rack)
        : this()
    {
        Hit(rack.PickRandom());
    }

    public override WarningText Warning
    {
        get
        {
            string server = TargetNames(whenNone: "a server");
            return new("Monitoring", $"Disk failing on {server}",
                $"Disk errors reported on {server}. Check it in the Servers tab of Monitoring.");
        }
    }

    public override ServerPart? NeededPart => ServerPart.Drive;

    protected override bool IsRightAction(PlayerAction action)
    {
        return action == PlayerAction.ReplaceDisk;
    }
}
