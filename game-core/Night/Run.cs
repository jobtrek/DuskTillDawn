namespace DuskTillDawn.Core;

public sealed class Run
{
    private readonly Game _game;
    private readonly GameState _state;
    private readonly PhishingIncidents _phishing;
    private readonly IncidentSpawner _spawner;
    private readonly IncidentPool _pool;

    public Run(GameState state, Game game, PhishingIncidents phishing, IncidentSpawner spawner, IncidentPool pool)
    {
        _state = state;
        _game = game;
        _phishing = phishing;
        _spawner = spawner;
        _pool = pool;
    }

    public int Night { get; private set; } = NightPlan.FirstNight;
    public CounterUpgrades Upgrades => _state.Upgrades;

    // A night is lost at 0 % SLA or after too many failed
    // Incidents; it is won only by reaching 08:00 without either.
    public bool IsNightWon => _state.Status == NightStatus.Won && !_game.IsLost;
    public bool IsNightLost => _state.Status == NightStatus.Lost || _game.IsLost;
    public bool IsNightOver => IsNightWon || IsNightLost;

    // The shop only opens during the Day, after a night the player survived.
    public bool IsShopOpen => IsNightWon;

    public bool IsRunWon => Night == NightPlan.LastNight && IsNightWon;

    public void Tick()
    {
        // Night 5 is the last: surviving it ends the run instead of starting a night 6.
        if (!_state.IsDayOver || IsRunWon)
        {
            return;
        }

        Night++;
        NightPlan plan = NightPlan.For(Night, _state.Servers);
        _state.StartNight();
        _game.StartNight();
        _phishing.StartNight(plan.FakeEmails);
        _spawner.StartNight(plan.SpawnIntervalSeconds);
        _pool.StartNight(plan.Kinds);
    }

    public bool CanBuy(CounterUpgrade upgrade, int level)
    {
        return IsShopOpen && Upgrades.CanBuy(upgrade, level, _state.Player);
    }

    public bool TryBuy(CounterUpgrade upgrade)
    {
        if (!IsShopOpen)
        {
            return false;
        }

        return Upgrades.TryBuy(upgrade, _state.Player);
    }
}
