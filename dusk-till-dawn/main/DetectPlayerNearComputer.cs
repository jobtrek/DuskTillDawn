using Godot;

public partial class DetectPlayerNearComputer : MeshInstance3D
{
    [Signal] public delegate void ComputerOpenedEventHandler();

    // Assigned in _Ready(), not the constructor, so tell the compiler they won't be null.
    private InteractionPrompt _control = null!;
    private Control _control2 = null!;
    private bool _playerInRange;

    /* so if the player walks near the zone then it should display the press e to open the computer, then the user needs to clicks 'E' 
	it closes the original menu, opens the new one.

	I'll code the simple thing first, when the player leaves -> everything closes.
	 */

    public override void _Ready()
    {
        var area3D = GetNode<Area3D>("Area3D");
        _control = GetNode<InteractionPrompt>("UserHelper");
        _control2 = GetNode<Control>("Menu");

        _control.Hide();
        _control2.Hide();


        // these add the signals if the player has entered or left the zone
        area3D.BodyEntered += OnBodyEntered;
        area3D.BodyExited += OnBodyExited;

        // this verifies that there isn't an action and creates a new Action and assigns an event to said action.
        if (!InputMap.HasAction("open_menu"))
        {
            InputMap.AddAction("open_menu");
            InputMap.ActionAddEvent("open_menu", new InputEventKey { PhysicalKeycode = Key.E });
        }
    }

    // The Area3D also overlaps static bodies (floor, desk) at startup; only the player counts.
    private void OnBodyEntered(Node3D body)
    {
        if (body is not CharacterBody3D)
        {
            return;
        }
        _playerInRange = true;
        _control.Show();
    }

    private void OnBodyExited(Node3D body)
    {
        if (body is not CharacterBody3D)
        {
            return;
        }
        _playerInRange = false;
        _control.Hide();
        _control2.Hide();
    }

    // An open app sits deeper in the tree, so it takes Esc first and the desktop only closes on the next one.
    public override void _UnhandledInput(InputEvent @event)
    {
        if (UiMotion.TryConsumeClose(_control2, @event))
        {
            _control2.Hide();
            _control.Visible = _playerInRange;
        }
    }

    public override void _Process(double delta)
    {
        if (_playerInRange && Input.IsActionJustPressed("open_menu"))
        {
            _control2.Show();
            _control.Hide();
            EmitSignal(SignalName.ComputerOpened);
        }

    }
}