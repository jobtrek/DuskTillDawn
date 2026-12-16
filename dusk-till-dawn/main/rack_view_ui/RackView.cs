using System.Collections.Generic;
using DuskTillDawn.Core;
using Godot;

// One Server as the Rack view shows it: its name, what died in it, and whether it is down.
public readonly record struct RackNode(string Name, ServerPart? FailedPart, bool DriveFailed, bool Down)
{
    public bool NeedsHelp => Down || FailedPart != null || DriveFailed;
}

// The Rack view: a 3D close-up of the server rack. The player slides a Server out on its rails, takes the lid off,
// pulls the dead part (CPU, RAM, fan or drive) and puts a spare from the tray in its place, then closes the lid.
// A healthy part pulled by mistake costs nothing: it goes back in with a click on its empty slot.
// The trigger (DiskRepairSpot) decides what a swap does to the night.
public partial class RackView : CanvasLayer
{
    [Signal] public delegate void PartSwappedEventHandler(string server, int part);
    [Signal] public delegate void DiskSwappedEventHandler(string server);
    [Signal] public delegate void CloseRequestedEventHandler();

    [Export] public float OpenDuration = 0.45f;
    [Export] public float RevealDuration = 0.6f;
    [Export] public float HoverDuration = 0.12f;
    [Export] public float SlideOutDuration = 0.45f;
    [Export] public float TiltDuration = 0.5f;
    [Export] public float HoverSlide = 0.05f;
    [Export] public float RailLength = 0.75f;
    [Export] public float PartScale = 1.5f;
    [Export] public float ShakeDistance = 10f;
    [Export] public PackedScene NodeClosed { get; set; } = null!;
    [Export] public PackedScene NodeOpen { get; set; } = null!;
    [Export] public PackedScene ArrayClosed { get; set; } = null!;
    [Export] public PackedScene SwitchOn { get; set; } = null!;
    [Export] public PackedScene SwitchOff { get; set; } = null!;
    [Export] public PackedScene CpuHealthy { get; set; } = null!;
    [Export] public PackedScene CpuFailed { get; set; } = null!;
    [Export] public PackedScene RamHealthy { get; set; } = null!;
    [Export] public PackedScene RamFailed { get; set; } = null!;
    [Export] public PackedScene FanHealthy { get; set; } = null!;
    [Export] public PackedScene FanFailed { get; set; } = null!;

    private const float Gap = 0.018f;
    private const float LabelX = -0.27f;
    private const float LabelZ = 0.36f;
    private const string DriveSpare = "Drive";
    private static readonly Color FailedTint = new(1f, 0.35f, 0.3f);
    private static readonly Color OkTint = new(1f, 1f, 1f, 0.75f);
    private static readonly Pose RackPose = new(new Vector3(-0.1f, 0.6f, 1.85f), new Vector3(-0.1f, 0.48f, 0));

    private Control _root = null!;
    private Control _panel = null!;
    private Control _backdrop = null!;
    private BlockReveal _reveal = null!;
    private Label _title = null!;
    private Label _hint = null!;
    private Control _stage = null!;
    private Camera3D _camera = null!;
    private SubViewport _viewport = null!;
    private Node3D _rackStage = null!;
    private Button _back = null!;
    private Button _closeLid = null!;
    private readonly Dictionary<string, Button> _spares = [];
    private Tween? _openTween;
    private Tween? _shakeTween;
    private Tween? _move;
    private Vector2 _shakeRest;
    private Node3D? _driveHealthy;
    private Node3D? _driveFailed;

    private readonly List<ServerSlot> _servers = [];
    private readonly List<Label3D> _rackLabels = [];
    private readonly List<RackNode> _nodes = [];
    private Node3D _switchOn = null!;
    private Node3D _switchOff = null!;
    private Hoverable? _hovered;
    private Pose _pose = RackPose;

    private ServerSlot? _open;
    private RackNode _openNode;
    private readonly List<PartSlot> _slots = [];
    private Slot? _pulled;
    private bool _pulledWasDead;
    private bool _spareIn;
    private string? _held;

    private enum Slot
    {
        Cpu,
        Ram,
        Fan,
        Drive,
    }

    private readonly record struct Pose(Vector3 Eye, Vector3 Target);

    private abstract class Hoverable(Node3D body)
    {
        public Node3D Body { get; } = body;
        public Vector3 Rest { get; init; }
        public Vector3 Out { get; init; }
        public Tween? Move { get; set; }

        public abstract Aabb Box { get; }
    }

    private sealed class ServerSlot(int index, Node3D holder, Node3D closed, Node3D open, Label3D label, Aabb local)
        : Hoverable(holder)
    {
        public int Index { get; } = index;
        public Node3D Closed { get; } = closed;
        public Node3D Open { get; } = open;
        public Label3D Label { get; } = label;
        public float Height { get; } = local.Size.Y;

        public override Aabb Box => new(local.Position + Body.Position, local.Size);
    }

    private sealed class PartSlot(Slot kind, Node3D holder, Node3D healthy, Node3D failed, Label3D label, Aabb local)
        : Hoverable(holder)
    {
        public Slot Kind { get; } = kind;
        public Node3D Healthy { get; } = healthy;
        public Node3D Failed { get; } = failed;
        public Label3D Label { get; } = label;

        public override Aabb Box => new(local.Position + Body.GlobalPosition, local.Size);
    }

    public override void _Ready()
    {
        _root = GetNode<Control>("Root");
        _panel = GetNode<Control>("%Panel");
        _backdrop = GetNode<Control>("Root/Backdrop");
        _reveal = GetNode<BlockReveal>("%BlockReveal");
        _title = GetNode<Label>("%Title");
        _hint = GetNode<Label>("%Hint");
        _stage = GetNode<Control>("%Stage");
        _camera = GetNode<Camera3D>("%Camera");
        _viewport = GetNode<SubViewport>("%Stage/Viewport");
        _rackStage = GetNode<Node3D>("%RackStage");
        _back = GetNode<Button>("%Back");
        _closeLid = GetNode<Button>("%CloseLid");

        foreach (string spare in new[] { "Cpu", "Ram", "Fan", DriveSpare })
        {
            var button = GetNode<Button>($"%Spare{spare}");
            button.Pressed += () => TakeSpare(spare);
            UiMotion.AddHover(button);
            _spares[spare] = button;
        }

        _back.Pressed += () => CloseServer(swapped: false);
        _closeLid.Pressed += CloseLid;
        UiMotion.AddHover(_back);
        UiMotion.AddHover(_closeLid);
        _stage.GuiInput += OnStageInput;
        VisibilityChanged += OnVisibilityChanged;
        _viewport.RenderTargetUpdateMode = Visible ? SubViewport.UpdateMode.Always : SubViewport.UpdateMode.Disabled;
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (Visible && UiMotion.TryConsumeClose(_root, @event))
        {
            EmitSignal(SignalName.CloseRequested);
        }
    }

    // The drive has no exported model of its own yet: the view copies the one standing in the basement.
    public void UseDriveModels(Node3D healthy, Node3D failed)
    {
        _driveHealthy = (Node3D)healthy.Duplicate();
        _driveFailed = (Node3D)failed.Duplicate();
    }

    // Called every frame while the view is open: the night keeps going behind it.
    public void ShowRack(IReadOnlyList<RackNode> nodes, bool serversOn)
    {
        if (_servers.Count == 0)
        {
            BuildRack(nodes.Count);
        }

        _nodes.Clear();
        _nodes.AddRange(nodes);
        foreach (ServerSlot server in _servers)
        {
            if (server.Index >= nodes.Count)
            {
                continue;
            }

            RackNode node = nodes[server.Index];
            server.Label.Text = node.NeedsHelp ? $"! {node.Name}" : node.Name;
            server.Label.Modulate = node.NeedsHelp ? FailedTint : OkTint;
        }

        _switchOn.Visible = serversOn;
        _switchOff.Visible = !serversOn;
    }

    // The swap counted: the lid goes back on and the Server slides home.
    public void PlayPartFixed()
    {
        CloseServer(swapped: true);
    }

    private void BuildRack(int nodeCount)
    {
        Node3D array = Place(ArrayClosed, _rackStage, 0);
        float y = Bounds(array).Size.Y + Gap;
        _rackLabels.Add(AddLabel(_rackStage, "Storage", new Vector3(LabelX, y / 2f, LabelZ)));

        for (int i = 0; i < nodeCount; i++)
        {
            var holder = new Node3D { Name = $"Server{i}", Position = new Vector3(0, y, 0) };
            _rackStage.AddChild(holder);
            Node3D closed = Place(NodeClosed, holder, 0);
            Node3D open = Place(NodeOpen, holder, 0);
            open.Visible = false;
            Aabb local = Bounds(closed);
            Label3D label = AddLabel(_rackStage, "", new Vector3(LabelX, y + local.Size.Y / 2f, LabelZ));
            _rackLabels.Add(label);
            _servers.Add(new ServerSlot(i, holder, closed, open, label, local)
            {
                Rest = holder.Position,
                Out = holder.Position + Vector3.Back * HoverSlide,
            });
            y += local.Size.Y + Gap;
        }

        _switchOn = Place(SwitchOn, _rackStage, y);
        _switchOff = Place(SwitchOff, _rackStage, y);
        _rackLabels.Add(AddLabel(_rackStage, "Switch", new Vector3(LabelX, y + Bounds(_switchOn).Size.Y / 2f, LabelZ)));
    }

    private static Node3D Place(PackedScene scene, Node3D parent, float y)
    {
        var model = scene.Instantiate<Node3D>();
        model.Position = new Vector3(0, y, 0);
        parent.AddChild(model);
        return model;
    }

    private static Label3D AddLabel(Node3D parent, string text, Vector3 position)
    {
        var label = new Label3D
        {
            Text = text,
            Position = position,
            FontSize = 24,
            PixelSize = 0.0018f,
            OutlineSize = 6,
            HorizontalAlignment = HorizontalAlignment.Right,
            TextureFilter = BaseMaterial3D.TextureFilterEnum.Nearest,
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            NoDepthTest = true,
        };
        parent.AddChild(label);
        return label;
    }

    private static Aabb Bounds(Node3D model)
    {
        Aabb? box = null;
        foreach (Node child in model.FindChildren("*", "MeshInstance3D", true, false))
        {
            var mesh = (MeshInstance3D)child;
            Aabb part = model.Transform * (TransformTo(model, mesh) * mesh.GetAabb());
            box = box?.Merge(part) ?? part;
        }

        if (model is MeshInstance3D self)
        {
            Aabb own = model.Transform * self.GetAabb();
            box = box?.Merge(own) ?? own;
        }

        return box ?? new Aabb(model.Position, Vector3.One * 0.1f);
    }

    private static Transform3D TransformTo(Node3D root, Node3D node)
    {
        Transform3D transform = Transform3D.Identity;
        for (Node3D? current = node; current != null && current != root; current = current.GetParent() as Node3D)
        {
            transform = current.Transform * transform;
        }

        return transform;
    }

    // Seen from the front at eye level, as if standing at the rack, then from above with the lid off.
    private static Pose FrontOf(Vector3 server, float height)
    {
        return new Pose(server + new Vector3(0, height / 2f + 0.08f, 0.95f), server + new Vector3(0, height / 2f, 0));
    }

    private static Pose Above(Vector3 server)
    {
        return new Pose(server + new Vector3(0, 1.15f, 1.3f), server + new Vector3(0, 0, 0.18f));
    }

    private void Look(Pose pose)
    {
        _camera.Position = pose.Eye;
        _camera.LookAt(pose.Target);
    }

    // Each flight starts where the previous one in the same tween ends.
    private void FlyTo(Tween tween, Pose to, float duration)
    {
        Pose from = _pose;
        _pose = to;
        tween.TweenMethod(Callable.From<float>(t => Look(new Pose(from.Eye.Lerp(to.Eye, t), from.Target.Lerp(to.Target, t)))),
            0f, 1f, duration).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.InOut);
    }

    private void ShowRackAtRest()
    {
        _move?.Kill();
        _move = null;
        _hovered = null;
        _open = null;
        _held = null;
        ClearSlots();
        foreach (ServerSlot server in _servers)
        {
            server.Move?.Kill();
            server.Body.Position = server.Rest;
            server.Closed.Visible = true;
            server.Open.Visible = false;
        }

        ShowRackLabels(true);
        ShowRackControls();
        _pose = RackPose;
        Look(RackPose);
    }

    private void ShowRackLabels(bool visible)
    {
        foreach (Label3D label in _rackLabels)
        {
            label.Visible = visible;
        }
    }

    private void ShowRackControls()
    {
        _back.Visible = false;
        _closeLid.Visible = false;
        _title.Text = "Server rack";
        RefreshHint();
    }

    private void OpenServer(ServerSlot server)
    {
        if (server.Index >= _nodes.Count || _move != null)
        {
            return;
        }

        _open = server;
        _openNode = _nodes[server.Index];
        _hovered = null;
        _pulled = null;
        _pulledWasDead = false;
        _spareIn = false;
        _held = null;
        ShowRackLabels(false);
        server.Move?.Kill();
        Vector3 pulled = server.Rest + Vector3.Back * RailLength;
        _title.Text = $"{_openNode.Name}: sliding out";
        _hint.Text = "";

        _move = CreateTween();
        FlyTo(_move, FrontOf(server.Body.Position, server.Height), SlideOutDuration * 0.6f);
        _move.TweenProperty(server.Body, "position", pulled, SlideOutDuration)
            .SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
        _move.Parallel();
        FlyTo(_move, FrontOf(pulled, server.Height), SlideOutDuration);
        _move.TweenCallback(Callable.From(() =>
        {
            server.Closed.Visible = false;
            server.Open.Visible = true;
        }));
        FlyTo(_move, Above(pulled), TiltDuration);
        _move.TweenCallback(Callable.From(() =>
        {
            BuildSlots(server, _openNode);
            _move = null;
            _back.Visible = true;
            _closeLid.Visible = true;
            _title.Text = $"{_openNode.Name}: lid off";
            RefreshHint();
        }));
    }

    private void CloseServer(bool swapped)
    {
        if (_open is not { } server || (_move != null && !swapped))
        {
            return;
        }

        _move?.Kill();
        _back.Visible = false;
        _closeLid.Visible = false;
        _title.Text = $"{_openNode.Name}: sliding back in";
        _hint.Text = "";
        _held = null;

        _move = CreateTween();
        FlyTo(_move, FrontOf(server.Body.Position, server.Height), TiltDuration);
        _move.TweenCallback(Callable.From(() =>
        {
            ClearSlots();
            server.Closed.Visible = true;
            server.Open.Visible = false;
        }));
        _move.TweenProperty(server.Body, "position", server.Rest, SlideOutDuration)
            .SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.In);
        _move.Parallel();
        FlyTo(_move, FrontOf(server.Rest, server.Height), SlideOutDuration);
        FlyTo(_move, RackPose, SlideOutDuration * 0.6f);
        _move.TweenCallback(Callable.From(() =>
        {
            _move = null;
            _open = null;
            ShowRackLabels(true);
            ShowRackControls();
        }));
    }

    private void BuildSlots(ServerSlot server, RackNode node)
    {
        ClearSlots();
        Slot[] kinds = [Slot.Cpu, Slot.Ram, Slot.Fan, Slot.Drive];
        for (int i = 0; i < kinds.Length; i++)
        {
            Slot kind = kinds[i];
            var holder = new Node3D { Name = kind.ToString(), Position = new Vector3((i - 1.5f) * 0.2f, 0.02f, 0.52f) };
            server.Body.AddChild(holder);
            Node3D healthy = PartModel(kind, dead: false, holder);
            Node3D failed = PartModel(kind, dead: true, holder);
            bool dead = IsDead(node, kind);
            healthy.Visible = !dead;
            failed.Visible = dead;
            Label3D label = AddLabel(holder, SlotName(kind), new Vector3(0, 0, 0.11f));
            label.HorizontalAlignment = HorizontalAlignment.Center;
            label.Modulate = dead ? FailedTint : OkTint;
            Aabb local = Bounds(healthy).Merge(Bounds(failed)).Grow(0.03f);
            _slots.Add(new PartSlot(kind, holder, healthy, failed, label, local)
            {
                Rest = holder.Position,
                Out = holder.Position + Vector3.Up * HoverSlide,
            });
        }
    }

    private void ClearSlots()
    {
        foreach (PartSlot slot in _slots)
        {
            slot.Body.QueueFree();
        }

        _slots.Clear();
    }

    private static bool IsDead(RackNode node, Slot kind)
    {
        return kind == Slot.Drive ? node.DriveFailed : node.FailedPart is { } part && PartOf(kind) == part;
    }

    // A drive is not a Server part: a dead drive is its own Incident.
    private static ServerPart? PartOf(Slot kind)
    {
        return kind switch
        {
            Slot.Cpu => ServerPart.Cpu,
            Slot.Ram => ServerPart.Ram,
            Slot.Fan => ServerPart.Fan,
            _ => null,
        };
    }

    private Node3D PartModel(Slot kind, bool dead, Node3D parent)
    {
        Node3D model;
        if (kind == Slot.Drive)
        {
            Node3D? template = dead ? _driveFailed : _driveHealthy;
            model = template != null ? (Node3D)template.Duplicate() : new Node3D();
            model.Transform = Transform3D.Identity;
        }
        else
        {
            PackedScene scene = kind switch
            {
                Slot.Cpu => dead ? CpuFailed : CpuHealthy,
                Slot.Ram => dead ? RamFailed : RamHealthy,
                _ => dead ? FanFailed : FanHealthy,
            };
            model = scene.Instantiate<Node3D>();
        }

        model.Scale = Vector3.One * PartScale;
        parent.AddChild(model);
        return model;
    }

    private static string SlotName(Slot kind)
    {
        return kind switch
        {
            Slot.Cpu => "CPU",
            Slot.Ram => "RAM",
            Slot.Fan => "Fan",
            _ => "Drive",
        };
    }

    private void OnStageInput(InputEvent @event)
    {
        if (_move != null)
        {
            return;
        }

        if (@event is InputEventMouseMotion motion)
        {
            Hover(Pick(motion.Position));
        }
        else if (@event is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } click)
        {
            switch (Pick(click.Position))
            {
                case ServerSlot server:
                    OpenServer(server);
                    break;
                case PartSlot slot:
                    ClickSlot(slot);
                    break;
            }

            _stage.AcceptEvent();
        }
    }

    private Hoverable? Pick(Vector2 point)
    {
        Vector3 from = _camera.ProjectRayOrigin(point);
        Vector3 to = from + _camera.ProjectRayNormal(point) * 20f;
        IEnumerable<Hoverable> candidates = _open == null ? _servers : _slots;
        Hoverable? best = null;
        float bestDistance = float.MaxValue;
        foreach (Hoverable item in candidates)
        {
            if (!item.Box.IntersectsSegment(from, to))
            {
                continue;
            }

            float distance = from.DistanceTo(item.Box.GetCenter());
            if (distance < bestDistance)
            {
                best = item;
                bestDistance = distance;
            }
        }

        return best;
    }

    private void Hover(Hoverable? item)
    {
        if (item == _hovered)
        {
            return;
        }

        if (_hovered != null)
        {
            Slide(_hovered, _hovered.Rest);
        }

        _hovered = item;
        if (item != null)
        {
            Slide(item, item.Out);
        }
    }

    private void Slide(Hoverable item, Vector3 to)
    {
        item.Move?.Kill();
        item.Move = item.Body.CreateTween();
        item.Move.TweenProperty(item.Body, "position", to, HoverDuration)
            .SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
    }

    private void ClickSlot(PartSlot slot)
    {
        if (_pulled == null)
        {
            _pulled = slot.Kind;
            _pulledWasDead = slot.Failed.Visible;
            slot.Healthy.Visible = false;
            slot.Failed.Visible = false;
            slot.Label.Text = $"{SlotName(slot.Kind)}: empty";
        }
        else if (_pulled == slot.Kind && !_spareIn && _held == null && !_pulledWasDead)
        {
            _pulled = null;
            slot.Healthy.Visible = true;
            slot.Label.Text = SlotName(slot.Kind);
        }
        else if (_pulled == slot.Kind && !_spareIn && _held == slot.Kind.ToString())
        {
            _held = null;
            _spareIn = true;
            slot.Healthy.Visible = true;
            slot.Label.Text = $"{SlotName(slot.Kind)}: new";
            slot.Label.Modulate = OkTint;
        }
        else
        {
            Shake();
        }

        RefreshHint();
    }

    private void TakeSpare(string spare)
    {
        if (_open == null || _move != null || _pulled?.ToString() != spare || _spareIn)
        {
            Shake();
            return;
        }

        _held = spare;
        RefreshHint();
    }

    private void CloseLid()
    {
        if (_open == null || _move != null)
        {
            return;
        }

        if (_pulled != null && !_spareIn)
        {
            Shake();
            return;
        }

        if (_spareIn && _pulled is { } slot)
        {
            if (PartOf(slot) is { } part)
            {
                EmitSignal(SignalName.PartSwapped, _openNode.Name, (int)part);
            }
            else
            {
                EmitSignal(SignalName.DiskSwapped, _openNode.Name);
            }
        }

        // A fixed swap already started the slide back in through PlayPartFixed.
        if (_move == null)
        {
            CloseServer(swapped: false);
        }
    }

    private void RefreshHint()
    {
        string step;
        if (_open != null)
        {
            step = (_pulled, _spareIn, _held) switch
            {
                (null, _, _) => "Click the dead part to pull it out",
                (_, true, _) => "Close the lid to slide the server back in",
                (_, _, null) => _pulledWasDead
                    ? $"Take a spare {SlotName(_pulled.Value)} from the tray"
                    : "That part was fine: click its slot to put it back",
                _ => $"Click the empty {SlotName(_pulled.Value)} slot",
            };
        }
        else
        {
            step = "Click a server to slide it out and open it";
        }

        _hint.Text = $"{step} · Esc to close";
        foreach ((string spare, Button button) in _spares)
        {
            button.Modulate = _held == spare ? UiMotion.GainTint : Colors.White;
        }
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

        ShowRackAtRest();
        _openTween = UiMotion.PlayLiftOpen(_panel, _reveal, _openTween, OpenDuration, RevealDuration, _backdrop);
    }
}
