using System.Linq.Expressions;
using AwesomeAssertions;
using ForEach.Conduit;
using MojaMesara.Application.Abstractions;
using MojaMesara.Application.Shops.Queries;
using MojaMesara.Contracts.Common;
using MojaMesara.Contracts.Shops;
using MojaMesara.Domain.Aggregates.Shops;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace MojaMesara.Tests.Unit.Shops.Queries;

[Trait("Category", "Unit")]
public sealed class ListShopsQueryHandlerTests
{
    private static readonly PagedResult<ShopSummaryDto> SomePage =
        new([new ShopSummaryDto { ShopId = Guid.NewGuid(), Name = "Mesara", City = "Novi Sad" }], 1, 20, 1);

    private static readonly string[] UnsortedNames = ["Zlatibor", "Avala", "Morava"];

    private readonly IReadOnlyRepository<Shop> _shopRepository = Substitute.For<IReadOnlyRepository<Shop>>();
    private readonly ListShopsQueryHandler _handler;
    private PageRequest? _pageRequest;
    private Expression<Func<Shop, bool>>? _filter;
    private Func<IQueryable<Shop>, IOrderedQueryable<Shop>>? _sort;

    public ListShopsQueryHandlerTests()
    {
        _shopRepository
            .GetPagedArrayAsync(
                Arg.Any<Expression<Func<Shop, ShopSummaryDto>>>(),
                Arg.Any<PageRequest?>(),
                Arg.Any<Expression<Func<Shop, bool>>?>(),
                Arg.Any<Func<IQueryable<Shop>, IOrderedQueryable<Shop>>?>(),
                Arg.Any<CancellationToken>())
            .Returns(ci =>
            {
                _pageRequest = ci.ArgAt<PageRequest?>(1);
                _filter = ci.ArgAt<Expression<Func<Shop, bool>>?>(2);
                _sort = ci.ArgAt<Func<IQueryable<Shop>, IOrderedQueryable<Shop>>?>(3);
                return SomePage;
            });
        _handler = new ListShopsQueryHandler(_shopRepository);
    }

    [Fact]
    public async Task HandleWithoutCityReturnsTheRepositoryPageUnfiltered()
    {
        var result = await _handler.Handle(new ListShopsQuery(null), TestContext.Current.CancellationToken);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Should().BeSameAs(SomePage);
        _filter.Should().BeNull();
        _pageRequest.Should().Be(new PageRequest(1, PageRequest.DefaultPageSize));
    }

    [Fact]
    public async Task HandleWithCityMatchesOnlyShopsInThatCityIgnoringCaseAndSpaces()
    {
        var result = await _handler.Handle(new ListShopsQuery(" novi SAD ", 2, 10), TestContext.Current.CancellationToken);

        result.IsSuccess.Should().BeTrue();
        _pageRequest.Should().Be(new PageRequest(2, 10));
        ShopTestData.Matches(_filter, ShopTestData.NewShop(Guid.NewGuid(), city: "Novi Sad")).Should().BeTrue();
        ShopTestData.Matches(_filter, ShopTestData.NewShop(Guid.NewGuid(), city: "Beograd")).Should().BeFalse();
    }

    [Fact]
    public async Task HandleWithBlankCityDoesNotFilter()
    {
        await _handler.Handle(new ListShopsQuery("   "), TestContext.Current.CancellationToken);

        _filter.Should().BeNull();
    }

    [Fact]
    public async Task HandleSortsShopsByName()
    {
        await _handler.Handle(new ListShopsQuery(null), TestContext.Current.CancellationToken);

        var shops = UnsortedNames.Select(name => ShopTestData.NewShop(Guid.NewGuid(), name)).AsQueryable();
        _sort!(shops).Select(s => s.Name).Should().Equal("Avala", "Morava", "Zlatibor");
    }

    [Theory]
    [InlineData(0, 20)]
    [InlineData(-1, 20)]
    [InlineData(1, 0)]
    [InlineData(1, PageRequest.MaxPageSize + 1)]
    public async Task HandleOutOfRangePagingReturnsValidationAndDoesNotQuery(int page, int pageSize)
    {
        var result = await _handler.Handle(new ListShopsQuery(null, page, pageSize), TestContext.Current.CancellationToken);

        result.IsSuccess.Should().BeFalse();
        result.Error!.Value.Code.Should().Be(Error.Validation(string.Empty).Code);
        await _shopRepository.DidNotReceiveWithAnyArgs().GetPagedArrayAsync<ShopSummaryDto>(default!, cancellationToken: TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task HandleAcceptsTheLargestPageSize()
    {
        var result = await _handler.Handle(new ListShopsQuery(null, 1, PageRequest.MaxPageSize), TestContext.Current.CancellationToken);

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task HandleForwardsTheCancellationToken()
    {
        using var cts = new CancellationTokenSource();

        await _handler.Handle(new ListShopsQuery(null), cts.Token);

        await _shopRepository.Received(1).GetPagedArrayAsync(
            Arg.Any<Expression<Func<Shop, ShopSummaryDto>>>(),
            Arg.Any<PageRequest?>(),
            Arg.Any<Expression<Func<Shop, bool>>?>(),
            Arg.Any<Func<IQueryable<Shop>, IOrderedQueryable<Shop>>?>(),
            cts.Token);
    }

    [Fact]
    public async Task HandleCancelledReadThrowsOperationCanceled()
    {
        _shopRepository
            .GetPagedArrayAsync(
                Arg.Any<Expression<Func<Shop, ShopSummaryDto>>>(),
                Arg.Any<PageRequest?>(),
                Arg.Any<Expression<Func<Shop, bool>>?>(),
                Arg.Any<Func<IQueryable<Shop>, IOrderedQueryable<Shop>>?>(),
                Arg.Any<CancellationToken>())
            .ThrowsAsync(new OperationCanceledException());

        var act = () => _handler.Handle(new ListShopsQuery(null), TestContext.Current.CancellationToken).AsTask();

        await act.Should().ThrowAsync<OperationCanceledException>();
    }
}
