namespace DuskTillDawn.Core;

// The main breaker on the server room wall: one big lever that cuts the basement power and brings it back.
public sealed class PowerBreaker
{
    public bool IsOn { get; private set; } = true;

    internal void Throw()
    {
        IsOn = !IsOn;
    }
}
