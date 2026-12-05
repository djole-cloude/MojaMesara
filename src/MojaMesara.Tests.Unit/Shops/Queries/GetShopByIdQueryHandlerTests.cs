using System.Linq.Expressions;
using AwesomeAssertions;
using ForEach.Conduit;
using MojaMesara.Application.Abstractions;
using MojaMesara.Application.Mappers;
using MojaMesara.Application.Shops.Queries;
using MojaMesara.Contracts.Shops;
using MojaMesara.Domain.Aggregates.Shops;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace MojaMesara.Tests.Unit.Shops.Queries;

[Trait("Category", "Unit")]
public sealed class GetShopByIdQueryHandlerTests
{
    private readonly IReadOnlyRepository<Shop> _shopRepository = Substitute.For<IReadOnlyRepository<Shop>>();
    private readonly GetShopByIdQueryHandler _handler;
    private Expression<Func<Shop, bool>>? _filter;
    private Expression<Func<Shop, ShopDto>>? _projection;
    private ShopDto? _stored;

    public GetShopByIdQueryHandlerTests()
    {
        _shopRepository
            .SingleOrDefaultAsync(Arg.Any<Expression<Func<Shop, bool>>>(), Arg.Any<Expression<Func<Shop, ShopDto>>>(), Arg.Any<CancellationToken>())
            .Returns(ci =>
            {
                _filter = ci.ArgAt<Expression<Func<Shop, bool>>>(0);
                _projection = ci.ArgAt<Expression<Func<Shop, ShopDto>>>(1);
                return _stored;
            });
        _handler = new GetShopByIdQueryHandler(_shopRepository);
    }

    [Fact]
    public async Task HandleExistingShopReturnsItsProfile()
    {
        _stored = new ShopDto { ShopId = Guid.NewGuid(), Name = "Mesara" };

        var result = await _handler.Handle(new GetShopByIdQuery(_stored.ShopId), TestContext.Current.CancellationToken);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Should().BeSameAs(_stored);
    }

    [Fact]
    public async Task HandleMissingShopReturnsNotFound()
    {
        var result = await _handler.Handle(new GetShopByIdQuery(Guid.NewGuid()), TestContext.Current.CancellationToken);

        result.IsSuccess.Should().BeFalse();
        result.Error!.Value.Code.Should().Be(Error.NotFound(string.Empty).Code);
    }

    [Fact]
    public async Task HandleFiltersOnTheRequestedIdOnly()
    {
        var wanted = ShopTestData.NewShop(Guid.NewGuid());
        var other = ShopTestData.NewShop(Guid.NewGuid());

        await _handler.Handle(new GetShopByIdQuery(wanted.Id.Value), TestContext.Current.CancellationToken);

        ShopTestData.Matches(_filter, wanted).Should().BeTrue();
        ShopTestData.Matches(_filter, other).Should().BeFalse();
    }

    [Fact]
    public async Task HandleReadsThroughTheTranslatableProjection()
    {
        await _handler.Handle(new GetShopByIdQuery(Guid.NewGuid()), TestContext.Current.CancellationToken);

        _projection.Should().BeSameAs(ShopMapper.ToDtoProjection);
    }

    [Fact]
    public async Task HandleNeedsNoSignedInUser()
    {
        var shop = ShopTestData.NewShop(Guid.NewGuid());
        _stored = ShopMapper.ToDtoProjection.Compile()(shop);

        var result = await _handler.Handle(new GetShopByIdQuery(shop.Id.Value), TestContext.Current.CancellationToken);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Name.Should().Be(shop.Name);
    }

    [Fact]
    public async Task HandleForwardsTheCancellationToken()
    {
        using var cts = new CancellationTokenSource();

        await _handler.Handle(new GetShopByIdQuery(Guid.NewGuid()), cts.Token);

        await _shopRepository.Received(1).SingleOrDefaultAsync(
            Arg.Any<Expression<Func<Shop, bool>>>(), Arg.Any<Expression<Func<Shop, ShopDto>>>(), cts.Token);
    }

    [Fact]
    public async Task HandleRepositoryFailurePropagates()
    {
        _shopRepository
            .SingleOrDefaultAsync(Arg.Any<Expression<Func<Shop, bool>>>(), Arg.Any<Expression<Func<Shop, ShopDto>>>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("database down"));

        var act = () => _handler.Handle(new GetShopByIdQuery(Guid.NewGuid()), TestContext.Current.CancellationToken).AsTask();

        await act.Should().ThrowAsync<InvalidOperationException>();
    }
}
