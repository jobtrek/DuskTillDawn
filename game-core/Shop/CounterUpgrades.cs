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

    internal bool TryBuy(CounterUpgrade upgrade, PlayerProfile player)
    {
        int currentLevel = LevelOf(upgrade);
        if (currentLevel >= CounterUpgrade.MaxLevel)
        {
            return false;
        }

        int price = currentLevel == 0 ? upgrade.Level1Price : upgrade.Level2Price;
        if (!player.TrySpendPoints(price))
        {
            return false;
        }

        _levels[upgrade] = currentLevel + 1;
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
