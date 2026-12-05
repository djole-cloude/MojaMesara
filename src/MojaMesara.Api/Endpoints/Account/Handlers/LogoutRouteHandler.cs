using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using MojaMesara.Api.Authentication;

namespace MojaMesara.Api.Endpoints.Account.Handlers;

internal static class LogoutRouteHandler
{
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [EndpointSummary("Signs out and clears the session cookie.")]
    internal static async Task<IResult> HandleAsync(HttpContext httpContext, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await httpContext.SignOutAsync(AuthenticationSetup.Scheme);
        return TypedResults.NoContent();
    }
}
