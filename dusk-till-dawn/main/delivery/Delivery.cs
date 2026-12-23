using System.Collections.Generic;
using System.Linq;
using DuskTillDawn.Core;
using Godot;

// Shows the Orders that are due: the Truck brings their Parcels to the Dock and drives off again.
// All positions are local to this node, which sits at the origin of the Scenery.
public partial class Delivery : Node3D
{
    private enum Trip
    {
        Away,
        Arriving,
        BackingIn,
        Unloading,
        Leaving,
    }

    private static readonly Vector2 DoorSpot = new(5f, -19f);
    private static readonly Vector2 GateSpot = new(26f, 8f);
    private const float TruckDoorDistance = 8f;
    // The door closes further away than it opens, so it never flickers for a player standing at the limit.
    private const float PlayerOpensDoorDistance = 4f;
    private const float PlayerClosesDoorDistance = 5f;
    private const float GateDistance = 20f;
    private const float GateLeafWidth = 4.4f;
    private const double GateSeconds = 1;

    // Half the Truck plus room for the player's own body.
    private const float BlockedHalfWidth = 1.75f;
    private const float BlockedLength = 4.3f;

    // The free floor behind the parked Truck. Parcels fill it row by row, then stack.
    private static readonly float[] ParcelColumns = [4.2f, 5.0f, 5.8f, 6.6f];
    private static readonly float[] ParcelRows = [-24.5f, -25.3f, -26.1f];
    private static readonly int ParcelsPerLayer = ParcelColumns.Length * ParcelRows.Length;
    private const float DockFloorHeight = 0.225f;
    private const float ParcelHeight = 0.2656f;

    [Export] public Node3D Truck { get; set; } = null!;
    [Export] public Node3D DoorOpen { get; set; } = null!;
    [Export] public Node3D DoorClosed { get; set; } = null!;
    [Export] public Node3D GateNorth { get; set; } = null!;
    [Export] public Node3D GateSouth { get; set; } = null!;
    [Export] public MeshInstance3D ParcelModel { get; set; } = null!;
    [Export] public float DriveSpeed { get; set; } = 12f;
    [Export] public float ReverseSpeed { get; set; } = 3f;
    [Export] public double UnloadSeconds { get; set; } = 2;

    private sealed class ShownParcel(Order order, MeshInstance3D model, int spot)
    {
        public Order Order => order;
        public MeshInstance3D Model => model;
        public int Spot { get; set; } = spot;
    }

    private readonly List<ShownParcel> _parcels = [];
    private Orders _orders = null!;
    private Player _player = null!;
    private Hud _hud = null!;
    private PathFollow3D _arrive = null!;
    private PathFollow3D _backIn = null!;
    private PathFollow3D _leave = null!;
    private CollisionShape3D _doorPanel = null!;
    private Trip _trip = Trip.Away;
    private double _unloadLeft;
    private bool _doorIsOpen;
    private bool _gateIsOpen;
    private Tween? _gateTween;

    public override void _Ready()
    {
        var main = (Main)GetTree().CurrentScene;
        _orders = main.State.Orders;
        _player = main.GetNode<Player>("Player");
        _hud = main.GetNode<Hud>("Hud");
        _arrive = GetNode<PathFollow3D>("Arrive/Follow");
        _backIn = GetNode<PathFollow3D>("BackIn/Follow");
        _leave = GetNode<PathFollow3D>("Leave/Follow");
        _doorPanel = GetNode<CollisionShape3D>("DoorPanel/Shape");
        SendTruckAway();
        ShowDoor(false);
    }

    // The Parcel the player would reach for: with several at the Dock, the closest one.
    public Order? NearestParcel(Vector3 globalPosition)
    {
        return _parcels.MinBy(parcel => parcel.Model.GlobalPosition.DistanceSquaredTo(globalPosition))?.Order;
    }

    // Physics step: the Truck is solid, so it moves in step with the player.
    public override void _PhysicsProcess(double delta)
    {
        RemoveCheckedParcels();

        switch (_trip)
        {
            case Trip.Away:
                if (OrdersToUnload().Any())
                {
                    StartTrip();
                }
                break;
            case Trip.Arriving:
                if (DriveTo(_arrive, 1f, DriveSpeed * (float)delta))
                {
                    _backIn.ProgressRatio = 1f;
                    _trip = Trip.BackingIn;
                }
                break;
            case Trip.BackingIn:
                if (DriveTo(_backIn, 0f, ReverseSpeed * (float)delta))
                {
                    _unloadLeft = UnloadSeconds;
                    _trip = Trip.Unloading;
                }
                break;
            case Trip.Unloading:
                _unloadLeft -= delta;
                if (_unloadLeft <= 0)
                {
                    Unload();
                    _leave.ProgressRatio = 0f;
                    _trip = Trip.Leaving;
                }
                break;
            case Trip.Leaving:
                if (DriveTo(_leave, 1f, DriveSpeed * (float)delta))
                {
                    SendTruckAway();
                }
                break;
        }

        UpdateDoor();
        UpdateGate();
    }

    private IEnumerable<Order> OrdersToUnload()
    {
        return _orders.Unchecked.Where(order => IsWaiting(order) && _parcels.All(parcel => parcel.Order != order));
    }

    private static bool IsWaiting(Order order)
    {
        return order.Status == OrderStatus.AtDock;
    }

    // An accepted Parcel is in stock and a sent back one is with the supplier: neither is at the Dock any more.
    private void RemoveCheckedParcels()
    {
        List<ShownParcel> gone = _parcels
            .Where(parcel => !IsWaiting(parcel.Order) || !_orders.Unchecked.Contains(parcel.Order))
            .ToList();
        if (gone.Count == 0)
        {
            return;
        }

        foreach (ShownParcel parcel in gone)
        {
            parcel.Model.QueueFree();
            _parcels.Remove(parcel);
        }

        DropStackedParcels();
    }

    // Lowest first, so a whole stack comes down together.
    private void DropStackedParcels()
    {
        foreach (ShownParcel parcel in _parcels.OrderBy(parcel => parcel.Spot).ToList())
        {
            while (parcel.Spot >= ParcelsPerLayer && IsFree(parcel.Spot - ParcelsPerLayer))
            {
                parcel.Spot -= ParcelsPerLayer;
            }

            parcel.Model.Position = SpotPosition(parcel.Spot);
        }
    }

    private bool IsFree(int spot)
    {
        return _parcels.All(parcel => parcel.Spot != spot);
    }

    private int FirstFreeSpot()
    {
        int spot = 0;
        while (!IsFree(spot))
        {
            spot++;
        }

        return spot;
    }

    private void StartTrip()
    {
        _arrive.ProgressRatio = 0f;
        Truck.GlobalTransform = _arrive.GlobalTransform;
        Truck.Visible = true;
        Truck.ProcessMode = ProcessModeEnum.Inherit;
        _trip = Trip.Arriving;
    }

    // Disabled, so the player cannot bump into a Truck that is not there.
    private void SendTruckAway()
    {
        Truck.Visible = false;
        Truck.ProcessMode = ProcessModeEnum.Disabled;
        _trip = Trip.Away;
    }

    // True once the Truck reached that end of the path (0 = start, 1 = end).
    private bool DriveTo(PathFollow3D follow, float end, float distance)
    {
        bool reversing = end == 0f;
        if (IsPlayerInTheWay(reversing))
        {
            return false;
        }

        follow.Progress += reversing ? -distance : distance;
        Truck.GlobalTransform = follow.GlobalTransform;
        return Mathf.IsEqualApprox(follow.ProgressRatio, end);
    }

    private bool IsPlayerInTheWay(bool reversing)
    {
        Vector3 player = Truck.ToLocal(_player.GlobalPosition);
        float ahead = reversing ? -player.Z : player.Z;
        return Mathf.Abs(player.X) < BlockedHalfWidth && ahead > 0f && ahead < BlockedLength;
    }

    // Orders that became due during the drive share the trip.
    private void Unload()
    {
        List<Order> orders = OrdersToUnload().ToList();
        foreach (Order order in orders)
        {
            int spot = FirstFreeSpot();
            var model = new MeshInstance3D { Mesh = ParcelModel.Mesh, Position = SpotPosition(spot) };
            AddChild(model);
            _parcels.Add(new ShownParcel(order, model, spot));
        }

        _hud.ShowDockToast(orders.Count);
    }

    private static Vector3 SpotPosition(int spot)
    {
        int floorSpot = spot % ParcelsPerLayer;
        return new Vector3(
            ParcelColumns[floorSpot % ParcelColumns.Length],
            DockFloorHeight + spot / ParcelsPerLayer * ParcelHeight,
            ParcelRows[floorSpot / ParcelColumns.Length]);
    }

    private void UpdateDoor()
    {
        float playerLimit = _doorIsOpen ? PlayerClosesDoorDistance : PlayerOpensDoorDistance;
        bool open = _trip is Trip.BackingIn or Trip.Unloading
            || (_trip == Trip.Leaving && GroundDistance(Truck, DoorSpot) < TruckDoorDistance)
            || GroundDistance(_player, DoorSpot) < playerLimit;
        if (open != _doorIsOpen)
        {
            ShowDoor(open);
        }
    }

    private void ShowDoor(bool open)
    {
        _doorIsOpen = open;
        DoorOpen.Visible = open;
        DoorClosed.Visible = !open;
        _doorPanel.SetDeferred(CollisionShape3D.PropertyName.Disabled, open);
    }

    private void UpdateGate()
    {
        bool open = _trip != Trip.Away && GroundDistance(Truck, GateSpot) < GateDistance;
        if (open == _gateIsOpen)
        {
            return;
        }

        _gateIsOpen = open;
        float slide = open ? GateLeafWidth : 0f;
        _gateTween?.Kill();
        _gateTween = CreateTween().SetParallel();
        _gateTween.TweenProperty(GateNorth, "position:z", -slide, GateSeconds);
        _gateTween.TweenProperty(GateSouth, "position:z", slide, GateSeconds);
    }

    private float GroundDistance(Node3D node, Vector2 spot)
    {
        Vector3 local = ToLocal(node.GlobalPosition);
        return new Vector2(local.X, local.Z).DistanceTo(spot);
    }
}
