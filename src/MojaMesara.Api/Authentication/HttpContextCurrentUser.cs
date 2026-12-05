using System.Security.Claims;
using MojaMesara.Application.Abstractions;

namespace MojaMesara.Api.Authentication;

/// <summary>Reads the caller from the authenticated principal of the current request.</summary>
internal sealed class HttpContextCurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    private ClaimsPrincipal? Principal => accessor.HttpContext?.User;

    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated == true;

    public Guid? UserId => IsAuthenticated ? Principal.GetUserId() : null;

    public bool IsInRole(string role) => IsAuthenticated && Principal!.IsInRole(role);
}

internal static class ClaimsPrincipalExtensions
{
    /// <summary>The one place that knows which claim carries the user id (Identity writes NameIdentifier).</summary>
    internal static Guid? GetUserId(this ClaimsPrincipal? principal) =>
        Guid.TryParse(principal?.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;
}
