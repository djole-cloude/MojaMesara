using Microsoft.EntityFrameworkCore;
using MojaMesara.Application.Abstractions;
using MojaMesara.Domain.Aggregates.Orders;
using MojaMesara.Domain.Aggregates.Shops;

namespace MojaMesara.Infrastructure.Persistence.Queries.Orders;

/// <summary>
/// Joins an order of one shop to its customer's account and reads only the email. The order and shop filter
/// come first, so a shop never reaches a customer without an order of its own (invariant owner-only-writes).
/// </summary>
internal sealed class ShopOrderCustomerReader(MojaMesaraDbContext context) : IShopOrderCustomerReader
{
    public Task<string?> FindCustomerEmailAsync(OrderId orderId, ShopId shopId, CancellationToken cancellationToken = default) =>
        CustomerEmailQuery(context, orderId, shopId).FirstOrDefaultAsync(cancellationToken);

    /// <summary>The query itself, exposed so the translation test can read its SQL without a database.</summary>
    internal static IQueryable<string?> CustomerEmailQuery(MojaMesaraDbContext context, OrderId orderId, ShopId shopId) =>
        from order in context.Set<Order>().AsNoTracking()
        where order.Id == orderId && order.ShopId == shopId
        join user in context.Users.AsNoTracking() on order.CustomerUserId equals user.Id
        select user.Email;
}
