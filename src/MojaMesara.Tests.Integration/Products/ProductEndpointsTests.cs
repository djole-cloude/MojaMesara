using System.Net;
using System.Net.Http.Json;
using AwesomeAssertions;
using MojaMesara.Contracts.Account;
using MojaMesara.Contracts.Products;
using MojaMesara.Contracts.Shops;
using MojaMesara.Tests.Integration.Infrastructure;

namespace MojaMesara.Tests.Integration.Products;

/// <summary>The product endpoints against a real PostgreSQL database, signed in through the real cookie flow.</summary>
[Trait("Category", "Integration")]
[Collection(DatabaseTestGroup.Name)]
public sealed class ProductEndpointsTests(PostgresFixture database) : IAsyncDisposable
{
    private const string Password = "Correct-horse-1";
    private const string MyProducts = "/v1/shops/mine/products";

    private readonly ApiFactory _factory = new(database);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task OwnerCreatesAProductAndAnyoneCanReadIt()
    {
        var (owner, shop) = await OwnerWithShopAsync();
        using var _ = owner;

        using var created = await owner.PostAsJsonAsync(MyProducts, Request("Juneći biftek", 1290.5m), Ct);
        created.StatusCode.Should().Be(HttpStatusCode.OK);
        var product = await created.Content.ReadFromJsonAsync<MyProductDto>(Ct);

        using var anonymous = _factory.CreateClient();
        var read = await anonymous.GetFromJsonAsync<ProductDto>($"/v1/products/{product!.ProductId}", Ct);
        read!.ShopId.Should().Be(shop.ShopId);
        read.Name.Should().Be("Juneći biftek");
        read.Price.Should().Be(1290.50m);
        read.Category.Should().Be(ProductCategory.Beef);
        read.Unit.Should().Be(ProductUnit.Kilogram);
        read.CreatedAt.Offset.Should().Be(TimeSpan.Zero);
    }

    [Fact]
    public async Task EnumsTravelAsNames()
    {
        var (owner, _) = await OwnerWithShopAsync();
        using var client = owner;

        using var created = await owner.PostAsJsonAsync(MyProducts, Request("Jagnjeći but", 1800m, ProductCategory.Lamb, ProductUnit.HundredGrams), Ct);

        var json = await created.Content.ReadAsStringAsync(Ct);
        json.Should().Contain("\"category\":\"Lamb\"").And.Contain("\"unit\":\"HundredGrams\"");
    }

    [Fact]
    public async Task ShopListShowsAvailableFirstThenByNameAndFiltersByCategory()
    {
        var (owner, shop) = await OwnerWithShopAsync();
        using var _ = owner;
        await owner.PostAsJsonAsync(MyProducts, Request("Vrat", 890m, ProductCategory.Pork) with { IsAvailable = false }, Ct);
        await owner.PostAsJsonAsync(MyProducts, Request("Rebra", 790m, ProductCategory.Pork), Ct);
        await owner.PostAsJsonAsync(MyProducts, Request("Biftek", 2490m), Ct);
        using var anonymous = _factory.CreateClient();

        var all = await anonymous.GetFromJsonAsync<List<ProductDto>>($"/v1/shops/{shop.ShopId}/products", Ct);
        var pork = await anonymous.GetFromJsonAsync<List<ProductDto>>($"/v1/shops/{shop.ShopId}/products?category=Pork", Ct);

        all!.Select(p => p.Name).Should().Equal("Biftek", "Rebra", "Vrat");
        pork!.Select(p => p.Name).Should().Equal("Rebra", "Vrat");
    }

    [Fact]
    public async Task UnknownShopListIsNotFound()
    {
        using var anonymous = _factory.CreateClient();

        using var response = await anonymous.GetAsync(new Uri($"/v1/shops/{Guid.NewGuid()}/products", UriKind.Relative), Ct);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task OwnerUpdatesTogglesListsAndDeletesTheirProduct()
    {
        var (owner, _) = await OwnerWithShopAsync();
        using var _client = owner;
        var product = await CreateAsync(owner, "Kobasica", 990m);

        using var update = await owner.PutAsJsonAsync($"{MyProducts}/{product.ProductId}", Request("Domaća kobasica", 1050m, ProductCategory.CuredMeat), Ct);
        update.StatusCode.Should().Be(HttpStatusCode.OK);
        using var toggle = await owner.PutAsJsonAsync($"{MyProducts}/{product.ProductId}/availability", new SetProductAvailabilityRequest { IsAvailable = false }, Ct);
        toggle.StatusCode.Should().Be(HttpStatusCode.OK);

        var mine = await owner.GetFromJsonAsync<List<MyProductDto>>(MyProducts, Ct);
        var row = mine!.Should().ContainSingle().Which;
        row.Details.Name.Should().Be("Domaća kobasica");
        row.Details.Category.Should().Be(ProductCategory.CuredMeat);
        row.Details.IsAvailable.Should().BeFalse();

        using var delete = await owner.DeleteAsync(new Uri($"{MyProducts}/{product.ProductId}", UriKind.Relative), Ct);
        delete.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await owner.GetFromJsonAsync<List<MyProductDto>>(MyProducts, Ct)).Should().BeEmpty();
    }

    [Fact]
    public async Task ForeignOwnerCannotChangeToggleOrDeleteAnotherShopsProduct()
    {
        var (ownerA, _) = await OwnerWithShopAsync();
        using var _a = ownerA;
        var product = await CreateAsync(ownerA, "Biftek A", 2490m);
        var (ownerB, _) = await OwnerWithShopAsync();
        using var _b = ownerB;

        using var update = await ownerB.PutAsJsonAsync($"{MyProducts}/{product.ProductId}", Request("Preuzet", 1m), Ct);
        using var toggle = await ownerB.PutAsJsonAsync($"{MyProducts}/{product.ProductId}/availability", new SetProductAvailabilityRequest { IsAvailable = false }, Ct);
        using var delete = await ownerB.DeleteAsync(new Uri($"{MyProducts}/{product.ProductId}", UriKind.Relative), Ct);

        update.StatusCode.Should().Be(HttpStatusCode.NotFound);
        toggle.StatusCode.Should().Be(HttpStatusCode.NotFound);
        delete.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var anonymous = _factory.CreateClient();
        var stillThere = await anonymous.GetFromJsonAsync<ProductDto>($"/v1/products/{product.ProductId}", Ct);
        stillThere!.Name.Should().Be("Biftek A");
        stillThere.Price.Should().Be(2490m);
        stillThere.IsAvailable.Should().BeTrue();
        (await ownerB.GetFromJsonAsync<List<MyProductDto>>(MyProducts, Ct)).Should().BeEmpty();
    }

    [Fact]
    public async Task OwnerWithoutShopGetsNotFound()
    {
        using var owner = await SignedInClientAsync(AuthRoles.ShopOwner);

        using var list = await owner.GetAsync(new Uri(MyProducts, UriKind.Relative), Ct);
        using var create = await owner.PostAsJsonAsync(MyProducts, Request("Biftek", 1m), Ct);

        list.StatusCode.Should().Be(HttpStatusCode.NotFound);
        create.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task CustomerIsForbidden()
    {
        using var customer = await SignedInClientAsync(AuthRoles.Customer);

        using var response = await customer.PostAsJsonAsync(MyProducts, Request("Biftek", 1m), Ct);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Theory]
    [InlineData("0", "greater than zero")]
    [InlineData("12.345", "at most two decimals")]
    [InlineData("1000000.01", "at most")]
    public async Task InvalidPriceIsRejected(string price, string message)
    {
        var (owner, _) = await OwnerWithShopAsync();
        using var _client = owner;

        using var response = await owner.PostAsJsonAsync(
            MyProducts,
            Request("Biftek", decimal.Parse(price, System.Globalization.CultureInfo.InvariantCulture)),
            Ct);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync(Ct)).Should().Contain(message);
    }

    [Fact]
    public async Task UnknownProductIdIsNotFound()
    {
        using var anonymous = _factory.CreateClient();

        using var response = await anonymous.GetAsync(new Uri($"/v1/products/{Guid.NewGuid()}", UriKind.Relative), Ct);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    public async ValueTask DisposeAsync() => await _factory.DisposeAsync();

    private static SaveProductRequest Request(
        string name,
        decimal price,
        ProductCategory category = ProductCategory.Beef,
        ProductUnit unit = ProductUnit.Kilogram) => new()
        {
            Name = name,
            Category = category,
            Description = "Iz domaćeg uzgoja.",
            Price = price,
            Unit = unit,
            IsAvailable = true,
        };

    private static async Task<MyProductDto> CreateAsync(HttpClient owner, string name, decimal price)
    {
        using var created = await owner.PostAsJsonAsync(MyProducts, Request(name, price), Ct);
        created.EnsureSuccessStatusCode();
        return (await created.Content.ReadFromJsonAsync<MyProductDto>(Ct))!;
    }

    private async Task<(HttpClient Client, MyShopDto Shop)> OwnerWithShopAsync()
    {
        var owner = await SignedInClientAsync(AuthRoles.ShopOwner);
        using var created = await owner.PostAsJsonAsync("/v1/shops/mine", new SaveShopRequest
        {
            Name = $"Mesara {Guid.NewGuid():N}",
            Street = "Zmaj Jovina 12",
            City = "Novi Sad",
            PostalCode = "21000",
        }, Ct);
        created.EnsureSuccessStatusCode();
        return (owner, (await created.Content.ReadFromJsonAsync<MyShopDto>(Ct))!);
    }

    private async Task<HttpClient> SignedInClientAsync(string role)
    {
        var client = _factory.CreateClient();
        var email = $"user-{Guid.NewGuid():N}@example.test";
        (await client.PostAsJsonAsync("/v1/account/register", new RegisterRequest { Email = email, Password = Password, Role = role }, Ct))
            .EnsureSuccessStatusCode();
        (await client.PostAsJsonAsync("/v1/account/login", new LoginRequest { Email = email, Password = Password }, Ct))
            .EnsureSuccessStatusCode();
        return client;
    }
}
