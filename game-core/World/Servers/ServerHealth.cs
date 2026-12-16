namespace DuskTillDawn.Core;

// What the Monitoring app will show for a server.
// Ok: nothing wrong.
// Warn: in danger but still serving, because the room is hot or a DDoS floods the server.
// Down: an incident hits the server or the room is shut down by heat or rebooting.
public enum ServerHealth
{
    Ok,
    Warn,
    Down,
}
