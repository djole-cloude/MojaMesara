using ForEach.Conduit;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using MojaMesara.Api.Authentication;
using MojaMesara.Api.Results;
using MojaMesara.Application.Abstractions;
using MojaMesara.Contracts.Account;

namespace MojaMesara.Api.Endpoints.Account.Handlers;

internal static class LoginRouteHandler
{
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [EndpointSummary("Signs in with email and password and issues the session cookie.")]
    internal static async Task<IResult> HandleAsync(
        [FromBody] LoginRequest request,
        IAccountService accounts,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var result = await accounts.ValidateCredentialsAsync(request, AuthenticationSetup.Scheme, cancellationToken);
        if (result.IsSuccess && result.Value is { } principal)
        {
            // Transport only: the account service decided; the API issues the cookie.
            await httpContext.SignInAsync(AuthenticationSetup.Scheme, principal);
            return ValueResult.Success().ToHttpResult();
        }

        return result.ToHttpResult();
    }
}
