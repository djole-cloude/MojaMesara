namespace MojaMesara.Contracts.Products;

/// <summary>
/// A product in the owner's own list. <see cref="Details"/> has the exact shape the update route takes, so the
/// edit form binds to a copy of it (<c>Details with { }</c>) and sends it back unchanged.
/// </summary>
public sealed record MyProductDto
{
    public Guid ProductId { get; init; }

    public SaveProductRequest Details { get; init; } = new();

    /// <summary>UTC instant (invariant business-time).</summary>
    public DateTimeOffset CreatedAt { get; init; }

    /// <summary>UTC instant (invariant business-time).</summary>
    public DateTimeOffset ChangedAt { get; init; }
}
