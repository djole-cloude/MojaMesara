using MojaMesara.Application.Abstractions;
using MojaMesara.Application.Mappers;
using MojaMesara.Contracts.Shops;
using MojaMesara.Domain.Aggregates.Shops;

namespace MojaMesara.Application.Shops.Queries;

/// <summary>A shop's public profile by id. Public: shop profiles are readable without signing in.</summary>
public sealed record GetShopByIdQuery(Guid ShopId) : IQuery<ShopDto>;

internal sealed class GetShopByIdQueryHandler(IReadOnlyRepository<Shop> shopRepository)
    : IQueryHandler<GetShopByIdQuery, ShopDto>
{
    public async ValueTask<ValueResult<ShopDto>> Handle(GetShopByIdQuery query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        var shopId = ShopId.FromGuid(query.ShopId);
        var dto = await shopRepository.SingleOrDefaultAsync(
            shop => shop.Id == shopId,
            ShopMapper.ToDtoProjection,
            cancellationToken).ConfigureAwait(false);

        return dto is null
            ? ValueResult<ShopDto>.Failure(Error.NotFound($"Shop '{query.ShopId}' was not found."))
            : ValueResult<ShopDto>.Success(dto);
    }
}
