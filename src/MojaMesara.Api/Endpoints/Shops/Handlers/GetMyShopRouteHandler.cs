using ForEach.Conduit.Dispatching;
using Microsoft.AspNetCore.Mvc;
using MojaMesara.Api.Results;
using MojaMesara.Application.Shops.Queries;
using MojaMesara.Contracts.Shops;

namespace MojaMesara.Api.Endpoints.Shops.Handlers;

internal static class GetMyShopRouteHandler
{
    [ProducesResponseType<MyShopDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [EndpointSummary("Retrieves the signed-in shop owner's shop; 404 until one is created.")]
    internal static async Task<IResult> HandleAsync(
        IQueryDispatcher dispatcher,
        CancellationToken cancellationToken)
    {
        var result = await dispatcher.Query(new GetMyShopQuery(), cancellationToken);
        return result.ToHttpResult();
    }
}
