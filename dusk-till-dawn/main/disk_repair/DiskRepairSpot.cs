using System.Collections.Generic;
using System.Linq;
using DuskTillDawn.Core;
using Godot;

// The rack in the server room. E opens the RackChoice: the player opens the rack to swap a drive or a dead server
// part by hand, or reboots the servers after a heat Auto-shutdown. A wrong move inside the Rack view never makes
// them Busy.
public partial class DiskRepairSpot : InteractionSpot
{
    private const string RebootServers = "RebootServers";
    private const string OpenRack = "OpenRack";

    [Export] public Node3D RackOk { get; set; } = null!;
    [Export] public Node3D RackWarn { get; set; } = null!;
    [Export] public Node3D RackFailed { get; set; } = null!;
    [Export] public Node3D HealthyDisk { get; set; } = null!;
    [Export] public Node3D FailedDisk { get; set; } = null!;

    private ServerRoom _serverRoom = null!;
    private RackChoice _choice = null!;
    private RackView _view = null!;
    private readonly List<RackNode> _nodes = [];

    public RackChoice Choice => _choice;

    public override void _Ready()
    {
        base._Ready();
        _serverRoom = Main.State.ServerRoom;
        _choice = GetNode<RackChoice>("RackChoice");
        _choice.ChoicePressed += OnChoicePressed;
        _choice.CloseRequested += () => _choice.Hide();
        _view = GetNode<RackView>("RackView");
        _view.CloseRequested += () => _view.Hide();
        _view.PartSwapped += OnPartSwapped;
        _view.DiskSwapped += OnDiskSwapped;
        _view.UseDriveModels(HealthyDisk, FailedDisk);

        ShowRack();
    }

    public override void _Process(double delta)
    {
        ShowRack();
        if (_view.Visible)
        {
            _view.ShowRack(Nodes(), _serverRoom.ServersServing, Main.State.Spares.Counts);
        }

        // The choice and the Rack view cover the prompt's spot, so only one of them shows at a time.
        Prompt.Visible = PlayerInRange && !_choice.Visible && !_view.Visible;
        if (!Prompt.Visible)
        {
            return;
        }

        ShowUseOrBusy(_serverRoom.Status == ServerStatus.ShutDownByHeat && !_serverRoom.CanReboot
            ? $"Too hot to reboot: wait until {ServerRoom.ThrottleHeat:0} °C"
            : "Press E to use the rack");
        if (UsePressed())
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
            _view.ShowRack(Nodes(), _serverRoom.ServersServing, Main.State.Spares.Counts);
            return;
        }

        if (action == RebootServers)
        {
            _serverRoom.TryReboot();
        }
    }

    protected override void OnPlayerExited()
    {
        _choice.Hide();
        _view.Hide();
    }

    private void OnPartSwapped(string server, int part)
    {
        Server? target = Main.State.Servers.All.FirstOrDefault(candidate => candidate.Name == server);
        if (target != null && Game.SwapPart(Player, target, (ServerPart)part))
        {
            _view.PlayPartFixed();
        }
    }

    private void OnDiskSwapped(string server)
    {
        Server? target = Main.State.Servers.All.FirstOrDefault(candidate => candidate.Name == server);
        if (target != null && Game.SwapDisk(Player, target))
        {
            _view.PlayPartFixed();
        }
    }

    private List<RackNode> Nodes()
    {
        _nodes.Clear();
        foreach (Server server in Main.State.Servers.All)
        {
            _nodes.Add(new RackNode(server.Name, Game.FailureIn(server)?.Part, Game.DiskFailedIn(server) != null,
                server.Status == ServerHealth.Down || !_serverRoom.ServersServing));
        }

        return _nodes;
    }

    // The rack's top light: red when a drive died or the servers are off, orange when a part or a cable failed.
    private void ShowRack()
    {
        bool failed = Game.IsRunning<BrokenDisk>() || !_serverRoom.ServersServing;
        bool warn = !failed && (Game.IsRunning<HardwareFailure>() || Game.IsRunning<UnpluggedCable>());
        RackFailed.Visible = failed;
        RackWarn.Visible = warn;
        RackOk.Visible = !failed && !warn;
    }
}
