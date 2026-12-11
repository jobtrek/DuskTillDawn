namespace DuskTillDawn.Core;

// A piece of glass the lightning knocked out of a damaged panel. Its hole sits in the panel's own 0–1 space,
// and its shape fits only that hole, without rotation.
public sealed class PanelPiece(int shape, double x, double y)
{
    public const int ShapeCount = 6;

    public int Shape { get; } = shape;
    public double X { get; } = x;
    public double Y { get; } = y;
    public bool IsPlaced { get; internal set; }
}
