using MojaMesara.Api.Endpoints.Account.Handlers;

namespace MojaMesara.Api.Endpoints.Account;

/// <summary>
/// Auth transport: registration, sign-in, sign-out and "who am I". These handlers call the account
/// service directly instead of dispatching (blessed exception 1 of the minimal-APIs module).
/// </summary>
internal static class AccountEndpoints
{
    private const string RouteGroup = "/account";

    internal static void MapAccountEndpoints(this IEndpointRouteBuilder app)
    {
        var routes = app.MapGroup(RouteGroup).WithTags("Account");

        routes.MapPost("/register", RegisterRouteHandler.HandleAsync).AllowAnonymous();
        routes.MapPost("/login", LoginRouteHandler.HandleAsync).AllowAnonymous();
        routes.MapPost("/logout", LogoutRouteHandler.HandleAsync);
        routes.MapGet("/me", GetCurrentUserRouteHandler.Handle).AllowAnonymous();
    }
}
