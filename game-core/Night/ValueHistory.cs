using System.Collections.Generic;

namespace DuskTillDawn.Core;

// The recent samples of one monitored value, oldest first, so the player sees trouble coming on the Monitoring graph.
public sealed class ValueHistory
{
    private readonly List<double> _samples = new();
    private readonly int _capacity;

    public ValueHistory(int capacity)
    {
        _capacity = capacity;
    }

    public IReadOnlyList<double> Values => _samples;

    // Counts every sample, dropped ones included, so a reader can tell a new one arrived even when the list is full.
    public int TotalAdded { get; private set; }

    public void Add(double value)
    {
        TotalAdded++;
        _samples.Add(value);
        if (_samples.Count > _capacity)
        {
            _samples.RemoveAt(0);
        }
    }
}
