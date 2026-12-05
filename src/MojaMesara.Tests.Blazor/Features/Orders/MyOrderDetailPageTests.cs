using System.Net;
using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using MojaMesara.Contracts.Orders;
using MojaMesara.UI.Features.Orders.Pages;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace MojaMesara.Tests.Blazor.Features.Orders;

[Trait("Category", "Blazor")]
public sealed class MyOrderDetailPageTests : UiTestContext
{
    public MyOrderDetailPageTests() =>
        OrdersApi.GetMyOrderAsync(OrderUiData.OrderId, Arg.Any<CancellationToken>()).Returns(OrderUiData.Order());

    [Fact]
    public void ShowsTheOrderSummary()
    {
        var cut = RenderDetail();

        cut.Find("h1").TextContent.Should().Be("Porudžbina");
        cut.Find(".order-total-value").TextContent.Should().Be("2.385,83 RSD");
        cut.FindAll(".placed-banner").Should().BeEmpty();
        cut.Find(".to-shop").GetAttribute("href").Should().Be($"shops/{OrderUiData.ShopId}");
    }

    [Fact]
    public void AfterCheckoutItConfirmsThatTheOrderWasSent()
    {
        Services.GetRequiredService<NavigationManager>().NavigateTo($"my-orders/{OrderUiData.OrderId}?placed=true");

        var cut = RenderDetail();

        cut.Find("h1").TextContent.Should().Be("Porudžbina je poslata");
        cut.Find(".placed-banner").TextContent.Should().Contain("Mesara je primila tvoju porudžbinu");
    }

    [Fact]
    public async Task CancellingAsksFirstThenShowsTheNewStatus()
    {
        OrdersApi.CancelMyOrderAsync(OrderUiData.OrderId, Arg.Any<CancellationToken>())
            .Returns(OrderUiData.Order(OrderStatus.Cancelled, canCancel: false));
        var cut = RenderDetail();

        await cut.InvokeAsync(() => cut.Find(".cancel-order").Click());
        await OrdersApi.DidNotReceiveWithAnyArgs().CancelMyOrderAsync(default, Xunit.TestContext.Current.CancellationToken);
        await cut.InvokeAsync(() => cut.Find(".confirm-cancel .confirm").Click());

        cut.Find(".status-badge").TextContent.Should().Contain("Otkazana");
        cut.FindAll(".cancel-order").Should().BeEmpty();
    }

    [Fact]
    public void AReadyOrderOffersNoCancel()
    {
        OrdersApi.GetMyOrderAsync(OrderUiData.OrderId, Arg.Any<CancellationToken>()).Returns(OrderUiData.Order(OrderStatus.Ready, canCancel: false));

        var cut = RenderDetail();

        cut.FindAll(".cancel-order").Should().BeEmpty();
    }

    [Fact]
    public async Task ACancelRefusedByTheServerShowsWhy()
    {
        OrdersApi.CancelMyOrderAsync(OrderUiData.OrderId, Arg.Any<CancellationToken>())
            .ThrowsAsync(await ApiExceptions.ProblemAsync(HttpStatusCode.Conflict, "Porudžbinu možeš otkazati samo dok je primljena."));
        var cut = RenderDetail();

        await cut.InvokeAsync(() => cut.Find(".cancel-order").Click());
        await cut.InvokeAsync(() => cut.Find(".confirm-cancel .confirm").Click());

        cut.Find(".action-error").TextContent.Should().Be("Porudžbinu možeš otkazati samo dok je primljena.");
        cut.Find(".status-badge").TextContent.Should().Contain("Primljena");
    }

    [Fact]
    public async Task AnotherCustomersOrderIsNotFound()
    {
        OrdersApi.GetMyOrderAsync(OrderUiData.OrderId, Arg.Any<CancellationToken>())
            .ThrowsAsync(await ApiExceptions.ProblemAsync(HttpStatusCode.NotFound, "Porudžbina nije pronađena."));

        var cut = RenderDetail();

        cut.Find(".load-error").TextContent.Should().Be("Porudžbina nije pronađena.");
        cut.FindAll(".order-summary").Should().BeEmpty();
    }

    private IRenderedComponent<MyOrderDetail> RenderDetail() =>
        Render<MyOrderDetail>(p => p.Add(c => c.OrderId, OrderUiData.OrderId));
}
