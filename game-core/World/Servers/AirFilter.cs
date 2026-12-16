using System;
using System.Collections.Generic;

namespace DuskTillDawn.Core;

// The AC's air filter. Clogged with 3–5 patches of dust, it chokes the AC; the player slides it out, rubs
// every patch off and slides it back in.
public sealed class AirFilter
{
    public const int MinPatches = 3;
    public const int MaxPatches = 5;

    // Patches sit on a 3×2 grid of the filter so two patches never hide each other.
    private const int PatchColumns = 3;
    private const int PatchRows = 2;

    private readonly List<DirtPatch> _patches = [];

    public AirFilter(Random? random = null)
    {
        random ??= new Random();
        int[] cells = new int[PatchColumns * PatchRows];
        for (int i = 0; i < cells.Length; i++)
        {
            cells[i] = i;
        }

        random.Shuffle(cells);
        int count = random.Next(MinPatches, MaxPatches + 1);
        for (int i = 0; i < count; i++)
        {
            double x = (cells[i] % PatchColumns + 0.5) / PatchColumns;
            double y = (cells[i] / PatchColumns + 0.5) / PatchRows;
            _patches.Add(new DirtPatch(x, y));
        }
    }

    public bool IsOut { get; private set; }
    public bool IsClean => _patches.Count == 0;

    // The AC only breathes again with a clean filter in its slot.
    public bool LetsAirThrough => IsClean && !IsOut;

    public IReadOnlyList<DirtPatch> Patches => _patches;

    public void SlideOut()
    {
        IsOut = true;
    }

    public void SlideIn()
    {
        IsOut = false;
    }

    // The dust can only be reached while the filter is out of the AC.
    public bool Rub(DirtPatch patch, double seconds)
    {
        if (!IsOut || !_patches.Contains(patch))
        {
            return false;
        }

        if (patch.Rub(seconds))
        {
            _patches.Remove(patch);
        }

        return true;
    }

    // The whole repair in one go, for callers that do not play it by hand.
    public void Clean()
    {
        _patches.Clear();
        SlideIn();
    }
}
