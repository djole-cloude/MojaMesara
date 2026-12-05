using MojaMesara.Application.Abstractions;
using MojaMesara.Application.Mappers;
using MojaMesara.Contracts.Products;
using MojaMesara.Domain.Aggregates.Products;

namespace MojaMesara.Application.Products.Queries;

/// <summary>A product by id. Public: product offers are readable without signing in.</summary>
public sealed record GetProductByIdQuery(Guid ProductId) : IQuery<ProductDto>;

internal sealed class GetProductByIdQueryHandler(IReadOnlyRepository<Product> productRepository)
    : IQueryHandler<GetProductByIdQuery, ProductDto>
{
    public async ValueTask<ValueResult<ProductDto>> Handle(GetProductByIdQuery query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        var productId = ProductId.FromGuid(query.ProductId);
        var dto = await productRepository.SingleOrDefaultAsync(
            product => product.Id == productId,
            ProductMapper.ToDtoProjection,
            cancellationToken).ConfigureAwait(false);

        return dto is null
            ? ValueResult<ProductDto>.Failure(Error.NotFound($"Product '{query.ProductId}' was not found."))
            : ValueResult<ProductDto>.Success(dto);
    }
}
