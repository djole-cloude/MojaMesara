using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using MojaMesara.Api.Authentication;
using MojaMesara.Contracts.Account;

namespace MojaMesara.Api.Endpoints.Account.Handlers;

internal static class GetCurrentUserRouteHandler
{
    /// <summary>
    /// Anonymous on purpose: the client asks this on startup, also from the login page, so a 401 here
    /// would start a login loop.
    /// </summary>
    [ProducesResponseType<CurrentUserDto>(StatusCodes.Status200OK)]
    [EndpointSummary("Returns the signed-in user, or an anonymous marker.")]
    internal static IResult Handle(ClaimsPrincipal user)
    {
        if (user.Identity?.IsAuthenticated != true || user.GetUserId() is not { } userId)
        {
            return TypedResults.Ok(CurrentUserDto.Anonymous);
        }

        var roles = user.FindAll(ClaimTypes.Role).Select(c => c.Value).ToArray();
        return TypedResults.Ok(new CurrentUserDto(true, userId, user.FindFirstValue(ClaimTypes.Email) ?? user.Identity.Name, roles));
    }
}
