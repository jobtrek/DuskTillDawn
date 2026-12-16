using System.Collections.Generic;

namespace DuskTillDawn.Core;

public sealed class Server
{
    private const double NormalLoad = 0.5;

    // A flooded Server keeps serving but runs past its capacity.
    private const double DdosLoad = 1.3;

    private readonly ServerRoom _room;
    public string Name { get; }
    public IReadOnlyList<string> Clients { get; }
    public double Load => Flooded ? DdosLoad : NormalLoad;
    internal bool HitByIncident { get; set; }
    internal bool Flooded { get; set; }
    public ServerHealth Status
    {
        get
        {
            if (HitByIncident)
            {
                return ServerHealth.Down;
            }

            // A room that is down takes the Server with it, flooded or not.
            if (Flooded && _room.Health != ServerHealth.Down)
            {
                return ServerHealth.Warn;
            }

            return _room.Health;
        }
    }

    public Server(string name, ServerRoom room, params string[] clients)
    {
        Name = name;
        _room = room;
        Clients = clients;
    }
}
