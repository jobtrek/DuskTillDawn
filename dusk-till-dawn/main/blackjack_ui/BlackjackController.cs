using DuskTillDawn.Core;
using Godot;

// Shows and hides the Blackjack window and plays its hands on the night's BlackjackTable.
// The game keeps ticking while the window is open: Incidents do not wait for a hand to end.
public partial class BlackjackController : Node
{
    private GameState _state = null!;
    private BlackjackApp _app = null!;

    public override void _Ready()
    {
        // global:: because "Main" alone could resolve to the DuskTillDawn.Main namespace.
        var main = (global::Main)GetTree().CurrentScene;
        _state = main.State;

        var menu = GetParent<ComputerMenu>();
        _app = menu.GetNode<BlackjackApp>("Map/Screen/BlackjackApp");
        _app.Hide();

        menu.BlackjackPressed += () =>
        {
            _app.ShowTable(_state.Blackjack);
            _app.Show();
        };
        // Only one app window at a time: the other apps sit in the same spot.
        menu.MailPressed += () => _app.Hide();
        menu.MonitoringPressed += () => _app.Hide();
        menu.AdminPressed += () => _app.Hide();
        menu.ShopPressed += () => _app.Hide();
        menu.TerminalPressed += () => _app.Hide();
        menu.VisibilityChanged += () =>
        {
            if (!menu.IsVisibleInTree())
            {
                _app.Hide();
            }
        };
        _app.CloseRequested += () => _app.Hide();
        _app.HandShown += () => _state.Blackjack.PayOut(_state.Player);
        // Closed mid-animation: pay now rather than wait for the next Deal.
        _app.VisibilityChanged += () =>
        {
            if (!_app.IsVisibleInTree())
            {
                _state.Blackjack.PayOut(_state.Player);
            }
        };
        _app.DealPressed += () =>
        {
            _state.Blackjack.TryDeal(_state.Player);
            _app.ShowTable(_state.Blackjack);
            // A blackjack on the deal shows every card at once: nothing left to wait for.
            _state.Blackjack.PayOut(_state.Player);
        };
        _app.HitPressed += () =>
        {
            _state.Blackjack.TryHit();
            _app.ShowTable(_state.Blackjack, animate: true);
        };
        _app.StandPressed += () =>
        {
            _state.Blackjack.TryStand();
            _app.ShowTable(_state.Blackjack, animate: true);
        };
    }
}
