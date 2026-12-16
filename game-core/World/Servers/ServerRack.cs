using System;
using System.Collections.Generic;

namespace DuskTillDawn.Core;

public sealed class ServerRack
{
    private readonly List<Server> _servers = [];
    private readonly Random _random;

    public ServerRack(ServerRoom room, Random? random = null)
    {
        _random = random ?? new Random();
        _servers.Add(new Server("WEB-01", room, "Shop", "Bakery Rossi", "Hotel Lac", "Florist", "Garage Meier", "Library"));
        _servers.Add(new Server("WEB-02", room, "Town Hall", "School", "Dentist", "Law Office"));
        _servers.Add(new Server("DB-01", room, "Shop", "Clinic Nord", "Pharmacy", "Hotel Lac", "Town Hall", "Garage Meier", "Dentist", "Law Office"));
        _servers.Add(new Server("MAIL-01", room, "Clinic Nord", "School", "Bakery Rossi", "Town Hall", "Law Office"));
        _servers.Add(new Server("APP-02", room, "Clinic Nord", "Pharmacy", "Dentist"));
        _servers.Add(new Server("APP-03", room, "Shop", "Hotel Lac", "Library"));
        _servers.Add(new Server("DNS-01", room, "Town Hall", "School"));
        _servers.Add(new Server("VPN-01", room, "Clinic Nord"));
    }

    public IReadOnlyList<Server> All => _servers;

    public Server PickRandom()
    {
        return _servers[_random.Next(_servers.Count)];
    }

    // The player types Server names in lower case in the Terminal.
    public Server? FindByName(string name)
    {
        return _servers.Find(server => string.Equals(server.Name, name, StringComparison.OrdinalIgnoreCase));
    }
}
