using System.Net;
using System.Net.Http.Json;
using AwesomeAssertions;
using MojaMesara.Contracts.Account;
using MojaMesara.Contracts.Orders;
using MojaMesara.Contracts.Products;
using MojaMesara.Contracts.Shops;
using MojaMesara.Tests.Integration.Infrastructure;

namespace MojaMesara.Tests.Integration.Orders;

/// <summary>
/// The order endpoints against a real PostgreSQL database, signed in through the real cookie flow. The API runs
/// on the system clock, so every test shop opens 08:00–20:00 every day and orders are for tomorrow 12:00 in
/// Belgrade: always more than two hours ahead and inside the seven-day horizon, whenever the test runs.
/// </summary>
[Trait("Category", "Integration")]
[Collection(DatabaseTestGroup.Name)]
public sealed class OrderEndpointsTests(PostgresFixture database) : IAsyncDisposable
{
    private const string Password = "Correct-horse-1";
    private const string MyOrders = "/v1/orders/mine";
    private const string ShopOrders = "/v1/shops/mine/orders";
    private const string MyProducts = "/v1/shops/mine/products";

    private readonly ApiFactory _factory = new(database);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static DateTimeOffset TomorrowNoonInBelgrade
    {
        get
        {
            var belgrade = TimeZoneInfo.FindSystemTimeZoneById("Europe/Belgrade");
            var localNow = TimeZoneInfo.ConvertTime(TimeProvider.System.GetUtcNow(), belgrade);
            var noon = localNow.Date.AddDays(1).AddHours(12);
            return new DateTimeOffset(noon, belgrade.GetUtcOffset(noon)).ToUniversalTime();
        }
    }

    [Fact]
    public async Task CustomerPlacesAnOrderWithPricesFromTheDatabase()
    {
        var shop = await ShopWithProductsAsync();
        using var customer = await SignedInClientAsync(AuthRoles.Customer);

        using var placed = await customer.PostAsJsonAsync(MyOrders, Request(shop.ShopId, (shop.Biftek, 1.5m), (shop.Cevapi, 4m)), Ct);

        placed.StatusCode.Should().Be(HttpStatusCode.OK);
        var order = (await placed.Content.ReadFromJsonAsync<OrderDto>(Ct))!;
        order.Status.Should().Be(OrderStatus.Placed);
        order.ShopName.Should().Be(shop.Name);
        order.Lines.Select(l => (l.ProductName, l.UnitPrice, l.Quantity, l.LineTotal))
            .Should().Equal(("Juneći biftek", 1290.55m, 1.5m, 1935.83m), ("Ćevapi", 45m, 4m, 180m));
        order.Total.Should().Be(2115.83m);
        order.PickupAt.Should().Be(TomorrowNoonInBelgrade);
        order.PickupAt.Offset.Should().Be(TimeSpan.Zero);
        order.CanCancel.Should().BeTrue();

        var read = await customer.GetFromJsonAsync<OrderDto>($"{MyOrders}/{order.OrderId}", Ct);
        read!.Lines.Should().HaveCount(2);
        read.Lines[0].LineTotal.Should().Be(1935.83m, "1290.55 × 1.5 = 1935.825 is rounded half away from zero");
        var list = await customer.GetFromJsonAsync<List<OrderSummaryDto>>(MyOrders, Ct);
        list!.Should().ContainSingle().Which.LineCount.Should().Be(2);
    }

    [Fact]
    public async Task EnumsTravelAsNames()
    {
        var shop = await ShopWithProductsAsync();
        using var customer = await SignedInClientAsync(AuthRoles.Customer);

        using var placed = await customer.PostAsJsonAsync(MyOrders, Request(shop.ShopId, (shop.Biftek, 1m)), Ct);

        var json = await placed.Content.ReadAsStringAsync(Ct);
        json.Should().Contain("\"status\":\"Placed\"").And.Contain("\"unit\":\"Kilogram\"");
    }

    [Fact]
    public async Task OrderKeepsItsPriceWhenTheProductChangesOrIsDeleted()
    {
        var shop = await ShopWithProductsAsync();
        using var customer = await SignedInClientAsync(AuthRoles.Customer);
        var order = await PlaceAsync(customer, Request(shop.ShopId, (shop.Biftek, 1m)));

        using var changed = await shop.Owner.PutAsJsonAsync($"{MyProducts}/{shop.Biftek}", Product("Biftek novi", 9999m), Ct);
        changed.StatusCode.Should().Be(HttpStatusCode.OK);
        using var deleted = await shop.Owner.DeleteAsync(new Uri($"{MyProducts}/{shop.Biftek}", UriKind.Relative), Ct);
        deleted.StatusCode.Should().Be(HttpStatusCode.NoContent, "order lines are a copy, not a foreign key");

        var read = await customer.GetFromJsonAsync<OrderDto>($"{MyOrders}/{order.OrderId}", Ct);
        read!.Lines.Single().ProductName.Should().Be("Juneći biftek");
        read.Lines.Single().UnitPrice.Should().Be(1290.55m);
    }

    [Fact]
    public async Task ShopSeesTheOrderWithTheCustomersEmailAndMovesItAlong()
    {
        var shop = await ShopWithProductsAsync();
        var (customer, email) = await SignedInWithEmailAsync(AuthRoles.Customer);
        using var _ = customer;
        var order = await PlaceAsync(customer, Request(shop.ShopId, (shop.Biftek, 2m)) with { Note = "Bez kostiju." });

        var list = await shop.Owner.GetFromJsonAsync<List<OrderSummaryDto>>(ShopOrders, Ct);
        list!.Should().ContainSingle().Which.OrderId.Should().Be(order.OrderId);
        var detail = await shop.Owner.GetFromJsonAsync<ShopOrderDto>($"{ShopOrders}/{order.OrderId}", Ct);
        detail!.CustomerEmail.Should().Be(email);
        detail.Order.Note.Should().Be("Bez kostiju.");
        detail.NextStatuses.Should().Equal(OrderStatus.Ready, OrderStatus.Cancelled);

        using var ready = await shop.Owner.PutAsJsonAsync($"{ShopOrders}/{order.OrderId}/status", new ChangeOrderStatusRequest { Status = OrderStatus.Ready }, Ct);
        ready.StatusCode.Should().Be(HttpStatusCode.OK);
        var readyOnly = await shop.Owner.GetFromJsonAsync<List<OrderSummaryDto>>($"{ShopOrders}?status=Ready", Ct);
        readyOnly!.Should().ContainSingle();
        (await shop.Owner.GetFromJsonAsync<List<OrderSummaryDto>>($"{ShopOrders}?status=Placed", Ct)).Should().BeEmpty();

        using var pickedUp = await shop.Owner.PutAsJsonAsync($"{ShopOrders}/{order.OrderId}/status", new ChangeOrderStatusRequest { Status = OrderStatus.PickedUp }, Ct);
        (await pickedUp.Content.ReadFromJsonAsync<ShopOrderDto>(Ct))!.NextStatuses.Should().BeEmpty();
        using var again = await shop.Owner.PutAsJsonAsync($"{ShopOrders}/{order.OrderId}/status", new ChangeOrderStatusRequest { Status = OrderStatus.Cancelled }, Ct);
        again.StatusCode.Should().Be(HttpStatusCode.Conflict);

        var seenByCustomer = await customer.GetFromJsonAsync<OrderDto>($"{MyOrders}/{order.OrderId}", Ct);
        seenByCustomer!.Status.Should().Be(OrderStatus.PickedUp);
    }

    [Fact]
    public async Task CustomerCancelsWhilePlacedButNotOnceReady()
    {
        var shop = await ShopWithProductsAsync();
        using var customer = await SignedInClientAsync(AuthRoles.Customer);
        var first = await PlaceAsync(customer, Request(shop.ShopId, (shop.Biftek, 1m)));
        var second = await PlaceAsync(customer, Request(shop.ShopId, (shop.Cevapi, 2m)));
        (await shop.Owner.PutAsJsonAsync($"{ShopOrders}/{second.OrderId}/status", new ChangeOrderStatusRequest { Status = OrderStatus.Ready }, Ct))
            .EnsureSuccessStatusCode();

        using var cancelled = await customer.PostAsync(new Uri($"{MyOrders}/{first.OrderId}/cancel", UriKind.Relative), null, Ct);
        using var tooLate = await customer.PostAsync(new Uri($"{MyOrders}/{second.OrderId}/cancel", UriKind.Relative), null, Ct);

        cancelled.StatusCode.Should().Be(HttpStatusCode.OK);
        (await cancelled.Content.ReadFromJsonAsync<OrderDto>(Ct))!.Status.Should().Be(OrderStatus.Cancelled);
        tooLate.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task ForeignCustomerCannotSeeOrCancelAnotherCustomersOrder()
    {
        var shop = await ShopWithProductsAsync();
        using var customer = await SignedInClientAsync(AuthRoles.Customer);
        var order = await PlaceAsync(customer, Request(shop.ShopId, (shop.Biftek, 1m)));
        using var stranger = await SignedInClientAsync(AuthRoles.Customer);

        using var get = await stranger.GetAsync(new Uri($"{MyOrders}/{order.OrderId}", UriKind.Relative), Ct);
        using var cancel = await stranger.PostAsync(new Uri($"{MyOrders}/{order.OrderId}/cancel", UriKind.Relative), null, Ct);

        get.StatusCode.Should().Be(HttpStatusCode.NotFound);
        cancel.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await stranger.GetFromJsonAsync<List<OrderSummaryDto>>(MyOrders, Ct)).Should().BeEmpty();
        (await customer.GetFromJsonAsync<OrderDto>($"{MyOrders}/{order.OrderId}", Ct))!.Status.Should().Be(OrderStatus.Placed);
    }

    [Fact]
    public async Task ForeignShopCannotSeeOrChangeAnotherShopsOrder()
    {
        var shop = await ShopWithProductsAsync();
        using var customer = await SignedInClientAsync(AuthRoles.Customer);
        var order = await PlaceAsync(customer, Request(shop.ShopId, (shop.Biftek, 1m)));
        var otherShop = await ShopWithProductsAsync();

        using var get = await otherShop.Owner.GetAsync(new Uri($"{ShopOrders}/{order.OrderId}", UriKind.Relative), Ct);
        using var change = await otherShop.Owner.PutAsJsonAsync($"{ShopOrders}/{order.OrderId}/status", new ChangeOrderStatusRequest { Status = OrderStatus.Cancelled }, Ct);

        get.StatusCode.Should().Be(HttpStatusCode.NotFound);
        change.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await get.Content.ReadAsStringAsync(Ct)).Should().NotContain("@example.test");
        (await otherShop.Owner.GetFromJsonAsync<List<OrderSummaryDto>>(ShopOrders, Ct)).Should().BeEmpty();
        (await customer.GetFromJsonAsync<OrderDto>($"{MyOrders}/{order.OrderId}", Ct))!.Status.Should().Be(OrderStatus.Placed);
    }

    [Fact]
    public async Task RolesAreSeparated()
    {
        var shop = await ShopWithProductsAsync();
        using var customer = await SignedInClientAsync(AuthRoles.Customer);

        using var ownerPlaces = await shop.Owner.PostAsJsonAsync(MyOrders, Request(shop.ShopId, (shop.Biftek, 1m)), Ct);
        using var customerListsShopOrders = await customer.GetAsync(new Uri(ShopOrders, UriKind.Relative), Ct);

        ownerPlaces.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        customerListsShopOrders.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task InvalidOrdersAreRejected()
    {
        var shop = await ShopWithProductsAsync();
        var otherShop = await ShopWithProductsAsync();
        using var customer = await SignedInClientAsync(AuthRoles.Customer);

        using var tooSoon = await customer.PostAsJsonAsync(MyOrders, Request(shop.ShopId, (shop.Biftek, 1m)) with { PickupAt = TimeProvider.System.GetUtcNow().AddMinutes(30) }, Ct);
        using var unavailable = await customer.PostAsJsonAsync(MyOrders, Request(shop.ShopId, (shop.Kulen, 1m)), Ct);
        using var foreignProduct = await customer.PostAsJsonAsync(MyOrders, Request(shop.ShopId, (otherShop.Biftek, 1m)), Ct);
        using var badQuantity = await customer.PostAsJsonAsync(MyOrders, Request(shop.ShopId, (shop.Cevapi, 1.5m)), Ct);
        using var unknownShop = await customer.PostAsJsonAsync(MyOrders, Request(Guid.NewGuid(), (shop.Biftek, 1m)), Ct);

        tooSoon.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        unavailable.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        foreignProduct.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        badQuantity.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        unknownShop.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await customer.GetFromJsonAsync<List<OrderSummaryDto>>(MyOrders, Ct)).Should().BeEmpty();
    }

    public async ValueTask DisposeAsync() => await _factory.DisposeAsync();

    private static PlaceOrderRequest Request(Guid shopId, params (Guid ProductId, decimal Quantity)[] lines) => new()
    {
        ShopId = shopId,
        Lines = [.. lines.Select(l => new PlaceOrderLineRequest { ProductId = l.ProductId, Quantity = l.Quantity })],
        PickupAt = TomorrowNoonInBelgrade,
    };

    private static SaveProductRequest Product(string name, decimal price, ProductUnit unit = ProductUnit.Kilogram, bool available = true) => new()
    {
        Name = name,
        Category = ProductCategory.Beef,
        Price = price,
        Unit = unit,
        IsAvailable = available,
    };

    private static async Task<OrderDto> PlaceAsync(HttpClient customer, PlaceOrderRequest request)
    {
        using var placed = await customer.PostAsJsonAsync(MyOrders, request, Ct);
        placed.EnsureSuccessStatusCode();
        return (await placed.Content.ReadFromJsonAsync<OrderDto>(Ct))!;
    }

    private static async Task<Guid> CreateProductAsync(HttpClient owner, SaveProductRequest request)
    {
        using var created = await owner.PostAsJsonAsync(MyProducts, request, Ct);
        created.EnsureSuccessStatusCode();
        return (await created.Content.ReadFromJsonAsync<MyProductDto>(Ct))!.ProductId;
    }

    private async Task<TestShop> ShopWithProductsAsync()
    {
        var owner = await SignedInClientAsync(AuthRoles.ShopOwner);
        var name = $"Mesara {Guid.NewGuid():N}";
        using var created = await owner.PostAsJsonAsync("/v1/shops/mine", new SaveShopRequest
        {
            Name = name,
            Street = "Zmaj Jovina 12",
            City = "Novi Sad",
            PostalCode = "21000",
            OpeningHours = [.. Enum.GetValues<DayOfWeek>().Select(day => new OpeningHoursDto { Day = day, Opens = new TimeOnly(8, 0), Closes = new TimeOnly(20, 0) })],
        }, Ct);
        created.EnsureSuccessStatusCode();
        var shop = (await created.Content.ReadFromJsonAsync<MyShopDto>(Ct))!;

        var biftek = await CreateProductAsync(owner, Product("Juneći biftek", 1290.55m));
        var cevapi = await CreateProductAsync(owner, Product("Ćevapi", 45m, ProductUnit.Piece));
        var kulen = await CreateProductAsync(owner, Product("Kulen", 189.9m, ProductUnit.HundredGrams, available: false));
        return new TestShop(owner, shop.ShopId, name, biftek, cevapi, kulen);
    }

    private async Task<HttpClient> SignedInClientAsync(string role) => (await SignedInWithEmailAsync(role)).Client;

    private async Task<(HttpClient Client, string Email)> SignedInWithEmailAsync(string role)
    {
        var client = _factory.CreateClient();
        var email = $"user-{Guid.NewGuid():N}@example.test";
        (await client.PostAsJsonAsync("/v1/account/register", new RegisterRequest { Email = email, Password = Password, Role = role }, Ct))
            .EnsureSuccessStatusCode();
        (await client.PostAsJsonAsync("/v1/account/login", new LoginRequest { Email = email, Password = Password }, Ct))
            .EnsureSuccessStatusCode();
        return (client, email);
    }

    private sealed record TestShop(HttpClient Owner, Guid ShopId, string Name, Guid Biftek, Guid Cevapi, Guid Kulen);
}
