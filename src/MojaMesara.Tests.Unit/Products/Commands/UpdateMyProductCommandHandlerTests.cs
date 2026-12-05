using System.Linq.Expressions;
using AwesomeAssertions;
using ForEach.Conduit;
using MojaMesara.Application.Products.Commands;
using MojaMesara.Domain.Aggregates.Products;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace MojaMesara.Tests.Unit.Products.Commands;

[Trait("Category", "Unit")]
public sealed class UpdateMyProductCommandHandlerTests
{
    private readonly OwnerProductCommandFixture _f = new();
    private readonly UpdateMyProductCommandHandler _handler;

    public UpdateMyProductCommandHandlerTests() =>
        _handler = new UpdateMyProductCommandHandler(_f.ProductRepository, _f.ShopRepository, _f.UnitOfWork, _f.CurrentUser, _f.Time);

    [Fact]
    public async Task HandleOwnerChangesTheDetailsAndCommitsOnce()
    {
        var request = ProductTestData.ValidRequest(name: "Novi biftek", price: 1490.5m) with { IsAvailable = false };

        var result = await _handler.Handle(new UpdateMyProductCommand(_f.Stored.Id.Value, request), TestContext.Current.CancellationToken);

        result.IsSuccess.Should().BeTrue();
        _f.Stored.Name.Should().Be("Novi biftek");
        _f.Stored.Price.Should().Be(1490.50m);
        _f.Stored.IsAvailable.Should().BeFalse();
        await _f.UnitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HandleStampsChangedAtAndKeepsCreatedAt()
    {
        var result = await _handler.Handle(new UpdateMyProductCommand(_f.Stored.Id.Value, ProductTestData.ValidRequest()), TestContext.Current.CancellationToken);

        result.Value!.ChangedAt.Should().Be(ProductTestData.Now.AddHours(2));
        result.Value.CreatedAt.Should().Be(ProductTestData.Now);
        result.Value.ProductId.Should().Be(_f.Stored.Id.Value);
    }

    [Fact]
    public async Task HandleForeignShopsProductIsNotFoundAndUnchanged()
    {
        var result = await _handler.Handle(new UpdateMyProductCommand(_f.Foreign.Id.Value, ProductTestData.ValidRequest(name: "Preuzet")), TestContext.Current.CancellationToken);

        result.Error!.Value.Code.Should().Be(Error.NotFound(string.Empty).Code);
        _f.Foreign.Name.Should().Be("Tuđi biftek");
        ProductTestData.Matches(_f.ProductFilter, _f.Foreign).Should().BeFalse();
        await _f.UnitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HandleUnknownProductIsNotFound()
    {
        var result = await _handler.Handle(new UpdateMyProductCommand(Guid.NewGuid(), ProductTestData.ValidRequest()), TestContext.Current.CancellationToken);

        result.Error!.Value.Code.Should().Be(Error.NotFound(string.Empty).Code);
    }

    [Fact]
    public async Task HandleCallerWithoutShopIsNotFoundWithoutReadingProducts()
    {
        _f.CallerWithoutShop();

        var result = await _handler.Handle(new UpdateMyProductCommand(_f.Stored.Id.Value, ProductTestData.ValidRequest()), TestContext.Current.CancellationToken);

        result.Error!.Value.Code.Should().Be(Error.NotFound(string.Empty).Code);
        await _f.ProductRepository.DidNotReceiveWithAnyArgs().SingleOrDefaultAsync(default, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task HandleAnonymousCallerReturnsUnauthorized()
    {
        _f.CurrentUser.UserId.Returns((Guid?)null);

        var result = await _handler.Handle(new UpdateMyProductCommand(_f.Stored.Id.Value, ProductTestData.ValidRequest()), TestContext.Current.CancellationToken);

        result.Error!.Value.Code.Should().Be(Error.Unauthorized(string.Empty).Code);
    }

    [Fact]
    public async Task HandleInvalidDetailsReturnValidationAndLeaveTheProductUnchanged()
    {
        var request = ProductTestData.ValidRequest(name: "Novo ime", price: -5m);

        var result = await _handler.Handle(new UpdateMyProductCommand(_f.Stored.Id.Value, request), TestContext.Current.CancellationToken);

        result.Error!.Value.Code.Should().Be(Error.Validation(string.Empty).Code);
        _f.Stored.Name.Should().Be("Stari biftek");
        await _f.UnitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HandleMissingBodyReturnsValidation()
    {
        var result = await _handler.Handle(new UpdateMyProductCommand(_f.Stored.Id.Value, null!), TestContext.Current.CancellationToken);

        result.Error!.Value.Code.Should().Be(Error.Validation(string.Empty).Code);
    }

    [Fact]
    public async Task HandleCommitFailurePropagates()
    {
        _f.UnitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>()).ThrowsAsync(new InvalidOperationException("db"));

        var act = () => _handler.Handle(new UpdateMyProductCommand(_f.Stored.Id.Value, ProductTestData.ValidRequest()), TestContext.Current.CancellationToken).AsTask();

        await act.Should().ThrowAsync<InvalidOperationException>();
    }

    [Fact]
    public async Task HandleCancelledReadThrowsOperationCanceled()
    {
        _f.ProductRepository.SingleOrDefaultAsync(Arg.Any<Expression<Func<Product, bool>>?>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new OperationCanceledException());

        var act = () => _handler.Handle(new UpdateMyProductCommand(_f.Stored.Id.Value, ProductTestData.ValidRequest()), TestContext.Current.CancellationToken).AsTask();

        await act.Should().ThrowAsync<OperationCanceledException>();
    }
}
