using Bunit;
using Bunit.TestDoubles;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using MojaMesara.Contracts.Account;
using MojaMesara.Contracts.Orders;
using MojaMesara.Contracts.Products;
using MojaMesara.Infrastructure.HttpClients.ApiClients.Account;
using MojaMesara.Infrastructure.HttpClients.ApiClients.Orders;
using MojaMesara.Infrastructure.HttpClients.ApiClients.Products;
using MojaMesara.Infrastructure.HttpClients.ApiClients.Shops;
using MojaMesara.UI.Authentication;
using MojaMesara.UI.Features.Orders;
using NSubstitute;

namespace MojaMesara.Tests.Blazor;

/// <summary>
/// Shared bUnit context: substitutes for every service the UI injects. Tests override single
/// substitutes; nothing reaches a real API.
/// </summary>
public abstract class UiTestContext : BunitContext
{
    protected UiTestContext()
    {
        AccountApi.GetCurrentUserAsync(Arg.Any<CancellationToken>()).Returns(CurrentUserDto.Anonymous);

        Services.AddSingleton(AccountApi);
        Services.AddSingleton(ShopsApi);
        ProductsApi.ListShopProductsAsync(Arg.Any<Guid>(), Arg.Any<ProductCategory?>(), Arg.Any<CancellationToken>())
            .Returns(Array.Empty<ProductDto>());
        Services.AddSingleton(ProductsApi);
        OrdersApi.ListMyOrdersAsync(Arg.Any<CancellationToken>()).Returns(Array.Empty<OrderSummaryDto>());
        OrdersApi.ListShopOrdersAsync(Arg.Any<OrderStatus?>(), Arg.Any<CancellationToken>()).Returns(Array.Empty<OrderSummaryDto>());
        Services.AddSingleton(OrdersApi);
        Services.AddSingleton(new ApiAuthenticationStateProvider(AccountApi));
        Services.AddSingleton<TimeProvider>(Time);
        Authorization = AddAuthorization();

        // The real basket service: it holds no I/O, and page tests assert what it contains.
        Services.AddScoped<BasketState>(provider => new BasketState(provider.GetRequiredService<AuthenticationStateProvider>()));
    }

    protected IAccountApiClient AccountApi { get; } = Substitute.For<IAccountApiClient>();

    protected IShopsApiClient ShopsApi { get; } = Substitute.For<IShopsApiClient>();

    protected IProductsApiClient ProductsApi { get; } = Substitute.For<IProductsApiClient>();

    protected IOrdersApiClient OrdersApi { get; } = Substitute.For<IOrdersApiClient>();

    protected BasketState Basket => Services.GetRequiredService<BasketState>();

    protected FakeTimeProvider Time { get; } = new();

    protected BunitAuthorizationContext Authorization { get; }
}
