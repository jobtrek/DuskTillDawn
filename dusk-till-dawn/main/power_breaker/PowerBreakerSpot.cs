using DuskTillDawn.Core;
using Godot;

// The main breaker on the server room wall. During an Electrical fault it throws sparks; E opens the Breaker view,
// where the player cuts the power and brings it back.
public partial class PowerBreakerSpot : Node3D
{
    private const string RepairAction = "repair";
    private const string UseText = "Press E to open the breaker";

    private Game _game = null!;
    private InteractionPrompt _prompt = null!;
    private BreakerView _view = null!;
    private Node3D _on = null!;
    private Node3D _off = null!;
    private GpuParticles3D _sparks = null!;
    private bool _playerInRange;

    public override void _Ready()
    {
        _game = ((Main)GetTree().CurrentScene).Game;
        _prompt = GetNode<InteractionPrompt>("InteractionPrompt");
        _view = GetNode<BreakerView>("BreakerView");
        _on = GetNode<Node3D>("Model/On");
        _off = GetNode<Node3D>("Model/Off");
        _sparks = GetNode<GpuParticles3D>("Sparks");
        _view.CloseRequested += () => _view.Hide();
        _view.LeverThrown += () => _game.ThrowPowerBreaker(_game.Players[0]);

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
        if (_view.Visible)
        {
            _view.ShowBreaker(Reading());
        }

        PlayerProfile player = _game.Players[0];
        _prompt.Visible = _playerInRange && !_view.Visible;
        if (!_prompt.Visible)
        {
            return;
        }

        _prompt.SetText(player.IsBusy ? BusyText.For(player.BusySecondsLeft) : UseText);
        if (!player.IsBusy && Input.IsActionJustPressed(RepairAction))
        {
            _view.ShowBreaker(Reading());
            _view.Show();
        }
    }

    private BreakerReading Reading()
    {
        return new BreakerReading(_game.PowerBreaker.IsOn, _game.IsRunning<ElectricalFault>());
    }

    private void ShowModel()
    {
        BreakerReading reading = Reading();
        _on.Visible = reading.IsOn;
        _off.Visible = !reading.IsOn;
        _sparks.Emitting = reading.IsSparking;
    }

    // The zone also overlaps the wall and the floor; only the player counts.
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
