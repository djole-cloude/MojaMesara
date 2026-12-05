using AwesomeAssertions;
using Bunit;
using MojaMesara.Contracts.Account;
using MojaMesara.Contracts.Products;
using MojaMesara.UI.Features.Products.Components;
using NSubstitute;

namespace MojaMesara.Tests.Blazor.Features.Orders;

/// <summary>The basket controls on a shop's product cards, per kind of visitor.</summary>
[Trait("Category", "Blazor")]
public sealed class ShopProductsBasketTests : UiTestContext
{
    private readonly ProductDto _biftek = OrderUiData.Product("Biftek", 2490m);
    private readonly ProductDto _cevapi = OrderUiData.Product("Ćevapi", 45m, ProductUnit.Piece);
    private readonly ProductDto _kulen = OrderUiData.Product("Kulen", 189.9m, ProductUnit.HundredGrams, available: false);

    public ShopProductsBasketTests() =>
        ProductsApi.ListShopProductsAsync(OrderUiData.ShopId, Arg.Any<ProductCategory?>(), Arg.Any<CancellationToken>())
            .Returns([_biftek, _cevapi, _kulen]);

    [Fact]
    public void CustomerGetsAStepperAndAnAddButtonOnAvailableProductsOnly()
    {
        AsCustomer();

        var cut = RenderProducts();

        cut.FindAll(".add-to-basket").Should().HaveCount(2);
        cut.Find($"li[data-product='{_kulen.ProductId}']").QuerySelector(".add-to-basket").Should().BeNull();
        cut.Find($"li[data-product='{_biftek.ProductId}'] .stepper-value").TextContent.Should().Be("0,5 kg");
        cut.Find($"li[data-product='{_cevapi.ProductId}'] .stepper-value").TextContent.Should().Be("1 kom.");
    }

    [Fact]
    public async Task AddingPutsTheChosenQuantityInThisShopsBasket()
    {
        AsCustomer();
        var cut = RenderProducts();
        var card = $"li[data-product='{_biftek.ProductId}']";

        await cut.InvokeAsync(() => cut.Find($"{card} .step-up").Click());
        await cut.InvokeAsync(() => cut.Find($"{card} .add-to-basket").Click());

        var basket = Basket.For(OrderUiData.ShopId)!;
        basket.ShopName.Should().Be("Mesara Kod Mileta");
        basket.Lines.Should().ContainSingle().Which.Quantity.Should().Be(0.6m);
        cut.Find($"{card} .in-basket").TextContent.Should().Contain("0,6 kg");
        cut.Find($"{card} .add-to-basket").TextContent.Should().Be("Izmeni količinu");
    }

    [Fact]
    public async Task TheBasketBarLinksToThisShopsCheckout()
    {
        AsCustomer();
        var cut = RenderProducts();

        await cut.InvokeAsync(() => cut.Find($"li[data-product='{_cevapi.ProductId}'] .add-to-basket").Click());

        cut.Find(".basket-bar").TextContent.Should().Contain("1 proizvod").And.Contain("45,00 RSD");
        cut.Find(".checkout-link").GetAttribute("href").Should().Be($"checkout/{OrderUiData.ShopId}");
    }

    [Fact]
    public void TheBasketBarIsThereBeforeTheFirstProductSoNothingMoves()
    {
        AsCustomer();

        var cut = RenderProducts();

        cut.Find(".basket-bar .basket-empty").TextContent.Should().StartWith("Korpa za ovu mesaru je prazna");
        cut.FindAll(".checkout-link").Should().BeEmpty();
    }

    [Fact]
    public void AnonymousVisitorIsSentToSignInAndBack()
    {
        var cut = RenderProducts();

        cut.FindAll(".add-to-basket").Should().BeEmpty();
        var links = cut.FindAll(".sign-in-to-order");
        links.Should().HaveCount(2);
        links[0].GetAttribute("href").Should().Be($"account/login?returnUrl=shops%2F{OrderUiData.ShopId}");
    }

    [Fact]
    public void ShopOwnerSeesNoBasketControls()
    {
        Authorization.SetAuthorized("mesar@example.test");
        Authorization.SetRoles(AuthRoles.ShopOwner);

        var cut = RenderProducts();

        cut.FindAll(".add-to-basket").Should().BeEmpty();
        cut.FindAll(".sign-in-to-order").Should().BeEmpty();
        cut.FindAll(".basket-bar").Should().BeEmpty();
    }

    [Fact]
    public void AProductAlreadyInTheBasketStartsAtItsQuantity()
    {
        AsCustomer();
        Basket.Put(_biftek, "Mesara Kod Mileta", 2.3m);

        var cut = RenderProducts();

        cut.Find($"li[data-product='{_biftek.ProductId}'] .stepper-value").TextContent.Should().Be("2,3 kg");
        cut.Find(".basket-bar").Should().NotBeNull();
    }

    private void AsCustomer()
    {
        Authorization.SetAuthorized("kupac@example.test");
        Authorization.SetRoles(AuthRoles.Customer);
    }

    private IRenderedComponent<ShopProducts> RenderProducts() =>
        Render<ShopProducts>(p => p.Add(c => c.ShopId, OrderUiData.ShopId).Add(c => c.ShopName, "Mesara Kod Mileta"));
}
