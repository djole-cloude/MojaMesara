namespace MojaMesara.Contracts.Orders;

/// <summary>
/// An order as the shop it was placed with sees it. The customer's email reaches a shop only here, through its
/// own order, never through a customer list (invariant owner-only-writes).
/// </summary>
public sealed record ShopOrderDto
{
    public OrderDto Order { get; init; } = new();

    public string CustomerEmail { get; init; } = string.Empty;

    /// <summary>The statuses the shop may move the order to now, decided by the server.</summary>
    public IReadOnlyList<OrderStatus> NextStatuses { get; init; } = [];
}
