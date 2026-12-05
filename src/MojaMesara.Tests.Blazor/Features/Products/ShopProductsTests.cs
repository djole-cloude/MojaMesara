using System.Net;
using AwesomeAssertions;
using Bunit;
using MojaMesara.Contracts.Products;
using MojaMesara.UI.Authentication;
using MojaMesara.UI.Features.Products.Components;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace MojaMesara.Tests.Blazor.Features.Products;

[Trait("Category", "Blazor")]
public sealed class ShopProductsTests : UiTestContext
{
    private static readonly Guid ShopId = new("0b8f2c1e-5d4a-4c3b-9a2e-1f0e9d8c7b6a");

    private static readonly ProductDto[] Products =
    [
        Product("Biftek", ProductCategory.Beef, 2490m, ProductUnit.Kilogram),
        Product("Rebarca", ProductCategory.Pork, 790m, ProductUnit.Kilogram),
        Product("Kulen", ProductCategory.CuredMeat, 189.9m, ProductUnit.HundredGrams, isAvailable: false),
    ];

    [Fact]
    public void RendersOneCardPerProductWithNameCategoryAndPrice()
    {
        GivenProducts(Products);

        var cut = Render<ShopProducts>(p => p.Add(c => c.ShopId, ShopId));

        cut.FindAll(".product-name").Select(n => n.TextContent).Should().Equal("Biftek", "Rebarca", "Kulen");
        cut.FindAll(".product-price").Select(n => n.TextContent).Should().Equal("2.490,00 RSD / kg", "790,00 RSD / kg", "189,90 RSD / 100 g");
        cut.FindAll(".product-category")[0].TextContent.Should().Be("Junetina");
    }

    [Fact]
    public void CardImageMatchesTheCategoryAndIsDecorative()
    {
        GivenProducts(Products);

        var cut = Render<ShopProducts>(p => p.Add(c => c.ShopId, ShopId));

        var image = cut.Find("li .product-image");
        image.GetAttribute("src").Should().Be("_content/MojaMesara.UI/images/cat-beef.svg");
        image.GetAttribute("alt").Should().BeEmpty();
    }

    [Fact]
    public void UnavailableProductIsDimmedWithABadge()
    {
        GivenProducts(Products);

        var cut = Render<ShopProducts>(p => p.Add(c => c.ShopId, ShopId));

        var kulen = cut.Find($"li[data-product='{Products[2].ProductId}']");
        kulen.ClassList.Should().Contain("product-unavailable");
        kulen.QuerySelector(".unavailable-badge")!.TextContent.Should().Be("Trenutno nema");
        cut.FindAll(".unavailable-badge").Should().ContainSingle();
    }

    [Fact]
    public void FiltersOfferOnlyCategoriesTheShopHasInFixedOrder()
    {
        GivenProducts(Products);

        var cut = Render<ShopProducts>(p => p.Add(c => c.ShopId, ShopId));

        cut.FindAll(".chip").Select(c => c.TextContent).Should().Equal("Sve", "Junetina", "Svinjetina", "Suhomesnato");
        cut.Find(".chip").GetAttribute("aria-pressed").Should().Be("true");
    }

    [Fact]
    public async Task ChoosingAFilterShowsOnlyThatCategoryAndSveShowsAllAgain()
    {
        GivenProducts(Products);
        var cut = Render<ShopProducts>(p => p.Add(c => c.ShopId, ShopId));

        await cut.InvokeAsync(() => cut.Find(".chip[data-category=Pork]").Click());

        cut.FindAll(".product-name").Select(n => n.TextContent).Should().Equal("Rebarca");
        cut.Find(".chip[data-category=Pork]").GetAttribute("aria-pressed").Should().Be("true");

        await cut.InvokeAsync(() => cut.FindAll(".chip")[0].Click());

        cut.FindAll(".product-name").Should().HaveCount(3);
        await ProductsApi.Received(1).ListShopProductsAsync(ShopId, null, Arg.Any<CancellationToken>());
    }

    [Fact]
    public void ShopWithoutProductsShowsAnEmptyStateWithAWayOn()
    {
        GivenProducts([]);

        var cut = Render<ShopProducts>(p => p.Add(c => c.ShopId, ShopId));

        cut.Find(".products-empty p").TextContent.Should().StartWith("Ova mesara još nije dodala proizvode.");
        cut.Find(".products-empty a").GetAttribute("href").Should().Be("shops");
        cut.FindAll(".chip").Should().BeEmpty();
    }

    [Fact]
    public void UnreachableServerShowsAnError()
    {
        ProductsApi.ListShopProductsAsync(ShopId, Arg.Any<ProductCategory?>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new HttpRequestException("offline"));

        var cut = Render<ShopProducts>(p => p.Add(c => c.ShopId, ShopId));

        cut.Find(".error").TextContent.Should().Be(ApiErrorMessage.Unreachable);
    }

    [Fact]
    public async Task MissingShopShowsNotFound()
    {
        ProductsApi.ListShopProductsAsync(ShopId, Arg.Any<ProductCategory?>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(await ApiExceptions.ProblemAsync(HttpStatusCode.NotFound, "Shop was not found."));

        var cut = Render<ShopProducts>(p => p.Add(c => c.ShopId, ShopId));

        cut.Find(".error").TextContent.Should().Be(ShopProducts.ShopNotFoundMessage);
    }

    private void GivenProducts(ProductDto[] products) =>
        ProductsApi.ListShopProductsAsync(ShopId, Arg.Any<ProductCategory?>(), Arg.Any<CancellationToken>()).Returns(products);

    private static ProductDto Product(string name, ProductCategory category, decimal price, ProductUnit unit, bool isAvailable = true) => new()
    {
        ProductId = Guid.NewGuid(),
        ShopId = ShopId,
        Name = name,
        Category = category,
        Price = price,
        Unit = unit,
        IsAvailable = isAvailable,
    };
}
