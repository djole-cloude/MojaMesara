using ForEach.Conduit.DependencyInjection;
using Microsoft.Extensions.DependencyInjection;
using MojaMesara.Application.Products.Commands;
using MojaMesara.Application.Products.Queries;
using MojaMesara.Contracts.Products;

namespace MojaMesara.Application.Extensions;

public static partial class ServiceCollectionExtensions
{
    private static IServiceCollection AddProductsHandlers(this IServiceCollection services)
    {
        services.AddQueryHandler<ListShopProductsQuery, IReadOnlyList<ProductDto>, ListShopProductsQueryHandler>();
        services.AddQueryHandler<GetProductByIdQuery, ProductDto, GetProductByIdQueryHandler>();
        services.AddQueryHandler<ListMyProductsQuery, IReadOnlyList<MyProductDto>, ListMyProductsQueryHandler>();
        services.AddCommandHandler<CreateMyProductCommand, MyProductDto, CreateMyProductCommandHandler>();
        services.AddCommandHandler<UpdateMyProductCommand, MyProductDto, UpdateMyProductCommandHandler>();
        services.AddCommandHandler<SetMyProductAvailabilityCommand, MyProductDto, SetMyProductAvailabilityCommandHandler>();
        services.AddCommandHandler<DeleteMyProductCommand, DeleteMyProductCommandHandler>();
        return services;
    }
}
