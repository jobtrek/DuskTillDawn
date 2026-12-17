namespace DuskTillDawn.Core;

// How fast the game clock runs: one in-game hour lasts 50 real seconds.
public static class GameClock
{
    public const double RealSecondsPerInGameHour = 50;
    public const double RealSecondsPerInGameMinute = RealSecondsPerInGameHour / 60;
}
