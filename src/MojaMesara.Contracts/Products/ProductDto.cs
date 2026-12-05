namespace MojaMesara.Contracts.Products;

/// <summary>A product as anyone sees it: product offers are public to read (invariant owner-only-writes).</summary>
public sealed record ProductDto
{
    public Guid ProductId { get; init; }

    public Guid ShopId { get; init; }

    public string Name { get; init; } = string.Empty;

    public ProductCategory Category { get; init; }

    public string? Description { get; init; }

    /// <summary>Price in RSD per <see cref="Unit"/>, at most two decimals.</summary>
    public decimal Price { get; init; }

    public ProductUnit Unit { get; init; }

    public bool IsAvailable { get; init; }

    /// <summary>UTC instant (invariant business-time).</summary>
    public DateTimeOffset CreatedAt { get; init; }

    /// <summary>UTC instant (invariant business-time).</summary>
    public DateTimeOffset ChangedAt { get; init; }
}
