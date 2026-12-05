using ForEach.Conduit.Dispatching;
using Microsoft.AspNetCore.Mvc;
using MojaMesara.Api.Results;
using MojaMesara.Application.Orders.Commands;
using MojaMesara.Contracts.Orders;

namespace MojaMesara.Api.Endpoints.Orders.Handlers;

internal static class ChangeShopOrderStatusRouteHandler
{
    [ProducesResponseType<ShopOrderDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [EndpointSummary("Moves one order of the signed-in shop owner's shop to the next status.")]
    internal static async Task<IResult> HandleAsync(
        Guid orderId,
        [FromBody] ChangeOrderStatusRequest request,
        ICommandDispatcher dispatcher,
        CancellationToken cancellationToken)
    {
        var result = await dispatcher.Send(new ChangeShopOrderStatusCommand(orderId, request), cancellationToken);
        return result.ToHttpResult();
    }
}
