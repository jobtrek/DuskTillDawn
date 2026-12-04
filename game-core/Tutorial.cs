using System;

namespace DuskTillDawn.Core;

public enum TutorialStep
{
    Intro,
    GoToComputer,
}

// The guided first night: each step waits for one player action before the next one shows.
public sealed class Tutorial
{
    public TutorialStep Step { get; private set; } = TutorialStep.Intro;

    public event Action<TutorialStep>? StepChanged;

    public void CloseIntro()
    {
        if (Step != TutorialStep.Intro)
        {
            return;
        }

        MoveTo(TutorialStep.GoToComputer);
    }

    private void MoveTo(TutorialStep next)
    {
        Step = next;
        StepChanged?.Invoke(Step);
    }
}
