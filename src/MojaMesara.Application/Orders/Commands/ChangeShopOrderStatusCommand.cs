using MojaMesara.Application.Abstractions;
using MojaMesara.Application.Mappers;
using MojaMesara.Application.Products;
using MojaMesara.Contracts.Orders;
using MojaMesara.Domain.Aggregates.Orders;
using MojaMesara.Domain.Aggregates.Shops;

namespace MojaMesara.Application.Orders.Commands;

/// <summary>
/// The signed-in owner moves one of their shop's orders to the next status (Ready, PickedUp or Cancelled). The
/// order is looked up tracked by id and the owner's own shop together, so another shop's order answers NotFound
/// (invariant owner-only-writes). A step the flow does not allow is a conflict.
/// </summary>
public sealed record ChangeShopOrderStatusCommand(Guid OrderId, ChangeOrderStatusRequest Request) : ICommand<ShopOrderDto>;

internal sealed class ChangeShopOrderStatusCommandHandler(
    IRepository<Order> orderRepository,
    IReadOnlyRepository<Shop> shopRepository,
    IShopOrderCustomerReader customerReader,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    TimeProvider timeProvider) : ICommandHandler<ChangeShopOrderStatusCommand, ShopOrderDto>
{
    public async ValueTask<ValueResult<ShopOrderDto>> Handle(ChangeShopOrderStatusCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (currentUser.UserId is not { } ownerUserId)
        {
            return ValueResult<ShopOrderDto>.Failure(Error.Unauthorized("Prijavi se da bi menjao porudžbinu."));
        }

        if (command.Request is not { } request || !Enum.IsDefined(request.Status))
        {
            return ValueResult<ShopOrderDto>.Failure(Error.Validation("Novi status porudžbine nije ispravan."));
        }

        var shopId = await shopRepository.FindShopIdOfOwnerAsync(ownerUserId, cancellationToken).ConfigureAwait(false);
        if (shopId is not { } ownShopId)
        {
            return ValueResult<ShopOrderDto>.Failure(Error.NotFound("Još nemaš mesaru."));
        }

        // Tracked read through the write repository, filtered by id and the owner's shop in SQL.
        var orderId = OrderId.FromGuid(command.OrderId);
        var order = await orderRepository.SingleOrDefaultAsync(
            o => o.Id == orderId && o.ShopId == ownShopId,
            cancellationToken).ConfigureAwait(false);
        if (order is null)
        {
            return ValueResult<ShopOrderDto>.Failure(Error.NotFound("Porudžbina nije pronađena."));
        }

        var target = request.Status.MapToDomain();
        if (!order.ShopMayChangeTo(target))
        {
            return ValueResult<ShopOrderDto>.Failure(Error.Conflict("Porudžbina ne može preći u taj status iz trenutnog."));
        }

        order.ChangeStatusByShop(target, timeProvider.GetUtcNow());
        await unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        var email = await customerReader.FindCustomerEmailAsync(orderId, ownShopId, cancellationToken).ConfigureAwait(false);
        return ValueResult<ShopOrderDto>.Success(order.MapToDto().ToShopOrderDto(email ?? string.Empty));
    }
}
