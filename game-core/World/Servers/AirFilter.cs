using System;
using System.Collections.Generic;

namespace DuskTillDawn.Core;

// The AC's air filter. Clogged with 3–5 patches of dust, it chokes the AC; the player slides it out, rubs
// every patch off and slides it back in.
public sealed class AirFilter
{
    private readonly DirtPatches _dirt;

    public AirFilter(Random? random = null)
    {
        _dirt = new DirtPatches(random ?? new Random());
    }

    public bool IsOut { get; private set; }
    public bool IsClean => _dirt.IsClean;

    // The AC only breathes again with a clean filter in its slot.
    public bool LetsAirThrough => IsClean && !IsOut;

    public IReadOnlyList<DirtPatch> Patches => _dirt.Patches;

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
        return IsOut && _dirt.Rub(patch, seconds);
    }

    // The whole repair in one go, for callers that do not play it by hand.
    public void Clean()
    {
        _dirt.Clear();
        SlideIn();
    }
}
