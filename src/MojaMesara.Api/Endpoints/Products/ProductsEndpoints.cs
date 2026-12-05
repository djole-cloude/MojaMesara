using Microsoft.AspNetCore.Authorization;
using MojaMesara.Api.Endpoints.Products.Handlers;
using MojaMesara.Contracts.Account;

namespace MojaMesara.Api.Endpoints.Products;

/// <summary>
/// Product offers. Reads are public (invariant owner-only-writes: product offers are public to read); the
/// owner's own products under <c>/shops/mine/products</c> need the ShopOwner role, and handlers resolve the
/// shop from the current user only. Patterns are spelled out in full: the routes span two path roots, and an
/// empty group-root pattern would gain a trailing slash.
/// </summary>
internal static class ProductsEndpoints
{
    private const string MyProducts = "/shops/mine/products";

    internal static void MapProductsEndpoints(this IEndpointRouteBuilder app)
    {
        var routes = app.MapGroup(string.Empty).WithTags("Products");

        routes.MapGet("/shops/{shopId:guid}/products", ListShopProductsRouteHandler.HandleAsync).AllowAnonymous();
        routes.MapGet("/products/{productId:guid}", GetProductByIdRouteHandler.HandleAsync).AllowAnonymous();

        MapOwnerRoutes(routes);
    }

    private static void MapOwnerRoutes(RouteGroupBuilder routes)
    {
        var shopOwner = new AuthorizeAttribute { Roles = AuthRoles.ShopOwner };

        routes.MapGet(MyProducts, ListMyProductsRouteHandler.HandleAsync).RequireAuthorization(shopOwner);
        routes.MapPost(MyProducts, CreateMyProductRouteHandler.HandleAsync).RequireAuthorization(shopOwner);
        routes.MapPut(MyProducts + "/{productId:guid}", UpdateMyProductRouteHandler.HandleAsync).RequireAuthorization(shopOwner);
        routes.MapDelete(MyProducts + "/{productId:guid}", DeleteMyProductRouteHandler.HandleAsync).RequireAuthorization(shopOwner);
        routes.MapPut(MyProducts + "/{productId:guid}/availability", SetMyProductAvailabilityRouteHandler.HandleAsync)
            .RequireAuthorization(shopOwner);
    }
}
