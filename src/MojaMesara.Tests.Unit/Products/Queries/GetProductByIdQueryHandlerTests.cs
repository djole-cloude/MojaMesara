using System.Linq.Expressions;
using AwesomeAssertions;
using ForEach.Conduit;
using MojaMesara.Application.Abstractions;
using MojaMesara.Application.Products.Queries;
using MojaMesara.Contracts.Products;
using MojaMesara.Domain.Aggregates.Products;
using MojaMesara.Domain.Aggregates.Shops;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace MojaMesara.Tests.Unit.Products.Queries;

[Trait("Category", "Unit")]
public sealed class GetProductByIdQueryHandlerTests
{
    private readonly IReadOnlyRepository<Product> _productRepository = Substitute.For<IReadOnlyRepository<Product>>();
    private readonly GetProductByIdQueryHandler _handler;
    private readonly Product _stored = ProductTestData.NewProduct(ShopId.FromGuid(Guid.NewGuid()), isAvailable: false);
    private Expression<Func<Product, bool>>? _filter;

    public GetProductByIdQueryHandlerTests()
    {
        _productRepository
            .SingleOrDefaultAsync(Arg.Any<Expression<Func<Product, bool>>>(), Arg.Any<Expression<Func<Product, ProductDto>>>(), Arg.Any<CancellationToken>())
            .Returns(ci =>
            {
                _filter = ci.ArgAt<Expression<Func<Product, bool>>>(0);
                var selector = ci.ArgAt<Expression<Func<Product, ProductDto>>>(1);
                return _filter.Compile()(_stored) ? selector.Compile()(_stored) : null;
            });
        _handler = new GetProductByIdQueryHandler(_productRepository);
    }

    [Fact]
    public async Task HandleExistingProductReturnsIt()
    {
        var result = await _handler.Handle(new GetProductByIdQuery(_stored.Id.Value), TestContext.Current.CancellationToken);

        result.IsSuccess.Should().BeTrue();
        result.Value!.ProductId.Should().Be(_stored.Id.Value);
        result.Value.ShopId.Should().Be(_stored.ShopId.Value);
    }

    [Fact]
    public async Task HandleMapsEveryPublicField()
    {
        var result = await _handler.Handle(new GetProductByIdQuery(_stored.Id.Value), TestContext.Current.CancellationToken);

        result.Value!.Name.Should().Be("Juneći biftek");
        result.Value.Category.Should().Be(Contracts.Products.ProductCategory.Beef);
        result.Value.Unit.Should().Be(Contracts.Products.ProductUnit.Kilogram);
        result.Value.Price.Should().Be(1290m);
        result.Value.CreatedAt.Should().Be(ProductTestData.Now);
    }

    [Fact]
    public async Task HandleUnavailableProductIsStillReturned()
    {
        var result = await _handler.Handle(new GetProductByIdQuery(_stored.Id.Value), TestContext.Current.CancellationToken);

        result.Value!.IsAvailable.Should().BeFalse();
    }

    [Fact]
    public async Task HandleUnknownIdReturnsNotFound()
    {
        var result = await _handler.Handle(new GetProductByIdQuery(Guid.NewGuid()), TestContext.Current.CancellationToken);

        result.IsSuccess.Should().BeFalse();
        result.Error!.Value.Code.Should().Be(Error.NotFound(string.Empty).Code);
    }

    [Fact]
    public async Task HandleFiltersByTheRequestedId()
    {
        await _handler.Handle(new GetProductByIdQuery(_stored.Id.Value), TestContext.Current.CancellationToken);

        ProductTestData.Matches(_filter, _stored).Should().BeTrue();
        ProductTestData.Matches(_filter, ProductTestData.NewProduct(_stored.ShopId, now: ProductTestData.Now.AddSeconds(1))).Should().BeFalse();
    }

    [Fact]
    public async Task HandleForwardsTheCancellationToken()
    {
        using var cts = new CancellationTokenSource();

        await _handler.Handle(new GetProductByIdQuery(_stored.Id.Value), cts.Token);

        await _productRepository.Received(1).SingleOrDefaultAsync(
            Arg.Any<Expression<Func<Product, bool>>>(), Arg.Any<Expression<Func<Product, ProductDto>>>(), cts.Token);
    }

    [Fact]
    public async Task HandleCancelledReadThrowsOperationCanceled()
    {
        _productRepository
            .SingleOrDefaultAsync(Arg.Any<Expression<Func<Product, bool>>>(), Arg.Any<Expression<Func<Product, ProductDto>>>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new OperationCanceledException());

        var act = () => _handler.Handle(new GetProductByIdQuery(_stored.Id.Value), TestContext.Current.CancellationToken).AsTask();

        await act.Should().ThrowAsync<OperationCanceledException>();
    }
}
