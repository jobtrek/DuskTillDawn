namespace DuskTillDawn.Core;

// What the Monitoring app will show for a server.
// Ok: no incident on it. Down: a running incident targets it.
// Warn: in danger but still serving, like a Server flooded by a DDoS (overloaded).
public enum ServerHealth
{
    Ok,
    Warn,
    Down,
}
