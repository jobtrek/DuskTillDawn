namespace DuskTillDawn.Core;

public sealed class Run
{
    private readonly Game _game;
    private readonly GameState _state;
    private readonly PhishingIncidents _phishing;
    private readonly IncidentSpawner _spawner;

    public Run(GameState state, Game game, PhishingIncidents phishing, IncidentSpawner spawner)
    {
        _state = state;
        _game = game;
        _phishing = phishing;
        _spawner = spawner;
    }

    public int Night { get; private set; } = NightPlan.FirstNight;

    public void Tick()
    {
        if (_state.IsDayOver)
        {
            Night++;
            _state.StartNight();
            _game.StartNight();
            _phishing.StartNight();
            _spawner.StartNight();
        }
    }
}
