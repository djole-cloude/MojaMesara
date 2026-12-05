using AwesomeAssertions;
using ForEach.Conduit;
using MojaMesara.Application.Orders.Queries;
using MojaMesara.Domain.Aggregates.Orders;
using MojaMesara.Domain.Aggregates.Shops;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using DomainStatus = MojaMesara.Domain.Aggregates.Orders.OrderStatus;
using StatusDto = MojaMesara.Contracts.Orders.OrderStatus;

namespace MojaMesara.Tests.Unit.Orders.Queries;

[Trait("Category", "Unit")]
public sealed class GetShopOrderQueryHandlerTests
{
    private readonly OrderHandlerFixture _f = new();
    private readonly GetShopOrderQueryHandler _handler;

    public GetShopOrderQueryHandlerTests()
    {
        _f.AsOwner();
        _handler = new GetShopOrderQueryHandler(_f.ReadRepository, _f.ShopRepository, _f.CustomerReader, _f.CurrentUser);
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task HandleReturnsTheOrderWithTheCustomersEmailAndNextSteps()
    {
        var result = await _handler.Handle(new GetShopOrderQuery(_f.OtherCustomers.Id.Value), Ct);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Order.OrderId.Should().Be(_f.OtherCustomers.Id.Value);
        result.Value.CustomerEmail.Should().Be($"{OrderTestData.ForeignCustomer:N}@example.test");
        result.Value.NextStatuses.Should().Equal(StatusDto.Ready, StatusDto.Cancelled);
        result.Value.Order.CanCancel.Should().BeFalse("cancelling as the customer is not the shop's action");
    }

    [Fact]
    public async Task HandleReadyOrderOffersPickedUpAndCancelled()
    {
        OrderHandlerFixture.Move(_f.Mine, DomainStatus.Ready);

        var result = await _handler.Handle(new GetShopOrderQuery(_f.Mine.Id.Value), Ct);

        result.Value!.NextStatuses.Should().Equal(StatusDto.PickedUp, StatusDto.Cancelled);
    }

    [Fact]
    public async Task HandleForeignShopsOrderIsNotFoundAndNoEmailIsRead()
    {
        var result = await _handler.Handle(new GetShopOrderQuery(_f.ForeignShops.Id.Value), Ct);

        result.Error!.Value.Code.Should().Be(Error.NotFound(string.Empty).Code);
        OrderTestData.Matches(_f.OrderFilter, _f.ForeignShops).Should().BeFalse();
        await _f.CustomerReader.DidNotReceiveWithAnyArgs().FindCustomerEmailAsync(default, default, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task HandleEmailIsAskedForThroughTheOwnShopOnly()
    {
        await _handler.Handle(new GetShopOrderQuery(_f.Mine.Id.Value), Ct);

        await _f.CustomerReader.Received(1).FindCustomerEmailAsync(_f.Mine.Id, _f.OwnShop.Id, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HandleUnknownOrderIsNotFound()
    {
        var result = await _handler.Handle(new GetShopOrderQuery(Guid.NewGuid()), Ct);

        result.Error!.Value.Code.Should().Be(Error.NotFound(string.Empty).Code);
    }

    [Fact]
    public async Task HandleCallerWithoutShopIsNotFound()
    {
        _f.AsCustomer();

        var result = await _handler.Handle(new GetShopOrderQuery(_f.Mine.Id.Value), Ct);

        result.Error!.Value.Code.Should().Be(Error.NotFound(string.Empty).Code);
        _f.OrderFilter.Should().BeNull();
    }

    [Fact]
    public async Task HandleAnonymousCallerReturnsUnauthorized()
    {
        _f.Anonymous();

        var result = await _handler.Handle(new GetShopOrderQuery(_f.Mine.Id.Value), Ct);

        result.Error!.Value.Code.Should().Be(Error.Unauthorized(string.Empty).Code);
    }

    [Fact]
    public async Task HandleCancelledEmailReadThrowsOperationCanceled()
    {
        _f.CustomerReader.FindCustomerEmailAsync(Arg.Any<OrderId>(), Arg.Any<ShopId>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new OperationCanceledException());

        var act = () => _handler.Handle(new GetShopOrderQuery(_f.Mine.Id.Value), Ct).AsTask();

        await act.Should().ThrowAsync<OperationCanceledException>();
    }
}
