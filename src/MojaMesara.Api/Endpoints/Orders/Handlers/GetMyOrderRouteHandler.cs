using ForEach.Conduit.Dispatching;
using Microsoft.AspNetCore.Mvc;
using MojaMesara.Api.Results;
using MojaMesara.Application.Orders.Queries;
using MojaMesara.Contracts.Orders;

namespace MojaMesara.Api.Endpoints.Orders.Handlers;

internal static class GetMyOrderRouteHandler
{
    [ProducesResponseType<OrderDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [EndpointSummary("Retrieves one of the signed-in customer's orders.")]
    internal static async Task<IResult> HandleAsync(
        Guid orderId,
        IQueryDispatcher dispatcher,
        CancellationToken cancellationToken)
    {
        var result = await dispatcher.Query(new GetMyOrderQuery(orderId), cancellationToken);
        return result.ToHttpResult();
    }
}
