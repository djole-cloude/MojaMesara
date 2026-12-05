using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components;
using MojaMesara.Contracts.Orders;
using MojaMesara.UI.Features.Orders.Components;

namespace MojaMesara.Tests.Blazor.Features.Orders;

[Trait("Category", "Blazor")]
public sealed class OrderSummaryTests : UiTestContext
{
    [Fact]
    public void ShowsShopAndPickupInBelgradeTime()
    {
        var cut = Summary(OrderUiData.Order());

        cut.Find("h2").TextContent.Should().Be("Mesara Kod Mileta");
        cut.Find(".order-pickup").TextContent.Should().Contain("Utorak, 3. mart u 12:00");
    }

    [Fact]
    public void ListsEveryLineWithQuantityAndTheCopiedPrice()
    {
        var cut = Summary(OrderUiData.Order());

        cut.FindAll(".summary-line .order-line-name").Select(n => n.TextContent).Should().Equal("Juneći biftek", "Ćevapi");
        cut.FindAll(".summary-line .quantity").Select(n => n.TextContent).Should().Equal("1,5 kg", "10 kom.");
        cut.FindAll(".summary-line .order-line-price")[0].TextContent.Should().Be("1.290,55 RSD / kg");
        cut.FindAll(".summary-line .amount").Select(n => n.TextContent).Should().Equal("1.935,83 RSD", "450,00 RSD");
    }

    [Fact]
    public void ShowsTheTotalLikeTheCatalog()
    {
        var cut = Summary(OrderUiData.Order());

        cut.Find(".order-total-value").TextContent.Should().Be("2.385,83 RSD");
    }

    [Theory]
    [InlineData(OrderStatus.Placed, "Primljena", "status-placed")]
    [InlineData(OrderStatus.Ready, "Spremna", "status-ready")]
    [InlineData(OrderStatus.PickedUp, "Preuzeta", "status-picked-up")]
    [InlineData(OrderStatus.Cancelled, "Otkazana", "status-cancelled")]
    public void StatusBadgeCarriesTextNotOnlyColor(OrderStatus status, string text, string cssClass)
    {
        var badge = Summary(OrderUiData.Order(status)).Find(".status-badge");

        badge.TextContent.Should().Contain(text);
        badge.ClassList.Should().Contain(cssClass);
    }

    [Fact]
    public void ShowsTheNoteOnlyWhenThereIsOne()
    {
        Summary(OrderUiData.Order()).Find(".order-note").TextContent.Should().Contain("Bez kostiju.");
        Summary(OrderUiData.Order(note: null)).FindAll(".order-note").Should().BeEmpty();
    }

    [Fact]
    public void RendersTheActionsGivenAsChildContent()
    {
        var cut = Render<OrderSummary>(p => p
            .Add(c => c.Order, OrderUiData.Order())
            .Add(c => c.ChildContent, (RenderFragment)(builder => builder.AddMarkupContent(0, "<button class=\"act\">Akcija</button>"))));

        cut.Find("button.act").TextContent.Should().Be("Akcija");
    }

    private IRenderedComponent<OrderSummary> Summary(OrderDto order) =>
        Render<OrderSummary>(p => p.Add(c => c.Order, order));
}
