using System.Net;
using AwesomeAssertions;
using Bunit;
using MojaMesara.Contracts.Products;
using MojaMesara.Contracts.Shops;
using MojaMesara.UI.Authentication;
using MojaMesara.UI.Features.Shops.Pages;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace MojaMesara.Tests.Blazor.Features.Shops;

[Trait("Category", "Blazor")]
public sealed class ShopDetailsPageTests : UiTestContext
{
    private static readonly Guid ShopId = new("0b8f2c1e-5d4a-4c3b-9a2e-1f0e9d8c7b6a");

    private static ShopDto Shop => new()
    {
        ShopId = ShopId,
        Name = "Mesara Mile",
        Street = "Zmaj Jovina 12",
        City = "Novi Sad",
        PostalCode = "21000",
        Phone = "021 123",
        Description = "Domaća kobasica.",
        OpeningHours =
        [
            new OpeningHoursDto { Day = DayOfWeek.Sunday, IsClosed = true },
            new OpeningHoursDto { Day = DayOfWeek.Monday, Opens = new TimeOnly(8, 0), Closes = new TimeOnly(16, 0) },
        ],
    };

    [Fact]
    public void RendersNameAddressPhoneAndDescription()
    {
        ShopsApi.GetShopByIdAsync(ShopId, Arg.Any<CancellationToken>()).Returns(Shop);

        var cut = Render<ShopDetails>(p => p.Add(c => c.ShopId, ShopId));

        cut.Find("h1").TextContent.Should().Be("Mesara Mile");
        cut.Find("address").TextContent.Should().Contain("Zmaj Jovina 12").And.Contain("21000 Novi Sad");
        cut.Find("a.shop-phone").GetAttribute("href").Should().Be("tel:021 123");
        cut.Find(".shop-description p").TextContent.Should().Be("Domaća kobasica.");
    }

    [Fact]
    public void OpeningHoursAreListedMondayFirstWithClosedDays()
    {
        ShopsApi.GetShopByIdAsync(ShopId, Arg.Any<CancellationToken>()).Returns(Shop);

        var cut = Render<ShopDetails>(p => p.Add(c => c.ShopId, ShopId));

        var rows = cut.FindAll(".opening-hours tr");
        rows.Select(r => $"{r.QuerySelector("th")!.TextContent} {r.QuerySelector("td")!.TextContent}")
            .Should().Equal("Ponedeljak 08:00–16:00", "Nedelja Zatvoreno");
    }

    [Fact]
    public async Task MissingShopShowsNotFound()
    {
        ShopsApi.GetShopByIdAsync(ShopId, Arg.Any<CancellationToken>())
            .ThrowsAsync(await ApiExceptions.ProblemAsync(HttpStatusCode.NotFound, "Shop was not found."));

        var cut = Render<ShopDetails>(p => p.Add(c => c.ShopId, ShopId));

        cut.Find(".error").TextContent.Should().Be("Mesara nije pronađena.");
    }

    [Fact]
    public void UnreachableServerShowsAnError()
    {
        ShopsApi.GetShopByIdAsync(ShopId, Arg.Any<CancellationToken>()).ThrowsAsync(new HttpRequestException("offline"));

        var cut = Render<ShopDetails>(p => p.Add(c => c.ShopId, ShopId));

        cut.Find(".error").TextContent.Should().Be(ApiErrorMessage.Unreachable);
    }

    [Fact]
    public void ProductsOfTheShopReplaceThePlaceholder()
    {
        ShopsApi.GetShopByIdAsync(ShopId, Arg.Any<CancellationToken>()).Returns(Shop);
        ProductsApi.ListShopProductsAsync(ShopId, Arg.Any<ProductCategory?>(), Arg.Any<CancellationToken>())
            .Returns([new ProductDto { ProductId = Guid.NewGuid(), ShopId = ShopId, Name = "Biftek", Category = ProductCategory.Beef, Price = 1290m, Unit = ProductUnit.Kilogram, IsAvailable = true }]);

        var cut = Render<ShopDetails>(p => p.Add(c => c.ShopId, ShopId));

        cut.Find(".shop-products h2").TextContent.Should().Be("Ponuda");
        cut.Find(".product-price").TextContent.Should().Be("1.290,00 RSD / kg");
        cut.Markup.Should().NotContain("uskoro stiže");
    }

    [Fact]
    public void BackLinkIsBaseRelative()
    {
        ShopsApi.GetShopByIdAsync(ShopId, Arg.Any<CancellationToken>()).Returns(Shop);

        var cut = Render<ShopDetails>(p => p.Add(c => c.ShopId, ShopId));

        cut.Find("a.back").GetAttribute("href").Should().Be("shops");
    }
}
