using System.Collections.Generic;
using DuskTillDawn.Core;
using Godot;

// The Panel view: a close-up of one dirty roof panel. The player holds left-click and rubs the dirt patches
// off with a sponge; the trigger (PanelRepairSpot) decides what each rub does to the panel.
// Scrubbing a patch throws foam and dirt crumbs, a wiped patch sparkles, and a fully clean panel flashes.
public partial class PanelView : CanvasLayer
{
    [Signal] public delegate void PatchRubbedEventHandler(int patch, double seconds);
    [Signal] public delegate void CloseRequestedEventHandler();

    [Export] public float OpenDuration = 0.45f;
    [Export] public float RevealDuration = 0.6f;
    [Export] public Texture2D DirtTexture { get; set; } = null!;
    [Export(PropertyHint.Range, "0.05,0.5,0.01")] public float PatchSize = 0.22f;
    [Export] public float ScrubLinger = 0.12f;
    [Export] public float WiggleSpeed = 28f;
    [Export] public float WiggleAngle = 0.18f;
    [Export] public Vector2 ScrubSquash = new(1.1f, 0.88f);
    [Export] public float CleanCloseDelay = 0.45f;

    private Control _root = null!;
    private Control _panel = null!;
    private Control _backdrop = null!;
    private Control _glass = null!;
    private Label _title = null!;
    private BlockReveal _reveal = null!;
    private readonly List<TextureRect> _patches = [];
    private TextureRect _sponge = null!;
    private CpuParticles2D _foam = null!;
    private CpuParticles2D _crumbs = null!;
    private CpuParticles2D _sparkle = null!;
    private Tween? _openTween;
    private Tween? _closeTween;
    private bool _rubbing;
    private double _scrubLeft;
    private double _wigglePhase;

    public override void _Ready()
    {
        _root = GetNode<Control>("Root");
        _panel = GetNode<Control>("%Panel");
        _backdrop = GetNode<Control>("Root/Backdrop");
        _glass = GetNode<Control>("%Glass");
        _title = GetNode<Label>("%Title");
        _reveal = GetNode<BlockReveal>("%BlockReveal");
        _sponge = GetNode<TextureRect>("%Sponge");
        _foam = GetNode<CpuParticles2D>("%Foam");
        _crumbs = GetNode<CpuParticles2D>("%Crumbs");
        _sparkle = GetNode<CpuParticles2D>("%Sparkle");
        VisibilityChanged += OnVisibilityChanged;
    }

    public void ShowPanel(string name, IReadOnlyList<DirtPatch> patches)
    {
        StopClosing();
        _title.Text = $"{name}: rub off the dirt";
        while (_patches.Count < patches.Count)
        {
            var patch = new TextureRect
            {
                Texture = DirtTexture,
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.Scale,
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            _glass.AddChild(patch);
            _patches.Add(patch);
        }

        float side = PatchSize * Mathf.Min(_glass.Size.X, _glass.Size.Y);
        for (int i = 0; i < _patches.Count; i++)
        {
            TextureRect patch = _patches[i];
            patch.Visible = i < patches.Count;
            if (!patch.Visible)
            {
                continue;
            }

            DirtPatch dirt = patches[i];
            patch.Size = new Vector2(side, side);
            patch.Position = new Vector2((float)dirt.X * _glass.Size.X, (float)dirt.Y * _glass.Size.Y) - patch.Size / 2f;
            patch.Modulate = new Color(1, 1, 1, (float)dirt.Dirt);
        }
    }

    public void PlayPatchCleaned(int patch)
    {
        if (patch >= _patches.Count)
        {
            return;
        }

        _sparkle.Position = _patches[patch].GetGlobalRect().GetCenter();
        _sparkle.Restart();
        _sparkle.Emitting = true;
    }

    // The panel is spotless: the glass flashes, then the view closes on its own.
    public void FinishCleaned()
    {
        StopClosing();
        _scrubLeft = 0;
        _closeTween = CreateTween();
        _closeTween.TweenProperty(_glass, "self_modulate", new Color(1.6f, 1.6f, 1.6f), 0.1f);
        _closeTween.TweenProperty(_glass, "self_modulate", Colors.White, CleanCloseDelay);
        _closeTween.TweenCallback(Callable.From(Hide));
    }

    public override void _Input(InputEvent @event)
    {
        if (Visible && _closeTween == null && @event is InputEventMouseMotion && Input.IsMouseButtonPressed(MouseButton.Left))
        {
            _rubbing = true;
        }
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (Visible && UiMotion.TryConsumeClose(_root, @event))
        {
            EmitSignal(SignalName.CloseRequested);
        }
    }

    // Only a moving sponge rubs: holding the button still over a patch does nothing.
    public override void _Process(double delta)
    {
        if (!Visible)
        {
            return;
        }

        if (Input.MouseMode == Input.MouseModeEnum.Visible)
        {
            Input.MouseMode = Input.MouseModeEnum.Hidden;
        }

        Vector2 mouse = _root.GetGlobalMousePosition();
        _sponge.Position = mouse - _sponge.Size / 2f;
        bool scrubbed = _rubbing && RubPatchUnder(mouse, delta);
        _rubbing = false;
        _scrubLeft = scrubbed ? ScrubLinger : Mathf.Max(0, _scrubLeft - delta);
        AnimateScrub(mouse, delta, _scrubLeft > 0);
    }

    private bool RubPatchUnder(Vector2 mouse, double delta)
    {
        for (int i = 0; i < _patches.Count; i++)
        {
            if (_patches[i].Visible && _patches[i].GetGlobalRect().HasPoint(mouse))
            {
                EmitSignal(SignalName.PatchRubbed, i, delta);
                return true;
            }
        }

        return false;
    }

    private void AnimateScrub(Vector2 mouse, double delta, bool scrubbing)
    {
        _foam.Position = mouse;
        _crumbs.Position = mouse + new Vector2(0, _sponge.Size.Y / 2f);
        _foam.Emitting = scrubbing;
        _crumbs.Emitting = scrubbing;

        float settle = (float)Mathf.Min(1, delta * 20);
        if (scrubbing)
        {
            _wigglePhase += delta * WiggleSpeed;
            _sponge.Rotation = WiggleAngle * Mathf.Sin((float)_wigglePhase);
            _sponge.Scale = _sponge.Scale.Lerp(ScrubSquash, settle);
        }
        else
        {
            _sponge.Rotation = Mathf.Lerp(_sponge.Rotation, 0, settle);
            _sponge.Scale = _sponge.Scale.Lerp(Vector2.One, settle);
        }
    }

    private void StopClosing()
    {
        if (_closeTween == null)
        {
            return;
        }

        _closeTween.Kill();
        _closeTween = null;
        _glass.SelfModulate = Colors.White;
    }

    private void OnVisibilityChanged()
    {
        _rubbing = false;
        _scrubLeft = 0;
        _closeTween = null;
        _glass.SelfModulate = Colors.White;
        _sponge.Rotation = 0;
        _sponge.Scale = Vector2.One;
        _foam.Emitting = false;
        _crumbs.Emitting = false;
        if (!Visible)
        {
            if (Input.MouseMode == Input.MouseModeEnum.Hidden)
            {
                Input.MouseMode = Input.MouseModeEnum.Visible;
            }

            return;
        }

        _openTween = UiMotion.PlayLiftOpen(_panel, _reveal, _openTween, OpenDuration, RevealDuration, _backdrop);
    }
}
