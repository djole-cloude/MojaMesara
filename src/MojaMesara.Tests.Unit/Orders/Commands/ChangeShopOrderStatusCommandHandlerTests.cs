using AwesomeAssertions;
using ForEach.Conduit;
using MojaMesara.Application.Orders.Commands;
using MojaMesara.Contracts.Orders;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using DomainStatus = MojaMesara.Domain.Aggregates.Orders.OrderStatus;
using StatusDto = MojaMesara.Contracts.Orders.OrderStatus;

namespace MojaMesara.Tests.Unit.Orders.Commands;

[Trait("Category", "Unit")]
public sealed class ChangeShopOrderStatusCommandHandlerTests
{
    private readonly OrderHandlerFixture _f = new();
    private readonly ChangeShopOrderStatusCommandHandler _handler;

    public ChangeShopOrderStatusCommandHandlerTests()
    {
        _f.AsOwner();
        _handler = new ChangeShopOrderStatusCommandHandler(
            _f.OrderRepository, _f.ShopRepository, _f.CustomerReader, _f.UnitOfWork, _f.CurrentUser, _f.Time);
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task HandleMarksAPlacedOrderReadyAndCommitsOnce()
    {
        var result = await _handler.Handle(Command(_f.Mine.Id.Value, StatusDto.Ready), Ct);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Order.Status.Should().Be(StatusDto.Ready);
        result.Value.NextStatuses.Should().Equal(StatusDto.PickedUp, StatusDto.Cancelled);
        result.Value.CustomerEmail.Should().Be($"{OrderTestData.Customer:N}@example.test");
        _f.Mine.ChangedAt.Should().Be(OrderTestData.Now.AddMinutes(30));
        await _f.UnitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HandleMarksAReadyOrderPickedUp()
    {
        OrderHandlerFixture.Move(_f.Mine, DomainStatus.Ready);

        var result = await _handler.Handle(Command(_f.Mine.Id.Value, StatusDto.PickedUp), Ct);

        result.Value!.Order.Status.Should().Be(StatusDto.PickedUp);
        result.Value.NextStatuses.Should().BeEmpty();
    }

    [Fact]
    public async Task HandleShopMayCancelAReadyOrder()
    {
        OrderHandlerFixture.Move(_f.Mine, DomainStatus.Ready);

        var result = await _handler.Handle(Command(_f.Mine.Id.Value, StatusDto.Cancelled), Ct);

        result.Value!.Order.Status.Should().Be(StatusDto.Cancelled);
    }

    [Theory]
    [InlineData(DomainStatus.Placed, StatusDto.PickedUp)]
    [InlineData(DomainStatus.Placed, StatusDto.Placed)]
    [InlineData(DomainStatus.PickedUp, StatusDto.Cancelled)]
    [InlineData(DomainStatus.Cancelled, StatusDto.Ready)]
    public async Task HandleStepTheFlowDoesNotAllowIsAConflictWithoutWrites(DomainStatus from, StatusDto to)
    {
        OrderHandlerFixture.Move(_f.Mine, from);

        var result = await _handler.Handle(Command(_f.Mine.Id.Value, to), Ct);

        result.Error!.Value.Code.Should().Be(Error.Conflict(string.Empty).Code);
        _f.Mine.Status.Should().Be(from);
        await _f.UnitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HandleForeignShopsOrderIsNotFoundAndUnchanged()
    {
        var result = await _handler.Handle(Command(_f.ForeignShops.Id.Value, StatusDto.Ready), Ct);

        result.Error!.Value.Code.Should().Be(Error.NotFound(string.Empty).Code);
        _f.ForeignShops.Status.Should().Be(DomainStatus.Placed);
        OrderTestData.Matches(_f.OrderFilter, _f.ForeignShops).Should().BeFalse();
        await _f.UnitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HandleUnknownStatusOrMissingBodyIsAValidationError()
    {
        var unknown = await _handler.Handle(Command(_f.Mine.Id.Value, (StatusDto)42), Ct);
        var missing = await _handler.Handle(new ChangeShopOrderStatusCommand(_f.Mine.Id.Value, null!), Ct);

        unknown.Error!.Value.Code.Should().Be(Error.Validation(string.Empty).Code);
        missing.Error!.Value.Code.Should().Be(Error.Validation(string.Empty).Code);
    }

    [Fact]
    public async Task HandleCallerWithoutShopIsNotFound()
    {
        _f.AsOwner(Guid.NewGuid());

        var result = await _handler.Handle(Command(_f.Mine.Id.Value, StatusDto.Ready), Ct);

        result.Error!.Value.Code.Should().Be(Error.NotFound(string.Empty).Code);
        _f.Mine.Status.Should().Be(DomainStatus.Placed);
    }

    [Fact]
    public async Task HandleAnonymousCallerReturnsUnauthorized()
    {
        _f.Anonymous();

        var result = await _handler.Handle(Command(_f.Mine.Id.Value, StatusDto.Ready), Ct);

        result.Error!.Value.Code.Should().Be(Error.Unauthorized(string.Empty).Code);
    }

    [Fact]
    public async Task HandleCommitFailurePropagates()
    {
        _f.UnitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>()).ThrowsAsync(new InvalidOperationException("db"));

        var act = () => _handler.Handle(Command(_f.Mine.Id.Value, StatusDto.Ready), Ct).AsTask();

        await act.Should().ThrowAsync<InvalidOperationException>();
    }

    private static ChangeShopOrderStatusCommand Command(Guid orderId, StatusDto status) =>
        new(orderId, new ChangeOrderStatusRequest { Status = status });
}
