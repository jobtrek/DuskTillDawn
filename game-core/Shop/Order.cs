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
    public TimeOnly ArrivesAt { get; }
    public double SecondsUntilArrival { get; private set; } = Orders.DeliverySeconds;
    public OrderStatus Status => SecondsUntilArrival > 0 ? OrderStatus.OnTheWay : OrderStatus.AtDock;

    internal void Tick(double seconds)
    {
        SecondsUntilArrival = Math.Max(SecondsUntilArrival - seconds, 0);
    }
}
