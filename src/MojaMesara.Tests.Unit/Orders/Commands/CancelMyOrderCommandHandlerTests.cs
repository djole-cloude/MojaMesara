using AwesomeAssertions;
using ForEach.Conduit;
using MojaMesara.Application.Orders.Commands;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using DomainStatus = MojaMesara.Domain.Aggregates.Orders.OrderStatus;
using StatusDto = MojaMesara.Contracts.Orders.OrderStatus;

namespace MojaMesara.Tests.Unit.Orders.Commands;

[Trait("Category", "Unit")]
public sealed class CancelMyOrderCommandHandlerTests
{
    private readonly OrderHandlerFixture _f = new();
    private readonly CancelMyOrderCommandHandler _handler;

    public CancelMyOrderCommandHandlerTests() =>
        _handler = new CancelMyOrderCommandHandler(_f.OrderRepository, _f.UnitOfWork, _f.CurrentUser, _f.Time);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task HandleCancelsAPlacedOrderAndCommitsOnce()
    {
        var result = await _handler.Handle(new CancelMyOrderCommand(_f.Mine.Id.Value), Ct);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Status.Should().Be(StatusDto.Cancelled);
        result.Value.CanCancel.Should().BeFalse();
        result.Value.ChangedAt.Should().Be(OrderTestData.Now.AddMinutes(30));
        _f.Mine.Status.Should().Be(DomainStatus.Cancelled);
        await _f.UnitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HandleAnotherCustomersOrderIsNotFoundAndUnchanged()
    {
        var result = await _handler.Handle(new CancelMyOrderCommand(_f.OtherCustomers.Id.Value), Ct);

        result.Error!.Value.Code.Should().Be(Error.NotFound(string.Empty).Code);
        _f.OtherCustomers.Status.Should().Be(DomainStatus.Placed);
        OrderTestData.Matches(_f.OrderFilter, _f.OtherCustomers).Should().BeFalse();
        await _f.UnitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HandleUnknownOrderIsNotFound()
    {
        var result = await _handler.Handle(new CancelMyOrderCommand(Guid.NewGuid()), Ct);

        result.Error!.Value.Code.Should().Be(Error.NotFound(string.Empty).Code);
    }

    [Theory]
    [InlineData(DomainStatus.Ready)]
    [InlineData(DomainStatus.PickedUp)]
    [InlineData(DomainStatus.Cancelled)]
    public async Task HandleOrderPastPlacedIsAConflictWithoutWrites(DomainStatus status)
    {
        OrderHandlerFixture.Move(_f.Mine, status);

        var result = await _handler.Handle(new CancelMyOrderCommand(_f.Mine.Id.Value), Ct);

        result.Error!.Value.Code.Should().Be(Error.Conflict(string.Empty).Code);
        _f.Mine.Status.Should().Be(status);
        await _f.UnitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HandleAnonymousCallerReturnsUnauthorized()
    {
        _f.Anonymous();

        var result = await _handler.Handle(new CancelMyOrderCommand(_f.Mine.Id.Value), Ct);

        result.Error!.Value.Code.Should().Be(Error.Unauthorized(string.Empty).Code);
        _f.Mine.Status.Should().Be(DomainStatus.Placed);
    }

    [Fact]
    public async Task HandleCommitFailurePropagates()
    {
        _f.UnitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>()).ThrowsAsync(new InvalidOperationException("db"));

        var act = () => _handler.Handle(new CancelMyOrderCommand(_f.Mine.Id.Value), Ct).AsTask();

        await act.Should().ThrowAsync<InvalidOperationException>();
    }
}
