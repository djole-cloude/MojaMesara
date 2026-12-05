using System.Linq.Expressions;
using MojaMesara.Contracts.Orders;
using MojaMesara.Contracts.Shops;
using MojaMesara.Domain.Aggregates.Orders;
using MojaMesara.Domain.Aggregates.Products;
using MojaMesara.Domain.Aggregates.Shops;
using DomainStatus = MojaMesara.Domain.Aggregates.Orders.OrderStatus;
using DomainUnit = MojaMesara.Domain.Aggregates.Products.ProductUnit;
using StatusDto = MojaMesara.Contracts.Orders.OrderStatus;
using UnitDto = MojaMesara.Contracts.Products.ProductUnit;

namespace MojaMesara.Application.Mappers;

/// <summary>
/// Order ↔ contract mapping. The projections are expressions so EF Core translates them to SQL (see
/// <see cref="ShopMapper"/>). What the caller may do next (<see cref="OrderDto.CanCancel"/>,
/// <see cref="ShopOrderDto.NextStatuses"/>) is not projected: it is the aggregate's rule, applied to the loaded
/// DTO with <see cref="WithCustomerActions"/> and <see cref="ToShopOrderDto"/>. There is no <c>MapToEntity()</c>:
/// an <see cref="Order"/> is only built through <see cref="Order.Place"/>.
/// </summary>
internal static class OrderMapper
{
    /// <summary>Translatable projection to the order with its lines in line order, for repository reads.</summary>
    internal static Expression<Func<Order, OrderDto>> ToDtoProjection { get; } = order => new OrderDto
    {
        OrderId = order.Id.Value,
        ShopId = order.ShopId.Value,
        ShopName = order.ShopName,
        Lines = order.Lines
            .OrderBy(line => line.LineNumber)
            .Select(line => new OrderLineDto
            {
                ProductId = line.ProductId.Value,
                ProductName = line.ProductName,
                Unit = (UnitDto)(int)line.Unit,
                UnitPrice = line.UnitPrice,
                Quantity = line.Quantity,
                LineTotal = line.LineTotal,
            })
            .ToList(),
        PickupAt = order.PickupAt,
        Note = order.Note,
        Status = (StatusDto)(int)order.Status,
        Total = order.Total,
        CreatedAt = order.CreatedAt,
        ChangedAt = order.ChangedAt,
    };

    /// <summary>Translatable projection to a list row, for repository reads.</summary>
    internal static Expression<Func<Order, OrderSummaryDto>> ToSummaryProjection { get; } = order => new OrderSummaryDto
    {
        OrderId = order.Id.Value,
        ShopId = order.ShopId.Value,
        ShopName = order.ShopName,
        PickupAt = order.PickupAt,
        Status = (StatusDto)(int)order.Status,
        Total = order.Total,
        LineCount = order.Lines.Count,
        CreatedAt = order.CreatedAt,
    };

    /// <summary>Translatable projection to the product data an order line copies, for the place-order read.</summary>
    internal static Expression<Func<Product, OrderableProduct>> ToOrderableProductProjection { get; } = product =>
        new OrderableProduct(product.Id, product.Name, product.Unit, product.Price, product.IsAvailable);

    // Declared after the projections on purpose: static initializers run in textual order.
    private static Func<Order, OrderDto> CompiledToDto { get; } = ToDtoProjection.Compile();

    /// <summary>In-memory mapping of a loaded order, the same shape as <see cref="ToDtoProjection"/>.</summary>
    internal static OrderDto MapToDto(this Order order) => CompiledToDto(order);

    /// <summary>The order as its customer sees it: adds whether the customer may still cancel.</summary>
    internal static OrderDto WithCustomerActions(this OrderDto order) =>
        order with { CanCancel = Order.CustomerMayCancel(order.Status.MapToDomain()) };

    /// <summary>The order as its shop sees it: the customer's email and the statuses the shop may move it to.</summary>
    internal static ShopOrderDto ToShopOrderDto(this OrderDto order, string customerEmail) => new()
    {
        Order = order with { CanCancel = false },
        CustomerEmail = customerEmail,
        NextStatuses = [.. Order.NextStatusesForShop(order.Status.MapToDomain()).Select(status => status.MapToContract())],
    };

    /// <summary>The domain status with the same number.</summary>
    internal static DomainStatus MapToDomain(this StatusDto status) => (DomainStatus)(int)status;

    /// <summary>The contract status with the same number.</summary>
    internal static StatusDto MapToContract(this DomainStatus status) => (StatusDto)(int)status;

    /// <summary>
    /// A shop's opening hours as the domain needs them for the pickup-slot rule. The hours come from the
    /// database, where an open day always has both times.
    /// </summary>
    internal static IReadOnlyList<DailyOpeningHours> MapToDomainHours(this IEnumerable<OpeningHoursDto> hours) =>
        [.. hours.Select(day => day is { IsClosed: false, Opens: { } opens, Closes: { } closes }
            ? DailyOpeningHours.Open(day.Day, opens, closes)
            : DailyOpeningHours.Closed(day.Day))];

    /// <summary>The product as the database holds it now; the order line copies these values.</summary>
    internal sealed record OrderableProduct(ProductId Id, string Name, DomainUnit Unit, decimal Price, bool IsAvailable);
}
