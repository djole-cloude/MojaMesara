using ForEach.Conduit.Dispatching;
using Microsoft.AspNetCore.Mvc;
using MojaMesara.Api.Results;
using MojaMesara.Application.Products.Queries;
using MojaMesara.Contracts.Products;

namespace MojaMesara.Api.Endpoints.Products.Handlers;

internal static class ListMyProductsRouteHandler
{
    [ProducesResponseType<IReadOnlyList<MyProductDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [EndpointSummary("Lists the signed-in shop owner's products by name, unavailable ones included; 404 until the shop exists.")]
    internal static async Task<IResult> HandleAsync(
        IQueryDispatcher dispatcher,
        CancellationToken cancellationToken)
    {
        var result = await dispatcher.Query(new ListMyProductsQuery(), cancellationToken);
        return result.ToHttpResult();
    }
}
