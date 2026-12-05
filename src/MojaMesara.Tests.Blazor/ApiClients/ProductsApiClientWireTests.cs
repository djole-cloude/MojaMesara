using System.Net;
using System.Text;
using AwesomeAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http;
using MojaMesara.Contracts.Products;
using MojaMesara.Infrastructure.HttpClients.ApiClients.Products;
using MojaMesara.Infrastructure.HttpClients.Extensions;

namespace MojaMesara.Tests.Blazor.ApiClients;

/// <summary>
/// The real Refit products client as registered by AddApiClients, talking to a stub handler: catches route,
/// verb, query-string, enum-format and source-generated JSON mistakes that substitutes cannot see.
/// </summary>
[Trait("Category", "Blazor")]
public sealed class ProductsApiClientWireTests : IDisposable
{
    private const string Id = "0b8f2c1e-5d4a-4c3b-9a2e-1f0e9d8c7b6a";

    private const string ProductJson =
        """{"productId":"0b8f2c1e-5d4a-4c3b-9a2e-1f0e9d8c7b6a","shopId":"1c9f2c1e-5d4a-4c3b-9a2e-1f0e9d8c7b6a","name":"Biftek","category":"Beef","description":null,"price":1290.50,"unit":"Kilogram","isAvailable":false,"createdAt":"2026-03-02T09:30:00+00:00","changedAt":"2026-03-02T09:30:00+00:00"}""";

    private const string MyProductJson =
        """{"productId":"0b8f2c1e-5d4a-4c3b-9a2e-1f0e9d8c7b6a","details":{"name":"Kulen","category":"CuredMeat","description":"Domaći","price":189.9,"unit":"HundredGrams","isAvailable":true},"createdAt":"2026-03-02T09:30:00+00:00","changedAt":"2026-03-02T09:30:00+00:00"}""";

    private readonly StubHandler _handler = new();
    private readonly ServiceProvider _provider;

    public ProductsApiClientWireTests()
    {
        var services = new ServiceCollection();
        services.AddApiClients(new Uri("http://localhost/"));
        services.ConfigureAll<HttpClientFactoryOptions>(options =>
            options.HttpMessageHandlerBuilderActions.Add(builder => builder.PrimaryHandler = _handler));
        _provider = services.BuildServiceProvider();
    }

    private static Guid ProductId => new(Id);

    private IProductsApiClient Client => _provider.GetRequiredService<IProductsApiClient>();

    [Fact]
    public async Task ListShopProductsSendsTheCategoryByNameAndReadsTheList()
    {
        _handler.Respond(HttpStatusCode.OK, $"[{ProductJson}]");

        var products = await Client.ListShopProductsAsync(ProductId, ProductCategory.CuredMeat, TestContext.Current.CancellationToken);

        _handler.LastRequest.Should().Be($"GET /v1/shops/{Id}/products?category=CuredMeat");
        var product = products.Should().ContainSingle().Which;
        product.Category.Should().Be(ProductCategory.Beef);
        product.Unit.Should().Be(ProductUnit.Kilogram);
        product.Price.Should().Be(1290.50m);
        product.IsAvailable.Should().BeFalse();
    }

    [Fact]
    public async Task ListShopProductsWithoutCategoryLeavesItOut()
    {
        _handler.Respond(HttpStatusCode.OK, "[]");

        await Client.ListShopProductsAsync(ProductId, cancellationToken: TestContext.Current.CancellationToken);

        _handler.LastRequest.Should().Be($"GET /v1/shops/{Id}/products");
    }

    [Fact]
    public async Task GetProductByIdReadsTheProduct()
    {
        _handler.Respond(HttpStatusCode.OK, ProductJson);

        var product = await Client.GetProductByIdAsync(ProductId, TestContext.Current.CancellationToken);

        _handler.LastRequest.Should().Be($"GET /v1/products/{Id}");
        product.Name.Should().Be("Biftek");
        product.CreatedAt.Offset.Should().Be(TimeSpan.Zero);
    }

    [Fact]
    public async Task ListMyProductsReadsTheEditableDetails()
    {
        _handler.Respond(HttpStatusCode.OK, $"[{MyProductJson}]");

        var products = await Client.ListMyProductsAsync(TestContext.Current.CancellationToken);

        _handler.LastRequest.Should().Be("GET /v1/shops/mine/products");
        var details = products.Should().ContainSingle().Which.Details;
        details.Category.Should().Be(ProductCategory.CuredMeat);
        details.Unit.Should().Be(ProductUnit.HundredGrams);
        details.Price.Should().Be(189.9m);
    }

    [Fact]
    public async Task CreateMyProductPostsCamelCaseJsonWithEnumNames()
    {
        _handler.Respond(HttpStatusCode.OK, MyProductJson);

        await Client.CreateMyProductAsync(Request(), TestContext.Current.CancellationToken);

        _handler.LastRequest.Should().Be("POST /v1/shops/mine/products");
        _handler.LastBody.Should().Contain("\"name\":\"Kulen\"")
            .And.Contain("\"category\":\"CuredMeat\"")
            .And.Contain("\"unit\":\"HundredGrams\"")
            .And.Contain("\"price\":189.9")
            .And.Contain("\"isAvailable\":true");
    }

    [Fact]
    public async Task UpdateMyProductPutsToTheProductRoute()
    {
        _handler.Respond(HttpStatusCode.OK, MyProductJson);

        await Client.UpdateMyProductAsync(ProductId, Request(), TestContext.Current.CancellationToken);

        _handler.LastRequest.Should().Be($"PUT /v1/shops/mine/products/{Id}");
    }

    [Fact]
    public async Task DeleteMyProductAcceptsNoContent()
    {
        _handler.Respond(HttpStatusCode.NoContent, string.Empty);

        await Client.DeleteMyProductAsync(ProductId, TestContext.Current.CancellationToken);

        _handler.LastRequest.Should().Be($"DELETE /v1/shops/mine/products/{Id}");
    }

    [Fact]
    public async Task SetMyProductAvailabilityPutsTheFlag()
    {
        _handler.Respond(HttpStatusCode.OK, MyProductJson);

        await Client.SetMyProductAvailabilityAsync(ProductId, new SetProductAvailabilityRequest { IsAvailable = false }, TestContext.Current.CancellationToken);

        _handler.LastRequest.Should().Be($"PUT /v1/shops/mine/products/{Id}/availability");
        _handler.LastBody.Should().Be("""{"isAvailable":false}""");
    }

    public void Dispose() => _provider.Dispose();

    private static SaveProductRequest Request() => new()
    {
        Name = "Kulen",
        Category = ProductCategory.CuredMeat,
        Price = 189.9m,
        Unit = ProductUnit.HundredGrams,
        IsAvailable = true,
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
