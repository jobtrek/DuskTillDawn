using DuskTillDawn.Core;
using Godot;

// The AC unit in the server room. E opens the AC view, where the player reads the error code, repairs the cause by
// hand and restarts the AC. A wrong move there costs only time: it never makes the player Busy.
public partial class AcRepairSpot : Node3D
{
    private const string RepairAction = "repair";
    private const string UseText = "Press E to open the AC";

    private Game _game = null!;
    private ServerRoom _serverRoom = null!;
    private InteractionPrompt _prompt = null!;
    private AcView _view = null!;
    private Node3D _on = null!;
    private Node3D _off = null!;
    private Node3D _broken = null!;
    private GpuParticles3D _smoke = null!;
    private bool _playerInRange;

    public bool IsViewOpen => _view.Visible;

    public override void _Ready()
    {
        var main = (Main)GetTree().CurrentScene;
        _game = main.Game;
        _serverRoom = main.State.ServerRoom;
        _prompt = GetNode<InteractionPrompt>("InteractionPrompt");
        _view = GetNode<AcView>("AcView");
        _on = GetNode<Node3D>("On");
        _off = GetNode<Node3D>("Off");
        _broken = GetNode<Node3D>("Broken");
        _smoke = GetNode<GpuParticles3D>("Smoke");
        _view.CloseRequested += () => _view.Hide();
        _view.FilterSlid += slideOut => _game.SlideFilter(_game.Players[0], slideOut);
        _view.PatchRubbed += OnPatchRubbed;
        _view.DebrisPulled += () => _game.PullFanDebris(_game.Players[0]);
        _view.BladesSpun += turns => _game.SpinFan(_game.Players[0], turns);
        _view.CoverOpened += () => _game.OpenBreakerCover(_game.Players[0]);
        _view.LeverFlipped += () => _game.FlipBreaker(_game.Players[0]);
        _view.RestartPressed += () => _game.RestartAc(_game.Players[0]);

        var zone = GetNode<Area3D>("Zone");
        zone.BodyEntered += OnBodyEntered;
        zone.BodyExited += OnBodyExited;

        if (!InputMap.HasAction(RepairAction))
        {
            InputMap.AddAction(RepairAction);
            InputMap.ActionAddEvent(RepairAction, new InputEventKey { PhysicalKeycode = Key.E });
        }

        ShowModel();
    }

    public override void _Process(double delta)
    {
        ShowModel();
        _smoke.Emitting = _game.CoolingFailure != null;
        if (_view.Visible)
        {
            _view.ShowUnit(Reading());
        }

        PlayerProfile player = _game.Players[0];
        // The battery rack next to the AC can burn: there, E with the extinguisher in hand is for the fire.
        bool fightingFire = player.Holding == HeldItem.Extinguisher && _game.IsRunning<Fire>();
        _prompt.Visible = _playerInRange && !_view.Visible && !fightingFire;
        if (!_prompt.Visible)
        {
            return;
        }

        _prompt.SetText(player.IsBusy ? BusyText.For(player.BusySecondsLeft) : UseText);
        if (!player.IsBusy && Input.IsActionJustPressed(RepairAction))
        {
            _view.Show();
            _view.ShowUnit(Reading());
        }
    }

    private AcReading Reading()
    {
        OverheatingServer? failure = _game.CoolingFailure;
        return new AcReading(failure?.ErrorCode, _serverRoom.Heat, _serverRoom.Battery > 0, failure?.Filter,
            failure?.Fan, failure?.Breaker);
    }

    private void OnPatchRubbed(int patch, double seconds)
    {
        if (_game.CoolingFailure is { } failure && patch < failure.Filter.Patches.Count)
        {
            _game.RubFilter(_game.Players[0], failure.Filter.Patches[patch], seconds);
        }
    }

    // Without power the display goes dark; a broken AC shows its red light first, so the player can find it.
    private void ShowModel()
    {
        bool broken = _game.CoolingFailure != null;
        bool noPower = !broken && _serverRoom.Battery <= 0;
        _broken.Visible = broken;
        _off.Visible = noPower;
        _on.Visible = !broken && !noPower;
    }

    // The zone also overlaps the AC and the floor; only the player counts.
    private void OnBodyEntered(Node3D body)
    {
        if (body is CharacterBody3D)
        {
            _playerInRange = true;
        }
    }

    private void OnBodyExited(Node3D body)
    {
        if (body is CharacterBody3D)
        {
            _playerInRange = false;
            _view.Hide();
        }
    }
}
