using System.Collections.Generic;
using System.Linq;
using DuskTillDawn.Core;
using Godot;

// The solar panels on the Company roof. Each lightning hit breaks one more panel: it burns until the player
// brings the server room extinguisher up and puts it out, then E opens the Panel view to put the missing
// pieces back. Dust also settles on every panel during the night; E on a dirty panel opens the Panel view to rub it clean.
public partial class PanelRepairSpot : Node3D
{
    private const string RepairAction = "repair";
    private const string CleanText = "Press E to clean the panel";
    private const string FixText = "Press E to fix the panel";
    private const string PutOutText = "Press E to put out the fire";
    private const string NeedExtinguisherText = "Put out the fire first";
    private const float MaxDirtAlpha = 0.75f;
    private static readonly Color DirtColor = new(0.42f, 0.36f, 0.27f);

    // One roof slot per SolarPanel, in the same order as GameState.SolarPanels (PANEL-01 first).
    [Export] public Node3D[] Slots { get; set; } = [];
    [Export] public Node3D CleanModel { get; set; } = null!;
    [Export] public Node3D DamagedModel { get; set; } = null!;
    [Export] public Node3D DirtyModel { get; set; } = null!;

    // Roof spots with no SolarPanel behind them: they always show a clean panel.
    [Export] public Node3D[] CleanDecor { get; set; } = [];

    private sealed record PanelSlot(Node3D Clean, Node3D Dirty, GeometryInstance3D Damaged, Area3D Zone, PanelDamage Damage, StandardMaterial3D Dirt);

    private readonly Dictionary<SolarPanel, PanelSlot> _slots = [];
    private readonly Dictionary<Area3D, Node3D> _playerInZone = [];
    private readonly HashSet<SolarPanel> _broken = [];
    private Game _game = null!;
    private InteractionPrompt _prompt = null!;
    private LightningBolt _bolt = null!;
    private PanelView _view = null!;
    private SolarPanel? _openPanel;
    private bool _openForRepair;

    // Soot over a struck panel, so it reads as burnt from the isometric camera.
    private static readonly StandardMaterial3D Scorch = new()
    {
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        AlbedoColor = new Color(0.04f, 0.02f, 0.01f, 0.85f),
    };

    public override void _Ready()
    {
        var main = (Main)GetTree().CurrentScene;
        _game = main.Game;
        _prompt = GetNode<InteractionPrompt>("InteractionPrompt");
        _bolt = GetNode<LightningBolt>("Bolt");
        _view = GetNode<PanelView>("PanelView");
        _view.PatchRubbed += OnPatchRubbed;
        _view.CloseRequested += CloseView;
        _view.PieceDropped += OnPieceDropped;
        _game.IncidentLaunched += OnIncidentLaunched;

        IReadOnlyList<SolarPanel> panels = main.State.SolarPanels.All;
        if (Slots.Length != panels.Count)
        {
            GD.PushError($"PanelRepairSpot has {Slots.Length} slots for {panels.Count} solar panels.");
        }

        // The roof model mixes clean and broken panels; every slot gets both looks so any panel can
        // break, plus its own repair zone and smoke, since several panels can be broken at once.
        var zoneTemplate = GetNode<Area3D>("Zone");
        var damageTemplate = GetNode<PanelDamage>("Damage");
        for (int i = 0; i < Mathf.Min(Slots.Length, panels.Count); i++)
        {
            _slots[panels[i]] = BuildSlot(Slots[i], zoneTemplate, damageTemplate);
        }

        zoneTemplate.QueueFree();
        damageTemplate.QueueFree();
        foreach (Node3D slot in Slots)
        {
            slot.Visible = false;
        }

        DirtyModel.Visible = false;
        foreach (Node3D decor in CleanDecor)
        {
            CopyOnto(CleanModel, decor).Visible = true;
            decor.Visible = false;
        }

        if (!InputMap.HasAction(RepairAction))
        {
            InputMap.AddAction(RepairAction);
            InputMap.ActionAddEvent(RepairAction, new InputEventKey { PhysicalKeycode = Key.E });
        }
    }

    public override void _Process(double delta)
    {
        _broken.Clear();
        _broken.UnionWith(_game.BrokenPanels);
        HashSet<SolarPanel> broken = _broken;

        SolarPanel? reachable = null;
        float closest = float.MaxValue;
        foreach ((SolarPanel panel, PanelSlot slot) in _slots)
        {
            bool isBroken = broken.Contains(panel);
            slot.Clean.Visible = !isBroken && !panel.IsDirty;
            slot.Dirty.Visible = !isBroken && panel.IsDirty;
            slot.Damaged.Visible = isBroken;
            slot.Dirt.AlbedoColor = DirtColor with { A = MaxDirtAlpha * (float)(1 - panel.Cleanliness) };
            if (isBroken)
            {
                slot.Damage.ShowAt(slot.Clean.GlobalPosition, _game.DamageOn(panel)?.IsBurning == true);
            }
            else
            {
                slot.Damage.Stop();
            }

            if (!isBroken && !panel.IsDirty)
            {
                continue;
            }

            Node3D? player = PlayerIn(slot);
            float distance = player?.GlobalPosition.DistanceTo(slot.Clean.GlobalPosition) ?? float.MaxValue;
            if (distance < closest)
            {
                closest = distance;
                reachable = panel;
            }
        }

        if (_openPanel != null)
        {
            UpdateView(broken);
            _prompt.Visible = false;
            return;
        }

        _prompt.Visible = reachable != null;
        if (reachable == null)
        {
            return;
        }

        PlayerProfile profile = _game.Players[0];
        DamagedSolarPanel? damage = _game.DamageOn(reachable);
        bool burning = damage?.IsBurning == true;
        bool hasExtinguisher = profile.Holding == HeldItem.Extinguisher;
        if (burning && !hasExtinguisher)
        {
            _prompt.SetText(NeedExtinguisherText);
            return;
        }

        _prompt.SetText(profile.IsBusy
            ? BusyText.For(profile.BusySecondsLeft)
            : burning ? PutOutText : damage != null ? FixText : CleanText);
        if (profile.IsBusy || !Input.IsActionJustPressed(RepairAction))
        {
            return;
        }

        if (burning)
        {
            _game.PutOutPanel(profile, reachable);
        }
        else
        {
            _openPanel = reachable;
            _openForRepair = damage != null;
            _view.Show();
        }
    }

    // The view stays open only while the player stands at that panel and it still needs what the view was opened for.
    private void UpdateView(HashSet<SolarPanel> broken)
    {
        SolarPanel panel = _openPanel!;
        if (PlayerIn(_slots[panel]) == null)
        {
            CloseView();
            return;
        }

        if (_openForRepair)
        {
            UpdateRepairView(panel);
            return;
        }

        if (!panel.IsDirty)
        {
            _openPanel = null;
            _view.FinishFixed();
            return;
        }

        if (broken.Contains(panel))
        {
            CloseView();
            return;
        }

        _view.ShowPanel(panel.Name, panel.Patches);
    }

    // The damage ends either fixed (the glass flashes) or failed when its time ran out (the view just closes).
    private void UpdateRepairView(SolarPanel panel)
    {
        if (_game.DamageOn(panel) is { } damage)
        {
            _view.ShowRepair(panel.Name, damage.Pieces);
            return;
        }

        bool fixedIt = _game.Incidents.OfType<DamagedSolarPanel>()
            .LastOrDefault(c => c.Target == panel)?.State == IncidentState.Succeeded;
        _openPanel = null;
        if (fixedIt)
        {
            _view.FinishFixed();
        }
        else
        {
            _view.Hide();
        }
    }

    private void OnPieceDropped(int piece, int hole)
    {
        if (_openPanel == null || _game.DamageOn(_openPanel) is not { } damage
            || piece >= damage.Pieces.Count || hole >= damage.Pieces.Count)
        {
            return;
        }

        PlayerProfile profile = _game.Players[0];
        if (profile.IsBusy)
        {
            _view.ReturnPiece(piece);
        }
        else if (_game.PlacePiece(profile, _openPanel, damage.Pieces[piece], damage.Pieces[hole]))
        {
            _view.PlayPieceInserted(piece);
        }
        else
        {
            _view.PlayWrongPiece(piece);
        }
    }

    private void OnPatchRubbed(int patch, double seconds)
    {
        if (_openPanel == null || patch >= _openPanel.Patches.Count)
        {
            return;
        }

        DirtPatch dirt = _openPanel.Patches[patch];
        if (_game.RubPanel(_game.Players[0], _openPanel, dirt, seconds) && dirt.Dirt <= 0)
        {
            _view.PlayPatchCleaned(patch);
        }
    }

    private void CloseView()
    {
        _openPanel = null;
        _view.Hide();
    }

    private Node3D? PlayerIn(PanelSlot slot)
    {
        return _playerInZone.GetValueOrDefault(slot.Zone);
    }

    // A C# event keeps a reference to this node, so stop listening before Godot frees it.
    public override void _ExitTree()
    {
        _game.IncidentLaunched -= OnIncidentLaunched;
    }

    private void OnIncidentLaunched(Incident incident)
    {
        if (incident is DamagedSolarPanel { Target: { } target } && _slots.TryGetValue(target, out PanelSlot? slot))
        {
            _bolt.StrikeAt(slot.Clean.GlobalPosition);
        }
    }

    private PanelSlot BuildSlot(Node3D roofSlot, Area3D zoneTemplate, PanelDamage damageTemplate)
    {
        Node3D clean = CopyOnto(CleanModel, roofSlot);
        Node3D dirty = CopyOnto(DirtyModel, roofSlot);
        var damaged = (GeometryInstance3D)CopyOnto(DamagedModel, roofSlot);
        damaged.MaterialOverlay = Scorch;

        var dirt = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            AlbedoColor = DirtColor with { A = 0 },
        };
        foreach (Node3D look in new[] { clean, dirty })
        {
            if (look is GeometryInstance3D mesh)
            {
                mesh.MaterialOverlay = dirt;
            }
        }

        var zone = (Area3D)zoneTemplate.Duplicate();
        AddChild(zone);
        Vector3 at = roofSlot.GlobalPosition;
        zone.GlobalPosition = new Vector3(at.X, GlobalPosition.Y, at.Z);
        zone.BodyEntered += body =>
        {
            if (body is CharacterBody3D player)
            {
                _playerInZone[zone] = player;
            }
        };
        zone.BodyExited += body =>
        {
            if (body is CharacterBody3D)
            {
                _playerInZone.Remove(zone);
            }
        };

        var damage = (PanelDamage)damageTemplate.Duplicate();
        AddChild(damage);

        return new PanelSlot(clean, dirty, damaged, zone, damage, dirt);
    }

    private static Node3D CopyOnto(Node3D model, Node3D slot)
    {
        var copy = (Node3D)model.Duplicate();
        slot.GetParent().AddChild(copy);
        copy.Transform = slot.Transform;
        copy.Visible = false;
        return copy;
    }
}
