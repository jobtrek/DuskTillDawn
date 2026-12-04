using System.Collections.Generic;
using System.Linq;
using DuskTillDawn.Core;
using Godot;

// The solar panels on the Company roof. Each lightning hit breaks one more panel: it smokes and
// looks burnt, and the player walks up to that panel and presses E to repair just that one.
// Dust also settles on every panel during the night; E on a dirty panel opens the Panel view to rub it clean.
public partial class PanelRepairSpot : Node3D
{
    private const string RepairAction = "repair";
    private const string CleanText = "Press E to clean the panel";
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
    private Game _game = null!;
    private InteractionPrompt _prompt = null!;
    private string _repairText = "";
    private LightningBolt _bolt = null!;
    private PanelView _view = null!;
    private SolarPanel? _openPanel;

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
        _repairText = _prompt.Text;
        _bolt = GetNode<LightningBolt>("Bolt");
        _view = GetNode<PanelView>("PanelView");
        _view.PatchRubbed += OnPatchRubbed;
        _view.CloseRequested += CloseView;
        _game.ChallengeLaunched += OnChallengeLaunched;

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
        var broken = _game.BrokenPanels.ToHashSet();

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
                slot.Damage.ShowAt(slot.Clean.GlobalPosition);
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
        bool repair = broken.Contains(reachable);
        _prompt.SetText(profile.IsBusy
            ? BusyText.For(profile.BusySecondsLeft)
            : repair ? _repairText : CleanText);
        if (profile.IsBusy || !Input.IsActionJustPressed(RepairAction))
        {
            return;
        }

        if (repair)
        {
            _game.RepairPanel(profile, reachable);
        }
        else
        {
            _openPanel = reachable;
            _view.Show();
        }
    }

    // The view stays open only while the player stands at that panel and it still needs cleaning.
    private void UpdateView(HashSet<SolarPanel> broken)
    {
        SolarPanel panel = _openPanel!;
        if (!panel.IsDirty)
        {
            _openPanel = null;
            _view.FinishCleaned();
            return;
        }

        if (broken.Contains(panel) || PlayerIn(_slots[panel]) == null)
        {
            CloseView();
            return;
        }

        _view.ShowPanel(panel.Name, panel.Patches);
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

    private static Node3D? PlayerIn(PanelSlot slot)
    {
        return slot.Zone.GetOverlappingBodies().FirstOrDefault(body => body is CharacterBody3D);
    }

    // A C# event keeps a reference to this node, so stop listening before Godot frees it.
    public override void _ExitTree()
    {
        _game.ChallengeLaunched -= OnChallengeLaunched;
    }

    private void OnChallengeLaunched(Challenge challenge)
    {
        if (challenge is DamagedSolarPanel { Target: { } target } && _slots.TryGetValue(target, out PanelSlot? slot))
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
