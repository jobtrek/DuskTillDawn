using Godot;

public partial class MainMenuController : Node
{
    private const string NightScenePath = "res://main/main.tscn";

    public override void _Ready()
    {
        GetParent<MainMenuApp>().StartPressed += OnStartPressed;
    }

    private void OnStartPressed()
    {
        GetTree().ChangeSceneToFile(NightScenePath);
    }
}
