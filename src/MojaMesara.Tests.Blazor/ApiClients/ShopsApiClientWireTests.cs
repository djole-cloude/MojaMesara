using System.Net;
using System.Text;
using AwesomeAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http;
using MojaMesara.Contracts.Shops;
using MojaMesara.Infrastructure.HttpClients.ApiClients.Shops;
using MojaMesara.Infrastructure.HttpClients.Extensions;

namespace MojaMesara.Tests.Blazor.ApiClients;

/// <summary>
/// The real Refit shops client as registered by AddApiClients, talking to a stub handler: catches route,
/// verb, query-string and source-generated JSON mistakes that substitutes in component tests cannot see.
/// </summary>
[Trait("Category", "Blazor")]
public sealed class ShopsApiClientWireTests : IDisposable
{
    private const string ShopJson =
        """{"shopId":"0b8f2c1e-5d4a-4c3b-9a2e-1f0e9d8c7b6a","name":"Mesara","street":"Zmaj Jovina 12","city":"Novi Sad","postalCode":"21000","phone":null,"description":null,"openingHours":[{"day":1,"isClosed":false,"opens":"08:00:00","closes":"16:00:00"}],"createdAt":"2026-03-02T09:30:00+00:00","changedAt":"2026-03-02T09:30:00+00:00"}""";

    private const string MyShopJson =
        """{"shopId":"0b8f2c1e-5d4a-4c3b-9a2e-1f0e9d8c7b6a","profile":{"name":"Mesara","street":"Zmaj Jovina 12","city":"Novi Sad","postalCode":"21000","phone":null,"description":null,"openingHours":[{"day":0,"isClosed":true,"opens":null,"closes":null}]},"createdAt":"2026-03-02T09:30:00+00:00","changedAt":"2026-03-02T09:30:00+00:00"}""";

    private readonly StubHandler _handler = new();
    private readonly ServiceProvider _provider;

    public ShopsApiClientWireTests()
    {
        var services = new ServiceCollection();
        services.AddApiClients(new Uri("http://localhost/"));
        services.ConfigureAll<HttpClientFactoryOptions>(options =>
            options.HttpMessageHandlerBuilderActions.Add(builder => builder.PrimaryHandler = _handler));
        _provider = services.BuildServiceProvider();
    }

    private IShopsApiClient Client => _provider.GetRequiredService<IShopsApiClient>();

    [Fact]
    public async Task ListShopsSendsCityAndPagingAsQueryAndReadsThePage()
    {
        _handler.Respond(HttpStatusCode.OK, """{"items":[{"shopId":"0b8f2c1e-5d4a-4c3b-9a2e-1f0e9d8c7b6a","name":"Mesara","street":"Ulica 1","city":"Novi Sad","phone":null}],"page":2,"pageSize":10,"totalCount":11}""");

        var page = await Client.ListShopsAsync("Novi Sad", 2, 10, TestContext.Current.CancellationToken);

        _handler.LastRequest.Should().Be("GET /v1/shops?city=Novi%20Sad&page=2&pageSize=10");
        page.TotalCount.Should().Be(11);
        page.Items.Should().ContainSingle().Which.Name.Should().Be("Mesara");
    }

    [Fact]
    public async Task ListShopsWithoutCityLeavesItOut()
    {
        _handler.Respond(HttpStatusCode.OK, """{"items":[],"page":1,"pageSize":20,"totalCount":0}""");

        await Client.ListShopsAsync(cancellationToken: TestContext.Current.CancellationToken);

        _handler.LastRequest.Should().Be("GET /v1/shops?page=1&pageSize=20");
    }

    [Fact]
    public async Task GetShopByIdReadsTheProfileWithOpeningHours()
    {
        _handler.Respond(HttpStatusCode.OK, ShopJson);

        var shop = await Client.GetShopByIdAsync(new Guid("0b8f2c1e-5d4a-4c3b-9a2e-1f0e9d8c7b6a"), TestContext.Current.CancellationToken);

        _handler.LastRequest.Should().Be("GET /v1/shops/0b8f2c1e-5d4a-4c3b-9a2e-1f0e9d8c7b6a");
        shop.OpeningHours.Should().ContainSingle().Which.Opens.Should().Be(new TimeOnly(8, 0));
        shop.CreatedAt.Offset.Should().Be(TimeSpan.Zero);
    }

    [Fact]
    public async Task GetMyShopReadsTheEditableProfile()
    {
        _handler.Respond(HttpStatusCode.OK, MyShopJson);

        var shop = await Client.GetMyShopAsync(TestContext.Current.CancellationToken);

        _handler.LastRequest.Should().Be("GET /v1/shops/mine");
        shop.Profile.OpeningHours.Should().ContainSingle().Which.Day.Should().Be(DayOfWeek.Sunday);
    }

    [Fact]
    public async Task CreateMyShopPostsCamelCaseJson()
    {
        _handler.Respond(HttpStatusCode.OK, MyShopJson);

        await Client.CreateMyShopAsync(Request(), TestContext.Current.CancellationToken);

        _handler.LastRequest.Should().Be("POST /v1/shops/mine");
        _handler.LastBody.Should().Contain("\"name\":\"Mesara\"")
            .And.Contain("\"day\":1")
            .And.Contain("\"opens\":\"08:00:00\"");
    }

    [Fact]
    public async Task UpdateMyShopPutsToTheSameRoute()
    {
        _handler.Respond(HttpStatusCode.OK, MyShopJson);

        await Client.UpdateMyShopAsync(Request(), TestContext.Current.CancellationToken);

        _handler.LastRequest.Should().Be("PUT /v1/shops/mine");
        _handler.LastBody.Should().Contain("\"postalCode\":\"21000\"");
    }

    public void Dispose() => _provider.Dispose();

    private static SaveShopRequest Request() => new()
    {
        Name = "Mesara",
        Street = "Zmaj Jovina 12",
        City = "Novi Sad",
        PostalCode = "21000",
        OpeningHours = [new OpeningHoursDto { Day = DayOfWeek.Monday, Opens = new TimeOnly(8, 0), Closes = new TimeOnly(16, 0) }],
    };

    private sealed class StubHandler : HttpMessageHandler
    {
        private HttpStatusCode _status = HttpStatusCode.OK;
        private string _body = string.Empty;

        public string? LastRequest { get; private set; }

        public string? LastBody { get; private set; }

        public void Respond(HttpStatusCode status, string body)
        {
            _status = status;
            _body = body;
        }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastRequest = $"{request.Method} {request.RequestUri!.PathAndQuery}";
            LastBody = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(_status) { Content = new StringContent(_body, Encoding.UTF8, "application/json") };
        }
    }
}
