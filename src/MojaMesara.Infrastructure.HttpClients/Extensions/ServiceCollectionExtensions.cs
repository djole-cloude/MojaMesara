using Microsoft.Extensions.DependencyInjection;
using MojaMesara.Infrastructure.HttpClients.ApiClients.Account;
using MojaMesara.Infrastructure.HttpClients.ApiClients.Orders;
using MojaMesara.Infrastructure.HttpClients.ApiClients.Products;
using MojaMesara.Infrastructure.HttpClients.ApiClients.Shops;
using MojaMesara.Infrastructure.HttpClients.Serialization;
using Refit;

namespace MojaMesara.Infrastructure.HttpClients.Extensions;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers every typed API client against <paramref name="apiBaseAddress"/>. The API serves the
    /// client from the same origin, so the browser sends the session cookie without extra handlers.
    /// </summary>
    public static IServiceCollection AddApiClients(this IServiceCollection services, Uri apiBaseAddress)
    {
        // Refit 17: AddRefitClient<T>() became AddRefitGeneratedClient<T>(), and JSON needs a source-generated context.
        services.AddRefitGeneratedClient<IAccountApiClient>(ApiJsonContext.Default)
            .ConfigureHttpClient(client => client.BaseAddress = apiBaseAddress);
        services.AddRefitGeneratedClient<IShopsApiClient>(ApiJsonContext.Default)
            .ConfigureHttpClient(client => client.BaseAddress = apiBaseAddress);
        services.AddRefitGeneratedClient<IProductsApiClient>(ApiJsonContext.Default)
            .ConfigureHttpClient(client => client.BaseAddress = apiBaseAddress);
        services.AddRefitGeneratedClient<IOrdersApiClient>(ApiJsonContext.Default)
            .ConfigureHttpClient(client => client.BaseAddress = apiBaseAddress);

        return services;
    }
}
