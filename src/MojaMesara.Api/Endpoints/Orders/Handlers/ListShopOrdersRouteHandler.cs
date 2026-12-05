using ForEach.Conduit.Dispatching;
using Microsoft.AspNetCore.Mvc;
using MojaMesara.Api.Results;
using MojaMesara.Application.Orders.Queries;
using MojaMesara.Contracts.Orders;

namespace MojaMesara.Api.Endpoints.Orders.Handlers;

internal static class ListShopOrdersRouteHandler
{
    [ProducesResponseType<IReadOnlyList<OrderSummaryDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [EndpointSummary("Lists the orders of the signed-in shop owner's shop, newest pickup first, optionally only one status.")]
    internal static async Task<IResult> HandleAsync(
        IQueryDispatcher dispatcher,
        OrderStatus? status = null,
        CancellationToken cancellationToken = default)
    {
        var result = await dispatcher.Query(new ListShopOrdersQuery(status), cancellationToken);
        return result.ToHttpResult();
    }
}
