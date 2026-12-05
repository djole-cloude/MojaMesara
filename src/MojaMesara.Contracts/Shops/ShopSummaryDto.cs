namespace MojaMesara.Contracts.Shops;

/// <summary>One row of the public shop list.</summary>
public sealed record ShopSummaryDto
{
    public Guid ShopId { get; init; }

    public string Name { get; init; } = string.Empty;

    public string Street { get; init; } = string.Empty;

    public string City { get; init; } = string.Empty;

    public string? Phone { get; init; }
}
