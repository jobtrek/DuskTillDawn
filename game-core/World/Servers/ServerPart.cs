namespace DuskTillDawn.Core;

// The parts inside a ServerNode that can fail and that the player swaps by hand in the Rack view.
// A dead drive is its own Incident (BrokenDisk); the other three are a Hardware failure.
public enum ServerPart
{
    Cpu,
    Ram,
    Fan,
    Drive,
}
