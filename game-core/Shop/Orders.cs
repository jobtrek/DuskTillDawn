using System;
using System.Collections.Generic;
using System.Linq;

namespace DuskTillDawn.Core;

// The Orders of the Run whose Parcel the player has not checked yet. A new night never cancels them.
public sealed class Orders
{
    // Every Server part costs the same, and one Order holds one part.
    public const int Price = 100;
    public const int DeliveryInGameHours = 2;
    public const double DeliverySeconds = DeliveryInGameHours * GameClock.RealSecondsPerInGameHour;
    private const int FirstNumber = 1001;

    private readonly List<Order> _unchecked = [];
    // Never goes back during the Run, so two Orders never share an order ID.
    private int _nextNumber = FirstNumber;

    public IReadOnlyList<Order> Unchecked => _unchecked;

    public static string NameOf(ServerPart part)
    {
        return part switch
        {
            ServerPart.Cpu => "CPU",
            ServerPart.Ram => "RAM stick",
            ServerPart.Fan => "Fan",
            ServerPart.Drive => "Drive",
            _ => throw new ArgumentOutOfRangeException(nameof(part), part, "Unknown Server part."),
        };
    }

    public int CountOf(ServerPart part)
    {
        return _unchecked.Count(order => order.Part == part);
    }

    internal bool Contains(string orderId)
    {
        return _unchecked.Any(order => order.Id == orderId);
    }

    internal Order Place(ServerPart part, TimeOnly now)
    {
        var order = new Order(_nextNumber++, part, now.AddHours(DeliveryInGameHours));
        _unchecked.Add(order);
        return order;
    }

    internal bool IsAtDock(Order order)
    {
        return order.Status == OrderStatus.AtDock && _unchecked.Contains(order);
    }

    internal void Accept(Order order)
    {
        _unchecked.Remove(order);
    }

    // The Order stays unchecked: its replacement still has to be checked when it arrives.
    internal void SendBack(Order order, TimeOnly now)
    {
        order.SendBack(now.AddHours(DeliveryInGameHours));
    }

    internal void Tick(double seconds)
    {
        foreach (Order order in _unchecked)
        {
            order.Tick(seconds);
        }
    }
}
