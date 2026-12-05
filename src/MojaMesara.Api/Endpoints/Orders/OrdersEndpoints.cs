using Microsoft.AspNetCore.Authorization;
using MojaMesara.Api.Endpoints.Orders.Handlers;
using MojaMesara.Contracts.Account;

namespace MojaMesara.Api.Endpoints.Orders;

/// <summary>
/// Orders. Nothing is anonymous: a customer's own orders live under <c>/orders/mine</c> (Customer role) and a
/// shop's orders under <c>/shops/mine/orders</c> (ShopOwner role); handlers resolve the customer or the shop
/// from the current user only (invariant owner-only-writes). Patterns are spelled out in full because the
/// routes span two path roots.
/// </summary>
internal static class OrdersEndpoints
{
    private const string MyOrders = "/orders/mine";
    private const string ShopOrders = "/shops/mine/orders";

    internal static void MapOrdersEndpoints(this IEndpointRouteBuilder app)
    {
        var routes = app.MapGroup(string.Empty).WithTags("Orders");

        MapCustomerRoutes(routes);
        MapShopRoutes(routes);
    }

    private static void MapCustomerRoutes(RouteGroupBuilder routes)
    {
        var customer = new AuthorizeAttribute { Roles = AuthRoles.Customer };

        routes.MapPost(MyOrders, PlaceOrderRouteHandler.HandleAsync).RequireAuthorization(customer);
        routes.MapGet(MyOrders, ListMyOrdersRouteHandler.HandleAsync).RequireAuthorization(customer);
        routes.MapGet(MyOrders + "/{orderId:guid}", GetMyOrderRouteHandler.HandleAsync).RequireAuthorization(customer);
        routes.MapPost(MyOrders + "/{orderId:guid}/cancel", CancelMyOrderRouteHandler.HandleAsync).RequireAuthorization(customer);
    }

    private static void MapShopRoutes(RouteGroupBuilder routes)
    {
        var shopOwner = new AuthorizeAttribute { Roles = AuthRoles.ShopOwner };

        routes.MapGet(ShopOrders, ListShopOrdersRouteHandler.HandleAsync).RequireAuthorization(shopOwner);
        routes.MapGet(ShopOrders + "/{orderId:guid}", GetShopOrderRouteHandler.HandleAsync).RequireAuthorization(shopOwner);
        routes.MapPut(ShopOrders + "/{orderId:guid}/status", ChangeShopOrderStatusRouteHandler.HandleAsync).RequireAuthorization(shopOwner);
    }
}
