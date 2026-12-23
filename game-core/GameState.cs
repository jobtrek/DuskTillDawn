using System;

namespace DuskTillDawn.Core;

public enum NightStatus
{
    Running,
    Won,
    Lost,
}

/// <summary>All game state lives here. Scene nodes display it, they never own it.</summary>
public sealed class GameState(int? seed = null, bool playTutorial = false)
{
    private const int NightLengthInGameHours = 12;
    private const int DayLengthInGameHours = 24;
    private const int NightStartInMinutes = 20 * 60;
    private const int MinutesPerDay = 24 * 60;
    private const double RealSecondsPerNight = GameClock.RealSecondsPerInGameHour * NightLengthInGameHours;
    private const double RealSecondsPerDay = GameClock.RealSecondsPerInGameHour * DayLengthInGameHours;
    private const int SampleEveryInGameMinutes = 5;
    private const double RealSecondsPerSample = GameClock.RealSecondsPerInGameHour * SampleEveryInGameMinutes / 60;
    private const int HistoryInGameHours = 2;
    private const int HistorySamples = HistoryInGameHours * 60 / SampleEveryInGameMinutes;
    private const int WrongReportPenalty = 25;
    // Panel protection level 1: dust settles half as fast (docs/game-v1.md §9).
    private const double ProtectedDustFactor = 0.5;

    private double _elapsedRealSeconds;
    // Counted in real seconds, so the Monitoring graphs keep moving while the tutorial holds the clock.
    private double _secondsUntilSample;

    private int _pointsAtNightStart = StartingPoints;

    public ServerRack Servers => ServerRoom.Rack;
    public SolarArray SolarPanels { get; } = new(seed is null ? null : new Random(seed.Value));
    public double Sla { get; private set; } = 100;
    public ServerRoom ServerRoom { get; } = new(seed is null ? null : new Random(seed.Value));
    public Certificate Certificate { get; } = new();
    public ValueHistory PowerHistory { get; } = new(HistorySamples);
    public ValueHistory HeatHistory { get; } = new(HistorySamples);
    public ValueHistory TrafficHistory { get; } = new(HistorySamples);
    public ValueHistory DiskHistory { get; } = new(HistorySamples);
    public ValueHistory SlaHistory { get; } = new(HistorySamples);

    public double Heat => ServerRoom.Heat;
    public double Traffic => ServerRoom.Traffic;
    public double Disk { get; private set; } = 0;
    public double Power => ServerRoom.Battery;


    private const int StartingPoints = 1000;

    /// <summary>The one player and the one points source: the HUD, the mail and the incidents all use it.</summary>
    public PlayerProfile Player { get; } = CreatePlayer();

    // Bought in the Shop and kept for the whole Run: a new night never takes them away.
    public CounterUpgrades Upgrades { get; } = new();
    public SpareParts Spares { get; } = new();
    public Orders Orders { get; } = new();

    public int Points => Player.Points;

    // Negative when the failure penalties cost more than the repairs and the night bonus earned.
    public int PointsEarnedThisNight => Points - _pointsAtNightStart;

    /// <summary>The night (20:00 to 08:00): Running, then Won at 08:00 or Lost when the SLA hits 0.</summary>
    public NightStatus Status { get; private set; } = NightStatus.Running;

    // The clock is back at 20:00 after a won night: the Run starts the next night.
    public bool IsDayOver => Status == NightStatus.Won && _elapsedRealSeconds >= RealSecondsPerDay;

    /// <summary>The weather. It ticks with the game clock.</summary>
    public WeatherSystem Weather { get; } = new(WeatherKind.Clear, seed ?? Random.Shared.Next());

    /// <summary>Real seconds since 08:00 (0 while the night is still running).</summary>
    public double RealSecondsSinceNightEnded => Math.Max(_elapsedRealSeconds - RealSecondsPerNight, 0);

    // Time left in the night; 0 once 08:00 has passed and the Day is running.
    public double RealSecondsUntilMorning => Math.Max(RealSecondsPerNight - _elapsedRealSeconds, 0);

    /// <summary>Hour of the day from 0 (inclusive) to 24 (exclusive), with fractions.</summary>
    public double HourOfDay =>
        (NightStartInMinutes / 60.0 + _elapsedRealSeconds / GameClock.RealSecondsPerInGameHour) % DayLengthInGameHours;

    public double MinutesSinceNightStart => _elapsedRealSeconds * 60 / GameClock.RealSecondsPerInGameHour;

    public Inbox Inbox { get; } = new();

    // While the tutorial runs, the night waits: it starts at 20:00 once the player has learned the basics.
    public Tutorial Tutorial { get; } = new(playTutorial);

    // One table for the whole run: there is no limit on hands per night.
    public BlackjackTable Blackjack { get; } = new();

    public event Action<Mail>? MailReceived;

    public string ClockText
    {
        get
        {
            int elapsedMinutes = (int)(_elapsedRealSeconds * 60 / GameClock.RealSecondsPerInGameHour);
            int minuteOfDay = (NightStartInMinutes + elapsedMinutes) % MinutesPerDay;
            return $"{minuteOfDay / 60:00}:{minuteOfDay % 60:00}";
        }
    }

    // The tutorial holds the clock at 20:00: only the dashboard graphs keep moving.
    public void TickTutorial(double realSeconds)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(realSeconds);
        SampleOnRealTime(realSeconds);
    }

    public void TickNight(double realSeconds)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(realSeconds);

        SampleOnRealTime(realSeconds);
        Weather.Tick(realSeconds);
        double dustFactor = Upgrades.Owns(typeof(DamagedSolarPanel)) ? ProtectedDustFactor : 1;
        SolarPanels.GatherDust(realSeconds / GameClock.RealSecondsPerInGameHour * dustFactor);
        AdvanceClock(realSeconds);
        Orders.Tick(realSeconds);

        foreach (Mail mail in Inbox.DeliverDue(MinutesSinceNightStart))
        {
            MailReceived?.Invoke(mail);
        }

        if (_elapsedRealSeconds >= RealSecondsPerNight)
        {
            Status = NightStatus.Won;
            Player.EarnPoints(PointsRule.NightBonus(Sla));
        }
    }

    // Only Order mails arrive during the Day, so no Phishing can start.
    public void TickDay(double realSeconds)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(realSeconds);

        SampleOnRealTime(realSeconds);
        Weather.Tick(realSeconds);
        AdvanceClock(realSeconds);
        Orders.Tick(realSeconds);
    }

    private void AdvanceClock(double realSeconds)
    {
        _elapsedRealSeconds = Math.Min(_elapsedRealSeconds + realSeconds, RealSecondsPerDay);
    }

    internal void StartNight()
    {
        _elapsedRealSeconds = 0;
        Status = NightStatus.Running;
        Sla = 100;
        Inbox.StartNight(mail => mail.OrderId is { } id && Orders.Contains(id));
        _pointsAtNightStart = Points;
    }

    private void SampleOnRealTime(double realSeconds)
    {
        _secondsUntilSample -= Math.Min(realSeconds, RealSecondsPerDay);
        while (_secondsUntilSample <= 0)
        {
            Sample();
            _secondsUntilSample += RealSecondsPerSample;
        }
    }

    private void Sample()
    {
        PowerHistory.Add(Power);
        HeatHistory.Add(Heat);
        TrafficHistory.Add(Traffic);
        DiskHistory.Add(Disk);
        SlaHistory.Add(Sla);
    }

    private TimeOnly Now => new TimeOnly(0, 0).AddMinutes(NightStartInMinutes + MinutesSinceNightStart);

    public void ReceiveWarning(Incident incident)
    {
        if (Inbox.DeliverWarning(incident, Now) is { } mail)
        {
            MailReceived?.Invoke(mail);
        }
    }

    internal bool TryOrder(ServerPart part)
    {
        if (!Player.TrySpendPoints(Orders.Price))
        {
            return false;
        }

        // A purchase is not a loss: the night report's points earned leave it out.
        _pointsAtNightStart -= Orders.Price;
        Order order = Orders.Place(part, Now);
        MailReceived?.Invoke(Inbox.DeliverOrder(order, Now));
        return true;
    }

    internal bool TryOpenParcel(Order order)
    {
        if (!Orders.IsAtDock(order))
        {
            return false;
        }

        order.Open();
        return true;
    }

    internal bool TryAcceptParcel(Order order)
    {
        if (!Orders.IsAtDock(order))
        {
            return false;
        }

        Orders.Accept(order);
        Spares.Add(order.Part);
        return true;
    }

    // Sending back is free: the supplier pays for the replacement.
    internal bool TrySendBackParcel(Order order)
    {
        if (!Orders.IsAtDock(order))
        {
            return false;
        }

        Orders.SendBack(order, Now);
        MailReceived?.Invoke(Inbox.DeliverReturn(order, Now));
        return true;
    }

    // Returns whether the mail really was Phishing. A wrong report costs points only the first time.
    public bool ReportPhishing(int mailId)
    {
        Mail mail = Inbox.Get(mailId);
        bool isPhishing = mail.Kind == MailKind.Phishing;
        if (!isPhishing && !mail.IsReported)
        {
            LosePoints(WrongReportPenalty);
        }
        Inbox.MarkReported(mail);
        return isPhishing;
    }

    private static PlayerProfile CreatePlayer()
    {
        var player = new PlayerProfile("Player");
        player.EarnPoints(StartingPoints);
        return player;
    }

    public void LosePoints(int points)
    {
        Player.LosePoints(points);
    }

    public void DrainSlaOverTime(double percentPerInGameMinute, double realSeconds)
    {
        DrainSla(percentPerInGameMinute * realSeconds * 60 / GameClock.RealSecondsPerInGameHour);
    }

    public void DrainSla(double percent)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(percent);

        if (Status != NightStatus.Running)
        {
            return;
        }

        Sla = Math.Max(Sla - percent, 0);

        if (Sla <= 0)
        {
            Status = NightStatus.Lost;
        }
    }

    // Deleting every file on the Server takes every client offline at once: the night is lost on the spot.
    public void WipeEverything()
    {
        DrainSla(Sla);
    }

    public void RestoreSla(double percent)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(percent);

        if (Status != NightStatus.Running)
        {
            return;
        }

        Sla = Math.Min(Sla + percent, 100);
    }
}
