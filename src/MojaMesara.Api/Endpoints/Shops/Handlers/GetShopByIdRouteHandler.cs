using ForEach.Conduit.Dispatching;
using Microsoft.AspNetCore.Mvc;
using MojaMesara.Api.Results;
using MojaMesara.Application.Shops.Queries;
using MojaMesara.Contracts.Shops;

namespace MojaMesara.Api.Endpoints.Shops.Handlers;

internal static class GetShopByIdRouteHandler
{
    [ProducesResponseType<ShopDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [EndpointSummary("Retrieves a shop's public profile by its identifier.")]
    internal static async Task<IResult> HandleAsync(
        Guid shopId,
        IQueryDispatcher dispatcher,
        CancellationToken cancellationToken)
    {
        var result = await dispatcher.Query(new GetShopByIdQuery(shopId), cancellationToken);
        return result.ToHttpResult();
    }
}
