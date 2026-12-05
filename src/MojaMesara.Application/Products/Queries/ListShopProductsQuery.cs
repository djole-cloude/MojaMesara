using System.Linq.Expressions;
using MojaMesara.Application.Abstractions;
using MojaMesara.Application.Mappers;
using MojaMesara.Contracts.Products;
using MojaMesara.Domain.Aggregates.Products;
using MojaMesara.Domain.Aggregates.Shops;
using CategoryDto = MojaMesara.Contracts.Products.ProductCategory;

namespace MojaMesara.Application.Products.Queries;

/// <summary>
/// Public list of one shop's products, unavailable ones included: available first, then by name. Optionally
/// only one category. NotFound for a shop that does not exist. Unpaged: a shop's range is small.
/// </summary>
public sealed record ListShopProductsQuery(Guid ShopId, CategoryDto? Category = null) : IQuery<IReadOnlyList<ProductDto>>;

internal sealed class ListShopProductsQueryHandler(
    IReadOnlyRepository<Product> productRepository,
    IReadOnlyRepository<Shop> shopRepository) : IQueryHandler<ListShopProductsQuery, IReadOnlyList<ProductDto>>
{
    public async ValueTask<ValueResult<IReadOnlyList<ProductDto>>> Handle(
        ListShopProductsQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        if (query.Category is { } given && !Enum.IsDefined(given))
        {
            return ValueResult<IReadOnlyList<ProductDto>>.Failure(Error.Validation($"Category '{given}' is not known."));
        }

        var shopId = ShopId.FromGuid(query.ShopId);
        var shopExists = await shopRepository.AnyAsync(shop => shop.Id == shopId, cancellationToken).ConfigureAwait(false);
        if (!shopExists)
        {
            return ValueResult<IReadOnlyList<ProductDto>>.Failure(Error.NotFound($"Shop '{query.ShopId}' was not found."));
        }

        Expression<Func<Product, bool>> where = product => product.ShopId == shopId;
        if (query.Category is { } category)
        {
            var domainCategory = category.MapToDomain();
            where = product => product.ShopId == shopId && product.Category == domainCategory;
        }

        var products = await productRepository.GetArrayAsync(
            where,
            ProductMapper.ToDtoProjection,
            all => all.OrderByDescending(product => product.IsAvailable).ThenBy(product => product.Name).ThenBy(product => product.Id),
            cancellationToken).ConfigureAwait(false);

        return ValueResult<IReadOnlyList<ProductDto>>.Success(products);
    }
}
