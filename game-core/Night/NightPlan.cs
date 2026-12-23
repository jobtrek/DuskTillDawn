using System;

namespace DuskTillDawn.Core;

// How hard a night is (docs/game-v1.md §9): which incidents can happen and how often a new one starts.
// Each night adds incidents and starts them faster; night 5 is the final night with all of them.
// Fake e-mails are not spawned here: they come from Phishing mails (PhishingIncidents), at most FakeEmails per night.
public sealed record NightPlan(double SpawnIntervalSeconds, int FakeEmails, Func<Incident>[] Kinds)
{
    public const int FirstNight = 1;
    public const int LastNight = 5;

    public static NightPlan For(int night, ServerRack servers)
    {
        return night switch
        {
            1 => new NightPlan(180, 1, [() => new BrokenDisk(servers), () => new SecurityAttack(servers), () => new OverheatingServer(randomCause: true)]),
            2 => new NightPlan(150, 2, [() => new BrokenDisk(servers), () => new SecurityAttack(servers), () => new OverheatingServer(randomCause: true)]),
            3 => new NightPlan(120, 2,
            [
                () => new BrokenDisk(servers), () => new SecurityAttack(servers), () => new OverheatingServer(randomCause: true), () => new UnpluggedCable(),
                () => new HardwareFailure(servers), () => new VulnerableDependency(servers),
            ]),
            4 => new NightPlan(90, 3, AllKinds(servers)),
            5 => new NightPlan(75, 3, AllKinds(servers)),
            _ => throw new ArgumentOutOfRangeException(nameof(night), night, $"Nights go from {FirstNight} to {LastNight}."),
        };
    }

    private static Func<Incident>[] AllKinds(ServerRack servers)
    {
        return
        [
            () => new BrokenDisk(servers), () => new SecurityAttack(servers),
            () => new UnpluggedCable(), () => new OverheatingServer(randomCause: true), () => new ElectricalFault(),
            () => new HardwareFailure(servers), () => new VulnerableDependency(servers),
        ];
    }
}
