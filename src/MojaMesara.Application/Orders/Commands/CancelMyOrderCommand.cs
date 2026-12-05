using MojaMesara.Application.Abstractions;
using MojaMesara.Application.Mappers;
using MojaMesara.Contracts.Orders;
using MojaMesara.Domain.Aggregates.Orders;

namespace MojaMesara.Application.Orders.Commands;

/// <summary>
/// The signed-in customer cancels one of their own orders. The order is looked up tracked by id and customer
/// together, so another customer's order answers NotFound (invariant owner-only-writes). Only a Placed order can
/// be cancelled by the customer; any other status is a conflict.
/// </summary>
public sealed record CancelMyOrderCommand(Guid OrderId) : ICommand<OrderDto>;

internal sealed class CancelMyOrderCommandHandler(
    IRepository<Order> orderRepository,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    TimeProvider timeProvider) : ICommandHandler<CancelMyOrderCommand, OrderDto>
{
    public async ValueTask<ValueResult<OrderDto>> Handle(CancelMyOrderCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (currentUser.UserId is not { } customerUserId)
        {
            return ValueResult<OrderDto>.Failure(Error.Unauthorized("Prijavi se da bi otkazao porudžbinu."));
        }

        // Tracked read through the write repository, filtered by id and the customer in SQL.
        var orderId = OrderId.FromGuid(command.OrderId);
        var order = await orderRepository.SingleOrDefaultAsync(
            o => o.Id == orderId && o.CustomerUserId == customerUserId,
            cancellationToken).ConfigureAwait(false);
        if (order is null)
        {
            return ValueResult<OrderDto>.Failure(Error.NotFound("Porudžbina nije pronađena."));
        }

        if (!Order.CustomerMayCancel(order.Status))
        {
            return ValueResult<OrderDto>.Failure(Error.Conflict("Porudžbinu možeš otkazati samo dok je primljena, pre nego što je mesar pripremi."));
        }

        order.CancelByCustomer(timeProvider.GetUtcNow());
        await unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return ValueResult<OrderDto>.Success(order.MapToDto().WithCustomerActions());
    }
}
