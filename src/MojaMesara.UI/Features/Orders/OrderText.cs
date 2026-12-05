using System.Globalization;
using MojaMesara.Contracts.Orders;
using MojaMesara.Contracts.Products;
using MojaMesara.UI.Features.Shops;

namespace MojaMesara.UI.Features.Orders;

/// <summary>
/// Serbian (Latin) display text for orders, and the one place the UI converts order instants to Belgrade time
/// (invariant business-time). Formatting is culture-free: WebAssembly may not ship sr-Latn culture data.
/// </summary>
internal static class OrderText
{
    internal const string BelgradeZoneId = "Europe/Belgrade";

    private static readonly NumberFormatInfo SerbianNumbers = new()
    {
        NumberDecimalSeparator = ",",
        NumberGroupSeparator = ".",
        NumberGroupSizes = [3],
    };

    private static readonly string[] MonthNames =
    [
        "januar", "februar", "mart", "april", "maj", "jun",
        "jul", "avgust", "septembar", "oktobar", "novembar", "decembar",
    ];

    /// <summary>The display zone; resolved once. Throws loudly if the runtime ships no time-zone data.</summary>
    internal static TimeZoneInfo Belgrade { get; } = TimeZoneInfo.FindSystemTimeZoneById(BelgradeZoneId);

    /// <summary>Every status, in the order the shop's filter lists them.</summary>
    internal static IReadOnlyList<OrderStatus> Statuses { get; } =
        [OrderStatus.Placed, OrderStatus.Ready, OrderStatus.PickedUp, OrderStatus.Cancelled];

    internal static DateTimeOffset ToBelgrade(DateTimeOffset instant) => TimeZoneInfo.ConvertTime(instant, Belgrade);

    internal static string StatusName(OrderStatus status) => status switch
    {
        OrderStatus.Placed => "Primljena",
        OrderStatus.Ready => "Spremna",
        OrderStatus.PickedUp => "Preuzeta",
        _ => "Otkazana",
    };

    /// <summary>Plural label for the shop's status filter.</summary>
    internal static string StatusFilterName(OrderStatus status) => status switch
    {
        OrderStatus.Placed => "Primljene",
        OrderStatus.Ready => "Spremne",
        OrderStatus.PickedUp => "Preuzete",
        _ => "Otkazane",
    };

    /// <summary>The button text for moving an order to <paramref name="status"/>.</summary>
    internal static string ActionName(OrderStatus status) => status switch
    {
        OrderStatus.Ready => "Označi kao spremnu",
        OrderStatus.PickedUp => "Označi kao preuzetu",
        OrderStatus.Cancelled => "Otkaži porudžbinu",
        _ => StatusName(status),
    };

    /// <summary>A symbol shown next to the status text, so color is never the only signal.</summary>
    internal static string StatusIcon(OrderStatus status) => status switch
    {
        OrderStatus.Placed => "●",
        OrderStatus.Ready => "✓",
        OrderStatus.PickedUp => "✔",
        _ => "✕",
    };

    internal static string StatusClass(OrderStatus status) => status switch
    {
        OrderStatus.Placed => "status-badge status-placed",
        OrderStatus.Ready => "status-badge status-ready",
        OrderStatus.PickedUp => "status-badge status-picked-up",
        _ => "status-badge status-cancelled",
    };

    /// <summary>"1,5 kg", "3 kom.", "2 × 100 g".</summary>
    internal static string Quantity(decimal quantity, ProductUnit unit) => unit switch
    {
        ProductUnit.Kilogram => quantity.ToString("0.0", SerbianNumbers) + " kg",
        ProductUnit.Piece => quantity.ToString("0", SerbianNumbers) + " kom.",
        _ => quantity.ToString("0", SerbianNumbers) + " × 100 g",
    };

    /// <summary>"Utorak, 3. mart u 12:00" in Belgrade time.</summary>
    internal static string Pickup(DateTimeOffset instant)
    {
        var local = ToBelgrade(instant);
        return $"{Day(DateOnly.FromDateTime(local.DateTime))} u {local.ToString("HH:mm", CultureInfo.InvariantCulture)}";
    }

    /// <summary>"Utorak, 3. mart".</summary>
    internal static string Day(DateOnly date) =>
        $"{ShopText.DayName(date.DayOfWeek)}, {date.Day.ToString(CultureInfo.InvariantCulture)}. {MonthNames[date.Month - 1]}";

    /// <summary>"1 proizvod", "2 proizvoda", "21 proizvod": Serbian uses "proizvoda" for every count but those ending in 1.</summary>
    internal static string ProductCount(int count)
    {
        var word = count % 10 == 1 && count % 100 != 11 ? "proizvod" : "proizvoda";
        return $"{count.ToString(CultureInfo.InvariantCulture)} {word}";
    }
}
