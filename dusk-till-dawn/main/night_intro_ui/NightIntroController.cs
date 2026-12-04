using DuskTillDawn.Core;
using Godot;

public partial class NightIntroController : Node
{
    private NightIntroApp _app = null!;
    private Tutorial _tutorial = null!;

    public override void _Ready()
    {
        _app = GetParent<NightIntroApp>();
        _tutorial = ((Main)GetTree().CurrentScene).State.Tutorial;

        _app.OkPressed += _tutorial.CloseIntro;
        _tutorial.StepChanged += OnStepChanged;
        OnStepChanged(_tutorial.Step);
    }

    public override void _ExitTree()
    {
        _app.OkPressed -= _tutorial.CloseIntro;
        _tutorial.StepChanged -= OnStepChanged;
    }

    private void OnStepChanged(TutorialStep step)
    {
        _app.Visible = step == TutorialStep.Intro;
    }
}
