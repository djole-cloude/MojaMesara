using System.Net;
using AwesomeAssertions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace MojaMesara.Tests.Integration;

/// <summary>
/// Protected by default: every endpoint needs a signed-in user except an explicit allowlist. A new
/// anonymous endpoint fails this test until it is added here on purpose. Needs no database.
/// </summary>
[Trait("Category", "Integration")]
public sealed class EndpointProtectionTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    private static readonly string[] AnonymousEndpoints =
    [
        "/health",
        "/openapi/{documentName}.json",
        "/v1/account/login",
        "/v1/account/me",
        "/v1/account/register",
        "/v1/shops/",
        "/v1/shops/{shopId:guid}",
        "{*path:nonfile}",
    ];

    [Fact]
    public void OnlyAllowlistedEndpointsAllowAnonymousAccess()
    {
        var anonymous = factory.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .Where(endpoint => endpoint.Metadata.GetMetadata<IAllowAnonymous>() is not null)
            .Select(endpoint => NormalizeRoute(endpoint.RoutePattern.RawText))
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal);

        anonymous.Should().Equal(AnonymousEndpoints);
    }

    [Fact]
    public async Task LogoutWithoutSessionReturnsUnauthorized()
    {
        using var client = factory.CreateClient();

        using var response = await client.PostAsync(new Uri("/v1/account/logout", UriKind.Relative), null, TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [InlineData("GET")]
    [InlineData("POST")]
    [InlineData("PUT")]
    public async Task MyShopWithoutSessionReturnsUnauthorized(string method)
    {
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(new HttpMethod(method), new Uri("/v1/shops/mine", UriKind.Relative));
        if (method != "GET")
        {
            request.Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json");
        }

        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task UnknownClientRouteServesTheWebAssemblyShell()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/account/login", UriKind.Relative), TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).Should().Contain("blazor.webassembly.js");
    }

    private static string NormalizeRoute(string? raw) =>
        raw is null ? string.Empty : (raw.StartsWith('/') || raw.StartsWith('{') ? raw : "/" + raw);
}
