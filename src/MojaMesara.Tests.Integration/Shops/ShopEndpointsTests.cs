using System.Net;
using System.Net.Http.Json;
using AwesomeAssertions;
using MojaMesara.Contracts.Account;
using MojaMesara.Contracts.Common;
using MojaMesara.Contracts.Shops;
using MojaMesara.Tests.Integration.Infrastructure;

namespace MojaMesara.Tests.Integration.Shops;

/// <summary>The /v1/shops endpoints against a real PostgreSQL database, signed in through the real cookie flow.</summary>
[Trait("Category", "Integration")]
[Collection(DatabaseTestGroup.Name)]
public sealed class ShopEndpointsTests(PostgresFixture database) : IAsyncDisposable
{
    private const string Password = "Correct-horse-1";
    private const string MyShop = "/v1/shops/mine";

    private readonly ApiFactory _factory = new(database);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task ShopOwnerCreatesThenReadsTheirShop()
    {
        using var owner = await SignedInClientAsync(AuthRoles.ShopOwner);

        using var created = await owner.PostAsJsonAsync(MyShop, Request("Mesara Mile"), Ct);
        created.StatusCode.Should().Be(HttpStatusCode.OK);
        var shop = await created.Content.ReadFromJsonAsync<MyShopDto>(Ct);

        var mine = await owner.GetFromJsonAsync<MyShopDto>(MyShop, Ct);
        mine!.ShopId.Should().Be(shop!.ShopId);
        mine.Profile.Name.Should().Be("Mesara Mile");
        mine.Profile.OpeningHours.Should().HaveCount(7);
        mine.CreatedAt.Offset.Should().Be(TimeSpan.Zero);
    }

    [Fact]
    public async Task SecondShopForTheSameOwnerIsAConflict()
    {
        using var owner = await SignedInClientAsync(AuthRoles.ShopOwner);
        (await owner.PostAsJsonAsync(MyShop, Request("Prva"), Ct)).StatusCode.Should().Be(HttpStatusCode.OK);

        using var second = await owner.PostAsJsonAsync(MyShop, Request("Druga"), Ct);

        second.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task CustomerCannotCreateAShop()
    {
        using var customer = await SignedInClientAsync(AuthRoles.Customer);

        using var response = await customer.PostAsJsonAsync(MyShop, Request("Kupac"), Ct);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task OwnerWithoutShopGetsNotFound()
    {
        using var owner = await SignedInClientAsync(AuthRoles.ShopOwner);

        using var response = await owner.GetAsync(new Uri(MyShop, UriKind.Relative), Ct);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ForeignOwnerCannotChangeAnotherOwnersShop()
    {
        using var ownerA = await SignedInClientAsync(AuthRoles.ShopOwner);
        using var createdA = await ownerA.PostAsJsonAsync(MyShop, Request("Mesara A"), Ct);
        var shopA = await createdA.Content.ReadFromJsonAsync<MyShopDto>(Ct);
        using var ownerB = await SignedInClientAsync(AuthRoles.ShopOwner);

        using var update = await ownerB.PutAsJsonAsync(MyShop, Request("Preuzeta"), Ct);

        update.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var anonymous = _factory.CreateClient();
        var publicA = await anonymous.GetFromJsonAsync<ShopDto>($"/v1/shops/{shopA!.ShopId}", Ct);
        publicA!.Name.Should().Be("Mesara A");
    }

    [Fact]
    public async Task OwnerUpdatesTheirShop()
    {
        using var owner = await SignedInClientAsync(AuthRoles.ShopOwner);
        await owner.PostAsJsonAsync(MyShop, Request("Stara"), Ct);

        using var update = await owner.PutAsJsonAsync(MyShop, Request("Nova", city: "Kragujevac"), Ct);

        update.StatusCode.Should().Be(HttpStatusCode.OK);
        var mine = await owner.GetFromJsonAsync<MyShopDto>(MyShop, Ct);
        mine!.Profile.Name.Should().Be("Nova");
        mine.Profile.City.Should().Be("Kragujevac");
        mine.ChangedAt.Should().BeOnOrAfter(mine.CreatedAt);
    }

    [Fact]
    public async Task InvalidOpeningHoursAreRejected()
    {
        using var owner = await SignedInClientAsync(AuthRoles.ShopOwner);
        var request = Request("Mesara");
        request.OpeningHours[0].Closes = new TimeOnly(6, 0);

        using var response = await owner.PostAsJsonAsync(MyShop, request, Ct);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync(Ct)).Should().Contain("must open before it closes");
    }

    [Fact]
    public async Task AnyoneCanListShopsFilteredByCity()
    {
        var city = $"Grad-{Guid.NewGuid():N}";
        using var owner = await SignedInClientAsync(AuthRoles.ShopOwner);
        await owner.PostAsJsonAsync(MyShop, Request("Mesara u gradu", city), Ct);
        using var anonymous = _factory.CreateClient();

        var page = await anonymous.GetFromJsonAsync<PagedResult<ShopSummaryDto>>($"/v1/shops?city={city.ToUpperInvariant()}", Ct);

        page!.TotalCount.Should().Be(1);
        page.Items.Should().ContainSingle().Which.Name.Should().Be("Mesara u gradu");
    }

    [Fact]
    public async Task UnknownShopIdIsNotFound()
    {
        using var anonymous = _factory.CreateClient();

        using var response = await anonymous.GetAsync(new Uri($"/v1/shops/{Guid.NewGuid()}", UriKind.Relative), Ct);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    public async ValueTask DisposeAsync() => await _factory.DisposeAsync();

    private static SaveShopRequest Request(string name, string city = "Novi Sad") => new()
    {
        Name = name,
        Street = "Zmaj Jovina 12",
        City = city,
        PostalCode = "21000",
        Phone = "021 123 456",
        OpeningHours =
        [
            new OpeningHoursDto { Day = DayOfWeek.Monday, Opens = new TimeOnly(8, 0), Closes = new TimeOnly(16, 0) },
            new OpeningHoursDto { Day = DayOfWeek.Sunday, IsClosed = true },
        ],
    };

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
