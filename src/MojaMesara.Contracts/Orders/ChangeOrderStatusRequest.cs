namespace MojaMesara.Contracts.Orders;

/// <summary>Body for a shop moving one of its orders to the next status.</summary>
public sealed record ChangeOrderStatusRequest
{
    public OrderStatus Status { get; init; }
}
