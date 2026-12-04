using DuskTillDawn.Core;
using Godot;

public partial class ComputerMarkerController : Node
{
    private const string ComputerPath = "Company/Desk/MeshInstance3D";
    private const string MenuPath = "Company/Desk/MeshInstance3D/Menu/ComputerMenu";
    private const string MonitoringIconPath = "Map/Screen/Icons/MonitoringApp/Button";
    private const string RackPath = "DiskRepairSpot";
    private const string RackChoicePath = "RackChoice";
    private const string RackButtonsPath = "Root/Panel/Content/Actions/";
    private const string CameraPath = "Player/Camera3D";

    private ComputerMarkerApp _app = null!;
    private Main _main = null!;
    private Tutorial _tutorial = null!;
    private DetectPlayerNearComputer _computer = null!;
    private Control _menu = null!;
    private Control _monitoringIcon = null!;
    private Node3D _rack = null!;
    private RackChoice _rackChoice = null!;
    private Control _restartCooling = null!;
    private Control _rebootServers = null!;

    public override void _Ready()
    {
        _app = GetParent<ComputerMarkerApp>();
        _main = (Main)GetTree().CurrentScene;
        _tutorial = _main.State.Tutorial;
        _computer = _main.GetNode<DetectPlayerNearComputer>(ComputerPath);
        _menu = _main.GetNode<Control>(MenuPath);
        _monitoringIcon = _menu.GetNode<Control>(MonitoringIconPath);
        _rack = _main.GetNode<Node3D>(RackPath);
        _rackChoice = _rack.GetNode<RackChoice>(RackChoicePath);
        _restartCooling = _rackChoice.GetNode<Control>(RackButtonsPath + "RestartCooling");
        _rebootServers = _rackChoice.GetNode<Control>(RackButtonsPath + "RebootServers");

        _app.Track(_main.GetNode<Camera3D>(CameraPath));
        _computer.ComputerOpened += OnComputerOpened;
        Refresh();
    }

    public override void _ExitTree()
    {
        _computer.ComputerOpened -= OnComputerOpened;
    }

    // The guided Overheating step comes from the Incident and the room, which change every frame.
    public override void _Process(double delta)
    {
        Refresh();
    }

    private void OnComputerOpened()
    {
        _tutorial.OpenComputer(_main.Game, _main.State.ServerRoom);
    }

    private void Refresh()
    {
        _app.Visible = true;
        switch (NextPlace())
        {
            case Node3D place:
                _app.PointAt(place, PlaceLabel());
                break;
            case Control button:
                _app.PointAt(button, ButtonLabel());
                break;
            default:
                _app.Visible = false;
                break;
        }
    }

    // Inside the computer or the rack popup the arrow points at the button to press; outside, at where to walk.
    // No arrow while the room cools down: the player only has to wait.
    private Node? NextPlace()
    {
        if (_tutorial.Step == TutorialStep.GoToComputer)
        {
            return _computer;
        }

        if (_tutorial.Step != TutorialStep.GuidedIncident || _tutorial.Guided == null)
        {
            return null;
        }

        return _tutorial.Guided.Step switch
        {
            GuidedStep.CheckMonitoring => _menu.IsVisibleInTree() ? _monitoringIcon : _computer,
            GuidedStep.RestartCooling => _rackChoice.Visible ? _restartCooling : _rack,
            GuidedStep.RebootServers => _rackChoice.Visible ? _rebootServers : _rack,
            _ => null,
        };
    }

    private string PlaceLabel()
    {
        return _tutorial.Step == TutorialStep.GoToComputer || _tutorial.Guided?.Step == GuidedStep.CheckMonitoring
            ? "Computer"
            : "Servers";
    }

    private string ButtonLabel()
    {
        return _tutorial.Guided?.Step == GuidedStep.CheckMonitoring ? "Monitoring" : "";
    }
}
