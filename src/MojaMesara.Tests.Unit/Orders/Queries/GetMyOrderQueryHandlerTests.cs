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
public sealed class GetMyOrderQueryHandlerTests
{
    private readonly OrderHandlerFixture _f = new();
    private readonly GetMyOrderQueryHandler _handler;

    public GetMyOrderQueryHandlerTests() => _handler = new GetMyOrderQueryHandler(_f.ReadRepository, _f.CurrentUser);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task HandleReturnsTheCustomersOrderWithItsLines()
    {
        var result = await _handler.Handle(new GetMyOrderQuery(_f.Mine.Id.Value), Ct);

        result.IsSuccess.Should().BeTrue();
        result.Value!.OrderId.Should().Be(_f.Mine.Id.Value);
        result.Value.Status.Should().Be(StatusDto.Placed);
        result.Value.Lines.Should().ContainSingle().Which.ProductName.Should().Be("Juneći biftek");
        result.Value.Total.Should().Be(1935m);
        result.Value.CanCancel.Should().BeTrue();
    }

    [Fact]
    public async Task HandleAnotherCustomersOrderIsNotFound()
    {
        var result = await _handler.Handle(new GetMyOrderQuery(_f.OtherCustomers.Id.Value), Ct);

        result.Error!.Value.Code.Should().Be(Error.NotFound(string.Empty).Code);
        OrderTestData.Matches(_f.OrderFilter, _f.OtherCustomers).Should().BeFalse();
    }

    [Fact]
    public async Task HandleTheCustomersOrderWithAnotherShopIsVisibleToo()
    {
        var result = await _handler.Handle(new GetMyOrderQuery(_f.ForeignShops.Id.Value), Ct);

        result.IsSuccess.Should().BeTrue();
        result.Value!.ShopId.Should().Be(_f.ForeignShop.Id.Value);
    }

    [Fact]
    public async Task HandleUnknownOrderIsNotFound()
    {
        var result = await _handler.Handle(new GetMyOrderQuery(Guid.NewGuid()), Ct);

        result.Error!.Value.Code.Should().Be(Error.NotFound(string.Empty).Code);
    }

    [Fact]
    public async Task HandleReadyOrderCanNoLongerBeCancelled()
    {
        OrderHandlerFixture.Move(_f.Mine, DomainStatus.Ready);

        var result = await _handler.Handle(new GetMyOrderQuery(_f.Mine.Id.Value), Ct);

        result.Value!.Status.Should().Be(StatusDto.Ready);
        result.Value.CanCancel.Should().BeFalse();
    }

    [Fact]
    public async Task HandleAnonymousCallerReturnsUnauthorizedWithoutReading()
    {
        _f.Anonymous();

        var result = await _handler.Handle(new GetMyOrderQuery(_f.Mine.Id.Value), Ct);

        result.Error!.Value.Code.Should().Be(Error.Unauthorized(string.Empty).Code);
        _f.OrderFilter.Should().BeNull();
    }

    [Fact]
    public async Task HandleCancelledReadThrowsOperationCanceled()
    {
        _f.ReadRepository.FirstOrDefaultAsync(
                Arg.Any<Expression<Func<Order, bool>>>(),
                Arg.Any<Expression<Func<Order, OrderDto>>>(),
                Arg.Any<CancellationToken>())
            .ThrowsAsync(new OperationCanceledException());

        var act = () => _handler.Handle(new GetMyOrderQuery(_f.Mine.Id.Value), Ct).AsTask();

        await act.Should().ThrowAsync<OperationCanceledException>();
    }
}
