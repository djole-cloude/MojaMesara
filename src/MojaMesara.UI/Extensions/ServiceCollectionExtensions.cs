using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.DependencyInjection;
using MojaMesara.UI.Authentication;
using MojaMesara.UI.Features.Orders;

namespace MojaMesara.UI.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddUiServices(this IServiceCollection services)
    {
        services.AddAuthorizationCore();
        services.AddCascadingAuthenticationState();
        services.AddScoped<ApiAuthenticationStateProvider>();
        services.AddScoped<AuthenticationStateProvider>(provider => provider.GetRequiredService<ApiAuthenticationStateProvider>());

        // Per-session client state (Blazor module: a scoped state service, never static fields).
        services.AddScoped<BasketState>();
        return services;
    }
}
