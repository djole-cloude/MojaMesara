using ForEach.Conduit.DependencyInjection;
using Microsoft.Extensions.DependencyInjection;
using MojaMesara.Application.Orders.Commands;
using MojaMesara.Application.Orders.Queries;
using MojaMesara.Contracts.Orders;

namespace MojaMesara.Application.Extensions;

public static partial class ServiceCollectionExtensions
{
    private static IServiceCollection AddOrdersHandlers(this IServiceCollection services)
    {
        services.AddCommandHandler<PlaceOrderCommand, OrderDto, PlaceOrderCommandHandler>();
        services.AddQueryHandler<ListMyOrdersQuery, IReadOnlyList<OrderSummaryDto>, ListMyOrdersQueryHandler>();
        services.AddQueryHandler<GetMyOrderQuery, OrderDto, GetMyOrderQueryHandler>();
        services.AddCommandHandler<CancelMyOrderCommand, OrderDto, CancelMyOrderCommandHandler>();
        services.AddQueryHandler<ListShopOrdersQuery, IReadOnlyList<OrderSummaryDto>, ListShopOrdersQueryHandler>();
        services.AddQueryHandler<GetShopOrderQuery, ShopOrderDto, GetShopOrderQueryHandler>();
        services.AddCommandHandler<ChangeShopOrderStatusCommand, ShopOrderDto, ChangeShopOrderStatusCommandHandler>();
        return services;
    }
}
