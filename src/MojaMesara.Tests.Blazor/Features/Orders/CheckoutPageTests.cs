using System.Net;
using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using MojaMesara.Contracts.Account;
using MojaMesara.Contracts.Orders;
using MojaMesara.Contracts.Products;
using MojaMesara.UI.Features.Orders.Pages;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace MojaMesara.Tests.Blazor.Features.Orders;

[Trait("Category", "Blazor")]
public sealed class CheckoutPageTests : UiTestContext
{
    private readonly ProductDto _biftek = OrderUiData.Product("Biftek", 1290.55m);
    private readonly ProductDto _cevapi = OrderUiData.Product("Ćevapi", 45m, ProductUnit.Piece);

    public CheckoutPageTests()
    {
        Authorization.SetAuthorized("kupac@example.test");
        Authorization.SetRoles(AuthRoles.Customer);
        Time.SetUtcNow(OrderUiData.MondayMorning);
        ShopsApi.GetShopByIdAsync(OrderUiData.ShopId, Arg.Any<CancellationToken>()).Returns(OrderUiData.Shop());
        OrdersApi.PlaceOrderAsync(Arg.Any<PlaceOrderRequest>(), Arg.Any<CancellationToken>()).Returns(OrderUiData.Order());
    }

    [Fact]
    public void ShowsTheShopsBasketLinesAndTotal()
    {
        FillBasket();

        var cut = RenderCheckout();

        cut.Find("h1").TextContent.Should().Be("Mesara Kod Mileta");
        cut.FindAll(".order-line-name").Select(n => n.TextContent).Should().Equal("Biftek", "Ćevapi");
        cut.FindAll(".order-line-total").Select(n => n.TextContent).Should().Equal("1.935,83 RSD", "450,00 RSD");
        cut.Find(".total").TextContent.Should().Be("2.385,83 RSD");
    }

    [Fact]
    public void EmptyBasketLeadsBackToTheShop()
    {
        var cut = RenderCheckout();

        cut.Find(".empty-state h2").TextContent.Should().Be("Korpa za ovu mesaru je prazna");
        cut.Find(".to-shop").GetAttribute("href").Should().Be($"shops/{OrderUiData.ShopId}");
        cut.FindAll(".place-order").Should().BeEmpty();
    }

    [Fact]
    public void OffersOpenDaysAndTheFirstDaysSlots()
    {
        FillBasket();

        var cut = RenderCheckout();

        cut.FindAll("#pickup-day option").Select(o => o.TextContent).Should().Equal("Ponedeljak, 2. mart", "Sreda, 4. mart");
        var times = cut.FindAll("#pickup-time option").Select(o => o.GetAttribute("value")).ToList();
        times[0].Should().BeEmpty();
        times[1].Should().Be("09:00", "07:00 in Belgrade plus the two-hour lead time");
        times[^1].Should().Be("15:30");
    }

    [Fact]
    public void ChoosingAnotherDayShowsItsSlots()
    {
        FillBasket();
        var cut = RenderCheckout();

        cut.Find("#pickup-day").Change("2026-03-04");

        cut.FindAll("#pickup-time option").Skip(1).Select(o => o.TextContent).Should().Equal("09:00", "09:30", "10:00", "10:30", "11:00", "11:30");
    }

    [Fact]
    public async Task OrderingWithoutATimeAsksForOneAndSendsNothing()
    {
        FillBasket();
        var cut = RenderCheckout();

        await cut.InvokeAsync(() => cut.Find("form").Submit());

        cut.Find(".slot-error").TextContent.Should().Be("Izaberi vreme preuzimanja.");
        await OrdersApi.DidNotReceiveWithAnyArgs().PlaceOrderAsync(default!, Xunit.TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task PlacingSendsQuantitiesTheUtcSlotAndTheNoteThenOpensTheOrder()
    {
        FillBasket();
        var cut = RenderCheckout();
        cut.Find("#pickup-day").Change("2026-03-04");
        cut.Find("#pickup-time").Change("10:30");
        cut.Find("#order-note").Change("Isecite na šnicle.");

        await cut.InvokeAsync(() => cut.Find("form").Submit());

        await OrdersApi.Received(1).PlaceOrderAsync(
            Arg.Is<PlaceOrderRequest>(r =>
                r.ShopId == OrderUiData.ShopId
                && r.PickupAt == new DateTimeOffset(2026, 3, 4, 9, 30, 0, TimeSpan.Zero)
                && r.Note == "Isecite na šnicle."
                && r.Lines.Count == 2
                && r.Lines[0].ProductId == _biftek.ProductId && r.Lines[0].Quantity == 1.5m
                && r.Lines[1].Quantity == 10m),
            Arg.Any<CancellationToken>());
        Basket.For(OrderUiData.ShopId).Should().BeNull();
        Services.GetRequiredService<NavigationManager>().Uri.Should().EndWith($"my-orders/{OrderUiData.OrderId}?placed=true");
    }

    [Fact]
    public async Task AFailedOrderShowsTheServersMessageAndKeepsTheBasket()
    {
        FillBasket();
        OrdersApi.PlaceOrderAsync(Arg.Any<PlaceOrderRequest>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(await ApiExceptions.ProblemAsync(HttpStatusCode.BadRequest, "„Biftek“ trenutno nema na stanju."));
        var cut = RenderCheckout();
        cut.Find("#pickup-time").Change("09:00");

        await cut.InvokeAsync(() => cut.Find("form").Submit());

        cut.Find(".place-error").TextContent.Should().Be("„Biftek“ trenutno nema na stanju.");
        Basket.For(OrderUiData.ShopId)!.Lines.Should().HaveCount(2);
        cut.Find(".place-order").HasAttribute("disabled").Should().BeFalse();
    }

    [Fact]
    public async Task ChangingAQuantityUpdatesTheBasketAndTheTotal()
    {
        FillBasket();
        var cut = RenderCheckout();

        await cut.InvokeAsync(() => cut.Find($"li[data-product='{_cevapi.ProductId}'] .step-down").Click());

        Basket.QuantityOf(OrderUiData.ShopId, _cevapi.ProductId).Should().Be(9m);
        cut.Find(".total").TextContent.Should().Be("2.340,83 RSD");
    }

    [Fact]
    public async Task UnknownShopShowsNotFound()
    {
        FillBasket();
        ShopsApi.GetShopByIdAsync(OrderUiData.ShopId, Arg.Any<CancellationToken>())
            .ThrowsAsync(await ApiExceptions.ProblemAsync(HttpStatusCode.NotFound, "x"));

        var cut = RenderCheckout();

        cut.Find(".load-error").TextContent.Should().Be("Mesara nije pronađena.");
    }

    private void FillBasket()
    {
        Basket.Put(_biftek, "Mesara Kod Mileta", 1.5m);
        Basket.Put(_cevapi, "Mesara Kod Mileta", 10m);
    }

    private IRenderedComponent<Checkout> RenderCheckout() =>
        Render<Checkout>(p => p.Add(c => c.ShopId, OrderUiData.ShopId));
}
