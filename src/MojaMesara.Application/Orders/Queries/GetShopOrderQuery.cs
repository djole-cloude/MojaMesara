using MojaMesara.Application.Abstractions;
using MojaMesara.Application.Mappers;
using MojaMesara.Application.Products;
using MojaMesara.Contracts.Orders;
using MojaMesara.Domain.Aggregates.Orders;
using MojaMesara.Domain.Aggregates.Shops;

namespace MojaMesara.Application.Orders.Queries;

/// <summary>
/// One order of the signed-in owner's shop, with the customer's email. The order is looked up by id and the
/// owner's own shop together in SQL, and the email only through that same order and shop; another shop's order
/// answers NotFound (invariant owner-only-writes).
/// </summary>
public sealed record GetShopOrderQuery(Guid OrderId) : IQuery<ShopOrderDto>;

internal sealed class GetShopOrderQueryHandler(
    IReadOnlyRepository<Order> orderRepository,
    IReadOnlyRepository<Shop> shopRepository,
    IShopOrderCustomerReader customerReader,
    ICurrentUser currentUser) : IQueryHandler<GetShopOrderQuery, ShopOrderDto>
{
    public async ValueTask<ValueResult<ShopOrderDto>> Handle(GetShopOrderQuery query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        if (currentUser.UserId is not { } ownerUserId)
        {
            return ValueResult<ShopOrderDto>.Failure(Error.Unauthorized("Prijavi se da bi video porudžbinu."));
        }

        var shopId = await shopRepository.FindShopIdOfOwnerAsync(ownerUserId, cancellationToken).ConfigureAwait(false);
        if (shopId is not { } ownShopId)
        {
            return ValueResult<ShopOrderDto>.Failure(Error.NotFound("Još nemaš mesaru."));
        }

        var orderId = OrderId.FromGuid(query.OrderId);
        var order = await orderRepository.FirstOrDefaultAsync(
            o => o.Id == orderId && o.ShopId == ownShopId,
            OrderMapper.ToDtoProjection,
            cancellationToken).ConfigureAwait(false);
        if (order is null)
        {
            return ValueResult<ShopOrderDto>.Failure(Error.NotFound("Porudžbina nije pronađena."));
        }

        var email = await customerReader.FindCustomerEmailAsync(orderId, ownShopId, cancellationToken).ConfigureAwait(false);

        return ValueResult<ShopOrderDto>.Success(order.ToShopOrderDto(email ?? string.Empty));
    }
}
