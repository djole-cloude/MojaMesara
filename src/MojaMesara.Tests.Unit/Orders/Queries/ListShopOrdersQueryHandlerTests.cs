using System.Linq.Expressions;
using AwesomeAssertions;
using ForEach.Conduit;
using MojaMesara.Application.Orders.Queries;
using MojaMesara.Contracts.Orders;
using MojaMesara.Domain.Aggregates.Orders;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using DomainStatus = MojaMesara.Domain.Aggregates.Orders.OrderStatus;
using StatusDto = MojaMesara.Contracts.Orders.OrderStatus;

namespace MojaMesara.Tests.Unit.Orders.Queries;

[Trait("Category", "Unit")]
public sealed class ListShopOrdersQueryHandlerTests
{
    private readonly OrderHandlerFixture _f = new();
    private readonly ListShopOrdersQueryHandler _handler;

    public ListShopOrdersQueryHandlerTests()
    {
        _f.AsOwner();
        _handler = new ListShopOrdersQueryHandler(_f.ReadRepository, _f.ShopRepository, _f.CurrentUser);
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task HandleReturnsEveryCustomersOrderWithTheOwnShopOnly()
    {
        var result = await _handler.Handle(new ListShopOrdersQuery(), Ct);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Select(o => o.OrderId).Should().BeEquivalentTo([_f.Mine.Id.Value, _f.OtherCustomers.Id.Value]);
        OrderTestData.Matches(_f.OrderFilter, _f.ForeignShops).Should().BeFalse();
    }

    [Fact]
    public async Task HandleSortsNewestPickupFirst()
    {
        var result = await _handler.Handle(new ListShopOrdersQuery(), Ct);

        result.Value!.Select(o => o.OrderId).Should().Equal(_f.OtherCustomers.Id.Value, _f.Mine.Id.Value);
    }

    [Fact]
    public async Task HandleFiltersByStatusInsideTheShop()
    {
        OrderHandlerFixture.Move(_f.Mine, DomainStatus.Ready);
        OrderHandlerFixture.Move(_f.ForeignShops, DomainStatus.Ready);

        var result = await _handler.Handle(new ListShopOrdersQuery(StatusDto.Ready), Ct);

        result.Value!.Should().ContainSingle().Which.OrderId.Should().Be(_f.Mine.Id.Value);
    }

    [Fact]
    public async Task HandleUnknownStatusIsAValidationErrorWithoutReading()
    {
        var result = await _handler.Handle(new ListShopOrdersQuery((StatusDto)99), Ct);

        result.Error!.Value.Code.Should().Be(Error.Validation(string.Empty).Code);
        _f.OrderFilter.Should().BeNull();
    }

    [Fact]
    public async Task HandleCallerWithoutShopIsNotFound()
    {
        _f.AsOwner(Guid.NewGuid());

        var result = await _handler.Handle(new ListShopOrdersQuery(), Ct);

        result.Error!.Value.Code.Should().Be(Error.NotFound(string.Empty).Code);
        _f.OrderFilter.Should().BeNull();
    }

    [Fact]
    public async Task HandleAnonymousCallerReturnsUnauthorized()
    {
        _f.Anonymous();

        var result = await _handler.Handle(new ListShopOrdersQuery(), Ct);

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

        var act = () => _handler.Handle(new ListShopOrdersQuery(), Ct).AsTask();

        await act.Should().ThrowAsync<OperationCanceledException>();
    }
}
