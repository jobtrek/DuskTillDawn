using DuskTillDawn.Core;
using Godot;

// The AC unit in the server room. E opens the AC view, where the player reads the error code, repairs the cause by
// hand and restarts the AC. A wrong move there costs only time: it never makes the player Busy.
public partial class AcRepairSpot : InteractionSpot
{
    private const string UseText = "Press E to open the AC";

    private ServerRoom _serverRoom = null!;
    private AcView _view = null!;
    private Node3D _on = null!;
    private Node3D _off = null!;
    private Node3D _broken = null!;
    private GpuParticles3D _smoke = null!;

    public bool IsViewOpen => _view.Visible;

    public override void _Ready()
    {
        base._Ready();
        _serverRoom = Main.State.ServerRoom;
        _view = GetNode<AcView>("AcView");
        _on = GetNode<Node3D>("On");
        _off = GetNode<Node3D>("Off");
        _broken = GetNode<Node3D>("Broken");
        _smoke = GetNode<GpuParticles3D>("Smoke");
        _view.CloseRequested += () => _view.Hide();
        _view.FilterSlid += slideOut => Game.SlideFilter(Player, slideOut);
        _view.PatchRubbed += OnPatchRubbed;
        _view.DebrisPulled += () => Game.PullFanDebris(Player);
        _view.BladesSpun += turns => Game.SpinFan(Player, turns);
        _view.CoverOpened += () => Game.OpenBreakerCover(Player);
        _view.LeverFlipped += () => Game.FlipBreaker(Player);
        _view.RestartPressed += () => Game.RestartAc(Player);

        ShowModel();
    }

    public override void _Process(double delta)
    {
        ShowModel();
        _smoke.Emitting = Game.CoolingFailure != null;
        if (_view.Visible)
        {
            _view.ShowUnit(Reading());
        }

        // The battery rack next to the AC can burn: there, E with the extinguisher in hand is for the fire.
        bool fightingFire = Player.Holding == HeldItem.Extinguisher && Game.IsRunning<Fire>();
        Prompt.Visible = PlayerInRange && !_view.Visible && !fightingFire;
        if (!Prompt.Visible)
        {
            return;
        }

        ShowUseOrBusy(UseText);
        if (UsePressed())
        {
            _view.Show();
            _view.ShowUnit(Reading());
        }
    }

    private AcReading Reading()
    {
        OverheatingServer? failure = Game.CoolingFailure;
        return new AcReading(failure?.ErrorCode, _serverRoom.Heat, _serverRoom.Battery > 0, failure?.Filter,
            failure?.Fan, failure?.Breaker);
    }

    private void OnPatchRubbed(int patch, double seconds)
    {
        if (Game.CoolingFailure is { } failure && patch < failure.Filter.Patches.Count)
        {
            Game.RubFilter(Player, failure.Filter.Patches[patch], seconds);
        }
    }

    // Without power the display goes dark; a broken AC shows its red light first, so the player can find it.
    private void ShowModel()
    {
        bool broken = Game.CoolingFailure != null;
        bool noPower = !broken && _serverRoom.Battery <= 0;
        _broken.Visible = broken;
        _off.Visible = noPower;
        _on.Visible = !broken && !noPower;
    }

    protected override void OnPlayerExited()
    {
        _view.Hide();
    }
}
