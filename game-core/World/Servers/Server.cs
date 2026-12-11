using System.Collections.Generic;

namespace DuskTillDawn.Core;

public sealed class Server
{
    public const double NormalLoad = 0.5;

    // A flooded Server keeps serving but runs past its capacity.
    public const double DdosLoad = 1.3;

    public string Name { get; }
    public IReadOnlyList<string> Clients { get; }
    public double Load { get; internal set; } = NormalLoad;
    public ServerHealth Status { get; internal set; } = ServerHealth.Ok;

    public Server(string name, params string[] clients)
    {
        Name = name;
        Clients = clients;
    }
}
