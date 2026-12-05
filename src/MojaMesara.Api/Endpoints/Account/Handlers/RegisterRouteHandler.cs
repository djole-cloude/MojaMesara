using Microsoft.AspNetCore.Mvc;
using MojaMesara.Api.Results;
using MojaMesara.Application.Abstractions;
using MojaMesara.Contracts.Account;

namespace MojaMesara.Api.Endpoints.Account.Handlers;

internal static class RegisterRouteHandler
{
    [ProducesResponseType<Guid>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [EndpointSummary("Registers a shop owner or a customer.")]
    internal static async Task<IResult> HandleAsync(
        [FromBody] RegisterRequest request,
        IAccountService accounts,
        CancellationToken cancellationToken)
    {
        var result = await accounts.RegisterAsync(request, cancellationToken);
        return result.ToHttpResult();
    }
}
