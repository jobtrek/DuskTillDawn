using Godot;

// One missing piece of a damaged panel's glass, or the hole it leaves, drawn as blocky solar cells on a 3×3 grid.
// Every shape is different and none fits another's hole, so the player matches them by outline alone.
public partial class PieceShape : Control
{
    private const int Grid = 3;

    private static readonly Vector2I[][] Shapes =
    [
        [new(0, 0), new(0, 1), new(0, 2), new(1, 2)],
        [new(0, 0), new(1, 0), new(2, 0), new(1, 1)],
        [new(1, 0), new(2, 0), new(0, 1), new(1, 1)],
        [new(0, 0), new(1, 0), new(0, 1), new(1, 1)],
        [new(1, 0), new(1, 1), new(1, 2)],
        [new(1, 0), new(0, 1), new(1, 1), new(2, 1), new(1, 2)],
    ];

    private static readonly Color CellColor = new(0.16f, 0.3f, 0.58f);
    private static readonly Color CellLight = new(0.38f, 0.58f, 0.9f);
    private static readonly Color CellDark = new(0.06f, 0.1f, 0.22f);
    private static readonly Color HoleColor = new(0.03f, 0.03f, 0.04f);
    private static readonly Color HoleEdge = new(0.22f, 0.16f, 0.1f);

    private int _shape;
    private bool _isHole;

    public int Shape
    {
        get => _shape;
        set
        {
            _shape = value;
            QueueRedraw();
        }
    }

    public bool IsHole
    {
        get => _isHole;
        set
        {
            _isHole = value;
            QueueRedraw();
        }
    }

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        Resized += QueueRedraw;
    }

    // Hit test on the cells, not the 3×3 box, so a drop between two cells of an L does not count.
    public bool HasCellAt(Vector2 globalPoint)
    {
        Vector2 local = (globalPoint - GlobalPosition) / Scale;
        float cell = Size.X / Grid;
        foreach (Vector2I at in Shapes[_shape])
        {
            if (new Rect2(at.X * cell, at.Y * cell, cell, cell).HasPoint(local))
            {
                return true;
            }
        }

        return false;
    }

    public override void _Draw()
    {
        float cell = Mathf.Floor(Size.X / Grid);
        float edge = Mathf.Max(2f, Mathf.Floor(cell / 8f));
        foreach (Vector2I at in Shapes[_shape])
        {
            var rect = new Rect2(at.X * cell, at.Y * cell, cell, cell);
            if (_isHole)
            {
                DrawRect(rect, HoleEdge);
                DrawRect(rect.Grow(-edge), HoleColor);
                continue;
            }

            DrawRect(rect, CellDark);
            DrawRect(rect.Grow(-edge), CellColor);
            DrawRect(new Rect2(rect.Position + new Vector2(edge, edge), new Vector2(cell - 2 * edge, edge)), CellLight);
            DrawRect(new Rect2(rect.Position + new Vector2(edge, edge), new Vector2(edge, cell - 2 * edge)), CellLight);
        }
    }
}
