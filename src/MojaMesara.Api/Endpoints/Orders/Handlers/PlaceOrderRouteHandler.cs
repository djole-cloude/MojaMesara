using ForEach.Conduit.Dispatching;
using Microsoft.AspNetCore.Mvc;
using MojaMesara.Api.Results;
using MojaMesara.Application.Orders.Commands;
using MojaMesara.Contracts.Orders;

namespace MojaMesara.Api.Endpoints.Orders.Handlers;

internal static class PlaceOrderRouteHandler
{
    [ProducesResponseType<OrderDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [EndpointSummary("Places the signed-in customer's order with one shop.")]
    internal static async Task<IResult> HandleAsync(
        [FromBody] PlaceOrderRequest request,
        ICommandDispatcher dispatcher,
        CancellationToken cancellationToken)
    {
        var result = await dispatcher.Send(new PlaceOrderCommand(request), cancellationToken);
        return result.ToHttpResult();
    }
}
