using AwesomeAssertions;
using MojaMesara.Contracts.Products;

namespace MojaMesara.Tests.Blazor.Features.Orders;

[Trait("Category", "Blazor")]
public sealed class BasketStateTests : UiTestContext
{
    [Fact]
    public void PutStartsOneBasketPerShop()
    {
        var biftek = OrderUiData.Product("Biftek", 2490m);
        var other = OrderUiData.Product("Kobasica", 990m, shopId: Guid.NewGuid());

        Basket.Put(biftek, "Kod Mileta", 1.5m);
        Basket.Put(other, "Druga mesara", 1m);

        Basket.Baskets.Select(b => b.ShopName).Should().Equal("Kod Mileta", "Druga mesara");
        Basket.LineCount.Should().Be(2);
        Basket.QuantityOf(OrderUiData.ShopId, biftek.ProductId).Should().Be(1.5m);
    }

    [Fact]
    public void PuttingTheSameProductAgainReplacesTheQuantity()
    {
        var biftek = OrderUiData.Product("Biftek", 2490m);

        Basket.Put(biftek, "Kod Mileta", 1.5m);
        Basket.Put(biftek, "Kod Mileta", 0.7m);

        Basket.For(OrderUiData.ShopId)!.Lines.Should().ContainSingle().Which.Quantity.Should().Be(0.7m);
    }

    [Fact]
    public void EstimatedTotalRoundsEachLineLikeTheServer()
    {
        Basket.Put(OrderUiData.Product("Biftek", 1290.55m), "Kod Mileta", 1.5m);
        Basket.Put(OrderUiData.Product("Ćevapi", 45m, ProductUnit.Piece), "Kod Mileta", 10m);

        Basket.For(OrderUiData.ShopId)!.EstimatedTotal.Should().Be(1935.83m + 450m);
    }

    [Fact]
    public void RemovingTheLastLineDropsTheShopsBasket()
    {
        var biftek = OrderUiData.Product("Biftek", 2490m);
        Basket.Put(biftek, "Kod Mileta", 1m);

        Basket.Remove(OrderUiData.ShopId, biftek.ProductId);

        Basket.For(OrderUiData.ShopId).Should().BeNull();
        Basket.LineCount.Should().Be(0);
    }

    [Fact]
    public void ClearEmptiesOnlyThatShop()
    {
        Basket.Put(OrderUiData.Product("Biftek", 2490m), "Kod Mileta", 1m);
        Basket.Put(OrderUiData.Product("Kobasica", 990m, shopId: Guid.NewGuid()), "Druga mesara", 1m);

        Basket.Clear(OrderUiData.ShopId);

        Basket.Baskets.Should().ContainSingle().Which.ShopName.Should().Be("Druga mesara");
    }

    [Fact]
    public void EveryChangeRaisesChanged()
    {
        var raised = 0;
        Basket.Changed += () => raised++;
        var biftek = OrderUiData.Product("Biftek", 2490m);

        Basket.Put(biftek, "Kod Mileta", 1m);
        Basket.SetQuantity(OrderUiData.ShopId, biftek.ProductId, 2m);
        Basket.Remove(OrderUiData.ShopId, biftek.ProductId);
        Basket.Clear(OrderUiData.ShopId);

        raised.Should().Be(3, "clearing an already empty shop changes nothing");
    }

    [Fact]
    public void ASignInChangeEmptiesTheBasket()
    {
        Basket.Put(OrderUiData.Product("Biftek", 2490m), "Kod Mileta", 1m);

        Authorization.SetAuthorized("drugi@example.test");

        Basket.Baskets.Should().BeEmpty();
    }
}
