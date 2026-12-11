using System.Collections.Generic;

namespace DuskTillDawn.Core;

public sealed class Server
{
    private readonly ServerRoom _room;
    public string Name { get; }
    public IReadOnlyList<string> Clients { get; }
    public double Load { get; } = 0.5;
    internal bool HitByIncident { get; set; }
    public ServerHealth Status
    {
        get
        {
            if (HitByIncident)
            {
                return ServerHealth.Down;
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
