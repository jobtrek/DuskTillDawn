using DuskTillDawn.Core;
using Godot;

// The Parcel as the Parcel view shows it: what is printed on its label, the part inside and whether it was opened.
public readonly record struct ParcelReading(string Id, ServerPart Part, bool IsOpened);

// The Parcel view: a 3D close-up of one Parcel at the Dock. The player turns the box, reads its label, clicks it to
// open it, then accepts the part or sends it back. The view never says what was ordered: the Order mail does.
public partial class ParcelView : CanvasLayer
{
    [Signal] public delegate void OpenPressedEventHandler();
    [Signal] public delegate void AcceptPressedEventHandler();
    [Signal] public delegate void SendBackPressedEventHandler();
    [Signal] public delegate void CloseRequestedEventHandler();

    [Export] public float OpenDuration = 0.45f;
    [Export] public float RevealDuration = 0.6f;
    [Export] public float UnpackDuration = 0.4f;
    [Export] public float TurnPerPixel = 0.01f;

    private const string ClosedHint = "Drag to turn the box · Click it to open · Esc to leave it here";
    private const string OpenedHint = "Accept the part or send it back · Esc to leave it here";

    // A hand is never perfectly still: a press that moves less than this is a click, not a turn.
    private const float ClickPixels = 6f;
    private const float MinPitch = -0.15f;
    private const float MaxPitch = 0.9f;
    // The part starts on the floor of the box and is lifted above the flaps.
    private const float PartInsideHeight = -0.06f;
    private const float PartLiftedHeight = 0.24f;
    private static readonly CloseUpStage.Pose CameraPose = new(new Vector3(0f, 0.5f, 1f), new Vector3(0f, 0.08f, 0f));
    private static readonly Aabb ClosedBox = new(new Vector3(-0.205f, -0.125f, -0.165f), new Vector3(0.41f, 0.265f, 0.33f));

    private Control _root = null!;
    private Control _panel = null!;
    private Control _backdrop = null!;
    private BlockReveal _reveal = null!;
    private Label _hint = null!;
    private Control _stage = null!;
    private Camera3D _camera = null!;
    private CloseUpStage _closeUp = null!;
    private Node3D _box = null!;
    private Node3D _sealed = null!;
    private Node3D _open = null!;
    private Node3D _part = null!;
    private Label3D _labelText = null!;
    private Tween? _openTween;
    private Tween? _unpackTween;

    private ParcelReading _reading;
    // How far the box is turned around itself, and how far its top leans towards the player.
    private float _yaw;
    private float _pitch;
    private bool _pressed;
    private bool _pressedOnBox;
    private bool _turning;
    private Vector2 _pressPosition;

    public override void _Ready()
    {
        _root = GetNode<Control>("Root");
        _panel = GetNode<Control>("%Panel");
        _backdrop = GetNode<Control>("Root/Backdrop");
        _reveal = GetNode<BlockReveal>("%BlockReveal");
        _hint = GetNode<Label>("%Hint");
        _stage = GetNode<Control>("%Stage");
        _camera = GetNode<Camera3D>("%Camera");
        _box = GetNode<Node3D>("%Box");
        _sealed = GetNode<Node3D>("%Sealed");
        _open = GetNode<Node3D>("%Open");
        _part = GetNode<Node3D>("%Part");
        _labelText = GetNode<Label3D>("%LabelText");

        _closeUp = new CloseUpStage(_camera, GetNode<SubViewport>("%Stage/Viewport"), _stage, shakeDistance: 0f);
        _closeUp.Look(CameraPose);
        _closeUp.SetOpen(false);

        var accept = GetNode<Button>("%Accept");
        var sendBack = GetNode<Button>("%SendBack");
        accept.Pressed += () => EmitSignal(SignalName.AcceptPressed);
        sendBack.Pressed += () => EmitSignal(SignalName.SendBackPressed);
        UiMotion.AddHover(accept);
        UiMotion.AddHover(sendBack);

        _stage.GuiInput += OnStageInput;
        _stage.MouseExited += () => ShowHand(false);
        VisibilityChanged += OnVisibilityChanged;
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (Visible && UiMotion.TryConsumeClose(_root, @event))
        {
            EmitSignal(SignalName.CloseRequested);
        }
    }

    // Called every frame while the view is open: the night keeps going behind it.
    public void ShowParcel(ParcelReading reading)
    {
        if (reading == _reading)
        {
            return;
        }

        bool openedNow = Visible && reading.IsOpened && !_reading.IsOpened;
        _reading = reading;
        _labelText.Text = $"{reading.Id}\n{Orders.NameOf(reading.Part)}";
        _hint.Text = reading.IsOpened ? OpenedHint : ClosedHint;
        _sealed.Visible = !reading.IsOpened;
        _open.Visible = reading.IsOpened;
        _part.Visible = reading.IsOpened;
        foreach (ServerPart part in System.Enum.GetValues<ServerPart>())
        {
            _part.GetNode<Node3D>(part.ToString()).Visible = part == reading.Part;
        }

        if (openedNow)
        {
            Unpack();
        }
    }

    // The box turns back to the player, whichever way is shorter, while the part comes out.
    private void Unpack()
    {
        ShowHand(false);
        float fromYaw = Mathf.Wrap(_yaw, -Mathf.Pi, Mathf.Pi);
        float fromPitch = _pitch;
        LiftPart(PartInsideHeight);
        _unpackTween?.Kill();
        _unpackTween = CreateTween().SetParallel();
        _unpackTween.TweenMethod(Callable.From<float>(left => Turn(fromYaw * left, fromPitch * left)), 1f, 0f, UnpackDuration)
            .SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
        _unpackTween.TweenMethod(Callable.From<float>(LiftPart), PartInsideHeight, PartLiftedHeight, UnpackDuration)
            .SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
    }

    private void LiftPart(float height)
    {
        _part.Position = new Vector3(0f, height, 0f);
    }

    // Leaning after turning keeps the drag straight on screen, whatever side faces the player.
    private void Turn(float yaw, float pitch)
    {
        _yaw = yaw;
        _pitch = Mathf.Clamp(pitch, MinPitch, MaxPitch);
        _box.Basis = new Basis(Vector3.Right, _pitch) * new Basis(Vector3.Up, _yaw);
    }

    private void OnStageInput(InputEvent @event)
    {
        if (@event is InputEventMouseMotion motion)
        {
            if (_pressed)
            {
                Drag(motion);
            }
            else
            {
                ShowHand(IsOnClosedBox(motion.Position));
            }
        }
        else if (@event is InputEventMouseButton { ButtonIndex: MouseButton.Left } click)
        {
            if (click.Pressed)
            {
                _pressed = true;
                _turning = false;
                _pressPosition = click.Position;
                _pressedOnBox = IsOnClosedBox(click.Position);
            }
            else if (_pressed)
            {
                LetGo();
            }

            _stage.AcceptEvent();
        }
    }

    private void Drag(InputEventMouseMotion motion)
    {
        if (!_turning)
        {
            if (motion.Position.DistanceTo(_pressPosition) < ClickPixels)
            {
                return;
            }

            _turning = true;
            // The player takes over: the box must not keep turning back by itself.
            FinishUnpacking();
        }

        Turn(_yaw + motion.Relative.X * TurnPerPixel, _pitch + motion.Relative.Y * TurnPerPixel);
    }

    private void LetGo()
    {
        _pressed = false;
        if (!_turning && _pressedOnBox)
        {
            EmitSignal(SignalName.OpenPressed);
        }
    }

    private void FinishUnpacking()
    {
        _unpackTween?.Kill();
        LiftPart(PartLiftedHeight);
    }

    private bool IsOnClosedBox(Vector2 mouse)
    {
        if (_reading.IsOpened)
        {
            return false;
        }

        Transform3D toBox = _box.GlobalTransform.AffineInverse();
        Vector3 from = _camera.ProjectRayOrigin(mouse);
        Vector3 to = from + _camera.ProjectRayNormal(mouse) * 20f;
        return ClosedBox.IntersectsSegment(toBox * from, toBox * to);
    }

    private void ShowHand(bool hand)
    {
        _stage.MouseDefaultCursorShape = hand ? Control.CursorShape.PointingHand : Control.CursorShape.Arrow;
    }

    private void OnVisibilityChanged()
    {
        _closeUp.SetOpen(Visible);
        _pressed = false;
        ShowHand(false);
        FinishUnpacking();
        if (!Visible)
        {
            return;
        }

        Turn(0f, 0f);
        _openTween = UiMotion.PlayLiftOpen(_panel, _reveal, _openTween, OpenDuration, RevealDuration, _backdrop);
    }
}
