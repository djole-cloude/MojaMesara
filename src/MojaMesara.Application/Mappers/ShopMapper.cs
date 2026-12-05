using System.Linq.Expressions;
using MojaMesara.Contracts.Shops;
using MojaMesara.Domain.Aggregates.Shops;

namespace MojaMesara.Application.Mappers;

/// <summary>
/// Shop ↔ contract mapping. The projections are expressions, not extension methods: EF Core cannot look
/// inside a method call, so <c>s => s.MapToDto()</c> would load the whole entity and map it in memory.
/// The mapping is one-directional on purpose: a <see cref="Shop"/> is only ever built through its factory
/// or changed through its intent method, so there is no <c>MapToEntity()</c>; the request is mapped to
/// the domain values those methods take.
/// </summary>
internal static class ShopMapper
{
    /// <summary>Translatable projection to the public profile, for repository reads.</summary>
    internal static Expression<Func<Shop, ShopDto>> ToDtoProjection { get; } = shop => new ShopDto
    {
        ShopId = shop.Id.Value,
        Name = shop.Name,
        Street = shop.Address.Street,
        City = shop.Address.City,
        PostalCode = shop.Address.PostalCode,
        Phone = shop.Phone,
        Description = shop.Description,
        OpeningHours = shop.OpeningHours
            .Select(hours => new OpeningHoursDto
            {
                Day = hours.Day,
                IsClosed = hours.Opens == null,
                Opens = hours.Opens,
                Closes = hours.Closes,
            })
            .ToList(),
        CreatedAt = shop.CreatedAt,
        ChangedAt = shop.ChangedAt,
    };

    /// <summary>Translatable projection to a list row, for repository reads.</summary>
    internal static Expression<Func<Shop, ShopSummaryDto>> ToSummaryProjection { get; } = shop => new ShopSummaryDto
    {
        ShopId = shop.Id.Value,
        Name = shop.Name,
        Street = shop.Address.Street,
        City = shop.Address.City,
        Phone = shop.Phone,
    };

    /// <summary>Translatable projection to the owner's editable view, for repository reads.</summary>
    internal static Expression<Func<Shop, MyShopDto>> ToMyShopProjection { get; } = shop => new MyShopDto
    {
        ShopId = shop.Id.Value,
        Profile = new SaveShopRequest
        {
            Name = shop.Name,
            Street = shop.Address.Street,
            City = shop.Address.City,
            PostalCode = shop.Address.PostalCode,
            Phone = shop.Phone,
            Description = shop.Description,
            OpeningHours = shop.OpeningHours
                .Select(hours => new OpeningHoursDto
                {
                    Day = hours.Day,
                    IsClosed = hours.Opens == null,
                    Opens = hours.Opens,
                    Closes = hours.Closes,
                })
                .ToList(),
        },
        CreatedAt = shop.CreatedAt,
        ChangedAt = shop.ChangedAt,
    };

    // Declared after the projections on purpose: static initializers run in textual order.
    private static Func<Shop, MyShopDto> CompiledToMyShopDto { get; } = ToMyShopProjection.Compile();

    /// <summary>In-memory mapping of a loaded shop, the same shape as <see cref="ToMyShopProjection"/>.</summary>
    internal static MyShopDto MapToMyShopDto(this Shop shop) => CompiledToMyShopDto(shop);

    /// <summary>The address in the request. Throws <see cref="ArgumentException"/> for a missing part.</summary>
    internal static Address MapToAddress(this SaveShopRequest request) =>
        Address.Create(request.Street, request.City, request.PostalCode);

    /// <summary>
    /// The opening hours in the request. Throws <see cref="ArgumentException"/> when an open day lacks a time
    /// or closes before it opens; a missing list means every day is closed.
    /// </summary>
    internal static IReadOnlyList<DailyOpeningHours> MapToOpeningHours(this SaveShopRequest request) =>
        [.. (request.OpeningHours ?? []).Select(MapToOpeningHours)];

    private static DailyOpeningHours MapToOpeningHours(OpeningHoursDto hours)
    {
        if (hours.IsClosed)
        {
            return DailyOpeningHours.Closed(hours.Day);
        }

        if (hours.Opens is not { } opens || hours.Closes is not { } closes)
        {
            throw new ArgumentException($"On {hours.Day} both the opening and the closing time are required, or mark the day as closed.");
        }

        return DailyOpeningHours.Open(hours.Day, opens, closes);
    }
}
