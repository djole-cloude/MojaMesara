namespace MojaMesara.Contracts.Shops;

/// <summary>
/// The signed-in owner's view of their shop. <see cref="Profile"/> has the exact shape the update route
/// takes, so the edit form binds to it directly and sends it back unchanged.
/// </summary>
public sealed record MyShopDto
{
    public Guid ShopId { get; init; }

    public SaveShopRequest Profile { get; init; } = new();

    /// <summary>UTC instant (invariant business-time).</summary>
    public DateTimeOffset CreatedAt { get; init; }

    /// <summary>UTC instant (invariant business-time).</summary>
    public DateTimeOffset ChangedAt { get; init; }
}
