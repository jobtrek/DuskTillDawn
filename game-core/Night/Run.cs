using System;

namespace DuskTillDawn.Core;

public sealed class Run
{
    private readonly Game _game;
    private readonly GameState _state;
    private readonly PhishingIncidents _phishing;
    private readonly IncidentSpawner _spawner;
    private readonly IncidentPool _pool;
    private readonly ElectricalFaultRisk _faultRisk;
    private readonly LightningDamage _lightning;

    public Run(GameState state, Game game, PhishingIncidents phishing, IncidentSpawner spawner, IncidentPool pool,
        ElectricalFaultRisk faultRisk, LightningDamage lightning)
    {
        _state = state;
        _game = game;
        _phishing = phishing;
        _spawner = spawner;
        _pool = pool;
        _faultRisk = faultRisk;
        _lightning = lightning;
        _state.Weather.LightningStruck += OnLightningStruck;
    }

    public event Action<int>? NightStarted;

    public int Night { get; private set; } = NightPlan.FirstNight;
    public CounterUpgrades Upgrades => _state.Upgrades;

    // A night is lost at 0 % SLA or after too many failed Incidents; the tutorial
    // holds the night at 20:00 until it ends; reaching 08:00 starts the Day.
    public GamePhase Phase
    {
        get
        {
            if (_state.Status == NightStatus.Lost || _game.IsLost)
            {
                return GamePhase.Lost;
            }

            if (_state.Tutorial.IsRunning)
            {
                return GamePhase.Tutorial;
            }

            return _state.Status == NightStatus.Won ? GamePhase.Day : GamePhase.Night;
        }
    }

    public bool IsNightWon => Phase == GamePhase.Day;
    public bool IsNightLost => Phase == GamePhase.Lost;
    public bool IsNightOver => IsNightWon || IsNightLost;

    // Counter-upgrades wait for the Day, after a night the player survived. Server parts are sold at night too.
    public bool IsShopOpen => IsNightWon;

    // Not in the tutorial: it holds the clock, so an Order would never arrive.
    public bool CanOrderPart => (Phase is GamePhase.Night or GamePhase.Day) && _state.Points >= Orders.Price;
    private bool CanCheckParcel => Phase is GamePhase.Night or GamePhase.Day;

    public bool IsRunWon => Night == NightPlan.LastNight && IsNightWon;

    public void Tick(double seconds)
    {
        switch (Phase)
        {
            // The tutorial holds the clock at 20:00 and starts no Incident of its own:
            // only the guided Incident and the server room move.
            case GamePhase.Tutorial:
                _state.TickTutorial(seconds);
                _game.Tick(seconds);
                TickServerRoom(seconds);
                _game.FinishRecovered(_state.ServerRoom);
                break;
            case GamePhase.Night:
                _state.TickNight(seconds);
                _game.Tick(seconds);
                TickServerRoom(seconds);
                // After the room tick, so a Recovering Incident sees this frame's heat and server status.
                _game.FinishRecovered(_state.ServerRoom);
                _faultRisk.Tick(seconds, _state.ServerRoom.PowerDraw);
                _spawner.Tick(seconds);
                _state.DrainSlaOverTime(_game.SlaDrainPerMinute + _state.ServerRoom.SlaDrainPerMinute, seconds);
                break;
            // The night is over: open Incidents are dropped and no new one starts, but the sysadmin's Busy time and a server reboot still run out.
            case GamePhase.Day:
                _game.DropOpenIncidents();
                _state.TickDay(seconds);
                _state.Player.Tick(seconds);
                _state.ServerRoom.TickReboot(seconds);
                StartNextNightIfDayOver();
                break;
            case GamePhase.Lost:
                break;
        }
    }

    private void TickServerRoom(double seconds)
    {
        _state.ServerRoom.Tick(seconds, _state.HourOfDay, _game, _state.SolarPanels.Output(_game.BrokenPanels));
    }

    // A storm flashes during the Day too, but only a night strike can hit the panels.
    private void OnLightningStruck()
    {
        if (Phase == GamePhase.Night)
        {
            _lightning.Strike();
        }
    }

    private void StartNextNightIfDayOver()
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
        NightStarted?.Invoke(Night);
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

    public bool TryOrder(ServerPart part)
    {
        return CanOrderPart && _state.TryOrder(part);
    }

    public bool TryOpenParcel(Order order)
    {
        return CanCheckParcel && _state.TryOpenParcel(order);
    }

    public bool TryAcceptParcel(Order order)
    {
        return CanCheckParcel && _state.TryAcceptParcel(order);
    }

    public bool TrySendBackParcel(Order order)
    {
        return CanCheckParcel && _state.TrySendBackParcel(order);
    }
}
