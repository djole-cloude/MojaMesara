using ForEach.Conduit.Dispatching;
using Microsoft.AspNetCore.Mvc;
using MojaMesara.Api.Results;
using MojaMesara.Application.Products.Queries;
using MojaMesara.Contracts.Products;

namespace MojaMesara.Api.Endpoints.Products.Handlers;

internal static class ListShopProductsRouteHandler
{
    [ProducesResponseType<IReadOnlyList<ProductDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [EndpointSummary("Lists a shop's products, available first and then by name, optionally only one category.")]
    internal static async Task<IResult> HandleAsync(
        Guid shopId,
        IQueryDispatcher dispatcher,
        ProductCategory? category = null,
        CancellationToken cancellationToken = default)
    {
        var result = await dispatcher.Query(new ListShopProductsQuery(shopId, category), cancellationToken);
        return result.ToHttpResult();
    }
}
