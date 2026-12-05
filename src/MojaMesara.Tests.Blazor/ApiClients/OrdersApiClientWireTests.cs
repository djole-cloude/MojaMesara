using System.Net;
using System.Text;
using AwesomeAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http;
using MojaMesara.Contracts.Orders;
using MojaMesara.Contracts.Products;
using MojaMesara.Infrastructure.HttpClients.ApiClients.Orders;
using MojaMesara.Infrastructure.HttpClients.Extensions;

namespace MojaMesara.Tests.Blazor.ApiClients;

/// <summary>
/// The real Refit orders client as registered by AddApiClients, talking to a stub handler: catches route, verb,
/// query-string, enum-format and source-generated JSON mistakes that substitutes cannot see.
/// </summary>
[Trait("Category", "Blazor")]
public sealed class OrdersApiClientWireTests : IDisposable
{
    private const string Id = "0b8f2c1e-5d4a-4c3b-9a2e-1f0e9d8c7b6a";

    private const string OrderJson =
        """{"orderId":"0b8f2c1e-5d4a-4c3b-9a2e-1f0e9d8c7b6a","shopId":"1c9f2c1e-5d4a-4c3b-9a2e-1f0e9d8c7b6a","shopName":"Kod Mileta","lines":[{"productId":"2c9f2c1e-5d4a-4c3b-9a2e-1f0e9d8c7b6a","productName":"Biftek","unit":"Kilogram","unitPrice":1290.55,"quantity":1.5,"lineTotal":1935.83}],"pickupAt":"2026-03-03T11:00:00+00:00","note":"Bez kostiju","status":"Ready","total":1935.83,"canCancel":false,"createdAt":"2026-03-02T09:30:00+00:00","changedAt":"2026-03-02T10:00:00+00:00"}""";

    private const string SummaryJson =
        """{"orderId":"0b8f2c1e-5d4a-4c3b-9a2e-1f0e9d8c7b6a","shopId":"1c9f2c1e-5d4a-4c3b-9a2e-1f0e9d8c7b6a","shopName":"Kod Mileta","pickupAt":"2026-03-03T11:00:00+00:00","status":"PickedUp","total":450.00,"lineCount":2,"createdAt":"2026-03-02T09:30:00+00:00"}""";

    private readonly StubHandler _handler = new();
    private readonly ServiceProvider _provider;

    public OrdersApiClientWireTests()
    {
        var services = new ServiceCollection();
        services.AddApiClients(new Uri("http://localhost/"));
        services.ConfigureAll<HttpClientFactoryOptions>(options =>
            options.HttpMessageHandlerBuilderActions.Add(builder => builder.PrimaryHandler = _handler));
        _provider = services.BuildServiceProvider();
    }

    private static Guid OrderId => new(Id);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private IOrdersApiClient Client => _provider.GetRequiredService<IOrdersApiClient>();

    [Fact]
    public async Task PlaceOrderPostsLinesAndUtcPickupAndReadsTheOrder()
    {
        _handler.Respond(HttpStatusCode.OK, OrderJson);
        var request = new PlaceOrderRequest
        {
            ShopId = new Guid("1c9f2c1e-5d4a-4c3b-9a2e-1f0e9d8c7b6a"),
            Lines = [new PlaceOrderLineRequest { ProductId = OrderId, Quantity = 1.5m }],
            PickupAt = new DateTimeOffset(2026, 3, 3, 11, 0, 0, TimeSpan.Zero),
            Note = "Bez kostiju",
        };

        var order = await Client.PlaceOrderAsync(request, Ct);

        _handler.LastRequest.Should().Be("POST /v1/orders/mine");
        _handler.LastBody.Should().Contain("\"quantity\":1.5")
            .And.Contain("\"pickupAt\":\"2026-03-03T11:00:00+00:00\"")
            .And.Contain("\"note\":\"Bez kostiju\"")
            .And.NotContain("price", "prices never travel from the client");
        order.Status.Should().Be(OrderStatus.Ready);
        var line = order.Lines.Should().ContainSingle().Which;
        line.Unit.Should().Be(ProductUnit.Kilogram);
        line.LineTotal.Should().Be(1935.83m);
        order.PickupAt.Offset.Should().Be(TimeSpan.Zero);
    }

    [Fact]
    public async Task ListMyOrdersReadsTheRows()
    {
        _handler.Respond(HttpStatusCode.OK, $"[{SummaryJson}]");

        var orders = await Client.ListMyOrdersAsync(Ct);

        _handler.LastRequest.Should().Be("GET /v1/orders/mine");
        var row = orders.Should().ContainSingle().Which;
        row.Status.Should().Be(OrderStatus.PickedUp);
        row.LineCount.Should().Be(2);
    }

    [Fact]
    public async Task GetMyOrderUsesTheOrderRoute()
    {
        _handler.Respond(HttpStatusCode.OK, OrderJson);

        var order = await Client.GetMyOrderAsync(OrderId, Ct);

        _handler.LastRequest.Should().Be($"GET /v1/orders/mine/{Id}");
        order.ShopName.Should().Be("Kod Mileta");
    }

    [Fact]
    public async Task CancelMyOrderPostsToTheCancelRoute()
    {
        _handler.Respond(HttpStatusCode.OK, OrderJson);

        await Client.CancelMyOrderAsync(OrderId, Ct);

        _handler.LastRequest.Should().Be($"POST /v1/orders/mine/{Id}/cancel");
    }

    [Fact]
    public async Task ListShopOrdersSendsTheStatusByName()
    {
        _handler.Respond(HttpStatusCode.OK, "[]");

        await Client.ListShopOrdersAsync(OrderStatus.Ready, Ct);

        _handler.LastRequest.Should().Be("GET /v1/shops/mine/orders?status=Ready");
    }

    [Fact]
    public async Task ListShopOrdersWithoutStatusLeavesItOut()
    {
        _handler.Respond(HttpStatusCode.OK, "[]");

        await Client.ListShopOrdersAsync(cancellationToken: Ct);

        _handler.LastRequest.Should().Be("GET /v1/shops/mine/orders");
    }

    [Fact]
    public async Task GetShopOrderReadsEmailAndNextStatuses()
    {
        _handler.Respond(HttpStatusCode.OK, $$"""{"order":{{OrderJson}},"customerEmail":"kupac@example.test","nextStatuses":["PickedUp","Cancelled"]}""");

        var order = await Client.GetShopOrderAsync(OrderId, Ct);

        _handler.LastRequest.Should().Be($"GET /v1/shops/mine/orders/{Id}");
        order.CustomerEmail.Should().Be("kupac@example.test");
        order.NextStatuses.Should().Equal(OrderStatus.PickedUp, OrderStatus.Cancelled);
        order.Order.Note.Should().Be("Bez kostiju");
    }

    [Fact]
    public async Task ChangeShopOrderStatusPutsTheStatusByName()
    {
        _handler.Respond(HttpStatusCode.OK, $$"""{"order":{{OrderJson}},"customerEmail":"kupac@example.test","nextStatuses":[]}""");

        await Client.ChangeShopOrderStatusAsync(OrderId, new ChangeOrderStatusRequest { Status = OrderStatus.PickedUp }, Ct);

        _handler.LastRequest.Should().Be($"PUT /v1/shops/mine/orders/{Id}/status");
        _handler.LastBody.Should().Be("""{"status":"PickedUp"}""");
    }

    public void Dispose() => _provider.Dispose();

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
