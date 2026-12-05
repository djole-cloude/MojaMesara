using AwesomeAssertions;
using MojaMesara.Domain.Aggregates.Orders;
using MojaMesara.Domain.Aggregates.Products;
using MojaMesara.Domain.Aggregates.Shops;
using MojaMesara.Tests.Unit.Orders;

namespace MojaMesara.Tests.Unit.Domain.Orders;

[Trait("Category", "Unit")]
public sealed class OrderTests
{
    private static readonly ShopId Shop = ShopId.FromGuid(Guid.NewGuid());

    [Fact]
    public void PlaceCopiesTheLinesInOrderAndSumsTheTotal()
    {
        var order = OrderTestData.NewOrder(lines:
        [
            OrderTestData.Draft("Biftek", 2490m, 0.5m),
            OrderTestData.Draft("Ćevapi", 120m, 10m, ProductUnit.Piece),
        ]);

        order.Lines.Select(l => (l.LineNumber, l.ProductName, l.LineTotal)).Should().Equal((1, "Biftek", 1245m), (2, "Ćevapi", 1200m));
        order.Total.Should().Be(2445m);
        order.Status.Should().Be(OrderStatus.Placed);
        order.CreatedAt.Should().Be(OrderTestData.Now);
        order.ChangedAt.Should().Be(OrderTestData.Now);
    }

    [Theory]
    [InlineData("1.25", "0.1", "0.13")]
    [InlineData("333.33", "1.5", "500.00")]
    [InlineData("1290.99", "0.3", "387.30")]
    public void KilogramLineTotalIsRoundedHalfAwayFromZero(string price, string quantity, string expected)
    {
        var total = OrderLine.TotalOf(Dec(price), Dec(quantity));

        total.Should().Be(Dec(expected));
    }

    [Fact]
    public void WholeQuantityLineTotalIsExact()
    {
        var order = OrderTestData.NewOrder(lines: [OrderTestData.Draft("Kulen", 189.99m, 7m, ProductUnit.HundredGrams)]);

        order.Lines.Single().LineTotal.Should().Be(1329.93m);
    }

    [Fact]
    public void PlaceWithoutLinesIsRejected()
    {
        var act = () => Place(lines: []);

        act.Should().Throw<ArgumentException>().WithMessage("*bar jedan proizvod*");
    }

    [Fact]
    public void PlaceWithTheSameProductTwiceIsRejected()
    {
        var productId = ProductId.FromGuid(Guid.NewGuid());

        var act = () => Place(lines: [OrderTestData.Draft(productId: productId), OrderTestData.Draft(productId: productId)]);

        act.Should().Throw<ArgumentException>().WithMessage("*samo jednom*");
    }

    [Fact]
    public void PlaceAboveTheMaximumTotalIsRejected()
    {
        var act = () => Place(lines: [OrderTestData.Draft(price: 1_000_000m, quantity: 11m, unit: ProductUnit.Piece)]);

        act.Should().Throw<ArgumentException>().WithMessage("*najviše 10000000 RSD*");
    }

    [Fact]
    public void PlaceWithAnInvalidQuantityIsRejected()
    {
        var act = () => Place(lines: [OrderTestData.Draft(quantity: 0.25m)]);

        act.Should().Throw<ArgumentException>().WithMessage("*0,1 kg*");
    }

    [Fact]
    public void PlaceTrimsTheNoteAndDropsAnEmptyOne()
    {
        OrderTestData.NewOrder(note: "  bez kostiju  ").Note.Should().Be("bez kostiju");
        OrderTestData.NewOrder(note: "   ").Note.Should().BeNull();
    }

    [Fact]
    public void PlaceRejectsATooLongNote()
    {
        var act = () => OrderTestData.NewOrder(note: new string('a', Order.NoteMaxLength + 1));

        act.Should().Throw<ArgumentException>().WithMessage("*Napomena*");
    }

    [Fact]
    public void PlaceStoresThePickupAsUtcWhateverOffsetItCameWith()
    {
        var belgradeOffset = OrderTestData.ValidPickup.ToOffset(TimeSpan.FromHours(1));

        var order = Place(pickupAt: belgradeOffset);

        order.PickupAt.Should().Be(OrderTestData.ValidPickup);
        order.PickupAt.Offset.Should().Be(TimeSpan.Zero);
    }

    [Fact]
    public void PlaceRejectsASlotThePickupRuleRejects()
    {
        var act = () => Place(pickupAt: OrderTestData.Now.AddHours(1));

        act.Should().Throw<ArgumentException>().WithMessage("*najmanje 2 sata*");
    }

    [Fact]
    public void PlaceRejectsANonUtcNow()
    {
        var act = () => Order.Place(
            OrderTestData.Customer, Shop, "Mesara", [OrderTestData.Draft()], OrderTestData.MondayHours(),
            OrderTestData.ValidPickup, null, OrderTestData.Now.ToOffset(TimeSpan.FromHours(1)));

        act.Should().Throw<ArgumentException>();
    }

    [Theory]
    [InlineData(OrderStatus.Placed, OrderStatus.Ready, true)]
    [InlineData(OrderStatus.Placed, OrderStatus.Cancelled, true)]
    [InlineData(OrderStatus.Placed, OrderStatus.PickedUp, false)]
    [InlineData(OrderStatus.Placed, OrderStatus.Placed, false)]
    [InlineData(OrderStatus.Ready, OrderStatus.PickedUp, true)]
    [InlineData(OrderStatus.Ready, OrderStatus.Cancelled, true)]
    [InlineData(OrderStatus.Ready, OrderStatus.Placed, false)]
    [InlineData(OrderStatus.Ready, OrderStatus.Ready, false)]
    [InlineData(OrderStatus.PickedUp, OrderStatus.Cancelled, false)]
    [InlineData(OrderStatus.PickedUp, OrderStatus.Ready, false)]
    [InlineData(OrderStatus.Cancelled, OrderStatus.Ready, false)]
    [InlineData(OrderStatus.Cancelled, OrderStatus.Placed, false)]
    public void ShopMayMoveTheOrderOnlyAlongTheFlow(OrderStatus from, OrderStatus to, bool allowed)
    {
        var order = OrderTestData.NewOrder(status: from);

        var act = () => order.ChangeStatusByShop(to, OrderTestData.Now.AddHours(1));

        order.ShopMayChangeTo(to).Should().Be(allowed);
        if (allowed)
        {
            act.Should().NotThrow();
            order.Status.Should().Be(to);
            order.ChangedAt.Should().Be(OrderTestData.Now.AddHours(1));
        }
        else
        {
            act.Should().Throw<InvalidOperationException>();
            order.Status.Should().Be(from);
        }
    }

    [Theory]
    [InlineData(OrderStatus.Placed, true)]
    [InlineData(OrderStatus.Ready, false)]
    [InlineData(OrderStatus.PickedUp, false)]
    [InlineData(OrderStatus.Cancelled, false)]
    public void CustomerMayCancelOnlyAPlacedOrder(OrderStatus from, bool allowed)
    {
        var order = OrderTestData.NewOrder(status: from);

        var act = () => order.CancelByCustomer(OrderTestData.Now.AddHours(1));

        Order.CustomerMayCancel(from).Should().Be(allowed);
        if (allowed)
        {
            act.Should().NotThrow();
            order.Status.Should().Be(OrderStatus.Cancelled);
        }
        else
        {
            act.Should().Throw<InvalidOperationException>();
            order.Status.Should().Be(from);
        }
    }

    [Fact]
    public void NextStatusesForShopListReadyBeforeCancelled()
    {
        Order.NextStatusesForShop(OrderStatus.Placed).Should().Equal(OrderStatus.Ready, OrderStatus.Cancelled);
        Order.NextStatusesForShop(OrderStatus.Ready).Should().Equal(OrderStatus.PickedUp, OrderStatus.Cancelled);
        Order.NextStatusesForShop(OrderStatus.PickedUp).Should().BeEmpty();
        Order.NextStatusesForShop(OrderStatus.Cancelled).Should().BeEmpty();
    }

    private static Order Place(IEnumerable<OrderLineDraft>? lines = null, DateTimeOffset? pickupAt = null) =>
        Order.Place(
            OrderTestData.Customer,
            Shop,
            "Mesara Kod Mileta",
            lines ?? [OrderTestData.Draft()],
            OrderTestData.MondayHours(),
            pickupAt ?? OrderTestData.ValidPickup,
            null,
            OrderTestData.Now);

    private static decimal Dec(string value) => decimal.Parse(value, System.Globalization.CultureInfo.InvariantCulture);
}
