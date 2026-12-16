using System;
using System.Collections.Generic;

namespace DuskTillDawn.Core;

public sealed record CounterUpgrade(string Name, Type Counters, int Level1Price, int Level2Price, string Lesson)
{
    public const int MaxLevel = 2;

    public static IReadOnlyList<CounterUpgrade> All { get; } =
    [
        new CounterUpgrade("2FA", typeof(PhishingEmail), 300, 800, "A stolen password is useless without the second factor."),
        new CounterUpgrade("RAID", typeof(BrokenDisk), 400, 900, "Data kept on several disks survives one failing disk."),
        new CounterUpgrade("Panel protection", typeof(DamagedSolarPanel), 400, 900, "A coating keeps dust off; a lightning rod takes the strike."),
        new CounterUpgrade("CDN shield", typeof(SecurityAttack), 500, 1200, "A CDN spreads attack traffic over many servers."),
        new CounterUpgrade("Second AC", typeof(OverheatingServer), 600, 1500, "A backup cooler keeps the room cool when one fails."),
    ];
}
