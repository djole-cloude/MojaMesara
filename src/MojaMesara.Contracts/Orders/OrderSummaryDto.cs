namespace MojaMesara.Contracts.Orders;

/// <summary>A row of an order list, for the customer's and for the shop's list alike.</summary>
public sealed record OrderSummaryDto
{
    public Guid OrderId { get; init; }

    public Guid ShopId { get; init; }

    public string ShopName { get; init; } = string.Empty;

    /// <summary>UTC instant of the pickup slot (invariant business-time).</summary>
    public DateTimeOffset PickupAt { get; init; }

    public OrderStatus Status { get; init; }

    public decimal Total { get; init; }

    public int LineCount { get; init; }

    /// <summary>UTC instant (invariant business-time).</summary>
    public DateTimeOffset CreatedAt { get; init; }
}
