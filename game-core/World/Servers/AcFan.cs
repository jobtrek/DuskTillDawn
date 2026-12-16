using System;

namespace DuskTillDawn.Core;

// The AC's fan. Jammed by rubbish, it cannot turn; once the rubbish is pulled out the blades are still stiff
// and have to be spun by hand until they run freely.
public sealed class AcFan(bool jammed = false)
{
    public const double TurnsToFree = 2;

    private double _turnsSpun = jammed ? 0 : TurnsToFree;

    public bool HasDebris { get; private set; } = jammed;

    public bool Spins => !HasDebris && _turnsSpun >= TurnsToFree;

    public void PullDebris()
    {
        HasDebris = false;
    }

    public void Spin(double turns)
    {
        if (!HasDebris)
        {
            _turnsSpun += Math.Abs(turns);
        }
    }
}
