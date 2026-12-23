using System;

namespace DuskTillDawn.Core;

// One part inside one Server died (a CPU, a RAM stick or a fan). The out-of-band monitoring names the Server and
// the symptom, the player opens that Server in the Rack view and swaps the dead part for a spare.
public sealed class HardwareFailure : Incident
{
    private static readonly ServerPart[] FailingParts = [ServerPart.Cpu, ServerPart.Ram, ServerPart.Fan];

    public HardwareFailure(ServerRack rack, Random? random = null)
        : base("Hardware fault on a server", Room.Servers, points: 120, durationSeconds: 70)
    {
        random ??= new Random();
        Server = rack.PickRandom();
        Part = FailingParts[random.Next(FailingParts.Length)];
        Hit(Server);
    }

    public Server Server { get; }
    public ServerPart Part { get; }
    public override ServerPart? NeededPart => Part;

    public override WarningText Warning => new("Monitoring", $"Hardware fault on {Server.Name}", Symptom);

    // What the server's management controller would report for each dead part.
    private string Symptom => Part switch
    {
        ServerPart.Cpu => $"{Server.Name} reports machine-check errors on CPU 1. Open it in the rack and swap the CPU.",
        ServerPart.Ram => $"{Server.Name} reports uncorrectable memory errors. Open it in the rack and swap the bad RAM stick.",
        _ => $"A fan in {Server.Name} reads 0 RPM. Open it in the rack and swap the fan before it overheats.",
    };

    protected override bool IsRightAction(PlayerAction action)
    {
        return action == PlayerAction.ReplacePart;
    }
}
