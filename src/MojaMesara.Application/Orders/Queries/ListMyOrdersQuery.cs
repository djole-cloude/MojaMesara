using MojaMesara.Application.Abstractions;
using MojaMesara.Application.Mappers;
using MojaMesara.Contracts.Orders;
using MojaMesara.Domain.Aggregates.Orders;

namespace MojaMesara.Application.Orders.Queries;

/// <summary>
/// The signed-in customer's own orders, newest pickup first. Filtered by the current user in SQL, so no other
/// customer's order can appear (invariant owner-only-writes). Unpaged: a customer has few orders for now.
/// </summary>
public sealed record ListMyOrdersQuery : IQuery<IReadOnlyList<OrderSummaryDto>>;

internal sealed class ListMyOrdersQueryHandler(
    IReadOnlyRepository<Order> orderRepository,
    ICurrentUser currentUser) : IQueryHandler<ListMyOrdersQuery, IReadOnlyList<OrderSummaryDto>>
{
    public async ValueTask<ValueResult<IReadOnlyList<OrderSummaryDto>>> Handle(
        ListMyOrdersQuery query,
        CancellationToken cancellationToken = default)
    {
        if (currentUser.UserId is not { } customerUserId)
        {
            return ValueResult<IReadOnlyList<OrderSummaryDto>>.Failure(Error.Unauthorized("Prijavi se da bi video svoje porudžbine."));
        }

        var orders = await orderRepository.GetArrayAsync(
            order => order.CustomerUserId == customerUserId,
            OrderMapper.ToSummaryProjection,
            all => all.OrderByDescending(order => order.PickupAt).ThenByDescending(order => order.Id),
            cancellationToken).ConfigureAwait(false);

        return ValueResult<IReadOnlyList<OrderSummaryDto>>.Success(orders);
    }
}
