using System;

namespace DuskTillDawn.Core;

// Dust settles on the panels all night; a dirty panel lets less sun through, so it charges the battery less.
public sealed class SolarPanel(string name, double dustPerHour = SolarPanel.AverageDustPerHour)
{
    public const double AverageDustPerHour = 0.06;
    public const double DirtyBelow = 0.7;
    private const double FullyDirtyCut = 0.6;

    public string Name { get; } = name;
    public double DustPerHour { get; } = dustPerHour;
    public double Cleanliness { get; private set; } = 1;
    public bool IsDirty => Cleanliness < DirtyBelow;

    // Share of a clean panel's power this panel still gives.
    public double Output => 1 - FullyDirtyCut * (1 - Cleanliness);

    public void GatherDust(double inGameHours)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(inGameHours);
        Cleanliness = Math.Max(0, Cleanliness - DustPerHour * inGameHours);
    }

    public bool TrySweep()
    {
        if (!IsDirty)
        {
            return false;
        }

        Cleanliness = 1;
        return true;
    }
}
