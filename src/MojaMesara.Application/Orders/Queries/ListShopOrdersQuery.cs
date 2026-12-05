using System.Linq.Expressions;
using MojaMesara.Application.Abstractions;
using MojaMesara.Application.Mappers;
using MojaMesara.Application.Products;
using MojaMesara.Contracts.Orders;
using MojaMesara.Domain.Aggregates.Orders;
using MojaMesara.Domain.Aggregates.Shops;
using StatusDto = MojaMesara.Contracts.Orders.OrderStatus;

namespace MojaMesara.Application.Orders.Queries;

/// <summary>
/// The orders placed with the signed-in owner's shop, newest pickup first, optionally only one status. The
/// shop comes from the current user only (invariant owner-only-writes); NotFound until the owner has a shop.
/// Unpaged for now: a shop's open orders fit on one screen.
/// </summary>
public sealed record ListShopOrdersQuery(StatusDto? Status = null) : IQuery<IReadOnlyList<OrderSummaryDto>>;

internal sealed class ListShopOrdersQueryHandler(
    IReadOnlyRepository<Order> orderRepository,
    IReadOnlyRepository<Shop> shopRepository,
    ICurrentUser currentUser) : IQueryHandler<ListShopOrdersQuery, IReadOnlyList<OrderSummaryDto>>
{
    public async ValueTask<ValueResult<IReadOnlyList<OrderSummaryDto>>> Handle(
        ListShopOrdersQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        if (currentUser.UserId is not { } ownerUserId)
        {
            return ValueResult<IReadOnlyList<OrderSummaryDto>>.Failure(Error.Unauthorized("Prijavi se da bi video porudžbine."));
        }

        if (query.Status is { } given && !Enum.IsDefined(given))
        {
            return ValueResult<IReadOnlyList<OrderSummaryDto>>.Failure(Error.Validation($"Status '{given}' nije poznat."));
        }

        var shopId = await shopRepository.FindShopIdOfOwnerAsync(ownerUserId, cancellationToken).ConfigureAwait(false);
        if (shopId is not { } ownShopId)
        {
            return ValueResult<IReadOnlyList<OrderSummaryDto>>.Failure(Error.NotFound("Još nemaš mesaru."));
        }

        Expression<Func<Order, bool>> where = order => order.ShopId == ownShopId;
        if (query.Status is { } status)
        {
            var domainStatus = status.MapToDomain();
            where = order => order.ShopId == ownShopId && order.Status == domainStatus;
        }

        var orders = await orderRepository.GetArrayAsync(
            where,
            OrderMapper.ToSummaryProjection,
            all => all.OrderByDescending(order => order.PickupAt).ThenByDescending(order => order.Id),
            cancellationToken).ConfigureAwait(false);

        return ValueResult<IReadOnlyList<OrderSummaryDto>>.Success(orders);
    }
}
