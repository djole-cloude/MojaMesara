using MojaMesara.Application.Abstractions;
using MojaMesara.Application.Mappers;
using MojaMesara.Contracts.Orders;
using MojaMesara.Domain.Aggregates.Orders;

namespace MojaMesara.Application.Orders.Queries;

/// <summary>
/// One of the signed-in customer's own orders. Looked up by id and customer together in SQL; another
/// customer's order answers NotFound, the same as a missing one (invariant owner-only-writes).
/// </summary>
public sealed record GetMyOrderQuery(Guid OrderId) : IQuery<OrderDto>;

internal sealed class GetMyOrderQueryHandler(
    IReadOnlyRepository<Order> orderRepository,
    ICurrentUser currentUser) : IQueryHandler<GetMyOrderQuery, OrderDto>
{
    public async ValueTask<ValueResult<OrderDto>> Handle(GetMyOrderQuery query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        if (currentUser.UserId is not { } customerUserId)
        {
            return ValueResult<OrderDto>.Failure(Error.Unauthorized("Prijavi se da bi video svoju porudžbinu."));
        }

        var orderId = OrderId.FromGuid(query.OrderId);
        var order = await orderRepository.FirstOrDefaultAsync(
            o => o.Id == orderId && o.CustomerUserId == customerUserId,
            OrderMapper.ToDtoProjection,
            cancellationToken).ConfigureAwait(false);

        return order is null
            ? ValueResult<OrderDto>.Failure(Error.NotFound("Porudžbina nije pronađena."))
            : ValueResult<OrderDto>.Success(order.WithCustomerActions());
    }
}
