namespace DuskTillDawn.Core;

// Why the AC stopped; the order matches the error codes E1 to E3.
public enum AcFault
{
    CloggedFilter,
    StuckFan,
    TrippedBreaker,
}

// The AC stopped cooling the server room. Fixed in steps: repair what the AC's error code names, restart the AC,
// then wait for the room to recover.
public sealed class OverheatingServer(bool hasTimeLimit = true, bool randomCause = false) : Incident("Temperature too high", Room.Servers, points: 100, durationSeconds: 75, hasTimeLimit: hasTimeLimit)
{
    // Otherwise the filter is the cause, which is what the tutorial teaches.
    public bool HasRandomCause => randomCause;

    public AcFault Cause { get; private set; } = AcFault.CloggedFilter;

    // The code on the AC's display; the sticker next to it says what it means.
    public string ErrorCode => $"E{(int)Cause + 1}";

    public AirFilter Filter { get; private set; } = new();

    public AcFan Fan { get; private set; } = new();

    public AcBreaker Breaker { get; private set; } = new();

    public bool CauseFixed => Filter.LetsAirThrough && Fan.Spins && !Breaker.IsTripped;

    // Only the part that failed is left to repair.
    public void BreakBy(AcFault cause)
    {
        Cause = cause;
        Filter = new AirFilter();
        if (cause != AcFault.CloggedFilter)
        {
            Filter.Clean();
        }

        Fan = new AcFan(jammed: cause == AcFault.StuckFan);
        Breaker = new AcBreaker(tripped: cause == AcFault.TrippedBreaker);
    }

    // The whole repair in one go, for callers that do not play it by hand.
    public void FixCause()
    {
        Filter.Clean();
        Fan.PullDebris();
        Fan.Spin(AcFan.TurnsToFree);
        Breaker.OpenCover();
        Breaker.FlipOn();
    }

    public override WarningText Warning => new("Monitoring", "Server room overheating",
        "Temperature is climbing fast. Check the Heat on Monitoring.");

    protected override bool IsRightAction(PlayerAction action)
    {
        return action == PlayerAction.RestartCooling && CauseFixed;
    }

    // Restarting the AC is only the first step (docs/game-v1.md §8): the room must cool below 32 °C and the
    // servers must be running again, rebooted at the rack after an Auto-shutdown.
    protected override bool NeedsRecovery => true;

    // With an empty battery the servers cannot be rebooted before the sun is back: the cooling part is done,
    // and the servers being off already drains the SLA.
    protected override bool IsRecovered(ServerRoom room)
    {
        bool onlyWaitingForPower = !room.ServersServing && room.Battery <= 0;
        return room.Heat < ServerRoom.ThrottleHeat && (room.ServersServing || onlyWaitingForPower);
    }
}
