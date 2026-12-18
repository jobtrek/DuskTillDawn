using Godot;

public partial class DetectPlayerNearComputer : InteractionSpot
{
    [Signal] public delegate void ComputerOpenedEventHandler();

    private Control _menu = null!;

    protected override string? ZonePath => "Area3D";
    protected override string PromptPath => "UserHelper";

    public override void _Ready()
    {
        base._Ready();
        _menu = GetNode<Control>("Menu");

        Prompt.Hide();
        _menu.Hide();
    }

    protected override void OnPlayerEntered()
    {
        Prompt.Show();
    }

    protected override void OnPlayerExited()
    {
        Prompt.Hide();
        _menu.Hide();
    }

    // An open app sits deeper in the tree, so it takes Esc first and the desktop only closes on the next one.
    public override void _UnhandledInput(InputEvent @event)
    {
        if (UiMotion.TryConsumeClose(_menu, @event))
        {
            _menu.Hide();
            Prompt.Visible = PlayerInRange;
        }
    }

    public override void _Process(double delta)
    {
        if (PlayerInRange && Input.IsActionJustPressed(OpenMenuAction))
        {
            _menu.Show();
            Prompt.Hide();
            EmitSignal(SignalName.ComputerOpened);
        }
    }
}
