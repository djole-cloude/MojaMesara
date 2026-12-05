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
using CategoryDto = MojaMesara.Contracts.Products.ProductCategory;
using DomainCategory = MojaMesara.Domain.Aggregates.Products.ProductCategory;

namespace MojaMesara.Tests.Unit.Products.Queries;

[Trait("Category", "Unit")]
public sealed class ListShopProductsQueryHandlerTests
{
    private static readonly ShopId Shop = ShopId.FromGuid(new Guid("66666666-6666-6666-6666-666666666666"));
    private static readonly ProductDto[] SomeRows = [new() { ProductId = Guid.NewGuid(), Name = "Biftek" }];

    private readonly IReadOnlyRepository<Product> _productRepository = Substitute.For<IReadOnlyRepository<Product>>();
    private readonly IReadOnlyRepository<Shop> _shopRepository = Substitute.For<IReadOnlyRepository<Shop>>();
    private readonly ListShopProductsQueryHandler _handler;
    private Expression<Func<Product, bool>>? _filter;
    private Func<IQueryable<Product>, IOrderedQueryable<Product>>? _sort;

    public ListShopProductsQueryHandlerTests()
    {
        _shopRepository.AnyAsync(Arg.Any<Expression<Func<Shop, bool>>?>(), Arg.Any<CancellationToken>()).Returns(true);
        _productRepository
            .GetArrayAsync(
                Arg.Any<Expression<Func<Product, bool>>>(),
                Arg.Any<Expression<Func<Product, ProductDto>>>(),
                Arg.Any<Func<IQueryable<Product>, IOrderedQueryable<Product>>?>(),
                Arg.Any<CancellationToken>())
            .Returns(ci =>
            {
                _filter = ci.ArgAt<Expression<Func<Product, bool>>>(0);
                _sort = ci.ArgAt<Func<IQueryable<Product>, IOrderedQueryable<Product>>?>(2);
                return SomeRows;
            });
        _handler = new ListShopProductsQueryHandler(_productRepository, _shopRepository);
    }

    [Fact]
    public async Task HandleReturnsTheShopsProductsOnly()
    {
        var result = await _handler.Handle(new ListShopProductsQuery(Shop.Value), TestContext.Current.CancellationToken);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeSameAs(SomeRows);
        ProductTestData.Matches(_filter, ProductTestData.NewProduct(Shop)).Should().BeTrue();
        ProductTestData.Matches(_filter, ProductTestData.NewProduct(ShopId.FromGuid(Guid.NewGuid()))).Should().BeFalse();
    }

    [Fact]
    public async Task HandleIncludesUnavailableProducts()
    {
        await _handler.Handle(new ListShopProductsQuery(Shop.Value), TestContext.Current.CancellationToken);

        ProductTestData.Matches(_filter, ProductTestData.NewProduct(Shop, isAvailable: false)).Should().BeTrue();
    }

    [Fact]
    public async Task HandleWithCategoryMatchesOnlyThatCategoryOfTheShop()
    {
        await _handler.Handle(new ListShopProductsQuery(Shop.Value, CategoryDto.Lamb), TestContext.Current.CancellationToken);

        ProductTestData.Matches(_filter, ProductTestData.NewProduct(Shop, category: DomainCategory.Lamb)).Should().BeTrue();
        ProductTestData.Matches(_filter, ProductTestData.NewProduct(Shop, category: DomainCategory.Beef)).Should().BeFalse();
        ProductTestData.Matches(_filter, ProductTestData.NewProduct(ShopId.FromGuid(Guid.NewGuid()), category: DomainCategory.Lamb)).Should().BeFalse();
    }

    [Fact]
    public async Task HandleSortsAvailableFirstThenByName()
    {
        await _handler.Handle(new ListShopProductsQuery(Shop.Value), TestContext.Current.CancellationToken);

        var products = new[]
        {
            ProductTestData.NewProduct(Shop, name: "Vrat", isAvailable: false),
            ProductTestData.NewProduct(Shop, name: "Rebra"),
            ProductTestData.NewProduct(Shop, name: "Ajvar kobasica", isAvailable: false),
            ProductTestData.NewProduct(Shop, name: "Biftek"),
        }.AsQueryable();
        _sort!(products).Select(p => p.Name).Should().Equal("Biftek", "Rebra", "Ajvar kobasica", "Vrat");
    }

    [Fact]
    public async Task HandleUnknownShopReturnsNotFoundAndDoesNotListProducts()
    {
        _shopRepository.AnyAsync(Arg.Any<Expression<Func<Shop, bool>>?>(), Arg.Any<CancellationToken>()).Returns(false);

        var result = await _handler.Handle(new ListShopProductsQuery(Guid.NewGuid()), TestContext.Current.CancellationToken);

        result.Error!.Value.Code.Should().Be(Error.NotFound(string.Empty).Code);
        await _productRepository.DidNotReceiveWithAnyArgs().GetArrayAsync<ProductDto>(default!, default!, default, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task HandleUndefinedCategoryReturnsValidationWithoutQuerying()
    {
        var result = await _handler.Handle(new ListShopProductsQuery(Shop.Value, (CategoryDto)99), TestContext.Current.CancellationToken);

        result.Error!.Value.Code.Should().Be(Error.Validation(string.Empty).Code);
        await _shopRepository.DidNotReceiveWithAnyArgs().AnyAsync(default, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task HandleChecksTheShopByItsId()
    {
        Expression<Func<Shop, bool>>? shopFilter = null;
        _shopRepository.AnyAsync(Arg.Do<Expression<Func<Shop, bool>>?>(f => shopFilter = f), Arg.Any<CancellationToken>()).Returns(true);
        var shop = ShopTestDataShop();

        await _handler.Handle(new ListShopProductsQuery(shop.Id.Value), TestContext.Current.CancellationToken);

        ProductTestData.Matches(shopFilter, shop).Should().BeTrue();
        ProductTestData.Matches(shopFilter, ShopTestDataShop()).Should().BeFalse();
    }

    [Fact]
    public async Task HandleCancelledReadThrowsOperationCanceled()
    {
        _shopRepository.AnyAsync(Arg.Any<Expression<Func<Shop, bool>>?>(), Arg.Any<CancellationToken>()).ThrowsAsync(new OperationCanceledException());

        var act = () => _handler.Handle(new ListShopProductsQuery(Shop.Value), TestContext.Current.CancellationToken).AsTask();

        await act.Should().ThrowAsync<OperationCanceledException>();
    }

    private static Shop ShopTestDataShop() => Shops.ShopTestData.NewShop(Guid.NewGuid());
}
