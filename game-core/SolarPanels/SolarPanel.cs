using System;
using System.Collections.Generic;

namespace DuskTillDawn.Core;

// Dust settles on the panels all night; a dirty panel lets less sun through, so it charges the battery less.
// Once dirty, the dust sits in 3–5 patches the player rubs off in the Panel view; the panel is only
// clean again when the last patch is gone.
public sealed class SolarPanel(string name, double dustPerHour = SolarPanel.AverageDustPerHour, Random? random = null)
{
    public const double AverageDustPerHour = 0.06;
    public const double DirtyBelow = 0.7;
    public const int MinPatches = 3;
    public const int MaxPatches = 5;
    private const double FullyDirtyCut = 0.6;

    private readonly Random _random = random ?? new Random();
    private readonly List<DirtPatch> _patches = [];

    public string Name { get; } = name;
    public double DustPerHour { get; } = dustPerHour;
    public double Cleanliness { get; private set; } = 1;
    public bool IsDirty => Cleanliness < DirtyBelow;
    public IReadOnlyList<DirtPatch> Patches => _patches;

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
        if (!_patches.Contains(patch))
        {
            return false;
        }

        patch.Dirt = Math.Max(0, patch.Dirt - seconds / DirtPatch.RubSeconds);
        if (patch.Dirt > 0)
        {
            return true;
        }

        _patches.Remove(patch);
        if (_patches.Count == 0)
        {
            Cleanliness = 1;
        }

        return true;
    }

    private void RollPatchesOnceDirty()
    {
        if (!IsDirty || _patches.Count > 0)
        {
            return;
        }

        int count = _random.Next(MinPatches, MaxPatches + 1);
        for (int i = 0; i < count; i++)
        {
            // Kept off the frame so every patch sits fully on the glass.
            _patches.Add(new DirtPatch(0.15 + 0.7 * _random.NextDouble(), 0.15 + 0.7 * _random.NextDouble()));
        }
    }
}
