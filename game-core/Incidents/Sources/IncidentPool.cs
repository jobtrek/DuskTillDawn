using System;
using System.Collections.Generic;

namespace DuskTillDawn.Core;

public sealed class IncidentPool
{
    private readonly List<Func<Incident>> _incidents;
    private readonly Random _random;

    public IncidentPool(IEnumerable<Func<Incident>> incidents, Random? random = null)
    {
        _incidents = [.. incidents];
        if (_incidents.Count == 0)
        {
            throw new ArgumentException("Give at least one incident to store.", nameof(incidents));
        }

        _random = random ?? new Random();
    }

    // Each night brings its own incidents, so the pool swaps its list instead of keeping the last night's.
    internal void StartNight(IEnumerable<Func<Incident>> incidents)
    {
        List<Func<Incident>> next = [.. incidents];
        if (next.Count == 0)
        {
            throw new ArgumentException("Give at least one incident to store.", nameof(incidents));
        }

        _incidents.Clear();
        _incidents.AddRange(next);
    }

    public Incident PickRandom()
    {
        return _incidents[_random.Next(_incidents.Count)]();
    }
}
