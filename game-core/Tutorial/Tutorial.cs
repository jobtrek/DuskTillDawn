using System;

namespace DuskTillDawn.Core;

public enum TutorialStep
{
    Intro,
    GoToComputer,
    GuidedIncident,
    PointsExplained,
    Done,
}

// The guided first night: each step waits for one player action before the next one shows.
public sealed class Tutorial
{
    public TutorialStep Step { get; private set; } = TutorialStep.Intro;
    public GuidedOverheating? Guided { get; private set; }

    public event Action<TutorialStep>? StepChanged;

    public void CloseIntro()
    {
        if (Step != TutorialStep.Intro)
        {
            return;
        }

        MoveTo(TutorialStep.GoToComputer);
    }

    public void OpenComputer(Game game, ServerRoom room)
    {
        if (Step != TutorialStep.GoToComputer)
        {
            return;
        }

        var incident = new OverheatingServer(hasTimeLimit: false);
        incident.Succeeded += _ => MoveTo(TutorialStep.PointsExplained);
        Guided = new GuidedOverheating(incident, room);
        game.Launch(incident);

        MoveTo(TutorialStep.GuidedIncident);
    }

    public void ClosePointsPopup()
    {
        if (Step != TutorialStep.PointsExplained)
        {
            return;
        }

        MoveTo(TutorialStep.Done);
    }

    private void MoveTo(TutorialStep next)
    {
        Step = next;
        StepChanged?.Invoke(Step);
    }
}
