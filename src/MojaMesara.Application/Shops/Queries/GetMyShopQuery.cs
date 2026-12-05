using MojaMesara.Application.Abstractions;
using MojaMesara.Application.Mappers;
using MojaMesara.Contracts.Shops;
using MojaMesara.Domain.Aggregates.Shops;

namespace MojaMesara.Application.Shops.Queries;

/// <summary>The signed-in owner's shop. NotFound until the owner has created one.</summary>
public sealed record GetMyShopQuery : IQuery<MyShopDto>;

internal sealed class GetMyShopQueryHandler(
    IReadOnlyRepository<Shop> shopRepository,
    ICurrentUser currentUser) : IQueryHandler<GetMyShopQuery, MyShopDto>
{
    public async ValueTask<ValueResult<MyShopDto>> Handle(GetMyShopQuery query, CancellationToken cancellationToken = default)
    {
        if (currentUser.UserId is not { } ownerUserId)
        {
            return ValueResult<MyShopDto>.Failure(Error.Unauthorized("Sign in to see your shop."));
        }

        var dto = await shopRepository.SingleOrDefaultAsync(
            shop => shop.OwnerUserId == ownerUserId,
            ShopMapper.ToMyShopProjection,
            cancellationToken).ConfigureAwait(false);

        return dto is null
            ? ValueResult<MyShopDto>.Failure(Error.NotFound("You have no shop yet."))
            : ValueResult<MyShopDto>.Success(dto);
    }
}
