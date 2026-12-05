using MojaMesara.Contracts.Orders;
using MojaMesara.Contracts.Products;
using MojaMesara.Contracts.Shops;

namespace MojaMesara.Tests.Blazor.Features.Orders;

/// <summary>DTO builders for the order UI tests.</summary>
internal static class OrderUiData
{
    internal static readonly Guid ShopId = new("1c9f2c1e-5d4a-4c3b-9a2e-1f0e9d8c7b6a");
    internal static readonly Guid OrderId = new("0b8f2c1e-5d4a-4c3b-9a2e-1f0e9d8c7b6a");

    /// <summary>Monday 2026-03-02 06:00 UTC, 07:00 in Belgrade.</summary>
    internal static readonly DateTimeOffset MondayMorning = new(2026, 3, 2, 6, 0, 0, TimeSpan.Zero);

    internal static ProductDto Product(string name, decimal price, ProductUnit unit = ProductUnit.Kilogram, bool available = true, Guid? shopId = null) => new()
    {
        ProductId = Guid.NewGuid(),
        ShopId = shopId ?? ShopId,
        Name = name,
        Category = ProductCategory.Beef,
        Price = price,
        Unit = unit,
        IsAvailable = available,
    };

    /// <summary>Open Monday 08:00–16:00 and Wednesday 09:00–12:00, closed otherwise.</summary>
    internal static ShopDto Shop() => new()
    {
        ShopId = ShopId,
        Name = "Mesara Kod Mileta",
        Street = "Zmaj Jovina 12",
        City = "Novi Sad",
        PostalCode = "21000",
        OpeningHours =
        [
            new OpeningHoursDto { Day = DayOfWeek.Monday, Opens = new TimeOnly(8, 0), Closes = new TimeOnly(16, 0) },
            new OpeningHoursDto { Day = DayOfWeek.Wednesday, Opens = new TimeOnly(9, 0), Closes = new TimeOnly(12, 0) },
            new OpeningHoursDto { Day = DayOfWeek.Sunday, IsClosed = true },
        ],
    };

    internal static OrderDto Order(OrderStatus status = OrderStatus.Placed, bool canCancel = true, string? note = "Bez kostiju.") => new()
    {
        OrderId = OrderId,
        ShopId = ShopId,
        ShopName = "Mesara Kod Mileta",
        Lines =
        [
            new OrderLineDto { ProductId = Guid.NewGuid(), ProductName = "Juneći biftek", Unit = ProductUnit.Kilogram, UnitPrice = 1290.55m, Quantity = 1.5m, LineTotal = 1935.83m },
            new OrderLineDto { ProductId = Guid.NewGuid(), ProductName = "Ćevapi", Unit = ProductUnit.Piece, UnitPrice = 45m, Quantity = 10m, LineTotal = 450m },
        ],
        PickupAt = new DateTimeOffset(2026, 3, 3, 11, 0, 0, TimeSpan.Zero),
        Note = note,
        Status = status,
        Total = 2385.83m,
        CanCancel = canCancel,
    };

    internal static OrderSummaryDto Summary(OrderStatus status, decimal total, int hoursAhead = 0) => new()
    {
        OrderId = Guid.NewGuid(),
        ShopId = ShopId,
        ShopName = "Mesara Kod Mileta",
        PickupAt = new DateTimeOffset(2026, 3, 3, 11, 0, 0, TimeSpan.Zero).AddHours(hoursAhead),
        Status = status,
        Total = total,
        LineCount = 2,
    };

    internal static ShopOrderDto ShopOrder(OrderStatus status, params OrderStatus[] next) => new()
    {
        Order = Order(status, canCancel: false),
        CustomerEmail = "kupac@example.test",
        NextStatuses = next,
    };
}
