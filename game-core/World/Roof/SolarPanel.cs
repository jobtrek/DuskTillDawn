using System;
using System.Collections.Generic;

namespace DuskTillDawn.Core;

// Dust settles on the panels all night; a dirty panel lets less sun through, so it charges the battery less.
// Once dirty, the dust sits in 3–5 patches on a grid of the glass that the player rubs off in the Panel view;
// the panel is only clean again when the last patch is gone.
public sealed class SolarPanel(string name, double dustPerHour = SolarPanel.AverageDustPerHour, Random? random = null)
{
    public const double AverageDustPerHour = 0.06;
    public const double DirtyBelow = 0.7;
    private const double FullyDirtyCut = 0.6;

    private readonly Random _random = random ?? new Random();
    private DirtPatches? _dirt;

    public string Name { get; } = name;
    public double DustPerHour { get; } = dustPerHour;
    public double Cleanliness { get; private set; } = 1;
    public bool IsDirty => Cleanliness < DirtyBelow;
    public IReadOnlyList<DirtPatch> Patches => _dirt?.Patches ?? [];

    // Share of a clean panel's power this panel still gives.
    public double Output => 1 - FullyDirtyCut * (1 - Cleanliness);

    public void GatherDust(double inGameHours)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(inGameHours);
        Cleanliness = Math.Max(0, Cleanliness - DustPerHour * inGameHours);
        RollPatchesOnceDirty();
    }

    public void MakeDirty()
    {
        Cleanliness = Math.Min(Cleanliness, DirtyBelow / 2);
        RollPatchesOnceDirty();
    }

    public bool Rub(DirtPatch patch, double seconds)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(seconds);
        if (_dirt == null || !_dirt.Rub(patch, seconds))
        {
            return false;
        }

        if (_dirt.IsClean)
        {
            Cleanliness = 1;
        }

        return true;
    }

    private void RollPatchesOnceDirty()
    {
        if (IsDirty && (_dirt == null || _dirt.IsClean))
        {
            _dirt = new DirtPatches(_random);
        }
    }
}
