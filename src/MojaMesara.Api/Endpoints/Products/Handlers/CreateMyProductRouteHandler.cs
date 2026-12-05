using ForEach.Conduit.Dispatching;
using Microsoft.AspNetCore.Mvc;
using MojaMesara.Api.Results;
using MojaMesara.Application.Products.Commands;
using MojaMesara.Contracts.Products;

namespace MojaMesara.Api.Endpoints.Products.Handlers;

internal static class CreateMyProductRouteHandler
{
    [ProducesResponseType<MyProductDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [EndpointSummary("Adds a product to the signed-in shop owner's shop.")]
    internal static async Task<IResult> HandleAsync(
        [FromBody] SaveProductRequest request,
        ICommandDispatcher dispatcher,
        CancellationToken cancellationToken)
    {
        var result = await dispatcher.Send(new CreateMyProductCommand(request), cancellationToken);
        return result.ToHttpResult();
    }
}
