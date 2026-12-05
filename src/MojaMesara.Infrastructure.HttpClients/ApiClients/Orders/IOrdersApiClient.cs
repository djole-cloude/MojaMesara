using MojaMesara.Contracts.Orders;
using Refit;

namespace MojaMesara.Infrastructure.HttpClients.ApiClients.Orders;

/// <summary>Mirror of the API's order routes: the customer's /v1/orders/mine and the shop's /v1/shops/mine/orders.</summary>
public interface IOrdersApiClient
{
    /// <summary>Places the signed-in customer's order with one shop.</summary>
    [Post("/v1/orders/mine")]
    Task<OrderDto> PlaceOrderAsync([Body] PlaceOrderRequest request, CancellationToken cancellationToken = default);

    /// <summary>The signed-in customer's orders, newest pickup first.</summary>
    [Get("/v1/orders/mine")]
    Task<IReadOnlyList<OrderSummaryDto>> ListMyOrdersAsync(CancellationToken cancellationToken = default);

    /// <summary>One of the signed-in customer's orders; a 404 <see cref="ApiException"/> for any other order.</summary>
    [Get("/v1/orders/mine/{orderId}")]
    Task<OrderDto> GetMyOrderAsync(Guid orderId, CancellationToken cancellationToken = default);

    /// <summary>Cancels one of the signed-in customer's orders; a 409 once the shop has prepared it.</summary>
    [Post("/v1/orders/mine/{orderId}/cancel")]
    Task<OrderDto> CancelMyOrderAsync(Guid orderId, CancellationToken cancellationToken = default);

    /// <summary>The orders of the signed-in owner's shop, optionally only one status; a 404 until the shop exists.</summary>
    [Get("/v1/shops/mine/orders")]
    Task<IReadOnlyList<OrderSummaryDto>> ListShopOrdersAsync(OrderStatus? status = null, CancellationToken cancellationToken = default);

    /// <summary>One order of the signed-in owner's shop, with the customer's email.</summary>
    [Get("/v1/shops/mine/orders/{orderId}")]
    Task<ShopOrderDto> GetShopOrderAsync(Guid orderId, CancellationToken cancellationToken = default);

    /// <summary>Moves one order of the signed-in owner's shop to the next status.</summary>
    [Put("/v1/shops/mine/orders/{orderId}/status")]
    Task<ShopOrderDto> ChangeShopOrderStatusAsync(Guid orderId, [Body] ChangeOrderStatusRequest request, CancellationToken cancellationToken = default);
}
