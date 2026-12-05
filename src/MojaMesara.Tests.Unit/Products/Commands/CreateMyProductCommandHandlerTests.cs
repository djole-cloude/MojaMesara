using AwesomeAssertions;
using ForEach.Conduit;
using Microsoft.Extensions.Time.Testing;
using MojaMesara.Application.Abstractions;
using MojaMesara.Application.Products.Commands;
using MojaMesara.Domain.Aggregates.Products;
using MojaMesara.Domain.Aggregates.Shops;
using MojaMesara.Tests.Unit.Shops;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace MojaMesara.Tests.Unit.Products.Commands;

[Trait("Category", "Unit")]
public sealed class CreateMyProductCommandHandlerTests
{
    private static readonly Guid Owner = new("88888888-8888-8888-8888-888888888888");

    private readonly IRepository<Product> _productRepository = Substitute.For<IRepository<Product>>();
    private readonly IReadOnlyRepository<Shop> _shopRepository = Substitute.For<IReadOnlyRepository<Shop>>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly ICurrentUser _currentUser = Substitute.For<ICurrentUser>();
    private readonly FakeTimeProvider _time = ProductTestData.Clock();
    private readonly Shop _ownShop = ShopTestData.NewShop(Owner);
    private readonly CreateMyProductCommandHandler _handler;

    public CreateMyProductCommandHandlerTests()
    {
        _currentUser.UserId.Returns(Owner);
        ProductTestData.StubOwnerShop(_shopRepository, _ownShop);
        _handler = new CreateMyProductCommandHandler(_productRepository, _shopRepository, _unitOfWork, _currentUser, _time);
    }

    [Fact]
    public async Task HandleAddsTheProductToTheOwnersShopAndCommitsOnce()
    {
        var result = await _handler.Handle(new CreateMyProductCommand(ProductTestData.ValidRequest()), TestContext.Current.CancellationToken);

        result.IsSuccess.Should().BeTrue();
        _productRepository.Received(1).Save(Arg.Is<Product>(p => p.ShopId == _ownShop.Id && p.Name == "Juneći biftek" && p.Price == 1290m));
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HandleReturnsTheSavedDetailsWithUtcInstants()
    {
        var result = await _handler.Handle(new CreateMyProductCommand(ProductTestData.ValidRequest()), TestContext.Current.CancellationToken);

        result.Value!.Details.Name.Should().Be("Juneći biftek");
        result.Value.Details.Category.Should().Be(Contracts.Products.ProductCategory.Beef);
        result.Value.Details.IsAvailable.Should().BeTrue();
        result.Value.CreatedAt.Should().Be(ProductTestData.Now);
        result.Value.ChangedAt.Should().Be(ProductTestData.Now);
        result.Value.ProductId.Should().NotBeEmpty();
    }

    [Fact]
    public async Task HandleOwnerWithoutShopReturnsNotFoundAndSavesNothing()
    {
        _currentUser.UserId.Returns(Guid.NewGuid());

        var result = await _handler.Handle(new CreateMyProductCommand(ProductTestData.ValidRequest()), TestContext.Current.CancellationToken);

        result.Error!.Value.Code.Should().Be(Error.NotFound(string.Empty).Code);
        _productRepository.DidNotReceiveWithAnyArgs().Save(default!);
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HandleAnonymousCallerReturnsUnauthorizedWithoutReading()
    {
        _currentUser.UserId.Returns((Guid?)null);

        var result = await _handler.Handle(new CreateMyProductCommand(ProductTestData.ValidRequest()), TestContext.Current.CancellationToken);

        result.Error!.Value.Code.Should().Be(Error.Unauthorized(string.Empty).Code);
        await _shopRepository.DidNotReceiveWithAnyArgs().FirstOrDefaultAsync<ShopId?>(default!, default!, TestContext.Current.CancellationToken);
    }

    [Theory]
    [InlineData("0", "Price must be greater than zero.")]
    [InlineData("12.345", "Price can have at most two decimals.")]
    public async Task HandleInvalidPriceReturnsValidationAndSavesNothing(string price, string message)
    {
        var request = ProductTestData.ValidRequest(price: decimal.Parse(price, System.Globalization.CultureInfo.InvariantCulture));

        var result = await _handler.Handle(new CreateMyProductCommand(request), TestContext.Current.CancellationToken);

        result.Error!.Value.Code.Should().Be(Error.Validation(string.Empty).Code);
        result.Error!.Value.Message.Should().Be(message);
        _productRepository.DidNotReceiveWithAnyArgs().Save(default!);
    }

    [Fact]
    public async Task HandleUnknownCategoryReturnsValidation()
    {
        var request = ProductTestData.ValidRequest() with { Category = (Contracts.Products.ProductCategory)42 };

        var result = await _handler.Handle(new CreateMyProductCommand(request), TestContext.Current.CancellationToken);

        result.Error!.Value.Code.Should().Be(Error.Validation(string.Empty).Code);
    }

    [Fact]
    public async Task HandleMissingBodyReturnsValidation()
    {
        var result = await _handler.Handle(new CreateMyProductCommand(null!), TestContext.Current.CancellationToken);

        result.Error!.Value.Code.Should().Be(Error.Validation(string.Empty).Code);
    }

    [Fact]
    public async Task HandleCommitFailurePropagates()
    {
        _unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>()).ThrowsAsync(new InvalidOperationException("db"));

        var act = () => _handler.Handle(new CreateMyProductCommand(ProductTestData.ValidRequest()), TestContext.Current.CancellationToken).AsTask();

        await act.Should().ThrowAsync<InvalidOperationException>();
    }

    [Fact]
    public async Task HandleCancelledLookupThrowsOperationCanceled()
    {
        _shopRepository
            .FirstOrDefaultAsync(
                Arg.Any<System.Linq.Expressions.Expression<Func<Shop, bool>>>(),
                Arg.Any<System.Linq.Expressions.Expression<Func<Shop, ShopId?>>>(),
                Arg.Any<CancellationToken>())
            .ThrowsAsync(new OperationCanceledException());

        var act = () => _handler.Handle(new CreateMyProductCommand(ProductTestData.ValidRequest()), TestContext.Current.CancellationToken).AsTask();

        await act.Should().ThrowAsync<OperationCanceledException>();
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
