using DuskTillDawn.Core;
using Godot;

public partial class ComputerMarkerController : Node
{
    private const string ComputerPath = "Company/Desk/MeshInstance3D";
    private const string CameraPath = "Player/Camera3D";

    private ComputerMarkerApp _app = null!;
    private Tutorial _tutorial = null!;
    private DetectPlayerNearComputer _computer = null!;

    public override void _Ready()
    {
        _app = GetParent<ComputerMarkerApp>();
        var main = (Main)GetTree().CurrentScene;
        _tutorial = main.State.Tutorial;
        _computer = main.GetNode<DetectPlayerNearComputer>(ComputerPath);

        _app.Track(main.GetNode<Camera3D>(CameraPath), _computer);
        _computer.ComputerOpened += _tutorial.OpenComputer;
        _tutorial.StepChanged += OnStepChanged;
        OnStepChanged(_tutorial.Step);
    }

    public override void _ExitTree()
    {
        _computer.ComputerOpened -= _tutorial.OpenComputer;
        _tutorial.StepChanged -= OnStepChanged;
    }

    private void OnStepChanged(TutorialStep step)
    {
        _app.Visible = step == TutorialStep.GoToComputer;
    }
}
