using DuskTillDawn.Core;
using Godot;

public partial class PointsPopupController : Node
{
    // A bit longer than the Dashboard's points pop, so the player sees the points rise before the popup covers them.
    [Export] public float ShowDelay = 0.4f;

    private PointsPopupApp _app = null!;
    private Tutorial _tutorial = null!;

    public override void _Ready()
    {
        _app = GetParent<PointsPopupApp>();
        _tutorial = ((Main)GetTree().CurrentScene).State.Tutorial;

        _app.OkPressed += _tutorial.ClosePointsPopup;
        _tutorial.StepChanged += OnStepChanged;
        OnStepChanged(_tutorial.Step);
    }

    public override void _ExitTree()
    {
        _app.OkPressed -= _tutorial.ClosePointsPopup;
        _tutorial.StepChanged -= OnStepChanged;
    }

    private void OnStepChanged(TutorialStep step)
    {
        if (step != TutorialStep.PointsExplained)
        {
            _app.Visible = false;
            return;
        }

        GetTree().CreateTimer(ShowDelay).Timeout += ShowIfStillExplaining;
    }

    private void ShowIfStillExplaining()
    {
        _app.Visible = _tutorial.Step == TutorialStep.PointsExplained;
    }
}
