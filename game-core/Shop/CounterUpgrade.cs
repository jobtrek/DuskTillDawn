using System;
using System.Collections.Generic;

namespace DuskTillDawn.Core;

public sealed record CounterUpgrade(
    string Name,
    Type Counters,
    int Level1Price,
    int Level2Price,
    string Level1Effect,
    string Level2Effect,
    string Lesson)
{
    public const int MaxLevel = 2;

    public static IReadOnlyList<CounterUpgrade> All { get; } =
    [
        new CounterUpgrade("2FA", typeof(PhishingEmail), 300, 800,
            "Phishing never drains the SLA", "Phishing never starts",
            "A stolen password is useless without the second factor."),
        new CounterUpgrade("RAID", typeof(BrokenDisk), 400, 900,
            "Server stays up, 120 s to swap", "Broken disk never starts",
            "Data kept on several disks survives one failing disk."),
        new CounterUpgrade("Panel protection", typeof(DamagedSolarPanel), 400, 900,
            "Dust settles half as fast", "Lightning never damages a panel",
            "A coating keeps dust off; a lightning rod takes the strike."),
        new CounterUpgrade("CDN shield", typeof(SecurityAttack), 500, 1200,
            "Attack traffic halved", "DDoS never starts",
            "A CDN spreads attack traffic over many servers."),
        new CounterUpgrade("Second AC", typeof(OverheatingServer), 600, 1500,
            "Heat rises half as fast", "Overheating never starts",
            "A backup cooler keeps the room cool when one fails."),
    ];

    public int PriceOf(int level)
    {
        return level switch
        {
            1 => Level1Price,
            2 => Level2Price,
            _ => throw new ArgumentOutOfRangeException(nameof(level)),
        };
    }

    public string EffectOf(int level)
    {
        return level switch
        {
            1 => Level1Effect,
            2 => Level2Effect,
            _ => throw new ArgumentOutOfRangeException(nameof(level)),
        };
    }
}
