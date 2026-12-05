using ForEach.Conduit.Dispatching;
using Microsoft.AspNetCore.Mvc;
using MojaMesara.Api.Results;
using MojaMesara.Application.Shops.Commands;
using MojaMesara.Contracts.Shops;

namespace MojaMesara.Api.Endpoints.Shops.Handlers;

internal static class CreateMyShopRouteHandler
{
    [ProducesResponseType<MyShopDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [EndpointSummary("Creates the signed-in shop owner's shop; one shop per owner account.")]
    internal static async Task<IResult> HandleAsync(
        [FromBody] SaveShopRequest request,
        ICommandDispatcher dispatcher,
        CancellationToken cancellationToken)
    {
        var result = await dispatcher.Send(new CreateMyShopCommand(request), cancellationToken);
        return result.ToHttpResult();
    }
}
