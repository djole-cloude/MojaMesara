using System.Linq.Expressions;
using AwesomeAssertions;
using ForEach.Conduit;
using MojaMesara.Application.Abstractions;
using MojaMesara.Application.Products.Queries;
using MojaMesara.Contracts.Products;
using MojaMesara.Domain.Aggregates.Products;
using MojaMesara.Domain.Aggregates.Shops;
using MojaMesara.Tests.Unit.Shops;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace MojaMesara.Tests.Unit.Products.Queries;

[Trait("Category", "Unit")]
public sealed class ListMyProductsQueryHandlerTests
{
    private static readonly Guid Owner = new("77777777-7777-7777-7777-777777777777");
    private static readonly MyProductDto[] SomeRows = [new() { ProductId = Guid.NewGuid() }];

    private readonly IReadOnlyRepository<Product> _productRepository = Substitute.For<IReadOnlyRepository<Product>>();
    private readonly IReadOnlyRepository<Shop> _shopRepository = Substitute.For<IReadOnlyRepository<Shop>>();
    private readonly ICurrentUser _currentUser = Substitute.For<ICurrentUser>();
    private readonly Shop _ownShop = ShopTestData.NewShop(Owner);
    private readonly ListMyProductsQueryHandler _handler;
    private readonly ProductTestData.ShopLookupProbe _shopLookup;
    private Expression<Func<Product, bool>>? _filter;
    private Func<IQueryable<Product>, IOrderedQueryable<Product>>? _sort;

    public ListMyProductsQueryHandlerTests()
    {
        _currentUser.UserId.Returns(Owner);
        _shopLookup = ProductTestData.StubOwnerShop(_shopRepository, _ownShop);
        _productRepository
            .GetArrayAsync(
                Arg.Any<Expression<Func<Product, bool>>>(),
                Arg.Any<Expression<Func<Product, MyProductDto>>>(),
                Arg.Any<Func<IQueryable<Product>, IOrderedQueryable<Product>>?>(),
                Arg.Any<CancellationToken>())
            .Returns(ci =>
            {
                _filter = ci.ArgAt<Expression<Func<Product, bool>>>(0);
                _sort = ci.ArgAt<Func<IQueryable<Product>, IOrderedQueryable<Product>>?>(2);
                return SomeRows;
            });
        _handler = new ListMyProductsQueryHandler(_productRepository, _shopRepository, _currentUser);
    }

    [Fact]
    public async Task HandleReturnsTheOwnersProducts()
    {
        var result = await _handler.Handle(new ListMyProductsQuery(), TestContext.Current.CancellationToken);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeSameAs(SomeRows);
        ProductTestData.Matches(_filter, ProductTestData.NewProduct(_ownShop.Id)).Should().BeTrue();
    }

    [Fact]
    public async Task HandleIncludesUnavailableAndExcludesOtherShops()
    {
        await _handler.Handle(new ListMyProductsQuery(), TestContext.Current.CancellationToken);

        ProductTestData.Matches(_filter, ProductTestData.NewProduct(_ownShop.Id, isAvailable: false)).Should().BeTrue();
        ProductTestData.Matches(_filter, ProductTestData.NewProduct(ShopId.FromGuid(Guid.NewGuid()))).Should().BeFalse();
    }

    [Fact]
    public async Task HandleLooksUpTheShopOfTheCurrentUser()
    {
        await _handler.Handle(new ListMyProductsQuery(), TestContext.Current.CancellationToken);

        ProductTestData.Matches(_shopLookup.Filter, _ownShop).Should().BeTrue();
        ProductTestData.Matches(_shopLookup.Filter, ShopTestData.NewShop(Guid.NewGuid())).Should().BeFalse();
    }

    [Fact]
    public async Task HandleSortsByName()
    {
        await _handler.Handle(new ListMyProductsQuery(), TestContext.Current.CancellationToken);

        var products = new[]
        {
            ProductTestData.NewProduct(_ownShop.Id, name: "Vrat"),
            ProductTestData.NewProduct(_ownShop.Id, name: "Biftek", isAvailable: false),
            ProductTestData.NewProduct(_ownShop.Id, name: "Rebra"),
        }.AsQueryable();
        _sort!(products).Select(p => p.Name).Should().Equal("Biftek", "Rebra", "Vrat");
    }

    [Fact]
    public async Task HandleOwnerWithoutShopReturnsNotFoundWithoutListing()
    {
        _currentUser.UserId.Returns(Guid.NewGuid());

        var result = await _handler.Handle(new ListMyProductsQuery(), TestContext.Current.CancellationToken);

        result.Error!.Value.Code.Should().Be(Error.NotFound(string.Empty).Code);
        await _productRepository.DidNotReceiveWithAnyArgs().GetArrayAsync<MyProductDto>(default!, default!, default, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task HandleAnonymousCallerReturnsUnauthorizedWithoutReading()
    {
        _currentUser.UserId.Returns((Guid?)null);

        var result = await _handler.Handle(new ListMyProductsQuery(), TestContext.Current.CancellationToken);

        result.Error!.Value.Code.Should().Be(Error.Unauthorized(string.Empty).Code);
        await _shopRepository.DidNotReceiveWithAnyArgs().FirstOrDefaultAsync<ShopId?>(default!, default!, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task HandleCancelledReadThrowsOperationCanceled()
    {
        _productRepository
            .GetArrayAsync(
                Arg.Any<Expression<Func<Product, bool>>>(),
                Arg.Any<Expression<Func<Product, MyProductDto>>>(),
                Arg.Any<Func<IQueryable<Product>, IOrderedQueryable<Product>>?>(),
                Arg.Any<CancellationToken>())
            .ThrowsAsync(new OperationCanceledException());

        var act = () => _handler.Handle(new ListMyProductsQuery(), TestContext.Current.CancellationToken).AsTask();

        await act.Should().ThrowAsync<OperationCanceledException>();
    }
}
