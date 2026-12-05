using ForEach.Conduit.Dispatching;
using Microsoft.AspNetCore.Mvc;
using MojaMesara.Api.Results;
using MojaMesara.Application.Orders.Commands;
using MojaMesara.Contracts.Orders;

namespace MojaMesara.Api.Endpoints.Orders.Handlers;

internal static class CancelMyOrderRouteHandler
{
    [ProducesResponseType<OrderDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [EndpointSummary("Cancels one of the signed-in customer's orders while it is still placed.")]
    internal static async Task<IResult> HandleAsync(
        Guid orderId,
        ICommandDispatcher dispatcher,
        CancellationToken cancellationToken)
    {
        var result = await dispatcher.Send(new CancelMyOrderCommand(orderId), cancellationToken);
        return result.ToHttpResult();
    }
}
