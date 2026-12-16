using System.Collections.Generic;
using DuskTillDawn.Core;
using Godot;

// Shows and hides the Shop window, turns ShopApp.BuyPressed into a purchase on the Run,
// and keeps Points, open/closed and each upgrade's level up to date.
public partial class ShopController : Node
{
    private Run _run = null!;
    private GameState _state = null!;
    private ShopApp _app = null!;
    private readonly IReadOnlyList<CounterUpgrade> _upgrades = CounterUpgrade.All;

    public override void _Ready()
    {
        // global:: because "Main" alone could resolve to the DuskTillDawn.Main namespace.
        var main = (global::Main)GetTree().CurrentScene;
        _run = main.Run;
        _state = main.State;

        var menu = GetParent<ComputerMenu>();
        _app = menu.GetNode<ShopApp>("Map/Screen/ShopApp");
        _app.Build(_upgrades);
        _app.Hide();

        menu.ShopPressed += () =>
        {
            Refresh();
            _app.Show();
        };
        // Only one app window at a time: the other apps sit in the same spot.
        menu.MailPressed += () => _app.Hide();
        menu.MonitoringPressed += () => _app.Hide();
        menu.AdminPressed += () => _app.Hide();
        menu.BlackjackPressed += () => _app.Hide();
        menu.TerminalPressed += () => _app.Hide();
        menu.VisibilityChanged += () =>
        {
            if (!menu.IsVisibleInTree())
            {
                _app.Hide();
            }
        };
        _app.CloseRequested += () => _app.Hide();
        _app.BuyPressed += OnBuyPressed;
    }

    // The Day can end while the window is open, so it refreshes every frame it is shown.
    public override void _Process(double delta)
    {
        if (_app.IsVisibleInTree())
        {
            Refresh();
        }
    }

    private void OnBuyPressed(int upgradeIndex)
    {
        _run.TryBuy(_upgrades[upgradeIndex]);
        Refresh();
    }

    private void Refresh()
    {
        _app.ShowPoints(_state.Points);
        _app.ShowOpen(_run.IsShopOpen);
        for (int index = 0; index < _upgrades.Count; index++)
        {
            CounterUpgrade upgrade = _upgrades[index];
            for (int level = 1; level <= CounterUpgrade.MaxLevel; level++)
            {
                _app.ShowLevel(index, level, _run.Upgrades.HasBought(upgrade, level), _run.CanBuy(upgrade, level));
            }
        }
    }
}
