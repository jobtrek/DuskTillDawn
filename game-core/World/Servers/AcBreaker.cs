namespace DuskTillDawn.Core;

// The AC's own breaker, a switch inside the AC. Its cover stays shut until the player opens it.
public sealed class AcBreaker(bool tripped = false)
{
    public bool IsTripped { get; private set; } = tripped;

    public bool IsCoverOpen { get; private set; } = !tripped;

    public void OpenCover()
    {
        IsCoverOpen = true;
    }

    public void FlipOn()
    {
        if (IsCoverOpen)
        {
            IsTripped = false;
        }
    }
}
