using System.Collections.Generic;
using DuskTillDawn.Core;
using Godot;

// The AC as the AC view shows it: the code on its display (null when nothing is wrong), the room's heat and the filter.
public readonly record struct AcReading(string? ErrorCode, double Heat, AirFilter? Filter);

// The AC view: a 3D close-up of the open AC unit. Its display shows an error code and the sticker says what each code
// means. The player slides the clogged filter out, rubs the dust off, puts it back and flips the red power switch.
// Restarting too early costs only time: the AC tries to start, then the same code comes back.
// The trigger (AcRepairSpot) decides what each move does to the AC.
public partial class AcView : CanvasLayer
{
    [Signal] public delegate void FilterSlidEventHandler(bool slideOut);
    [Signal] public delegate void PatchRubbedEventHandler(int patch, double seconds);
    [Signal] public delegate void RestartPressedEventHandler();
    [Signal] public delegate void CloseRequestedEventHandler();

    [Export] public float OpenDuration = 0.45f;
    [Export] public float RevealDuration = 0.6f;
    [Export] public float SlideDuration = 0.5f;
    [Export] public float HoverDuration = 0.12f;
    [Export] public float HoverSlide = 0.05f;
    [Export] public float RestartSeconds = 3f;
    [Export] public float SwitchedOffSeconds = 0.7f;
    [Export] public float ShakeDistance = 10f;
    [Export] public float PatchSize = 0.17f;
    [Export] public Texture2D DirtTexture { get; set; } = null!;

    private readonly record struct Pose(Vector3 Eye, Vector3 Target);

    private static readonly Pose UnitPose = new(new Vector3(0, 1.2f, 2.65f), new Vector3(0, 1.2f, 0.4f));
    private static readonly Pose FilterPose = new(new Vector3(0, 0.95f, 2.1f), new Vector3(0, 0.92f, 1f));
    private static readonly Vector3 FilterIn = new(0, 0.656f, 0.36f);
    private static readonly Vector3 FilterOut = new(0, 0.68f, 1.05f);
    private static readonly Vector2 FilterMedia = new(0.5f, 0.44f);
    private static readonly Aabb FilterBox = new(new Vector3(-0.28f, 0.656f, 0.3f), new Vector3(0.56f, 0.5f, 0.15f));
    private static readonly Aabb SwitchBox = new(new Vector3(0.17f, 1.51f, 0.42f), new Vector3(0.16f, 0.25f, 0.1f));
    private const float FilterMiddle = 0.25f;
    private const float PatchDepth = 0.045f;
    private static readonly Color ErrorTint = new(1f, 0.35f, 0.3f);
    private static readonly Color OkTint = new(0.5f, 1f, 0.55f);
    private static readonly Color StartingTint = new(1f, 0.8f, 0.35f);

    private Control _root = null!;
    private Control _panel = null!;
    private Control _backdrop = null!;
    private BlockReveal _reveal = null!;
    private Label _title = null!;
    private Label _hint = null!;
    private Control _stage = null!;
    private SubViewport _viewport = null!;
    private Camera3D _camera = null!;
    private Node3D _filter = null!;
    private Label3D _code = null!;
    private Label3D _heat = null!;
    private Label3D _power = null!;
    private Button _putBack = null!;
    private TextureRect _sponge = null!;
    private CpuParticles2D _crumbs = null!;
    private CpuParticles2D _sparkle = null!;

    private readonly Dictionary<DirtPatch, MeshInstance3D> _patches = [];
    private readonly List<DirtPatch> _wiped = [];
    private AirFilter? _shownFilter;
    private AcReading _reading;
    private bool _filterOut;
    private bool _rubbing;
    private bool _mouseOnStage;
    private Vector2 _mouse;
    private Spot _hovered;
    private float _restartLeft;
    private Pose _pose = UnitPose;
    private Tween? _openTween;
    private Tween? _slideTween;
    private Tween? _hoverTween;
    private Tween? _shakeTween;
    private Vector2 _shakeRest;

    private enum Spot
    {
        None,
        Filter,
        Switch,
    }

    private bool IsRestarting => _restartLeft > 0;
    private bool IsSliding => _slideTween?.IsRunning() == true;

    public override void _Ready()
    {
        _root = GetNode<Control>("Root");
        _panel = GetNode<Control>("%Panel");
        _backdrop = GetNode<Control>("Root/Backdrop");
        _reveal = GetNode<BlockReveal>("%BlockReveal");
        _title = GetNode<Label>("%Title");
        _hint = GetNode<Label>("%Hint");
        _stage = GetNode<Control>("%Stage");
        _viewport = GetNode<SubViewport>("%Stage/Viewport");
        _camera = GetNode<Camera3D>("%Camera");
        _filter = GetNode<Node3D>("%Filter");
        _code = GetNode<Label3D>("%Code");
        _heat = GetNode<Label3D>("%Heat");
        _power = GetNode<Label3D>("%Power");
        _putBack = GetNode<Button>("%PutBack");
        _sponge = GetNode<TextureRect>("%Sponge");
        _crumbs = GetNode<CpuParticles2D>("%Crumbs");
        _sparkle = GetNode<CpuParticles2D>("%Sparkle");

        UiMotion.AddHover(_putBack);
        _putBack.Pressed += () => EmitSignal(SignalName.FilterSlid, false);
        _stage.GuiInput += OnStageInput;
        _stage.MouseExited += OnMouseLeft;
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
    public void ShowUnit(AcReading reading)
    {
        _reading = reading;
        if (!ReferenceEquals(reading.Filter, _shownFilter))
        {
            BuildPatches(reading.Filter);
        }

        ShowDust();
        bool isOut = reading.Filter?.IsOut == true;
        if (isOut != _filterOut)
        {
            SlideFilter(isOut);
        }

        ShowDisplay();
        ShowControls();
    }

    // Only a moving sponge rubs: holding the button still over the dust does nothing.
    public override void _Process(double delta)
    {
        if (!Visible)
        {
            return;
        }

        _restartLeft = Mathf.Max(0, _restartLeft - (float)delta);
        bool canRub = _filterOut && !IsSliding;
        Vector2 mouse = _stage.GlobalPosition + _mouse;
        _sponge.Visible = canRub && _mouseOnStage;
        _sponge.GlobalPosition = mouse - _sponge.Size / 2f;

        bool scrubbed = canRub && _rubbing && RubPatchUnder(_mouse, delta);
        _rubbing = false;
        if (scrubbed)
        {
            _crumbs.GlobalPosition = mouse;
        }

        _crumbs.Emitting = scrubbed;
    }

    private bool RubPatchUnder(Vector2 mouse, double delta)
    {
        if (_reading.Filter is not { } filter || PointOnFilter(mouse) is not { } point)
        {
            return false;
        }

        for (int i = 0; i < filter.Patches.Count; i++)
        {
            Vector2 offset = (point - PlaceOf(filter.Patches[i])).Abs();
            if (Mathf.Max(offset.X, offset.Y) <= PatchSize / 2f)
            {
                EmitSignal(SignalName.PatchRubbed, i, delta);
                return true;
            }
        }

        return false;
    }

    // Where the mouse touches the filter's dusty side, measured from the bottom middle of the filter.
    private Vector2? PointOnFilter(Vector2 mouse)
    {
        var side = new Plane(Vector3.Back, _filter.Position.Z + PatchDepth);
        if (side.IntersectsRay(_camera.ProjectRayOrigin(mouse), _camera.ProjectRayNormal(mouse)) is not { } hit)
        {
            return null;
        }

        return new Vector2(hit.X - _filter.Position.X, hit.Y - _filter.Position.Y);
    }

    private static Vector2 PlaceOf(DirtPatch patch)
    {
        return new Vector2(((float)patch.X - 0.5f) * FilterMedia.X, FilterMiddle + (0.5f - (float)patch.Y) * FilterMedia.Y);
    }

    private void BuildPatches(AirFilter? filter)
    {
        foreach (MeshInstance3D patch in _patches.Values)
        {
            patch.QueueFree();
        }

        _patches.Clear();
        _shownFilter = filter;
        if (filter == null)
        {
            return;
        }

        foreach (DirtPatch dirt in filter.Patches)
        {
            Vector2 place = PlaceOf(dirt);
            var patch = new MeshInstance3D
            {
                Mesh = new QuadMesh { Size = Vector2.One * PatchSize },
                Position = new Vector3(place.X, place.Y, PatchDepth),
                MaterialOverride = new StandardMaterial3D
                {
                    AlbedoTexture = DirtTexture,
                    TextureFilter = BaseMaterial3D.TextureFilterEnum.Nearest,
                    Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                    ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                },
            };
            _filter.AddChild(patch);
            _patches[dirt] = patch;
        }
    }

    private void ShowDust()
    {
        _wiped.Clear();
        foreach ((DirtPatch dirt, MeshInstance3D patch) in _patches)
        {
            ((StandardMaterial3D)patch.MaterialOverride).AlbedoColor = new Color(1, 1, 1, (float)dirt.Dirt);
            if (dirt.Dirt <= 0)
            {
                _wiped.Add(dirt);
            }
        }

        foreach (DirtPatch dirt in _wiped)
        {
            MeshInstance3D patch = _patches[dirt];
            _sparkle.GlobalPosition = _stage.GlobalPosition + _camera.UnprojectPosition(patch.GlobalPosition);
            _sparkle.Restart();
            _sparkle.Emitting = true;
            _patches.Remove(dirt);
            patch.QueueFree();
        }
    }

    private void ShowDisplay()
    {
        (string code, Color tint) = (IsRestarting, _reading.ErrorCode) switch
        {
            (true, _) => (_restartLeft > RestartSeconds - SwitchedOffSeconds ? "" : "START", StartingTint),
            (_, { } error) => (error, ErrorTint),
            _ => ("OK", OkTint),
        };
        _code.Text = code;
        _code.Modulate = tint;
        _heat.Text = code == "" ? "" : $"{_reading.Heat:0} °C";
    }

    private void ShowControls()
    {
        _title.Text = _filterOut ? "AC unit: filter" : "AC unit";
        _putBack.Visible = _filterOut && !IsSliding;
        string step = (_reading.Filter, _filterOut) switch
        {
            _ when IsRestarting => "The AC is starting",
            (null, _) => "The AC is running",
            ({ IsClean: false }, true) => "Hold left-click and rub the dust off",
            (_, true) => "Put the filter back",
            ({ IsClean: true }, _) => "Switch the AC off and on with the red switch",
            _ => "Find the error code on the sticker, then fix that part",
        };
        _hint.Text = $"{step} · Esc to close";
    }

    private void OnStageInput(InputEvent @event)
    {
        if (@event is InputEventMouseMotion motion)
        {
            _mouse = motion.Position;
            _mouseOnStage = true;
            _rubbing = motion.ButtonMask.HasFlag(MouseButtonMask.Left);
            Hover(SpotUnder(motion.Position));
        }
        else if (@event is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } click)
        {
            Press(SpotUnder(click.Position));
            _stage.AcceptEvent();
        }
    }

    private void OnMouseLeft()
    {
        _mouseOnStage = false;
        Hover(Spot.None);
    }

    // With the filter out, only the dust on it can be touched.
    private Spot SpotUnder(Vector2 mouse)
    {
        if (_filterOut || IsSliding || IsRestarting)
        {
            return Spot.None;
        }

        Vector3 from = _camera.ProjectRayOrigin(mouse);
        Vector3 to = from + _camera.ProjectRayNormal(mouse) * 20f;
        if (SwitchBox.IntersectsSegment(from, to))
        {
            return Spot.Switch;
        }

        return FilterBox.IntersectsSegment(from, to) ? Spot.Filter : Spot.None;
    }

    private void Press(Spot spot)
    {
        switch (spot)
        {
            case Spot.Switch:
                Hover(Spot.None);
                _restartLeft = RestartSeconds;
                EmitSignal(SignalName.RestartPressed);
                break;
            case Spot.Filter when _reading.Filter != null:
                EmitSignal(SignalName.FilterSlid, true);
                break;
            // A running AC keeps its filter: pulling it out would stop the air.
            case Spot.Filter:
                Shake();
                break;
        }
    }

    private void Hover(Spot spot)
    {
        if (spot == _hovered)
        {
            return;
        }

        _hovered = spot;
        if (_filterOut || IsSliding)
        {
            return;
        }

        _hoverTween?.Kill();
        _hoverTween = CreateTween().SetParallel();
        Vector3 rest = spot == Spot.Filter ? FilterIn + Vector3.Back * HoverSlide : FilterIn;
        _hoverTween.TweenProperty(_filter, "position", rest, HoverDuration)
            .SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        _hoverTween.TweenProperty(_power, "scale", Vector3.One * (spot == Spot.Switch ? 1.3f : 1f), HoverDuration);
    }

    private void SlideFilter(bool slideOut)
    {
        _filterOut = slideOut;
        _hovered = Spot.None;
        _hoverTween?.Kill();
        _power.Scale = Vector3.One;
        _slideTween?.Kill();
        Pose from = _pose;
        Pose to = slideOut ? FilterPose : UnitPose;
        _slideTween = CreateTween().SetParallel();
        _slideTween.TweenProperty(_filter, "position", slideOut ? FilterOut : FilterIn, SlideDuration)
            .SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
        _slideTween.TweenMethod(
            Callable.From<float>(t => Look(new Pose(from.Eye.Lerp(to.Eye, t), from.Target.Lerp(to.Target, t)))),
            0f, 1f, SlideDuration).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.InOut);
    }

    private void Look(Pose pose)
    {
        _pose = pose;
        _camera.Position = pose.Eye;
        _camera.LookAt(pose.Target);
    }

    private void Shake()
    {
        if (_shakeTween == null)
        {
            _shakeRest = _stage.Position;
        }

        _shakeTween?.Kill();
        _stage.Position = _shakeRest;
        _shakeTween = _stage.CreateTween();
        foreach (float offset in new[] { ShakeDistance, -ShakeDistance, ShakeDistance * 0.5f, 0f })
        {
            _shakeTween.TweenProperty(_stage, "position:x", _shakeRest.X + offset, 0.05f);
        }

        _shakeTween.Finished += () => _shakeTween = null;
    }

    private void OnVisibilityChanged()
    {
        // The view stays in the scene all night but is open only a few times: render the close-up only while open.
        _viewport.RenderTargetUpdateMode = Visible ? SubViewport.UpdateMode.Always : SubViewport.UpdateMode.Disabled;
        if (!Visible)
        {
            return;
        }

        // A filter left outside is still outside when the player comes back.
        _slideTween?.Kill();
        _hoverTween?.Kill();
        _hovered = Spot.None;
        _restartLeft = 0;
        _power.Scale = Vector3.One;
        _filter.Position = _filterOut ? FilterOut : FilterIn;
        Look(_filterOut ? FilterPose : UnitPose);
        _openTween = UiMotion.PlayLiftOpen(_panel, _reveal, _openTween, OpenDuration, RevealDuration, _backdrop);
    }
}
