namespace DuskTillDawn.Core;

// A fault in the basement power equipment. Left alone it starts a Fire (see ElectricalFaultRisk).
public sealed class ElectricalFault() : Incident(IncidentCatalog.Get(nameof(ElectricalFault)))
{
    public override WarningText Warning => WarningFromData();

    protected override bool IsRightAction(PlayerAction action)
    {
        return action == PlayerAction.ResetPowerBreaker;
    }
}
