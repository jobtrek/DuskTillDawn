using System.Collections.Generic;
using System.Linq;
using DuskTillDawn.Core;
using Godot;

// The rack in the server room. E opens the RackChoice: the player opens the rack to swap a drive or a dead server
// part by hand, restarts the AC, or reboots the servers after a heat Auto-shutdown. A wrong AC or reboot choice
// makes them Busy; a wrong move inside the Rack view never does.
public partial class DiskRepairSpot : Node3D
{
    private const string RepairAction = "repair";
    private const string RebootServers = "RebootServers";
    private const string OpenRack = "OpenRack";

    [Export] public Node3D RackOk { get; set; } = null!;
    [Export] public Node3D RackWarn { get; set; } = null!;
    [Export] public Node3D RackFailed { get; set; } = null!;
    [Export] public Node3D HealthyDisk { get; set; } = null!;
    [Export] public Node3D FailedDisk { get; set; } = null!;

    private Main _main = null!;
    private Game _game = null!;
    private ServerRoom _serverRoom = null!;
    private InteractionPrompt _prompt = null!;
    private RackChoice _choice = null!;
    private RackView _view = null!;
    private bool _playerInRange;
    private readonly List<RackNode> _nodes = [];

    public RackChoice Choice => _choice;

    public override void _Ready()
    {
        _main = (Main)GetTree().CurrentScene;
        _game = _main.Game;
        _serverRoom = _main.State.ServerRoom;
        _prompt = GetNode<InteractionPrompt>("InteractionPrompt");
        _choice = GetNode<RackChoice>("RackChoice");
        _choice.ChoicePressed += OnChoicePressed;
        _choice.CloseRequested += () => _choice.Hide();
        _view = GetNode<RackView>("RackView");
        _view.CloseRequested += () => _view.Hide();
        _view.PartSwapped += OnPartSwapped;
        _view.DiskSwapped += OnDiskSwapped;
        _view.UseDriveModels(HealthyDisk, FailedDisk);

        var zone = GetNode<Area3D>("Zone");
        zone.BodyEntered += OnBodyEntered;
        zone.BodyExited += OnBodyExited;

        if (!InputMap.HasAction(RepairAction))
        {
            InputMap.AddAction(RepairAction);
            InputMap.ActionAddEvent(RepairAction, new InputEventKey { PhysicalKeycode = Key.E });
        }

        ShowRack();
    }

    public override void _Process(double delta)
    {
        ShowRack();
        if (_view.Visible)
        {
            _view.ShowRack(Nodes(), _serverRoom.ServersServing);
        }

        // The choice and the Rack view cover the prompt's spot, so only one of them shows at a time.
        _prompt.Visible = _playerInRange && !_choice.Visible && !_view.Visible;
        if (!_prompt.Visible)
        {
            return;
        }

        PlayerProfile player = _game.Players[0];
        if (player.IsBusy)
        {
            _prompt.SetText(BusyText.For(player.BusySecondsLeft));
            return;
        }

        _prompt.SetText(_serverRoom.Status == ServerStatus.ShutDownByHeat && !_serverRoom.CanReboot
            ? $"Too hot to reboot: wait until {ServerRoom.ThrottleHeat:0} °C"
            : "Press E to use the rack");
        if (Input.IsActionJustPressed(RepairAction))
        {
            _choice.Show();
        }
    }

    private void OnChoicePressed(string action)
    {
        _choice.Hide();
        if (action == OpenRack)
        {
            _view.Show();
            _view.ShowRack(Nodes(), _serverRoom.ServersServing);
            return;
        }

        if (action == RebootServers)
        {
            _serverRoom.TryReboot();
            return;
        }

        if (!System.Enum.TryParse(action, out PlayerAction playerAction) || !System.Enum.IsDefined(playerAction))
        {
            GD.PushError($"Rack choice '{action}' is not a PlayerAction.");
            return;
        }

        _game.Repair(_game.Players[0], playerAction);
    }

    // The zone also overlaps the rack and the floor; only the player counts.
    private void OnBodyEntered(Node3D body)
    {
        if (body is CharacterBody3D)
        {
            _playerInRange = true;
        }
    }

    private void OnBodyExited(Node3D body)
    {
        if (body is CharacterBody3D)
        {
            _playerInRange = false;
            _choice.Hide();
            _view.Hide();
        }
    }

    private void OnPartSwapped(string server, int part)
    {
        Server? target = _main.State.Servers.All.FirstOrDefault(candidate => candidate.Name == server);
        if (target != null && _game.SwapPart(_game.Players[0], target, (ServerPart)part))
        {
            _view.PlayPartFixed();
        }
    }

    private void OnDiskSwapped(string server)
    {
        Server? target = _main.State.Servers.All.FirstOrDefault(candidate => candidate.Name == server);
        if (target != null && _game.SwapDisk(_game.Players[0], target))
        {
            _view.PlayPartFixed();
        }
    }

    private List<RackNode> Nodes()
    {
        _nodes.Clear();
        foreach (Server server in _main.State.Servers.All)
        {
            _nodes.Add(new RackNode(server.Name, _game.FailureIn(server)?.Part, _game.DiskFailedIn(server) != null,
                server.Status == ServerHealth.Down || !_serverRoom.ServersServing));
        }

        return _nodes;
    }

    // The rack's top light: red when a drive died or the servers are off, orange when a part or a cable failed.
    private void ShowRack()
    {
        bool failed = _game.IsRunning<BrokenDisk>() || !_serverRoom.ServersServing;
        bool warn = !failed && (_game.IsRunning<HardwareFailure>() || _game.IsRunning<UnpluggedCable>());
        RackFailed.Visible = failed;
        RackWarn.Visible = warn;
        RackOk.Visible = !failed && !warn;
    }
}
