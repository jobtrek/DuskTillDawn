using Godot;

// The end of a run the player won: shown at 08:00 after the last night. Main decides when it shows.
public partial class RunWonPanel : CanvasLayer
{
    [Signal] public delegate void MainMenuPressedEventHandler();

    [Export] public float OpenDuration = 0.45f;
    [Export] public float RevealDuration = 0.6f;

    private Control _panel = null!;
    private BlockReveal _reveal = null!;
    private Label _nightsValue = null!;
    private Label _pointsValue = null!;
    private Tween? _openTween;

    public override void _Ready()
    {
        _panel = GetNode<Control>("%Panel");
        _reveal = GetNode<BlockReveal>("%BlockReveal");
        _nightsValue = GetNode<Label>("%NightsValue");
        _pointsValue = GetNode<Label>("%PointsValue");
        Button mainMenu = GetNode<Button>("%MainMenu");
        mainMenu.Pressed += () => EmitSignal(SignalName.MainMenuPressed);
        UiMotion.AddHover(mainMenu);

        VisibilityChanged += () =>
        {
            if (Visible)
            {
                _openTween = UiMotion.PlayLiftOpen(_panel, _reveal, _openTween, OpenDuration, RevealDuration);
            }
        };
    }

    public void ShowRun(int nights, int points)
    {
        _nightsValue.Text = nights.ToString();
        _pointsValue.Text = points.ToString();
    }
}
