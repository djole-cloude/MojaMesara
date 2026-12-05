namespace MojaMesara.Contracts.Orders;

/// <summary>One product and quantity in a <see cref="PlaceOrderRequest"/>.</summary>
public sealed record PlaceOrderLineRequest
{
    public Guid ProductId { get; init; }

    /// <summary>Kilograms in 0.1 steps, or a whole number of pieces or 100 g portions.</summary>
    public decimal Quantity { get; init; }
}
