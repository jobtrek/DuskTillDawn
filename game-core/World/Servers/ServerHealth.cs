namespace DuskTillDawn.Core;

// What the Monitoring app will show for a server.
// Ok: nothing wrong.
// Warn: the room is hot.
// Down: an incident hits the server or the room is shut down by heat or rebooting.
public enum ServerHealth
{
    Ok,
    Warn,
    Down,
}
