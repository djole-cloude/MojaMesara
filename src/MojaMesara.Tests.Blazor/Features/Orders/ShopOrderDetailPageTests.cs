using System.Net;
using AwesomeAssertions;
using Bunit;
using MojaMesara.Contracts.Orders;
using MojaMesara.UI.Features.Orders.Pages;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace MojaMesara.Tests.Blazor.Features.Orders;

[Trait("Category", "Blazor")]
public sealed class ShopOrderDetailPageTests : UiTestContext
{
    public ShopOrderDetailPageTests() =>
        OrdersApi.GetShopOrderAsync(OrderUiData.OrderId, Arg.Any<CancellationToken>())
            .Returns(OrderUiData.ShopOrder(OrderStatus.Placed, OrderStatus.Ready, OrderStatus.Cancelled));

    [Fact]
    public void ShowsLinesNoteAndTheCustomersEmail()
    {
        var cut = RenderDetail();

        cut.FindAll(".summary-line").Should().HaveCount(2);
        cut.Find(".order-note").TextContent.Should().Contain("Bez kostiju.");
        var email = cut.Find(".customer-email");
        email.TextContent.Should().Be("kupac@example.test");
        email.GetAttribute("href").Should().Be("mailto:kupac@example.test");
    }

    [Fact]
    public void OffersOneButtonPerStatusTheServerAllows()
    {
        var cut = RenderDetail();

        cut.FindAll(".status-action").Select(b => b.TextContent.Trim()).Should().Equal("Označi kao spremnu", "Otkaži porudžbinu");
    }

    [Fact]
    public async Task MarkingReadyShowsTheNewStatusAndTheNextStep()
    {
        OrdersApi.ChangeShopOrderStatusAsync(OrderUiData.OrderId, Arg.Is<ChangeOrderStatusRequest>(r => r.Status == OrderStatus.Ready), Arg.Any<CancellationToken>())
            .Returns(OrderUiData.ShopOrder(OrderStatus.Ready, OrderStatus.PickedUp, OrderStatus.Cancelled));
        var cut = RenderDetail();

        await cut.InvokeAsync(() => cut.Find(".status-action[data-next=Ready]").Click());

        cut.Find(".status-changed").TextContent.Should().Contain("Spremna");
        cut.Find(".status-badge").TextContent.Should().Contain("Spremna");
        cut.FindAll(".status-action").Select(b => b.TextContent.Trim()).Should().Equal("Označi kao preuzetu", "Otkaži porudžbinu");
    }

    [Fact]
    public async Task CancellingAsksForConfirmationFirst()
    {
        OrdersApi.ChangeShopOrderStatusAsync(OrderUiData.OrderId, Arg.Any<ChangeOrderStatusRequest>(), Arg.Any<CancellationToken>())
            .Returns(OrderUiData.ShopOrder(OrderStatus.Cancelled));
        var cut = RenderDetail();

        await cut.InvokeAsync(() => cut.Find(".status-action[data-next=Cancelled]").Click());
        await OrdersApi.DidNotReceiveWithAnyArgs().ChangeShopOrderStatusAsync(default, default!, Xunit.TestContext.Current.CancellationToken);
        await cut.InvokeAsync(() => cut.Find(".confirm-cancel .confirm").Click());

        await OrdersApi.Received(1).ChangeShopOrderStatusAsync(
            OrderUiData.OrderId, Arg.Is<ChangeOrderStatusRequest>(r => r.Status == OrderStatus.Cancelled), Arg.Any<CancellationToken>());
        cut.FindAll(".status-action").Should().BeEmpty();
    }

    [Fact]
    public async Task ARefusedStepShowsTheServersMessage()
    {
        OrdersApi.ChangeShopOrderStatusAsync(OrderUiData.OrderId, Arg.Any<ChangeOrderStatusRequest>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(await ApiExceptions.ProblemAsync(HttpStatusCode.Conflict, "Porudžbina ne može preći u taj status iz trenutnog."));
        var cut = RenderDetail();

        await cut.InvokeAsync(() => cut.Find(".status-action[data-next=Ready]").Click());

        cut.Find(".action-error").TextContent.Should().Be("Porudžbina ne može preći u taj status iz trenutnog.");
        cut.Find(".status-action[data-next=Ready]").HasAttribute("disabled").Should().BeFalse();
    }

    [Fact]
    public async Task AnotherShopsOrderIsNotFound()
    {
        OrdersApi.GetShopOrderAsync(OrderUiData.OrderId, Arg.Any<CancellationToken>())
            .ThrowsAsync(await ApiExceptions.ProblemAsync(HttpStatusCode.NotFound, "x"));

        var cut = RenderDetail();

        cut.Find(".load-error").TextContent.Should().Be("Porudžbina nije pronađena.");
        cut.FindAll(".customer-email").Should().BeEmpty();
    }

    private IRenderedComponent<ShopOrderDetail> RenderDetail() =>
        Render<ShopOrderDetail>(p => p.Add(c => c.OrderId, OrderUiData.OrderId));
}
