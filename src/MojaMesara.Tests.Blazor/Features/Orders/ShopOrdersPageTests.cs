using System.Net;
using AwesomeAssertions;
using Bunit;
using MojaMesara.Contracts.Orders;
using MojaMesara.UI.Features.Orders.Pages;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace MojaMesara.Tests.Blazor.Features.Orders;

[Trait("Category", "Blazor")]
public sealed class ShopOrdersPageTests : UiTestContext
{
    [Fact]
    public void ListsAllOrdersFirstWithPickupStatusAndTotal()
    {
        var order = OrderUiData.Summary(OrderStatus.Placed, 2385.83m);
        OrdersApi.ListShopOrdersAsync(null, Arg.Any<CancellationToken>()).Returns([order]);

        var cut = Render<ShopOrders>();

        cut.Find(".order-row-title").TextContent.Should().Be("Utorak, 3. mart u 12:00");
        cut.Find(".order-row .status-badge").TextContent.Should().Contain("Primljena");
        cut.Find(".order-row-total").TextContent.Should().Be("2.385,83 RSD");
        cut.Find(".order-row").GetAttribute("href").Should().Be($"my-shop/orders/{order.OrderId}");
        cut.Find(".chip").GetAttribute("aria-pressed").Should().Be("true");
    }

    [Fact]
    public async Task AStatusChipAsksTheServerForThatStatus()
    {
        var ready = OrderUiData.Summary(OrderStatus.Ready, 450m);
        OrdersApi.ListShopOrdersAsync(OrderStatus.Ready, Arg.Any<CancellationToken>()).Returns([ready]);
        var cut = Render<ShopOrders>();

        await cut.InvokeAsync(() => cut.Find(".chip[data-status=Ready]").Click());

        await OrdersApi.Received(1).ListShopOrdersAsync(OrderStatus.Ready, Arg.Any<CancellationToken>());
        cut.Find(".chip[data-status=Ready]").GetAttribute("aria-pressed").Should().Be("true");
        cut.FindAll(".order-row").Should().ContainSingle();
    }

    [Fact]
    public void ChipsNameEveryStatus()
    {
        var cut = Render<ShopOrders>();

        cut.FindAll(".chip").Select(c => c.TextContent).Should().Equal("Sve", "Primljene", "Spremne", "Preuzete", "Otkazane");
    }

    [Fact]
    public void NoOrdersYetPointsToTheProducts()
    {
        var cut = Render<ShopOrders>();

        cut.Find(".empty-state h2").TextContent.Should().Be("Još nema porudžbina");
        cut.Find(".to-products").GetAttribute("href").Should().Be("my-shop/products");
    }

    [Fact]
    public async Task AnEmptyFilterOffersToShowAll()
    {
        var cut = Render<ShopOrders>();

        await cut.InvokeAsync(() => cut.Find(".chip[data-status=Cancelled]").Click());

        cut.Find(".empty-state h2").TextContent.Should().Be("Nema porudžbina sa statusom „Otkazana“");
        cut.Find(".show-all").Should().NotBeNull();
    }

    [Fact]
    public async Task OwnerWithoutShopIsSentToCreateIt()
    {
        OrdersApi.ListShopOrdersAsync(Arg.Any<OrderStatus?>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(await ApiExceptions.ProblemAsync(HttpStatusCode.NotFound, "Još nemaš mesaru."));

        var cut = Render<ShopOrders>();

        cut.Find(".no-shop h2").TextContent.Should().Be("Prvo otvori svoju mesaru");
        cut.Find(".open-shop").GetAttribute("href").Should().Be("my-shop");
        cut.FindAll(".chip").Should().BeEmpty();
    }
}
