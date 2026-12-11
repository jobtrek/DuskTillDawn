namespace DuskTillDawn.Core;

// One spot of dirt on a dirty panel, placed in the panel's own 0–1 space so the Panel view can draw it.
public sealed class DirtPatch(double x, double y)
{
    public const double RubSeconds = 0.5;

    public double X { get; } = x;
    public double Y { get; } = y;

    // 1 = untouched, 0 = wiped off.
    public double Dirt { get; internal set; } = 1;
}
