namespace DuskTillDawn.Core;

public sealed class Run
{
    private readonly Game _game;
    private readonly GameState _state;
    private readonly PhishingIncidents _phishing;

    public Run(GameState state, Game game, PhishingIncidents phishing)
    {
        _state = state;
        _game = game;
        _phishing = phishing;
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
        }
    }
}
