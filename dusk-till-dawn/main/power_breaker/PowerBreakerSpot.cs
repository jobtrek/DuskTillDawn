using DuskTillDawn.Core;
using Godot;

// The main breaker on the server room wall. During an Electrical fault it throws sparks; E opens the Breaker view,
// where the player cuts the power and brings it back.
public partial class PowerBreakerSpot : InteractionSpot
{
    private const string UseText = "Press E to open the breaker";

    private BreakerView _view = null!;
    private Node3D _on = null!;
    private Node3D _off = null!;
    private GpuParticles3D _sparks = null!;

    public override void _Ready()
    {
        base._Ready();
        _view = GetNode<BreakerView>("BreakerView");
        _on = GetNode<Node3D>("Model/On");
        _off = GetNode<Node3D>("Model/Off");
        _sparks = GetNode<GpuParticles3D>("Sparks");
        _view.CloseRequested += () => _view.Hide();
        _view.LeverThrown += () => Game.ThrowPowerBreaker(Player);

        ShowModel();
    }

    public override void _Process(double delta)
    {
        ShowModel();
        if (_view.Visible)
        {
            _view.ShowBreaker(Reading());
        }

        Prompt.Visible = PlayerInRange && !_view.Visible;
        if (!Prompt.Visible)
        {
            return;
        }

        ShowUseOrBusy(UseText);
        if (UsePressed())
        {
            _view.ShowBreaker(Reading());
            _view.Show();
        }
    }

    private BreakerReading Reading()
    {
        return new BreakerReading(Game.PowerBreaker.IsOn, Game.IsRunning<ElectricalFault>());
    }

    private void ShowModel()
    {
        BreakerReading reading = Reading();
        _on.Visible = reading.IsOn;
        _off.Visible = !reading.IsOn;
        _sparks.Emitting = reading.IsSparking;
    }

    protected override void OnPlayerExited()
    {
        _view.Hide();
    }
}
