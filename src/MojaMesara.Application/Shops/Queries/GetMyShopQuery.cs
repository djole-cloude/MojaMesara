using MojaMesara.Application.Abstractions;
using MojaMesara.Application.Mappers;
using MojaMesara.Contracts.Shops;
using MojaMesara.Domain.Aggregates.Shops;

namespace MojaMesara.Application.Shops.Queries;

/// <summary>The signed-in owner's shop. NotFound until the owner has created one.</summary>
public sealed record GetMyShopQuery : IQuery<ShopDto>;

internal sealed class GetMyShopQueryHandler(
    IReadOnlyRepository<Shop> shopRepository,
    ICurrentUser currentUser) : IQueryHandler<GetMyShopQuery, ShopDto>
{
    public async ValueTask<ValueResult<ShopDto>> Handle(GetMyShopQuery query, CancellationToken cancellationToken = default)
    {
        if (currentUser.UserId is not { } ownerUserId)
        {
            return ValueResult<ShopDto>.Failure(Error.Unauthorized("Sign in to see your shop."));
        }

        var dto = await shopRepository.SingleOrDefaultAsync(
            shop => shop.OwnerUserId == ownerUserId,
            ShopMapper.ToDtoProjection,
            cancellationToken).ConfigureAwait(false);

        return dto is null
            ? ValueResult<ShopDto>.Failure(Error.NotFound("You have no shop yet."))
            : ValueResult<ShopDto>.Success(dto);
    }
}
