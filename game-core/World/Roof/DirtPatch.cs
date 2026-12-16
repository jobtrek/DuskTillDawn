using System;

namespace DuskTillDawn.Core;

// One spot of dirt on a dirty panel or a clogged AC filter, placed in its own 0–1 space so the Close-up can draw it.
public sealed class DirtPatch(double x, double y)
{
    public const double RubSeconds = 0.5;

    public double X { get; } = x;
    public double Y { get; } = y;

    // 1 = untouched, 0 = wiped off.
    public double Dirt { get; private set; } = 1;

    // True once the patch is wiped off.
    public bool Rub(double seconds)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(seconds);
        Dirt = Math.Max(0, Dirt - seconds / RubSeconds);
        return Dirt <= 0;
    }
}
