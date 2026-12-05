using MojaMesara.Application.Abstractions;
using MojaMesara.Application.Mappers;
using MojaMesara.Contracts.Products;
using MojaMesara.Domain.Aggregates.Products;
using MojaMesara.Domain.Aggregates.Shops;

namespace MojaMesara.Application.Products.Queries;

/// <summary>
/// The signed-in owner's own products by name, unavailable ones included. The shop comes from the current
/// user only (invariant owner-only-writes); NotFound until the owner has created a shop.
/// </summary>
public sealed record ListMyProductsQuery : IQuery<IReadOnlyList<MyProductDto>>;

internal sealed class ListMyProductsQueryHandler(
    IReadOnlyRepository<Product> productRepository,
    IReadOnlyRepository<Shop> shopRepository,
    ICurrentUser currentUser) : IQueryHandler<ListMyProductsQuery, IReadOnlyList<MyProductDto>>
{
    public async ValueTask<ValueResult<IReadOnlyList<MyProductDto>>> Handle(
        ListMyProductsQuery query,
        CancellationToken cancellationToken = default)
    {
        if (currentUser.UserId is not { } ownerUserId)
        {
            return ValueResult<IReadOnlyList<MyProductDto>>.Failure(Error.Unauthorized("Sign in to see your products."));
        }

        var shopId = await shopRepository.FindShopIdOfOwnerAsync(ownerUserId, cancellationToken).ConfigureAwait(false);
        if (shopId is not { } ownShopId)
        {
            return ValueResult<IReadOnlyList<MyProductDto>>.Failure(Error.NotFound("You have no shop yet."));
        }

        var products = await productRepository.GetArrayAsync(
            product => product.ShopId == ownShopId,
            ProductMapper.ToMyProductProjection,
            all => all.OrderBy(product => product.Name).ThenBy(product => product.Id),
            cancellationToken).ConfigureAwait(false);

        return ValueResult<IReadOnlyList<MyProductDto>>.Success(products);
    }
}
