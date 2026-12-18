using System;
using System.Collections.Generic;

namespace DuskTillDawn.Core;

// The 3–5 patches of dirt on a dirty panel or a clogged filter; clean once the last one is rubbed off.
public sealed class DirtPatches
{
    public const int MinPatches = 3;
    public const int MaxPatches = 5;

    private readonly List<DirtPatch> _patches = [];

    public DirtPatches(Random random)
    {
        int count = random.Next(MinPatches, MaxPatches + 1);
        foreach ((double x, double y) in PatchGrid.Spots(random, count))
        {
            _patches.Add(new DirtPatch(x, y));
        }
    }

    public IReadOnlyList<DirtPatch> Patches => _patches;
    public bool IsClean => _patches.Count == 0;

    public bool Rub(DirtPatch patch, double seconds)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(seconds);
        if (!_patches.Contains(patch))
        {
            return false;
        }

        if (patch.Rub(seconds))
        {
            _patches.Remove(patch);
        }

        return true;
    }

    public void Clear()
    {
        _patches.Clear();
    }
}
