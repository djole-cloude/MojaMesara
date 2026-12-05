using Bunit;
using Bunit.TestDoubles;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using MojaMesara.Contracts.Account;
using MojaMesara.Infrastructure.HttpClients.ApiClients.Account;
using MojaMesara.Infrastructure.HttpClients.ApiClients.Shops;
using MojaMesara.UI.Authentication;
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
        Services.AddSingleton(new ApiAuthenticationStateProvider(AccountApi));
        Services.AddSingleton<TimeProvider>(Time);
        Authorization = AddAuthorization();
    }

    protected IAccountApiClient AccountApi { get; } = Substitute.For<IAccountApiClient>();

    protected IShopsApiClient ShopsApi { get; } = Substitute.For<IShopsApiClient>();

    protected FakeTimeProvider Time { get; } = new();

    protected BunitAuthorizationContext Authorization { get; }
}
