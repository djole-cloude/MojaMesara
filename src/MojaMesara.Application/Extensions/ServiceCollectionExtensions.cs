using ForEach.Conduit.DependencyInjection;
using Microsoft.Extensions.DependencyInjection;

namespace MojaMesara.Application.Extensions;

public static partial class ServiceCollectionExtensions
{
    public static IServiceCollection AddApplicationLayer(this IServiceCollection services)
    {
        services.AddConduitHandlers();

        // One Add{Feature}Handlers() call per feature, each in ServiceCollectionExtensions.{Feature}.cs.
        services.AddShopsHandlers();
        services.AddProductsHandlers();
        services.AddOrdersHandlers();
        return services;
    }
}
