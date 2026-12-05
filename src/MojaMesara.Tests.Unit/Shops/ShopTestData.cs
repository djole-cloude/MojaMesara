using System.Linq.Expressions;
using Microsoft.Extensions.Time.Testing;
using MojaMesara.Contracts.Shops;
using MojaMesara.Domain.Aggregates.Shops;

namespace MojaMesara.Tests.Unit.Shops;

/// <summary>Builders for shops and shop requests, plus a helper to evaluate captured repository filters.</summary>
internal static class ShopTestData
{
    internal static readonly DateTimeOffset Now = new(2026, 3, 2, 9, 30, 0, TimeSpan.Zero);

    internal static FakeTimeProvider Clock() => new(Now);

    internal static SaveShopRequest ValidRequest(string name = "Mesara Kod Mileta", string city = "Novi Sad") => new()
    {
        Name = name,
        Street = "Zmaj Jovina 12",
        City = city,
        PostalCode = "21000",
        Phone = "021 123 456",
        Description = "Domaća kobasica i suvo meso.",
        OpeningHours =
        [
            new OpeningHoursDto { Day = DayOfWeek.Monday, Opens = new TimeOnly(8, 0), Closes = new TimeOnly(16, 0) },
            new OpeningHoursDto { Day = DayOfWeek.Saturday, Opens = new TimeOnly(7, 0), Closes = new TimeOnly(13, 0) },
            new OpeningHoursDto { Day = DayOfWeek.Sunday, IsClosed = true },
        ],
    };

    internal static Shop NewShop(Guid ownerUserId, string name = "Mesara Kod Mileta", string city = "Novi Sad", DateTimeOffset? now = null) =>
        Shop.Create(
            ownerUserId,
            name,
            Address.Create("Zmaj Jovina 12", city, "21000"),
            "021 123 456",
            null,
            [DailyOpeningHours.Open(DayOfWeek.Monday, new TimeOnly(8, 0), new TimeOnly(16, 0))],
            now ?? Now);

    internal static bool Matches<T>(Expression<Func<T, bool>>? filter, T candidate) =>
        filter is null || filter.Compile()(candidate);
}
