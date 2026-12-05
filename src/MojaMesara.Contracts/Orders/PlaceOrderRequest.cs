namespace MojaMesara.Contracts.Orders;

/// <summary>
/// Body for placing an order with one shop. It carries product ids and quantities only: names and prices come
/// from the database, and the customer is always the signed-in user (invariant owner-only-writes).
/// </summary>
public sealed record PlaceOrderRequest
{
    public Guid ShopId { get; init; }

    public IReadOnlyList<PlaceOrderLineRequest> Lines { get; init; } = [];

    /// <summary>UTC instant of the pickup slot (ISO 8601 with offset); the UI converts the Belgrade choice to UTC.</summary>
    public DateTimeOffset PickupAt { get; init; }

    public string? Note { get; init; }
}
