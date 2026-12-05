using ForEach.Conduit.Dispatching;
using Microsoft.AspNetCore.Mvc;
using MojaMesara.Api.Results;
using MojaMesara.Application.Products.Commands;

namespace MojaMesara.Api.Endpoints.Products.Handlers;

internal static class DeleteMyProductRouteHandler
{
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [EndpointSummary("Deletes one of the signed-in shop owner's products.")]
    internal static async Task<IResult> HandleAsync(
        Guid productId,
        ICommandDispatcher dispatcher,
        CancellationToken cancellationToken)
    {
        var result = await dispatcher.Send(new DeleteMyProductCommand(productId), cancellationToken);
        return result.ToHttpResult();
    }
}
