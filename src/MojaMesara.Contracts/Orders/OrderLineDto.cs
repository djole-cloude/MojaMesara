using MojaMesara.Contracts.Products;

namespace MojaMesara.Contracts.Orders;

/// <summary>One line of an order, as copied from the product when the order was placed.</summary>
public sealed record OrderLineDto
{
    public Guid ProductId { get; init; }

    public string ProductName { get; init; } = string.Empty;

    public ProductUnit Unit { get; init; }

    /// <summary>Price in RSD per <see cref="Unit"/> at the time of ordering.</summary>
    public decimal UnitPrice { get; init; }

    public decimal Quantity { get; init; }

    /// <summary>Unit price × quantity, rounded half away from zero to two decimals.</summary>
    public decimal LineTotal { get; init; }
}
