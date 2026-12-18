using System;

namespace DuskTillDawn.Core;

// One part inside one Server died (a CPU, a RAM stick or a fan). The out-of-band monitoring names the Server and
// the symptom, the player opens that Server in the Rack view and swaps the dead part for a spare.
public sealed class HardwareFailure : Incident
{
    public HardwareFailure(ServerRack rack, Random? random = null)
        : base(IncidentCatalog.Get(nameof(HardwareFailure)))
    {
        random ??= new Random();
        Server = rack.PickRandom();
        Part = (ServerPart)random.Next(Enum.GetValues<ServerPart>().Length);
        Hit(Server);
    }

    public Server Server { get; }
    public ServerPart Part { get; }

    public override WarningText Warning => VariantWarningFromData(Part.ToString(), ("server", Server.Name));

    protected override bool IsRightAction(PlayerAction action)
    {
        return action == PlayerAction.ReplacePart;
    }
}
