namespace MojaMesara.Contracts.Orders;

/// <summary>
/// An order with its lines. Visible only to its customer and to the shop it was placed with (invariant
/// owner-only-writes).
/// </summary>
public sealed record OrderDto
{
    public Guid OrderId { get; init; }

    public Guid ShopId { get; init; }

    /// <summary>The shop's name when the order was placed.</summary>
    public string ShopName { get; init; } = string.Empty;

    public IReadOnlyList<OrderLineDto> Lines { get; init; } = [];

    /// <summary>UTC instant of the pickup slot (invariant business-time); the UI shows it in Belgrade time.</summary>
    public DateTimeOffset PickupAt { get; init; }

    public string? Note { get; init; }

    public OrderStatus Status { get; init; }

    /// <summary>Sum of the line totals in RSD.</summary>
    public decimal Total { get; init; }

    /// <summary>Whether the customer may still cancel the order; decided by the server.</summary>
    public bool CanCancel { get; init; }

    /// <summary>UTC instant (invariant business-time).</summary>
    public DateTimeOffset CreatedAt { get; init; }

    /// <summary>UTC instant (invariant business-time).</summary>
    public DateTimeOffset ChangedAt { get; init; }
}
