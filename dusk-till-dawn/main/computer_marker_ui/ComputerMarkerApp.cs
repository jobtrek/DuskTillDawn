using Godot;

// Shows the player where the desk computer is: over it when it is on screen,
// on the screen edge pointing towards it when it is not.
public partial class ComputerMarkerApp : CanvasLayer
{
    [Export] public float EdgeMargin = 48f;
    [Export] public float HeightAboveTarget = 1.6f;
    [Export] public float BobPixels = 6f;
    [Export] public float BobSpeed = 4f;

    private Control _marker = null!;
    private TextureRect _arrow = null!;
    private Label _label = null!;
    private Camera3D? _camera;
    private Node3D? _target;
    private float _time;

    public override void _Ready()
    {
        _marker = GetNode<Control>("%Marker");
        _arrow = GetNode<TextureRect>("%Arrow");
        _label = GetNode<Label>("%Label");
    }

    public void Track(Camera3D camera, Node3D target)
    {
        _camera = camera;
        _target = target;
    }

    public override void _Process(double delta)
    {
        if (!Visible || _camera == null || _target == null)
        {
            return;
        }

        _time += (float)delta;
        Vector2 screen = _marker.GetViewportRect().Size;
        Vector3 point = _target.GlobalPosition + Vector3.Up * HeightAboveTarget;
        bool behind = _camera.IsPositionBehind(point);
        Vector2 projected = _camera.UnprojectPosition(point);
        var inner = new Rect2(Vector2.One * EdgeMargin, screen - Vector2.One * EdgeMargin * 2);

        if (!behind && inner.HasPoint(projected))
        {
            float bob = Mathf.Sin(_time * BobSpeed) * BobPixels;
            Place(projected + new Vector2(0, bob), Mathf.Pi, true);
            return;
        }

        Vector2 centre = screen / 2;
        Vector2 direction = behind ? centre - projected : projected - centre;
        if (direction == Vector2.Zero)
        {
            direction = Vector2.Down;
        }

        Place(centre + ToEdge(direction, inner.Size / 2), direction.Angle() + Mathf.Pi / 2, false);
    }

    private void Place(Vector2 point, float arrowRotation, bool showLabel)
    {
        _marker.Position = point - _marker.Size / 2;
        _arrow.Rotation = arrowRotation;
        _label.Visible = showLabel;
    }

    private static Vector2 ToEdge(Vector2 direction, Vector2 halfSize)
    {
        float scaleX = direction.X == 0 ? float.MaxValue : halfSize.X / Mathf.Abs(direction.X);
        float scaleY = direction.Y == 0 ? float.MaxValue : halfSize.Y / Mathf.Abs(direction.Y);
        return direction * Mathf.Min(scaleX, scaleY);
    }
}
