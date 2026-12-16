using Godot;

/// <summary>
/// Segmented SLA bar: one voxel block per 10 % (Blocks = 10), coloured by health.
/// The block being drained empties from the top down.
/// </summary>
public partial class SlaBar : Control
{
    [Export] public int Blocks = 10;
    [Export] public int Gap = 2;
    [Export] public double WarnBelow = 60;
    [Export] public double BadBelow = 30;

    private double _value = 100;

    public double Value
    {
        get => _value;
        set
        {
            double clamped = Mathf.Clamp(value, 0, 100);
            if (clamped == _value)
            {
                return;
            }

            _value = clamped;
            QueueRedraw();
        }
    }

    public Color CurrentColor => UiTheme.Color(_value < BadBelow ? "bad" : _value < WarnBelow ? "warn" : "good");

    public override void _Ready()
    {
        Resized += QueueRedraw;
    }

    public override void _Draw()
    {
        // Whole pixels only, so the blocks stay crisp.
        int width = Mathf.FloorToInt((Size.X - Gap * (Blocks - 1)) / Blocks);
        int height = Mathf.FloorToInt(Size.Y);
        int edge = Mathf.Max(2, height / 5);
        double perBlock = 100.0 / Blocks;
        Color color = CurrentColor;
        Color empty = UiTheme.Color("bar_empty");

        for (int i = 0; i < Blocks; i++)
        {
            var position = new Vector2(i * (width + Gap), 0);
            DrawRect(new Rect2(position, new Vector2(width, height)), empty);

            double fill = Mathf.Clamp((_value - i * perBlock) / perBlock, 0, 1);
            int filled = Mathf.RoundToInt(fill * height);
            if (filled <= 0)
            {
                continue;
            }

            var top = position + new Vector2(0, height - filled);
            DrawRect(new Rect2(top, new Vector2(width, filled)), color);
            DrawRect(new Rect2(top, new Vector2(width, Mathf.Min(edge, filled))), color.Lightened(0.3f));
            DrawRect(new Rect2(position + new Vector2(0, height - edge), new Vector2(width, edge)), color.Darkened(0.3f));
        }
    }
}
