using ForEach.Conduit.Dispatching;
using Microsoft.AspNetCore.Mvc;
using MojaMesara.Api.Results;
using MojaMesara.Application.Products.Queries;
using MojaMesara.Contracts.Products;

namespace MojaMesara.Api.Endpoints.Products.Handlers;

internal static class GetProductByIdRouteHandler
{
    [ProducesResponseType<ProductDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [EndpointSummary("Retrieves a product by its identifier.")]
    internal static async Task<IResult> HandleAsync(
        Guid productId,
        IQueryDispatcher dispatcher,
        CancellationToken cancellationToken)
    {
        var result = await dispatcher.Query(new GetProductByIdQuery(productId), cancellationToken);
        return result.ToHttpResult();
    }
}
