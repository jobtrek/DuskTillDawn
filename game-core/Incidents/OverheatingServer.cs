namespace DuskTillDawn.Core;

// The AC stopped cooling the server room. Fixed in steps: repair what the AC's error code names, restart the AC,
// then wait for the room to recover.
public sealed class OverheatingServer(bool hasTimeLimit = true) : Incident("Temperature too high", Room.Servers, points: 100, durationSeconds: 75, hasTimeLimit: hasTimeLimit)
{
    // The code on the AC's display; the sticker next to it says what it means.
    public string ErrorCode => "E1";

    public AirFilter Filter { get; } = new();

    public bool CauseFixed => Filter.LetsAirThrough;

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
