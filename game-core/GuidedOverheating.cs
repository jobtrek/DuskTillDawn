namespace DuskTillDawn.Core;

public enum GuidedStep
{
    CheckMonitoring,
    RestartCooling,
    WaitForCooling,
    RebootServers,
    Done,
}

// The tutorial's Overheating server: tells where the arrow points for each step of the fix.
public sealed class GuidedOverheating
{
    private readonly OverheatingServer _overheatingServer;
    private readonly ServerRoom _room;
    private bool _monitoringChecked;

    public GuidedOverheating(OverheatingServer overheatingServer, ServerRoom room)
    {
        _overheatingServer = overheatingServer;
        _room = room;
    }

    public GuidedStep Step => _overheatingServer.State switch
    {
        ChallengeState.Succeeded => GuidedStep.Done,
        ChallengeState.Recovering => _room.CanReboot ? GuidedStep.RebootServers : GuidedStep.WaitForCooling,
        _ => _monitoringChecked ? GuidedStep.RestartCooling : GuidedStep.CheckMonitoring,
    };

    public void OpenMonitoring()
    {
        _monitoringChecked = true;
    }
}
