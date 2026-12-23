using System;
using System.Collections.Generic;
using System.Linq;

namespace DuskTillDawn.Core;

// The spares on the tray of the Rack view. They last the whole Run: a new night never refills them.
public sealed class SpareParts
{
    private const int StartingCount = 1;

    private readonly Dictionary<ServerPart, int> _counts =
        Enum.GetValues<ServerPart>().ToDictionary(part => part, _ => StartingCount);

    public IReadOnlyDictionary<ServerPart, int> Counts => _counts;

    public bool Has(ServerPart part)
    {
        return _counts[part] > 0;
    }

    internal void Add(ServerPart part)
    {
        _counts[part]++;
    }

    internal void Use(ServerPart part)
    {
        if (!Has(part))
        {
            throw new InvalidOperationException($"No spare {part} left.");
        }

        _counts[part]--;
    }
}
