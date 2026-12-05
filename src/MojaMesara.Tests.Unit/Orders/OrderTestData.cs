using System.Linq.Expressions;
using Microsoft.Extensions.Time.Testing;
using MojaMesara.Contracts.Orders;
using MojaMesara.Domain.Aggregates.Orders;
using MojaMesara.Domain.Aggregates.Products;
using MojaMesara.Domain.Aggregates.Shops;
using MojaMesara.Tests.Unit.Shops;
using DomainStatus = MojaMesara.Domain.Aggregates.Orders.OrderStatus;

namespace MojaMesara.Tests.Unit.Orders;

/// <summary>
/// Builders for orders and order requests. <see cref="Now"/> is Monday 2026-03-02 09:30 UTC (10:30 in Belgrade);
/// <see cref="ShopTestData.NewShop"/> opens Mondays 08:00–16:00, so <see cref="ValidPickup"/> (13:30 Belgrade
/// the same day) is a valid slot.
/// </summary>
internal static class OrderTestData
{
    internal static readonly DateTimeOffset Now = ShopTestData.Now;
    internal static readonly DateTimeOffset ValidPickup = Now.AddHours(3);
    internal static readonly Guid Customer = new("cccccccc-cccc-cccc-cccc-cccccccccccc");
    internal static readonly Guid ForeignCustomer = new("dddddddd-dddd-dddd-dddd-dddddddddddd");

    internal static FakeTimeProvider Clock() => new(Now);

    internal static IReadOnlyList<DailyOpeningHours> MondayHours() =>
        [DailyOpeningHours.Open(DayOfWeek.Monday, new TimeOnly(8, 0), new TimeOnly(16, 0))];

    internal static OrderLineDraft Draft(
        string name = "Juneći biftek",
        decimal price = 1290m,
        decimal quantity = 1.5m,
        ProductUnit unit = ProductUnit.Kilogram,
        ProductId? productId = null) =>
        new(productId ?? ProductId.FromGuid(Guid.NewGuid()), name, unit, price, quantity);

    internal static Order NewOrder(
        Guid? customer = null,
        ShopId? shopId = null,
        DomainStatus status = DomainStatus.Placed,
        IEnumerable<OrderLineDraft>? lines = null,
        string? note = null,
        DateTimeOffset? pickupAt = null)
    {
        var order = Order.Place(
            customer ?? Customer,
            shopId ?? ShopId.FromGuid(Guid.NewGuid()),
            "Mesara Kod Mileta",
            lines ?? [Draft()],
            MondayHours(),
            pickupAt ?? ValidPickup,
            note,
            Now);
        MoveTo(order, status);
        return order;
    }

    /// <summary>Walks a placed order along the allowed flow to <paramref name="status"/>.</summary>
    internal static void MoveTo(Order order, DomainStatus status)
    {
        switch (status)
        {
            case DomainStatus.Ready:
                order.ChangeStatusByShop(DomainStatus.Ready, Now);
                break;
            case DomainStatus.PickedUp:
                order.ChangeStatusByShop(DomainStatus.Ready, Now);
                order.ChangeStatusByShop(DomainStatus.PickedUp, Now);
                break;
            case DomainStatus.Cancelled:
                order.CancelByCustomer(Now);
                break;
            default:
                break;
        }
    }

    internal static PlaceOrderRequest Request(ShopId shopId, params (Guid ProductId, decimal Quantity)[] lines) => new()
    {
        ShopId = shopId.Value,
        Lines = [.. lines.Select(l => new PlaceOrderLineRequest { ProductId = l.ProductId, Quantity = l.Quantity })],
        PickupAt = ValidPickup,
        Note = "Isecite na šnicle.",
    };

    internal static bool Matches<T>(Expression<Func<T, bool>>? filter, T candidate) => ShopTestData.Matches(filter, candidate);
}
