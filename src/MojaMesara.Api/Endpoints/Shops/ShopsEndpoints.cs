using Microsoft.AspNetCore.Authorization;
using MojaMesara.Api.Endpoints.Shops.Handlers;
using MojaMesara.Contracts.Account;

namespace MojaMesara.Api.Endpoints.Shops;

/// <summary>
/// Shop profiles. Reads are public (invariant owner-only-writes: shop profiles are public to read); the
/// owner's own shop under <c>/mine</c> needs the ShopOwner role, and handlers resolve the owner from the
/// current user only.
/// </summary>
internal static class ShopsEndpoints
{
    private const string RouteGroup = "/shops";

    internal static void MapShopsEndpoints(this IEndpointRouteBuilder app)
    {
        var routes = app.MapGroup(RouteGroup).WithTags("Shops");

        routes.MapGet("", ListShopsRouteHandler.HandleAsync).AllowAnonymous();
        routes.MapGet("/{shopId:guid}", GetShopByIdRouteHandler.HandleAsync).AllowAnonymous();

        MapOwnerRoutes(routes);
    }

    private static void MapOwnerRoutes(RouteGroupBuilder routes)
    {
        var shopOwner = new AuthorizeAttribute { Roles = AuthRoles.ShopOwner };

        routes.MapGet("/mine", GetMyShopRouteHandler.HandleAsync).RequireAuthorization(shopOwner);
        routes.MapPost("/mine", CreateMyShopRouteHandler.HandleAsync).RequireAuthorization(shopOwner);
        routes.MapPut("/mine", UpdateMyShopRouteHandler.HandleAsync).RequireAuthorization(shopOwner);
    }
}
