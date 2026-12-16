using System;
using System.Collections.Generic;

namespace DuskTillDawn.Core;

public sealed class CounterUpgrades
{
    private readonly Dictionary<CounterUpgrade, int> _levels = [];

    public int LevelOf(CounterUpgrade upgrade)
    {
        return _levels.GetValueOrDefault(upgrade);
    }

    public bool HasBought(CounterUpgrade upgrade, int level)
    {
        return LevelOf(upgrade) >= level;
    }

    // Levels are bought in order: level 2 only after level 1.
    internal bool CanBuy(CounterUpgrade upgrade, int level, PlayerProfile player)
    {
        if (level != LevelOf(upgrade) + 1 || level > CounterUpgrade.MaxLevel)
        {
            return false;
        }

        return player.Points >= upgrade.PriceOf(level);
    }

    internal bool TryBuy(CounterUpgrade upgrade, PlayerProfile player)
    {
        int nextLevel = LevelOf(upgrade) + 1;
        if (!CanBuy(upgrade, nextLevel, player))
        {
            return false;
        }

        if (!player.TrySpendPoints(upgrade.PriceOf(nextLevel)))
        {
            return false;
        }

        _levels[upgrade] = nextLevel;
        return true;
    }

    internal bool Stops(Incident incident)
    {
        foreach (CounterUpgrade upgrade in _levels.Keys)
        {
            if (upgrade.Counters == incident.GetType() && LevelOf(upgrade) == CounterUpgrade.MaxLevel)
            {
                return true;
            }
        }

        return false;
    }

    public bool Owns(Type incidentKind)
    {
        foreach (CounterUpgrade upgrade in _levels.Keys)
        {
            if (upgrade.Counters == incidentKind && LevelOf(upgrade) > 0)
            {
                return true;
            }
        }

        return false;
    }
}
