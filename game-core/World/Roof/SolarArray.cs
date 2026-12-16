using System;
using System.Collections.Generic;
using System.Linq;

namespace DuskTillDawn.Core;

public sealed class SolarArray
{
    private readonly List<SolarPanel> _panels = [];
    private readonly Random _random;

    public event Action<SolarPanel>? PanelGotDirty;

    public SolarArray(Random? random = null)
    {
        _random = random ?? new Random();
        for (int i = 1; i <= 9; i++)
        {
            // Some panels sit where more dust lands, so they do not all get dirty at the same time.
            double dustPerHour = SolarPanel.AverageDustPerHour * (0.5 + _random.NextDouble());
            _panels.Add(new SolarPanel($"PANEL-{i:00}", dustPerHour, _random));
        }
    }

    public IReadOnlyList<SolarPanel> All => _panels;

    // Share of the full roof's power the panels give: a broken panel gives nothing.
    public double Output(IEnumerable<SolarPanel> broken)
    {
        var brokenSet = broken.ToHashSet();
        return _panels.Average(p => brokenSet.Contains(p) ? 0 : p.Output);
    }

    public void GatherDust(double inGameHours)
    {
        foreach (SolarPanel panel in _panels)
        {
            bool wasDirty = panel.IsDirty;
            panel.GatherDust(inGameHours);
            if (!wasDirty && panel.IsDirty)
            {
                PanelGotDirty?.Invoke(panel);
            }
        }
    }

    public SolarPanel? MakeOneDirty()
    {
        var clean = _panels.FindAll(p => !p.IsDirty);
        if (clean.Count == 0)
        {
            return null;
        }

        SolarPanel panel = clean[_random.Next(clean.Count)];
        panel.MakeDirty();
        PanelGotDirty?.Invoke(panel);
        return panel;
    }

    public SolarPanel PickRandom()
    {
        return _panels[_random.Next(_panels.Count)];
    }

    public SolarPanel? PickRandomExcept(IEnumerable<SolarPanel> broken)
    {
        var list = _panels.FindAll(p => !broken.Contains(p));
        if (list.Count == 0)
        {
            return null;
        }

        return list[_random.Next(list.Count)];
    }
}
