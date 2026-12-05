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
public sealed class GetMyShopQueryHandlerTests
{
    private static readonly Guid Owner = new("22222222-2222-2222-2222-222222222222");

    private readonly IReadOnlyRepository<Shop> _shopRepository = Substitute.For<IReadOnlyRepository<Shop>>();
    private readonly ICurrentUser _currentUser = Substitute.For<ICurrentUser>();
    private readonly GetMyShopQueryHandler _handler;
    private Expression<Func<Shop, bool>>? _filter;
    private Expression<Func<Shop, MyShopDto>>? _projection;
    private MyShopDto? _stored;

    public GetMyShopQueryHandlerTests()
    {
        _currentUser.UserId.Returns(Owner);
        _shopRepository
            .SingleOrDefaultAsync(Arg.Any<Expression<Func<Shop, bool>>>(), Arg.Any<Expression<Func<Shop, MyShopDto>>>(), Arg.Any<CancellationToken>())
            .Returns(ci =>
            {
                _filter = ci.ArgAt<Expression<Func<Shop, bool>>>(0);
                _projection = ci.ArgAt<Expression<Func<Shop, MyShopDto>>>(1);
                return _stored;
            });
        _handler = new GetMyShopQueryHandler(_shopRepository, _currentUser);
    }

    [Fact]
    public async Task HandleOwnerWithShopReturnsTheEditableProfile()
    {
        _stored = ShopMapper.ToMyShopProjection.Compile()(ShopTestData.NewShop(Owner));

        var result = await _handler.Handle(new GetMyShopQuery(), TestContext.Current.CancellationToken);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Profile.Name.Should().Be("Mesara Kod Mileta");
        result.Value!.Profile.OpeningHours.Should().HaveCount(7);
    }

    [Fact]
    public async Task HandleOwnerWithoutShopReturnsNotFound()
    {
        var result = await _handler.Handle(new GetMyShopQuery(), TestContext.Current.CancellationToken);

        result.IsSuccess.Should().BeFalse();
        result.Error!.Value.Code.Should().Be(Error.NotFound(string.Empty).Code);
    }

    [Fact]
    public async Task HandleAnonymousCallerReturnsUnauthorizedWithoutQuerying()
    {
        _currentUser.UserId.Returns((Guid?)null);

        var result = await _handler.Handle(new GetMyShopQuery(), TestContext.Current.CancellationToken);

        result.IsSuccess.Should().BeFalse();
        result.Error!.Value.Code.Should().Be(Error.Unauthorized(string.Empty).Code);
        await _shopRepository.DidNotReceiveWithAnyArgs().SingleOrDefaultAsync<MyShopDto>(default!, default!, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task HandleMatchesOnlyTheCurrentUsersShop()
    {
        await _handler.Handle(new GetMyShopQuery(), TestContext.Current.CancellationToken);

        ShopTestData.Matches(_filter, ShopTestData.NewShop(Owner)).Should().BeTrue();
        ShopTestData.Matches(_filter, ShopTestData.NewShop(Guid.NewGuid())).Should().BeFalse();
    }

    [Fact]
    public async Task HandleReadsThroughTheTranslatableProjection()
    {
        await _handler.Handle(new GetMyShopQuery(), TestContext.Current.CancellationToken);

        _projection.Should().BeSameAs(ShopMapper.ToMyShopProjection);
    }

    [Fact]
    public async Task HandleForwardsTheCancellationToken()
    {
        using var cts = new CancellationTokenSource();

        await _handler.Handle(new GetMyShopQuery(), cts.Token);

        await _shopRepository.Received(1).SingleOrDefaultAsync(
            Arg.Any<Expression<Func<Shop, bool>>>(), Arg.Any<Expression<Func<Shop, MyShopDto>>>(), cts.Token);
    }

    [Fact]
    public async Task HandleRepositoryFailurePropagates()
    {
        _shopRepository
            .SingleOrDefaultAsync(Arg.Any<Expression<Func<Shop, bool>>>(), Arg.Any<Expression<Func<Shop, MyShopDto>>>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new OperationCanceledException());

        var act = () => _handler.Handle(new GetMyShopQuery(), TestContext.Current.CancellationToken).AsTask();

        await act.Should().ThrowAsync<OperationCanceledException>();
    }
}
