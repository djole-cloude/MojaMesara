using System.Linq.Expressions;
using AwesomeAssertions;
using ForEach.Conduit;
using MojaMesara.Application.Orders.Queries;
using MojaMesara.Contracts.Orders;
using MojaMesara.Domain.Aggregates.Orders;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace MojaMesara.Tests.Unit.Orders.Queries;

[Trait("Category", "Unit")]
public sealed class ListMyOrdersQueryHandlerTests
{
    private readonly OrderHandlerFixture _f = new();
    private readonly ListMyOrdersQueryHandler _handler;

    public ListMyOrdersQueryHandlerTests() => _handler = new ListMyOrdersQueryHandler(_f.ReadRepository, _f.CurrentUser);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task HandleReturnsTheCustomersOrdersFromEveryShop()
    {
        var result = await _handler.Handle(new ListMyOrdersQuery(), Ct);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Select(o => o.OrderId).Should().BeEquivalentTo([_f.Mine.Id.Value, _f.ForeignShops.Id.Value]);
    }

    [Fact]
    public async Task HandleNeverListsAnotherCustomersOrder()
    {
        var result = await _handler.Handle(new ListMyOrdersQuery(), Ct);

        result.Value!.Should().NotContain(o => o.OrderId == _f.OtherCustomers.Id.Value);
        OrderTestData.Matches(_f.OrderFilter, _f.OtherCustomers).Should().BeFalse();
    }

    [Fact]
    public async Task HandleSortsNewestPickupFirst()
    {
        var result = await _handler.Handle(new ListMyOrdersQuery(), Ct);

        result.Value!.Select(o => o.PickupAt).Should().BeInDescendingOrder();
        result.Value![0].OrderId.Should().Be(_f.ForeignShops.Id.Value);
    }

    [Fact]
    public async Task HandleRowsCarryShopNameTotalAndLineCount()
    {
        var result = await _handler.Handle(new ListMyOrdersQuery(), Ct);

        var row = result.Value!.Single(o => o.OrderId == _f.Mine.Id.Value);
        row.ShopName.Should().Be("Mesara Kod Mileta");
        row.Total.Should().Be(_f.Mine.Total);
        row.LineCount.Should().Be(1);
    }

    [Fact]
    public async Task HandleCustomerWithoutOrdersGetsAnEmptyList()
    {
        _f.AsCustomer(Guid.NewGuid());

        var result = await _handler.Handle(new ListMyOrdersQuery(), Ct);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeEmpty();
    }

    [Fact]
    public async Task HandleAnonymousCallerReturnsUnauthorized()
    {
        _f.Anonymous();

        var result = await _handler.Handle(new ListMyOrdersQuery(), Ct);

        result.Error!.Value.Code.Should().Be(Error.Unauthorized(string.Empty).Code);
    }

    [Fact]
    public async Task HandleCancelledReadThrowsOperationCanceled()
    {
        _f.ReadRepository.GetArrayAsync(
                Arg.Any<Expression<Func<Order, bool>>>(),
                Arg.Any<Expression<Func<Order, OrderSummaryDto>>>(),
                Arg.Any<Func<IQueryable<Order>, IOrderedQueryable<Order>>?>(),
                Arg.Any<CancellationToken>())
            .ThrowsAsync(new OperationCanceledException());

        var act = () => _handler.Handle(new ListMyOrdersQuery(), Ct).AsTask();

        await act.Should().ThrowAsync<OperationCanceledException>();
    }
}
