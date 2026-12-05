using MojaMesara.Domain.Aggregates.Orders;
using MojaMesara.Domain.Aggregates.Shops;

namespace MojaMesara.Application.Abstractions;

/// <summary>
/// The customer data a shop may see, reached only through one of its own orders (invariant owner-only-writes).
/// Customer accounts live in the identity store, which the generic repository cannot join, so this query class
/// lives in the persistence project (ORM module: a query the generic repository cannot express).
/// </summary>
public interface IShopOrderCustomerReader
{
    /// <summary>
    /// The email of the customer who placed order <paramref name="orderId"/> with shop <paramref name="shopId"/>,
    /// or <c>null</c> when that shop has no such order. Order and shop are filtered together in SQL.
    /// </summary>
    Task<string?> FindCustomerEmailAsync(OrderId orderId, ShopId shopId, CancellationToken cancellationToken = default);
}
