using AwesomeAssertions;
using Bunit;
using MojaMesara.UI.Features.Orders.Pages;

namespace MojaMesara.Tests.Blazor.Features.Orders;

[Trait("Category", "Blazor")]
public sealed class BasketPageTests : UiTestContext
{
    [Fact]
    public void EmptyBasketPointsToTheShops()
    {
        var cut = Render<Basket>();

        cut.Find(".empty-state h2").TextContent.Should().Be("Korpa je prazna");
        cut.Find(".find-shop").GetAttribute("href").Should().Be("shops");
    }

    [Fact]
    public void ListsOneBasketPerShopWithCountAndEstimatedTotal()
    {
        Basket.Put(OrderUiData.Product("Biftek", 1290m), "Kod Mileta", 1.5m);
        Basket.Put(OrderUiData.Product("Kobasica", 990m, shopId: Guid.NewGuid()), "Druga mesara", 1m);

        var cut = Render<Basket>();

        cut.FindAll(".shop-basket h2").Select(h => h.TextContent).Should().Equal("Kod Mileta", "Druga mesara");
        cut.FindAll(".shop-basket p")[0].TextContent.Should().Be("1 proizvod · 1.935,00 RSD");
    }

    [Fact]
    public void EachBasketContinuesToItsShopsCheckout()
    {
        Basket.Put(OrderUiData.Product("Biftek", 1290m), "Kod Mileta", 1m);

        var cut = Render<Basket>();

        cut.Find(".order-shop").GetAttribute("href").Should().Be($"checkout/{OrderUiData.ShopId}");
    }

    [Fact]
    public async Task EmptyingABasketRemovesIt()
    {
        Basket.Put(OrderUiData.Product("Biftek", 1290m), "Kod Mileta", 1m);
        var cut = Render<Basket>();

        await cut.InvokeAsync(() => cut.Find(".clear-shop").Click());

        cut.FindAll(".shop-basket").Should().BeEmpty();
        cut.Find(".empty-state").Should().NotBeNull();
    }
}
