using ForEach.Conduit.DependencyInjection;
using Microsoft.Extensions.DependencyInjection;
using MojaMesara.Application.Shops.Commands;
using MojaMesara.Application.Shops.Queries;
using MojaMesara.Contracts.Common;
using MojaMesara.Contracts.Shops;

namespace MojaMesara.Application.Extensions;

public static partial class ServiceCollectionExtensions
{
    private static IServiceCollection AddShopsHandlers(this IServiceCollection services)
    {
        services.AddQueryHandler<ListShopsQuery, PagedResult<ShopSummaryDto>, ListShopsQueryHandler>();
        services.AddQueryHandler<GetShopByIdQuery, ShopDto, GetShopByIdQueryHandler>();
        services.AddQueryHandler<GetMyShopQuery, ShopDto, GetMyShopQueryHandler>();
        services.AddCommandHandler<CreateMyShopCommand, ShopDto, CreateMyShopCommandHandler>();
        services.AddCommandHandler<UpdateMyShopCommand, ShopDto, UpdateMyShopCommandHandler>();
        return services;
    }
}
