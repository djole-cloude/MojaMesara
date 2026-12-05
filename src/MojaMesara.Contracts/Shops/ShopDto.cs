namespace MojaMesara.Contracts.Shops;

/// <summary>A shop's public profile. Carries no owner data: shop profiles are public to read.</summary>
public sealed record ShopDto
{
    public Guid ShopId { get; init; }

    public string Name { get; init; } = string.Empty;

    public string Street { get; init; } = string.Empty;

    public string City { get; init; } = string.Empty;

    public string PostalCode { get; init; } = string.Empty;

    public string? Phone { get; init; }

    public string? Description { get; init; }

    /// <summary>One entry per weekday, in no particular order.</summary>
    public IReadOnlyList<OpeningHoursDto> OpeningHours { get; init; } = [];

    /// <summary>UTC instant (invariant business-time).</summary>
    public DateTimeOffset CreatedAt { get; init; }

    /// <summary>UTC instant (invariant business-time).</summary>
    public DateTimeOffset ChangedAt { get; init; }
}
