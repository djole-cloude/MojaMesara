using ForEach.Conduit.Dispatching;
using Microsoft.AspNetCore.Mvc;
using MojaMesara.Api.Results;
using MojaMesara.Application.Products.Commands;
using MojaMesara.Contracts.Products;

namespace MojaMesara.Api.Endpoints.Products.Handlers;

internal static class UpdateMyProductRouteHandler
{
    [ProducesResponseType<MyProductDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [EndpointSummary("Replaces the details of one of the signed-in shop owner's products.")]
    internal static async Task<IResult> HandleAsync(
        Guid productId,
        [FromBody] SaveProductRequest request,
        ICommandDispatcher dispatcher,
        CancellationToken cancellationToken)
    {
        var result = await dispatcher.Send(new UpdateMyProductCommand(productId, request), cancellationToken);
        return result.ToHttpResult();
    }
}
