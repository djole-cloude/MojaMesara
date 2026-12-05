using System.Net;
using AwesomeAssertions;
using Bunit;
using MojaMesara.Contracts.Orders;
using MojaMesara.UI.Features.Orders.Pages;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace MojaMesara.Tests.Blazor.Features.Orders;

[Trait("Category", "Blazor")]
public sealed class MyOrdersPageTests : UiTestContext
{
    [Fact]
    public void EmptyListSuggestsFindingAShop()
    {
        var cut = Render<MyOrders>();

        cut.Find(".empty-state h2").TextContent.Should().Be("Još nemaš porudžbina");
        cut.Find(".find-shop").GetAttribute("href").Should().Be("shops");
    }

    [Fact]
    public void ListsOrdersInTheServersOrderWithStatusPickupAndTotal()
    {
        var later = OrderUiData.Summary(OrderStatus.Ready, 450m, hoursAhead: 24);
        var earlier = OrderUiData.Summary(OrderStatus.Placed, 1935.83m);
        OrdersApi.ListMyOrdersAsync(Arg.Any<CancellationToken>()).Returns([later, earlier]);

        var cut = Render<MyOrders>();

        cut.FindAll(".order-row .status-badge").Select(b => b.TextContent.Trim()).Should().Equal("✓ Spremna", "● Primljena");
        cut.FindAll(".order-row-total").Select(t => t.TextContent).Should().Equal("450,00 RSD", "1.935,83 RSD");
        cut.FindAll(".order-row-pickup")[1].TextContent.Should().Be("Preuzimanje: Utorak, 3. mart u 12:00");
    }

    [Fact]
    public void EachRowOpensItsOrder()
    {
        var order = OrderUiData.Summary(OrderStatus.Placed, 100m);
        OrdersApi.ListMyOrdersAsync(Arg.Any<CancellationToken>()).Returns([order]);

        var cut = Render<MyOrders>();

        cut.Find(".order-row").GetAttribute("href").Should().Be($"my-orders/{order.OrderId}");
    }

    [Fact]
    public void AnUnreachableServerIsShownInSerbian()
    {
        OrdersApi.ListMyOrdersAsync(Arg.Any<CancellationToken>()).ThrowsAsync(new HttpRequestException("down"));

        var cut = Render<MyOrders>();

        cut.Find(".load-error").TextContent.Should().StartWith("Server trenutno nije dostupan");
    }

    [Fact]
    public async Task AProblemDetailsErrorShowsItsMessage()
    {
        OrdersApi.ListMyOrdersAsync(Arg.Any<CancellationToken>())
            .ThrowsAsync(await ApiExceptions.ProblemAsync(HttpStatusCode.Unauthorized, "Prijavi se da bi video svoje porudžbine."));

        var cut = Render<MyOrders>();

        cut.Find(".load-error").TextContent.Should().Be("Prijavi se da bi video svoje porudžbine.");
    }
}
