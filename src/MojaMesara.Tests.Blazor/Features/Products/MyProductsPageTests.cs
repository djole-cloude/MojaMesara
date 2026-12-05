using System.Net;
using AwesomeAssertions;
using Bunit;
using MojaMesara.Contracts.Products;
using MojaMesara.UI.Authentication;
using MojaMesara.UI.Features.Products;
using MojaMesara.UI.Features.Products.Pages;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace MojaMesara.Tests.Blazor.Features.Products;

[Trait("Category", "Blazor")]
public sealed class MyProductsPageTests : UiTestContext
{
    private static readonly Guid BiftekId = new("11111111-0000-0000-0000-000000000001");
    private static readonly Guid VratId = new("11111111-0000-0000-0000-000000000002");

    private static List<MyProductDto> Existing =>
    [
        Mine(BiftekId, "Biftek", 2490m),
        Mine(VratId, "Vrat", 890m, isAvailable: false),
    ];

    [Fact]
    public void ListsTheOwnersProductsWithPriceAndAvailability()
    {
        GivenProducts(Existing);

        var cut = Render<MyProducts>();

        cut.FindAll(".my-product .product-name").Select(n => n.TextContent).Should().Equal("Biftek", "Vrat");
        Row(cut, BiftekId).QuerySelector(".product-meta")!.TextContent.Should().Be("Junetina · 2.490,00 RSD / kg");
        Row(cut, BiftekId).QuerySelector("button.toggle")!.GetAttribute("aria-checked").Should().Be("true");
        Row(cut, BiftekId).QuerySelector("button.toggle")!.TextContent.Trim().Should().Be("Na stanju");
        Row(cut, VratId).QuerySelector("button.toggle")!.GetAttribute("aria-checked").Should().Be("false");
        Row(cut, VratId).QuerySelector("button.toggle")!.TextContent.Trim().Should().Be("Nema na stanju");
        Row(cut, VratId).QuerySelector(".unavailable-badge")!.TextContent.Should().Be("Trenutno nema");
    }

    [Fact]
    public async Task OwnerWithoutShopIsSentToCreateItFirst()
    {
        ProductsApi.ListMyProductsAsync(Arg.Any<CancellationToken>())
            .ThrowsAsync(await ApiExceptions.ProblemAsync(HttpStatusCode.NotFound, "You have no shop yet."));

        var cut = Render<MyProducts>();

        cut.Find(".no-shop h2").TextContent.Should().Be("Prvo otvori svoju mesaru");
        cut.Find("a.open-shop").GetAttribute("href").Should().Be("my-shop");
        cut.FindAll("button.add-product").Should().BeEmpty();
    }

    [Fact]
    public void EmptyListInvitesTheFirstProduct()
    {
        GivenProducts([]);

        var cut = Render<MyProducts>();

        cut.Find(".products-empty p").TextContent.Should().StartWith("Još nemaš nijedan proizvod.");
        cut.Find("button.add-product").TextContent.Should().Contain("Dodaj proizvod");
    }

    [Fact]
    public void LoadFailureShowsAnError()
    {
        ProductsApi.ListMyProductsAsync(Arg.Any<CancellationToken>()).ThrowsAsync(new HttpRequestException("offline"));

        var cut = Render<MyProducts>();

        cut.Find(".error").TextContent.Should().Be(ApiErrorMessage.Unreachable);
    }

    [Fact]
    public async Task AddingAProductWithACommaPriceSendsItAndListsIt()
    {
        GivenProducts([]);
        ProductsApi.CreateMyProductAsync(Arg.Any<SaveProductRequest>(), Arg.Any<CancellationToken>())
            .Returns(ci => Mine(Guid.NewGuid(), ci.Arg<SaveProductRequest>().Name, ci.Arg<SaveProductRequest>().Price));
        var cut = Render<MyProducts>();

        await cut.InvokeAsync(() => cut.Find("button.add-product").Click());
        await cut.InvokeAsync(() => cut.Find("#product-name").Change("Jagnjeći but"));
        await cut.InvokeAsync(() => cut.Find("#product-category").Change("Lamb"));
        await cut.InvokeAsync(() => cut.Find("#product-unit").Change("HundredGrams"));
        await cut.InvokeAsync(() => cut.Find("#product-price").Change("1.290,50"));
        await cut.InvokeAsync(() => cut.Find("form").Submit());

        await ProductsApi.Received(1).CreateMyProductAsync(
            Arg.Is<SaveProductRequest>(r => r.Name == "Jagnjeći but" && r.Price == 1290.50m
                && r.Category == ProductCategory.Lamb && r.Unit == ProductUnit.HundredGrams && r.IsAvailable),
            Arg.Any<CancellationToken>());
        cut.Find(".success").TextContent.Should().Contain(MyProducts.Created);
        cut.FindAll(".my-product .product-name").Select(n => n.TextContent).Should().Equal("Jagnjeći but");
        cut.FindAll("form").Should().BeEmpty();
    }

    [Fact]
    public async Task PriceWithADotIsAcceptedToo()
    {
        GivenProducts([]);
        ProductsApi.CreateMyProductAsync(Arg.Any<SaveProductRequest>(), Arg.Any<CancellationToken>()).Returns(Mine(Guid.NewGuid(), "Pileći file", 12.5m));
        var cut = Render<MyProducts>();

        await cut.InvokeAsync(() => cut.Find("button.add-product").Click());
        await cut.InvokeAsync(() => cut.Find("#product-name").Change("Pileći file"));
        await cut.InvokeAsync(() => cut.Find("#product-price").Change("12.50"));
        await cut.InvokeAsync(() => cut.Find("form").Submit());

        await ProductsApi.Received(1).CreateMyProductAsync(Arg.Is<SaveProductRequest>(r => r.Price == 12.5m), Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData("abc", PriceInput.NotANumber)]
    [InlineData("0", PriceInput.NotPositive)]
    [InlineData("12,345", PriceInput.TooManyDecimals)]
    [InlineData("", PriceInput.Required)]
    public async Task InvalidPriceShowsWhyAndIsNotSent(string price, string message)
    {
        GivenProducts([]);
        var cut = Render<MyProducts>();

        await cut.InvokeAsync(() => cut.Find("button.add-product").Click());
        await cut.InvokeAsync(() => cut.Find("#product-name").Change("Biftek"));
        await cut.InvokeAsync(() => cut.Find("#product-price").Change(price));
        await cut.InvokeAsync(() => cut.Find("form").Submit());

        cut.Find(".price-error").TextContent.Should().Be(message);
        await ProductsApi.DidNotReceive().CreateMyProductAsync(Arg.Any<SaveProductRequest>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task MissingNameIsNotSent()
    {
        GivenProducts([]);
        var cut = Render<MyProducts>();

        await cut.InvokeAsync(() => cut.Find("button.add-product").Click());
        await cut.InvokeAsync(() => cut.Find("#product-price").Change("100"));
        await cut.InvokeAsync(() => cut.Find("form").Submit());

        cut.FindAll(".validation-message").Select(m => m.TextContent).Should().Contain("Naziv je obavezan.");
        await ProductsApi.DidNotReceive().CreateMyProductAsync(Arg.Any<SaveProductRequest>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task EditingPrefillsTheFormAndSavesTheChanges()
    {
        GivenProducts(Existing);
        ProductsApi.UpdateMyProductAsync(BiftekId, Arg.Any<SaveProductRequest>(), Arg.Any<CancellationToken>())
            .Returns(Mine(BiftekId, "Biftek odležao", 2690m));
        var cut = Render<MyProducts>();

        await cut.InvokeAsync(() => Row(cut, BiftekId).QuerySelector("button.edit")!.Click());
        cut.Find("#product-name").GetAttribute("value").Should().Be("Biftek");
        cut.Find("#product-price").GetAttribute("value").Should().Be("2490,00");
        await cut.InvokeAsync(() => cut.Find("#product-name").Change("Biftek odležao"));
        await cut.InvokeAsync(() => cut.Find("#product-price").Change("2690"));
        await cut.InvokeAsync(() => cut.Find("form").Submit());

        await ProductsApi.Received(1).UpdateMyProductAsync(
            BiftekId, Arg.Is<SaveProductRequest>(r => r.Name == "Biftek odležao" && r.Price == 2690m), Arg.Any<CancellationToken>());
        Row(cut, BiftekId).QuerySelector(".product-name")!.TextContent.Should().Be("Biftek odležao");
        cut.Find(".success").TextContent.Should().Contain(MyProducts.Saved);
    }

    [Fact]
    public async Task CancellingAnEditLeavesTheListUnchanged()
    {
        GivenProducts(Existing);
        var cut = Render<MyProducts>();

        await cut.InvokeAsync(() => Row(cut, BiftekId).QuerySelector("button.edit")!.Click());
        await cut.InvokeAsync(() => cut.Find("#product-name").Change("Nešto drugo"));
        await cut.InvokeAsync(() => cut.Find("button.cancel").Click());

        Row(cut, BiftekId).QuerySelector(".product-name")!.TextContent.Should().Be("Biftek");
        cut.FindAll("form").Should().BeEmpty();
    }

    [Fact]
    public async Task ServerRejectionKeepsTheFormOpenWithTheMessage()
    {
        GivenProducts(Existing);
        ProductsApi.UpdateMyProductAsync(BiftekId, Arg.Any<SaveProductRequest>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(await ApiExceptions.ProblemAsync(HttpStatusCode.BadRequest, "Price can have at most two decimals."));
        var cut = Render<MyProducts>();

        await cut.InvokeAsync(() => Row(cut, BiftekId).QuerySelector("button.edit")!.Click());
        await cut.InvokeAsync(() => cut.Find("form").Submit());

        cut.Find(".form-error").TextContent.Should().Be("Price can have at most two decimals.");
        cut.Find("button.save").HasAttribute("disabled").Should().BeFalse();
        cut.FindAll(".success").Should().BeEmpty();
    }

    [Fact]
    public async Task TogglingAvailabilitySendsTheOppositeStateAndShowsTheResult()
    {
        GivenProducts(Existing);
        ProductsApi.SetMyProductAvailabilityAsync(VratId, Arg.Any<SetProductAvailabilityRequest>(), Arg.Any<CancellationToken>())
            .Returns(Mine(VratId, "Vrat", 890m, isAvailable: true));
        var cut = Render<MyProducts>();

        await cut.InvokeAsync(() => Row(cut, VratId).QuerySelector("button.toggle")!.Click());

        await ProductsApi.Received(1).SetMyProductAvailabilityAsync(
            VratId, Arg.Is<SetProductAvailabilityRequest>(r => r.IsAvailable), Arg.Any<CancellationToken>());
        Row(cut, VratId).QuerySelector("button.toggle")!.GetAttribute("aria-checked").Should().Be("true");
        Row(cut, VratId).QuerySelector(".unavailable-badge").Should().BeNull();
    }

    [Fact]
    public async Task FailedToggleShowsAnErrorAndKeepsTheState()
    {
        GivenProducts(Existing);
        ProductsApi.SetMyProductAvailabilityAsync(VratId, Arg.Any<SetProductAvailabilityRequest>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new HttpRequestException("offline"));
        var cut = Render<MyProducts>();

        await cut.InvokeAsync(() => Row(cut, VratId).QuerySelector("button.toggle")!.Click());

        cut.Find(".row-error").TextContent.Should().Be(ApiErrorMessage.Unreachable);
        Row(cut, VratId).QuerySelector("button.toggle")!.HasAttribute("disabled").Should().BeFalse();
        Row(cut, VratId).QuerySelector("button.toggle")!.GetAttribute("aria-checked").Should().Be("false");
        Row(cut, VratId).QuerySelector(".unavailable-badge").Should().NotBeNull();
    }

    [Fact]
    public async Task DeleteAsksInsideThePageBeforeDeleting()
    {
        GivenProducts(Existing);
        var cut = Render<MyProducts>();

        await cut.InvokeAsync(() => Row(cut, BiftekId).QuerySelector("button.delete")!.Click());

        Row(cut, BiftekId).QuerySelector(".confirm-delete span")!.TextContent.Should().Be("Obrisati „Biftek“?");
        await ProductsApi.DidNotReceive().DeleteMyProductAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());

        await cut.InvokeAsync(() => Row(cut, BiftekId).QuerySelector("button.keep")!.Click());

        Row(cut, BiftekId).QuerySelector(".confirm-delete").Should().BeNull();
        await ProductsApi.DidNotReceive().DeleteMyProductAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ConfirmedDeleteRemovesTheProduct()
    {
        GivenProducts(Existing);
        var cut = Render<MyProducts>();

        await cut.InvokeAsync(() => Row(cut, BiftekId).QuerySelector("button.delete")!.Click());
        await cut.InvokeAsync(() => Row(cut, BiftekId).QuerySelector("button.confirm")!.Click());

        await ProductsApi.Received(1).DeleteMyProductAsync(BiftekId, Arg.Any<CancellationToken>());
        cut.FindAll(".my-product .product-name").Select(n => n.TextContent).Should().Equal("Vrat");
        cut.Find(".success").TextContent.Should().Contain(MyProducts.Deleted);
    }

    [Fact]
    public async Task FailedDeleteKeepsTheProductAndShowsTheMessage()
    {
        GivenProducts(Existing);
        ProductsApi.DeleteMyProductAsync(BiftekId, Arg.Any<CancellationToken>())
            .ThrowsAsync(await ApiExceptions.ProblemAsync(HttpStatusCode.NotFound, "Product was not found."));
        var cut = Render<MyProducts>();

        await cut.InvokeAsync(() => Row(cut, BiftekId).QuerySelector("button.delete")!.Click());
        await cut.InvokeAsync(() => Row(cut, BiftekId).QuerySelector("button.confirm")!.Click());

        cut.Find(".row-error").TextContent.Should().Be("Product was not found.");
        cut.FindAll(".my-product").Should().HaveCount(2);
    }

    private static AngleSharp.Dom.IElement Row(IRenderedComponent<MyProducts> cut, Guid productId) =>
        cut.Find($"li[data-product='{productId}']");

    private void GivenProducts(List<MyProductDto> products) =>
        ProductsApi.ListMyProductsAsync(Arg.Any<CancellationToken>()).Returns(products);

    private static MyProductDto Mine(Guid id, string name, decimal price, bool isAvailable = true) => new()
    {
        ProductId = id,
        Details = new SaveProductRequest
        {
            Name = name,
            Category = ProductCategory.Beef,
            Price = price,
            Unit = ProductUnit.Kilogram,
            IsAvailable = isAvailable,
        },
    };
}
