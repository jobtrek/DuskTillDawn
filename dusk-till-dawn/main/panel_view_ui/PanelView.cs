using System.Collections.Generic;
using DuskTillDawn.Core;
using Godot;

// The Panel view: a close-up of one roof panel. On a dirty panel the player holds left-click and rubs the dirt
// patches off with a sponge; on a damaged panel they drag the missing pieces from the tray into their holes.
// The trigger (PanelRepairSpot) decides what each rub or drop does to the panel.
// Scrubbing a patch throws foam and dirt crumbs, a wiped patch sparkles, a fitted piece pops into place,
// a wrong one shakes the view and flies back, and a fixed panel flashes.
public partial class PanelView : CanvasLayer
{
    [Signal] public delegate void PatchRubbedEventHandler(int patch, double seconds);
    [Signal] public delegate void CloseRequestedEventHandler();
    [Signal] public delegate void PieceDroppedEventHandler(int piece, int hole);

    [Export] public float OpenDuration = 0.45f;
    [Export] public float RevealDuration = 0.6f;
    [Export] public Texture2D DirtTexture { get; set; } = null!;
    [Export(PropertyHint.Range, "0.05,0.5,0.01")] public float PatchSize = 0.22f;
    [Export] public float ScrubLinger = 0.12f;
    [Export] public float WiggleSpeed = 28f;
    [Export] public float WiggleAngle = 0.18f;
    [Export] public Vector2 ScrubSquash = new(1.1f, 0.88f);
    [Export] public float CleanCloseDelay = 0.45f;
    [Export(PropertyHint.Range, "0.3,1,0.01")] public float HoleFill = 0.75f;
    [Export(PropertyHint.Range, "0.3,1,0.01")] public float TrayScale = 0.6f;
    [Export] public float InsertDuration = 0.25f;
    [Export] public float FlyBackDuration = 0.35f;
    [Export] public float ShakeDistance = 10f;

    private const string CleanHint = "Hold left-click and rub the dirt off · Esc to close";
    private const string RepairHint = "Drag each piece into its hole · Esc to close";

    private Control _root = null!;
    private Control _panel = null!;
    private Control _backdrop = null!;
    private Control _glass = null!;
    private Label _title = null!;
    private Label _hint = null!;
    private Control _tray = null!;
    private Control _pieceLayer = null!;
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
    private bool _repairing;
    private IReadOnlyList<PanelPiece>? _shownPieces;
    private readonly List<PieceShape> _pieces = [];
    private readonly List<PieceShape> _holes = [];
    private readonly Dictionary<PieceShape, Tween> _moves = [];
    private int _dragged = -1;
    private Vector2 _dragOffset;
    private Tween? _shakeTween;
    private Vector2 _shakeRest;

    public override void _Ready()
    {
        _root = GetNode<Control>("Root");
        _panel = GetNode<Control>("%Panel");
        _backdrop = GetNode<Control>("Root/Backdrop");
        _glass = GetNode<Control>("%Glass");
        _title = GetNode<Label>("%Title");
        _hint = GetNode<Label>("%Hint");
        _tray = GetNode<Control>("%Tray");
        _pieceLayer = GetNode<Control>("%Pieces");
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
        SetRepairing(false);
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

    public void ShowRepair(string name, IReadOnlyList<PanelPiece> pieces)
    {
        StopClosing();
        SetRepairing(true);
        _title.Text = $"{name}: put the missing pieces back";
        if (!ReferenceEquals(pieces, _shownPieces))
        {
            BuildPieces(pieces);
        }

        float side = HoleSide();
        for (int i = 0; i < _holes.Count; i++)
        {
            PieceShape hole = _holes[i];
            hole.Size = new Vector2(side, side);
            hole.Position = new Vector2((float)pieces[i].X * _glass.Size.X, (float)pieces[i].Y * _glass.Size.Y) - hole.Size / 2f;

            PieceShape piece = _pieces[i];
            piece.Size = hole.Size;
            piece.PivotOffset = piece.Size / 2f;
            if (i == _dragged || _moves.ContainsKey(piece))
            {
                continue;
            }

            piece.Position = HomeOf(i);
            piece.Scale = Vector2.One * (pieces[i].IsPlaced ? 1f : TrayScale);
        }
    }

    // The piece snaps into its hole with a small overshoot, like glass clicking into the frame.
    public void PlayPieceInserted(int piece)
    {
        if (piece >= _pieces.Count)
        {
            return;
        }

        PieceShape shape = _pieces[piece];
        Tween tween = Move(shape);
        tween.TweenProperty(shape, "position", LocalOf(_holes[piece]), InsertDuration * 0.6f)
            .SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
        tween.TweenProperty(shape, "scale", Vector2.One * 1.25f, InsertDuration * 0.6f);
        tween.Chain().TweenProperty(shape, "scale", Vector2.One, InsertDuration * 0.4f)
            .SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        tween.Chain().TweenCallback(Callable.From(() => _moves.Remove(shape)));

        _sparkle.Position = shape.GetGlobalRect().GetCenter();
        _sparkle.Restart();
        _sparkle.Emitting = true;
    }

    // A wrong hole costs nothing; the view just shakes and the piece goes back to the tray.
    public void PlayWrongPiece(int piece)
    {
        ReturnPiece(piece);
        if (_openTween?.IsRunning() == true)
        {
            return;
        }

        if (_shakeTween?.IsRunning() != true)
        {
            _shakeRest = _panel.Position;
        }

        _shakeTween?.Kill();
        Vector2 rest = _shakeRest;
        _shakeTween = CreateTween();
        foreach (float push in new[] { 1f, -1f, 0.6f, -0.6f, 0f })
        {
            _shakeTween.TweenProperty(_panel, "position", rest + new Vector2(push * ShakeDistance, 0), 0.04f);
        }
    }

    public void ReturnPiece(int piece)
    {
        if (piece >= _pieces.Count)
        {
            return;
        }

        PieceShape shape = _pieces[piece];
        Tween tween = Move(shape);
        tween.TweenProperty(shape, "position", HomeOf(piece), FlyBackDuration)
            .SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        tween.TweenProperty(shape, "scale", Vector2.One * TrayScale, FlyBackDuration);
        tween.Chain().TweenCallback(Callable.From(() => _moves.Remove(shape)));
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

    // The panel is spotless or whole again: the glass flashes, then the view closes on its own.
    public void FinishFixed()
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
        if (!Visible || _closeTween != null)
        {
            return;
        }

        if (_repairing)
        {
            DragPieces(@event);
        }
        else if (@event is InputEventMouseMotion && Input.IsMouseButtonPressed(MouseButton.Left))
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

        if (_repairing)
        {
            if (_dragged >= 0)
            {
                _pieces[_dragged].Position = _pieceLayer.GetLocalMousePosition() - _dragOffset;
            }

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

    private void DragPieces(InputEvent @event)
    {
        if (@event is not InputEventMouseButton { ButtonIndex: MouseButton.Left } click)
        {
            return;
        }

        Vector2 mouse = _root.GetGlobalMousePosition();
        if (click.Pressed)
        {
            for (int i = _pieces.Count - 1; i >= 0; i--)
            {
                if (_pieces[i].Visible && !IsPlaced(i) && _pieces[i].GetGlobalRect().HasPoint(mouse))
                {
                    StartDrag(i);
                    return;
                }
            }

            return;
        }

        if (_dragged < 0)
        {
            return;
        }

        int piece = _dragged;
        _dragged = -1;
        for (int hole = 0; hole < _holes.Count; hole++)
        {
            if (!IsPlaced(hole) && _holes[hole].GetGlobalRect().HasPoint(mouse))
            {
                EmitSignal(SignalName.PieceDropped, piece, hole);
                return;
            }
        }

        ReturnPiece(piece);
    }

    private void StartDrag(int piece)
    {
        PieceShape shape = _pieces[piece];
        if (_moves.Remove(shape, out Tween? tween))
        {
            tween.Kill();
        }

        _dragged = piece;
        shape.Scale = Vector2.One;
        shape.MoveToFront();
        _dragOffset = shape.Size / 2f;
    }

    private bool IsPlaced(int piece)
    {
        return _shownPieces != null && piece < _shownPieces.Count && _shownPieces[piece].IsPlaced;
    }

    private void BuildPieces(IReadOnlyList<PanelPiece> pieces)
    {
        foreach (PieceShape shape in _pieces)
        {
            shape.QueueFree();
        }

        foreach (PieceShape shape in _holes)
        {
            shape.QueueFree();
        }

        foreach (Tween tween in _moves.Values)
        {
            tween.Kill();
        }

        _pieces.Clear();
        _holes.Clear();
        _moves.Clear();
        _dragged = -1;
        _shownPieces = pieces;
        foreach (PanelPiece piece in pieces)
        {
            var hole = new PieceShape { Shape = piece.Shape, IsHole = true };
            _glass.AddChild(hole);
            _holes.Add(hole);

            var shape = new PieceShape { Shape = piece.Shape };
            _pieceLayer.AddChild(shape);
            _pieces.Add(shape);
        }
    }

    private float HoleSide()
    {
        return HoleFill * Mathf.Min(_glass.Size.X / 3f, _glass.Size.Y / 2f);
    }

    // A placed piece sits in its hole; the others wait in the tray, one per row in panel order.
    private Vector2 HomeOf(int piece)
    {
        PieceShape shape = _pieces[piece];
        if (IsPlaced(piece))
        {
            return LocalOf(_holes[piece]);
        }

        float row = _tray.Size.Y / Mathf.Max(1, _pieces.Count);
        Vector2 centre = LocalOf(_tray) + new Vector2(_tray.Size.X / 2f, row * (piece + 0.5f));
        return centre - shape.Size / 2f;
    }

    private Vector2 LocalOf(Control control)
    {
        return _pieceLayer.GetGlobalTransform().AffineInverse() * control.GetGlobalTransform().Origin;
    }

    private Tween Move(PieceShape shape)
    {
        if (_moves.Remove(shape, out Tween? previous))
        {
            previous.Kill();
        }

        Tween tween = CreateTween().SetParallel();
        _moves[shape] = tween;
        return tween;
    }

    private void SetRepairing(bool repairing)
    {
        _repairing = repairing;
        _tray.Visible = repairing;
        _pieceLayer.Visible = repairing;
        _sponge.Visible = !repairing;
        _hint.Text = repairing ? RepairHint : CleanHint;
        foreach (PieceShape hole in _holes)
        {
            hole.Visible = repairing;
        }

        foreach (TextureRect patch in _patches)
        {
            patch.Visible = patch.Visible && !repairing;
        }

        if (repairing && Input.MouseMode == Input.MouseModeEnum.Hidden)
        {
            Input.MouseMode = Input.MouseModeEnum.Visible;
        }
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
        _dragged = -1;
        _shownPieces = null;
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
