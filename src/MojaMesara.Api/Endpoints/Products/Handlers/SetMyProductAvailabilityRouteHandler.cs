using ForEach.Conduit.Dispatching;
using Microsoft.AspNetCore.Mvc;
using MojaMesara.Api.Results;
using MojaMesara.Application.Products.Commands;
using MojaMesara.Contracts.Products;

namespace MojaMesara.Api.Endpoints.Products.Handlers;

internal static class SetMyProductAvailabilityRouteHandler
{
    [ProducesResponseType<MyProductDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [EndpointSummary("Marks one of the signed-in shop owner's products as in stock or out of stock.")]
    internal static async Task<IResult> HandleAsync(
        Guid productId,
        [FromBody] SetProductAvailabilityRequest request,
        ICommandDispatcher dispatcher,
        CancellationToken cancellationToken)
    {
        var result = await dispatcher.Send(new SetMyProductAvailabilityCommand(productId, request), cancellationToken);
        return result.ToHttpResult();
    }
}
