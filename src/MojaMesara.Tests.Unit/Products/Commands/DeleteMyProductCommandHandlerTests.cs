using System.Linq.Expressions;
using AwesomeAssertions;
using ForEach.Conduit;
using MojaMesara.Application.Products.Commands;
using MojaMesara.Domain.Aggregates.Products;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace MojaMesara.Tests.Unit.Products.Commands;

[Trait("Category", "Unit")]
public sealed class DeleteMyProductCommandHandlerTests
{
    private readonly OwnerProductCommandFixture _f = new();
    private readonly DeleteMyProductCommandHandler _handler;

    public DeleteMyProductCommandHandlerTests() =>
        _handler = new DeleteMyProductCommandHandler(_f.ProductRepository, _f.ShopRepository, _f.UnitOfWork, _f.CurrentUser);

    [Fact]
    public async Task HandleOwnerDeletesTheLoadedProductAndCommitsOnce()
    {
        var result = await _handler.Handle(new DeleteMyProductCommand(_f.Stored.Id.Value), TestContext.Current.CancellationToken);

        result.IsSuccess.Should().BeTrue();
        _f.ProductRepository.Received(1).DeleteRange(Arg.Is<IEnumerable<Product>>(products => products.Single() == _f.Stored));
        await _f.UnitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HandleNeverDeletesByKeyAlone()
    {
        await _handler.Handle(new DeleteMyProductCommand(_f.Stored.Id.Value), TestContext.Current.CancellationToken);

        await _f.ProductRepository.DidNotReceiveWithAnyArgs().DeleteAsync(default!, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task HandleForeignShopsProductIsNotFoundAndNotDeleted()
    {
        var result = await _handler.Handle(new DeleteMyProductCommand(_f.Foreign.Id.Value), TestContext.Current.CancellationToken);

        result.Error!.Value.Code.Should().Be(Error.NotFound(string.Empty).Code);
        _f.ProductRepository.DidNotReceiveWithAnyArgs().DeleteRange(default!);
        await _f.UnitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HandleUnknownProductIsNotFound()
    {
        var result = await _handler.Handle(new DeleteMyProductCommand(Guid.NewGuid()), TestContext.Current.CancellationToken);

        result.Error!.Value.Code.Should().Be(Error.NotFound(string.Empty).Code);
    }

    [Fact]
    public async Task HandleCallerWithoutShopIsNotFound()
    {
        _f.CallerWithoutShop();

        var result = await _handler.Handle(new DeleteMyProductCommand(_f.Stored.Id.Value), TestContext.Current.CancellationToken);

        result.Error!.Value.Code.Should().Be(Error.NotFound(string.Empty).Code);
        _f.ProductRepository.DidNotReceiveWithAnyArgs().DeleteRange(default!);
    }

    [Fact]
    public async Task HandleAnonymousCallerReturnsUnauthorized()
    {
        _f.CurrentUser.UserId.Returns((Guid?)null);

        var result = await _handler.Handle(new DeleteMyProductCommand(_f.Stored.Id.Value), TestContext.Current.CancellationToken);

        result.Error!.Value.Code.Should().Be(Error.Unauthorized(string.Empty).Code);
    }

    [Fact]
    public async Task HandleCommitFailurePropagates()
    {
        _f.UnitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>()).ThrowsAsync(new InvalidOperationException("db"));

        var act = () => _handler.Handle(new DeleteMyProductCommand(_f.Stored.Id.Value), TestContext.Current.CancellationToken).AsTask();

        await act.Should().ThrowAsync<InvalidOperationException>();
    }

    [Fact]
    public async Task HandleCancelledReadThrowsOperationCanceled()
    {
        _f.ProductRepository.SingleOrDefaultAsync(Arg.Any<Expression<Func<Product, bool>>?>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new OperationCanceledException());

        var act = () => _handler.Handle(new DeleteMyProductCommand(_f.Stored.Id.Value), TestContext.Current.CancellationToken).AsTask();

        await act.Should().ThrowAsync<OperationCanceledException>();
    }
}
