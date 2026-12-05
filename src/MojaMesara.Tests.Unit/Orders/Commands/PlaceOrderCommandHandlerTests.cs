using System.Linq.Expressions;
using AwesomeAssertions;
using ForEach.Conduit;
using MojaMesara.Application.Abstractions;
using MojaMesara.Application.Mappers;
using MojaMesara.Application.Orders.Commands;
using MojaMesara.Contracts.Shops;
using MojaMesara.Domain.Aggregates.Orders;
using MojaMesara.Domain.Aggregates.Products;
using MojaMesara.Domain.Aggregates.Shops;
using MojaMesara.Tests.Unit.Products;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using DomainUnit = MojaMesara.Domain.Aggregates.Products.ProductUnit;

namespace MojaMesara.Tests.Unit.Orders.Commands;

[Trait("Category", "Unit")]
public sealed class PlaceOrderCommandHandlerTests
{
    private readonly OrderHandlerFixture _f = new();
    private readonly IReadOnlyRepository<Product> _productRepository = Substitute.For<IReadOnlyRepository<Product>>();
    private readonly Product _biftek;
    private readonly Product _cevapi;
    private readonly Product _kulen;
    private readonly Product _foreign;
    private readonly PlaceOrderCommandHandler _handler;
    private Expression<Func<Product, bool>>? _productFilter;

    public PlaceOrderCommandHandlerTests()
    {
        _biftek = ProductTestData.NewProduct(_f.OwnShop.Id, name: "Juneći biftek", price: 2490m);
        _cevapi = Product.Create(_f.OwnShop.Id, "Ćevapi", ProductCategory.Beef, null, 45m, DomainUnit.Piece, true, OrderTestData.Now);
        _kulen = ProductTestData.NewProduct(_f.OwnShop.Id, name: "Kulen", isAvailable: false);
        _foreign = ProductTestData.NewProduct(_f.ForeignShop.Id, name: "Tuđi biftek");

        Product[] products = [_biftek, _cevapi, _kulen, _foreign];
        _productRepository.GetArrayAsync(
                Arg.Any<Expression<Func<Product, bool>>>(),
                Arg.Any<Expression<Func<Product, OrderMapper.OrderableProduct>>>(),
                Arg.Any<Func<IQueryable<Product>, IOrderedQueryable<Product>>?>(),
                Arg.Any<CancellationToken>())
            .Returns(ci =>
            {
                _productFilter = ci.ArgAt<Expression<Func<Product, bool>>>(0);
                var selector = ci.ArgAt<Expression<Func<Product, OrderMapper.OrderableProduct>>>(1).Compile();
                return products.Where(_productFilter.Compile()).Select(selector).ToArray();
            });

        Shop[] shops = [_f.OwnShop, _f.ForeignShop];
        _f.ShopRepository.FirstOrDefaultAsync(
                Arg.Any<Expression<Func<Shop, bool>>>(),
                Arg.Any<Expression<Func<Shop, ShopDto>>>(),
                Arg.Any<CancellationToken>())
            .Returns(ci =>
            {
                var filter = ci.ArgAt<Expression<Func<Shop, bool>>>(0).Compile();
                var selector = ci.ArgAt<Expression<Func<Shop, ShopDto>>>(1).Compile();
                return shops.Where(filter).Select(selector).FirstOrDefault();
            });

        _handler = new PlaceOrderCommandHandler(
            _f.OrderRepository, _f.ShopRepository, _productRepository, _f.UnitOfWork, _f.CurrentUser, _f.Time);
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task HandleSavesTheOrderForTheCurrentCustomerAndCommitsOnce()
    {
        var request = OrderTestData.Request(_f.OwnShop.Id, (_biftek.Id.Value, 1.5m), (_cevapi.Id.Value, 10m));

        var result = await _handler.Handle(new PlaceOrderCommand(request), Ct);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Status.Should().Be(Contracts.Orders.OrderStatus.Placed);
        result.Value.CanCancel.Should().BeTrue();
        result.Value.ShopName.Should().Be(_f.OwnShop.Name);
        result.Value.Note.Should().Be("Isecite na šnicle.");
        result.Value.Total.Should().Be(3735m + 450m);
        _f.OrderRepository.Received(1).Save(Arg.Is<Order>(o =>
            o.CustomerUserId == OrderTestData.Customer && o.ShopId == _f.OwnShop.Id && o.Lines.Count == 2));
        await _f.UnitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HandleCopiesNameUnitAndPriceFromTheDatabase()
    {
        var request = OrderTestData.Request(_f.OwnShop.Id, (_cevapi.Id.Value, 3m));

        var result = await _handler.Handle(new PlaceOrderCommand(request), Ct);

        var line = result.Value!.Lines.Should().ContainSingle().Which;
        line.ProductName.Should().Be("Ćevapi");
        line.Unit.Should().Be(Contracts.Products.ProductUnit.Piece);
        line.UnitPrice.Should().Be(45m);
        line.LineTotal.Should().Be(135m);
    }

    [Fact]
    public async Task HandleProductOfAnotherShopIsRejectedWithoutWrites()
    {
        var request = OrderTestData.Request(_f.OwnShop.Id, (_biftek.Id.Value, 1m), (_foreign.Id.Value, 1m));

        var result = await _handler.Handle(new PlaceOrderCommand(request), Ct);

        result.Error!.Value.Code.Should().Be(Error.Validation(string.Empty).Code);
        _productFilter!.Compile()(_foreign).Should().BeFalse("the shop condition is part of the product query");
        _f.OrderRepository.DidNotReceiveWithAnyArgs().Save(default!);
        await _f.UnitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HandleUnknownProductIsRejected()
    {
        var request = OrderTestData.Request(_f.OwnShop.Id, (Guid.NewGuid(), 1m));

        var result = await _handler.Handle(new PlaceOrderCommand(request), Ct);

        result.Error!.Value.Code.Should().Be(Error.Validation(string.Empty).Code);
        result.Error.Value.Message.Should().Contain("nije u ponudi");
    }

    [Fact]
    public async Task HandleUnavailableProductIsRejectedByName()
    {
        var request = OrderTestData.Request(_f.OwnShop.Id, (_kulen.Id.Value, 1m));

        var result = await _handler.Handle(new PlaceOrderCommand(request), Ct);

        result.Error!.Value.Code.Should().Be(Error.Validation(string.Empty).Code);
        result.Error.Value.Message.Should().Contain("Kulen").And.Contain("nema na stanju");
    }

    [Fact]
    public async Task HandleUnknownShopIsNotFound()
    {
        var request = OrderTestData.Request(ShopId.FromGuid(Guid.NewGuid()), (_biftek.Id.Value, 1m));

        var result = await _handler.Handle(new PlaceOrderCommand(request), Ct);

        result.Error!.Value.Code.Should().Be(Error.NotFound(string.Empty).Code);
    }

    [Fact]
    public async Task HandleSlotOutsideTheRuleIsRejected()
    {
        var request = OrderTestData.Request(_f.OwnShop.Id, (_biftek.Id.Value, 1m)) with { PickupAt = OrderTestData.Now.AddHours(1) };

        var result = await _handler.Handle(new PlaceOrderCommand(request), Ct);

        result.Error!.Value.Code.Should().Be(Error.Validation(string.Empty).Code);
        result.Error.Value.Message.Should().Contain("najmanje 2 sata");
        await _f.UnitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HandleSlotOnAClosedDayIsRejected()
    {
        // Tuesday: the test shop opens on Mondays only.
        var request = OrderTestData.Request(_f.OwnShop.Id, (_biftek.Id.Value, 1m)) with { PickupAt = OrderTestData.Now.AddDays(1) };

        var result = await _handler.Handle(new PlaceOrderCommand(request), Ct);

        result.Error!.Value.Message.Should().Be("Mesara tog dana ne radi.");
    }

    [Fact]
    public async Task HandleInvalidQuantityIsRejected()
    {
        var request = OrderTestData.Request(_f.OwnShop.Id, (_cevapi.Id.Value, 1.5m));

        var result = await _handler.Handle(new PlaceOrderCommand(request), Ct);

        result.Error!.Value.Code.Should().Be(Error.Validation(string.Empty).Code);
        result.Error.Value.Message.Should().Contain("ceo broj");
    }

    [Fact]
    public async Task HandleEmptyBasketIsRejectedWithoutReading()
    {
        var result = await _handler.Handle(new PlaceOrderCommand(OrderTestData.Request(_f.OwnShop.Id)), Ct);
        var missing = await _handler.Handle(new PlaceOrderCommand(null!), Ct);

        result.Error!.Value.Code.Should().Be(Error.Validation(string.Empty).Code);
        missing.Error!.Value.Code.Should().Be(Error.Validation(string.Empty).Code);
        _productFilter.Should().BeNull();
    }

    [Fact]
    public async Task HandleShopOwnerCannotOrder()
    {
        _f.AsOwner();

        var result = await _handler.Handle(new PlaceOrderCommand(OrderTestData.Request(_f.OwnShop.Id, (_biftek.Id.Value, 1m))), Ct);

        result.Error!.Value.Code.Should().Be(Error.Unauthorized(string.Empty).Code);
    }

    [Fact]
    public async Task HandleAnonymousCallerReturnsUnauthorized()
    {
        _f.Anonymous();

        var result = await _handler.Handle(new PlaceOrderCommand(OrderTestData.Request(_f.OwnShop.Id, (_biftek.Id.Value, 1m))), Ct);

        result.Error!.Value.Code.Should().Be(Error.Unauthorized(string.Empty).Code);
    }

    [Fact]
    public async Task HandleCommitFailurePropagates()
    {
        _f.UnitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>()).ThrowsAsync(new InvalidOperationException("db"));

        var act = () => _handler.Handle(new PlaceOrderCommand(OrderTestData.Request(_f.OwnShop.Id, (_biftek.Id.Value, 1m))), Ct).AsTask();

        await act.Should().ThrowAsync<InvalidOperationException>();
    }
}
