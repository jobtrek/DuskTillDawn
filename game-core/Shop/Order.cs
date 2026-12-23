using System;

namespace DuskTillDawn.Core;

// One Server part the player bought, on its way to the Dock or waiting there in its Parcel.
public sealed class Order
{
    private readonly int _number;

    internal Order(int number, ServerPart part, TimeOnly arrivesAt)
    {
        _number = number;
        Part = part;
        ArrivesAt = arrivesAt;
    }

    public string Id => $"ORD-{_number}";
    public ServerPart Part { get; }
    public TimeOnly ArrivesAt { get; private set; }
    public bool IsOpened { get; private set; }
    public double SecondsUntilArrival { get; private set; } = Orders.DeliverySeconds;
    public OrderStatus Status => SecondsUntilArrival > 0 ? OrderStatus.OnTheWay : OrderStatus.AtDock;

    internal void Tick(double seconds)
    {
        SecondsUntilArrival = Math.Max(SecondsUntilArrival - seconds, 0);
    }

    internal void Open()
    {
        IsOpened = true;
    }

    // The supplier sends a replacement under the same order ID, in a new closed box.
    internal void SendBack(TimeOnly arrivesAt)
    {
        ArrivesAt = arrivesAt;
        SecondsUntilArrival = Orders.DeliverySeconds;
        IsOpened = false;
    }
}
