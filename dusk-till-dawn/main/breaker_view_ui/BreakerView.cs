using Godot;

// The main breaker as the Breaker view shows it.
public readonly record struct BreakerReading(bool IsOn, bool HasFault)
{
    // With the power cut there is nothing left to spark.
    public bool IsSparking => IsOn && HasFault;
}

// The Breaker view: a 3D close-up of the main breaker. During an Electrical fault the player drags the lever down to
// cut the power, then back up to restore it. A click on the lever throws it too.
// The trigger (PowerBreakerSpot) decides whether a throw counts.
public partial class BreakerView : CanvasLayer
{
    [Signal] public delegate void LeverThrownEventHandler();
    [Signal] public delegate void CloseRequestedEventHandler();

    [Export] public float OpenDuration = 0.45f;
    [Export] public float RevealDuration = 0.6f;
    [Export] public float LeverSpeed = 7f;
    [Export] public float HoverScale = 1.12f;
    [Export] public float HoverSpeed = 1.5f;
    [Export] public float PoweredLight = 0.55f;
    [Export] public float CutLight = 0.12f;

    // How far the lever gives when it is locked, so the player feels it is stuck on purpose.
    private const float LockedGive = 0.15f;
    private const float ClickDistance = 0.015f;
    private const float FootTravel = 0.078f;
    private const float BarTravel = 0.125f;
    private const float BarDepth = 0.27f;
    private const float LeanDegrees = 20f;
    private static readonly Vector3 BarSize = new(0.42f, 0.14f, 0.14f);
    private static readonly Color OnTint = new(0.2f, 1f, 0.3f);
    private static readonly Color OffTint = new(1f, 0.2f, 0.15f);

    private Control _root = null!;
    private Control _panel = null!;
    private Control _backdrop = null!;
    private BlockReveal _reveal = null!;
    private Label _hint = null!;
    private Control _stage = null!;
    private SubViewport _viewport = null!;
    private Camera3D _camera = null!;
    private Node3D _lever = null!;
    private DirectionalLight3D _sun = null!;
    private GpuParticles3D _sparks = null!;
    private StandardMaterial3D _led = null!;
    private Tween? _openTween;

    private BreakerReading _reading = new(IsOn: true, HasFault: false);
    // 1 is all the way up (on), 0 all the way down (off).
    private float _lift = 1f;
    private bool _dragging;
    private bool _hovering;
    private float _grabHeight;
    private float _grabLift;
    private bool _movedWhileHeld;

    private bool IsLocked => _reading is { IsOn: true, HasFault: false };
    private float RestLift => _reading.IsOn ? 1f : 0f;
    private float BarHeight => Mathf.Lerp(-BarTravel, BarTravel, _lift);

    public override void _Ready()
    {
        _root = GetNode<Control>("Root");
        _panel = GetNode<Control>("%Panel");
        _backdrop = GetNode<Control>("Root/Backdrop");
        _reveal = GetNode<BlockReveal>("%BlockReveal");
        _hint = GetNode<Label>("%Hint");
        _stage = GetNode<Control>("%Stage");
        _viewport = GetNode<SubViewport>("%Stage/Viewport");
        _camera = GetNode<Camera3D>("%Camera");
        _lever = GetNode<Node3D>("%Lever");
        _sun = GetNode<DirectionalLight3D>("%Sun");
        _sparks = GetNode<GpuParticles3D>("%Sparks");
        _led = (StandardMaterial3D)GetNode<MeshInstance3D>("%Led").MaterialOverride;

        _camera.LookAtFromPosition(_camera.Position, new Vector3(0, 0, 0.1f));
        _stage.GuiInput += OnStageInput;
        _stage.MouseExited += () => SetHovering(false);
        VisibilityChanged += OnVisibilityChanged;
        _viewport.RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled;
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (Visible && UiMotion.TryConsumeClose(_root, @event))
        {
            EmitSignal(SignalName.CloseRequested);
        }
    }

    // Called every frame while the view is open: the night keeps going behind it.
    public void ShowBreaker(BreakerReading reading)
    {
        _reading = reading;
        _sparks.Emitting = reading.IsSparking;
        _sun.LightEnergy = reading.IsOn ? PoweredLight : CutLight;
        _led.AlbedoColor = reading.IsOn ? OnTint : OffTint;
        string step = reading switch
        {
            { IsOn: false } => "Drag the lever up to bring the power back",
            { HasFault: true } => "Drag the lever down to cut the power",
            _ => "The power is on",
        };
        _hint.Text = $"{step} · Esc to close";
    }

    public override void _Process(double delta)
    {
        if (!Visible)
        {
            return;
        }

        if (!_dragging)
        {
            _lift = Mathf.MoveToward(_lift, RestLift, LeverSpeed * (float)delta);
        }

        PlaceLever();
        float scale = _hovering || _dragging ? HoverScale : 1f;
        _lever.Scale = Vector3.One * Mathf.MoveToward(_lever.Scale.X, scale, HoverSpeed * (float)delta);
    }

    private void PlaceLever()
    {
        _lever.Position = new Vector3(0, Mathf.Lerp(-FootTravel, FootTravel, _lift), _lever.Position.Z);
        _lever.RotationDegrees = new Vector3(Mathf.Lerp(LeanDegrees, -LeanDegrees, _lift), 0, 0);
    }

    private void OnStageInput(InputEvent @event)
    {
        if (@event is InputEventMouseMotion motion)
        {
            if (_dragging)
            {
                Drag(motion.Position);
            }
            else
            {
                SetHovering(IsOnLever(motion.Position));
            }
        }
        else if (@event is InputEventMouseButton { ButtonIndex: MouseButton.Left } click)
        {
            if (click.Pressed)
            {
                Grab(click.Position);
            }
            else if (_dragging)
            {
                LetGo();
            }

            _stage.AcceptEvent();
        }
    }

    private void Grab(Vector2 mouse)
    {
        if (!IsOnLever(mouse) || HeightAt(mouse) is not { } height)
        {
            return;
        }

        _dragging = true;
        _movedWhileHeld = false;
        _grabHeight = height;
        _grabLift = _lift;
    }

    private void Drag(Vector2 mouse)
    {
        if (HeightAt(mouse) is not { } height)
        {
            return;
        }

        float moved = height - _grabHeight;
        _movedWhileHeld |= Mathf.Abs(moved) > ClickDistance;
        _lift = Mathf.Clamp(_grabLift + moved / (2f * BarTravel), IsLocked ? 1f - LockedGive : 0f, 1f);
    }

    // Past the middle the lever snaps over; before it, the spring pulls it back.
    private void LetGo()
    {
        _dragging = false;
        if (IsLocked)
        {
            _lift = 1f - LockedGive;
        }
        else if (!_movedWhileHeld || Mathf.Abs(_lift - RestLift) > 0.5f)
        {
            EmitSignal(SignalName.LeverThrown);
        }
    }

    private void SetHovering(bool hovering)
    {
        _hovering = hovering;
        _stage.MouseDefaultCursorShape = hovering ? Control.CursorShape.PointingHand : Control.CursorShape.Arrow;
    }

    private bool IsOnLever(Vector2 mouse)
    {
        Vector3 from = _camera.ProjectRayOrigin(mouse);
        Vector3 to = from + _camera.ProjectRayNormal(mouse) * 20f;
        var bar = new Aabb(new Vector3(0, BarHeight, BarDepth) - BarSize / 2f, BarSize);
        return bar.IntersectsSegment(from, to);
    }

    // How high the mouse is on the upright plane the bar moves in.
    private float? HeightAt(Vector2 mouse)
    {
        var plane = new Plane(Vector3.Back, BarDepth);
        return plane.IntersectsRay(_camera.ProjectRayOrigin(mouse), _camera.ProjectRayNormal(mouse))?.Y;
    }

    private void OnVisibilityChanged()
    {
        // The view stays in the scene all night but is open only a few times: render the close-up only while open.
        _viewport.RenderTargetUpdateMode = Visible ? SubViewport.UpdateMode.Always : SubViewport.UpdateMode.Disabled;
        _dragging = false;
        SetHovering(false);
        if (!Visible)
        {
            return;
        }

        _lift = RestLift;
        PlaceLever();
        _openTween = UiMotion.PlayLiftOpen(_panel, _reveal, _openTween, OpenDuration, RevealDuration, _backdrop);
    }
}
