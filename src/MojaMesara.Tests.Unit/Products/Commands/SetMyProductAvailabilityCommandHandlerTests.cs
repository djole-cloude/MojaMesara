using System.Linq.Expressions;
using AwesomeAssertions;
using ForEach.Conduit;
using MojaMesara.Application.Products.Commands;
using MojaMesara.Contracts.Products;
using MojaMesara.Domain.Aggregates.Products;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace MojaMesara.Tests.Unit.Products.Commands;

[Trait("Category", "Unit")]
public sealed class SetMyProductAvailabilityCommandHandlerTests
{
    private static readonly SetProductAvailabilityRequest OutOfStock = new() { IsAvailable = false };

    private readonly OwnerProductCommandFixture _f = new();
    private readonly SetMyProductAvailabilityCommandHandler _handler;

    public SetMyProductAvailabilityCommandHandlerTests() =>
        _handler = new SetMyProductAvailabilityCommandHandler(_f.ProductRepository, _f.ShopRepository, _f.UnitOfWork, _f.CurrentUser, _f.Time);

    [Fact]
    public async Task HandleOwnerMarksTheProductOutOfStockAndCommitsOnce()
    {
        var result = await _handler.Handle(new SetMyProductAvailabilityCommand(_f.Stored.Id.Value, OutOfStock), TestContext.Current.CancellationToken);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Details.IsAvailable.Should().BeFalse();
        _f.Stored.IsAvailable.Should().BeFalse();
        _f.Stored.ChangedAt.Should().Be(ProductTestData.Now.AddHours(2));
        await _f.UnitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HandleSameAvailabilityKeepsChangedAt()
    {
        var result = await _handler.Handle(
            new SetMyProductAvailabilityCommand(_f.Stored.Id.Value, new SetProductAvailabilityRequest { IsAvailable = true }),
            TestContext.Current.CancellationToken);

        result.IsSuccess.Should().BeTrue();
        result.Value!.ChangedAt.Should().Be(ProductTestData.Now);
    }

    [Fact]
    public async Task HandleForeignShopsProductIsNotFoundAndUnchanged()
    {
        var result = await _handler.Handle(new SetMyProductAvailabilityCommand(_f.Foreign.Id.Value, OutOfStock), TestContext.Current.CancellationToken);

        result.Error!.Value.Code.Should().Be(Error.NotFound(string.Empty).Code);
        _f.Foreign.IsAvailable.Should().BeTrue();
        await _f.UnitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HandleCallerWithoutShopIsNotFound()
    {
        _f.CallerWithoutShop();

        var result = await _handler.Handle(new SetMyProductAvailabilityCommand(_f.Stored.Id.Value, OutOfStock), TestContext.Current.CancellationToken);

        result.Error!.Value.Code.Should().Be(Error.NotFound(string.Empty).Code);
        _f.Stored.IsAvailable.Should().BeTrue();
    }

    [Fact]
    public async Task HandleAnonymousCallerReturnsUnauthorized()
    {
        _f.CurrentUser.UserId.Returns((Guid?)null);

        var result = await _handler.Handle(new SetMyProductAvailabilityCommand(_f.Stored.Id.Value, OutOfStock), TestContext.Current.CancellationToken);

        result.Error!.Value.Code.Should().Be(Error.Unauthorized(string.Empty).Code);
    }

    [Fact]
    public async Task HandleMissingBodyReturnsValidation()
    {
        var result = await _handler.Handle(new SetMyProductAvailabilityCommand(_f.Stored.Id.Value, null!), TestContext.Current.CancellationToken);

        result.Error!.Value.Code.Should().Be(Error.Validation(string.Empty).Code);
        await _f.UnitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HandleCommitFailurePropagates()
    {
        _f.UnitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>()).ThrowsAsync(new InvalidOperationException("db"));

        var act = () => _handler.Handle(new SetMyProductAvailabilityCommand(_f.Stored.Id.Value, OutOfStock), TestContext.Current.CancellationToken).AsTask();

        await act.Should().ThrowAsync<InvalidOperationException>();
    }

    [Fact]
    public async Task HandleCancelledReadThrowsOperationCanceled()
    {
        _f.ProductRepository.SingleOrDefaultAsync(Arg.Any<Expression<Func<Product, bool>>?>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new OperationCanceledException());

        var act = () => _handler.Handle(new SetMyProductAvailabilityCommand(_f.Stored.Id.Value, OutOfStock), TestContext.Current.CancellationToken).AsTask();

        await act.Should().ThrowAsync<OperationCanceledException>();
    }
}
