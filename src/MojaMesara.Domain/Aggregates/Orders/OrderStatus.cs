namespace MojaMesara.Domain.Aggregates.Orders;

/// <summary>
/// Where an order stands. Stored as its number, so the values never change; the contracts enum of the same
/// name carries the same numbers. Flow: Placed → Ready → PickedUp; Cancelled from Placed (customer or shop)
/// or from Ready (shop only).
/// </summary>
public enum OrderStatus
{
    Placed = 1,
    Ready = 2,
    PickedUp = 3,
    Cancelled = 4,
}
