using System.Linq.Expressions;
using AwesomeAssertions;
using ForEach.Conduit;
using Microsoft.Extensions.Time.Testing;
using MojaMesara.Application.Abstractions;
using MojaMesara.Application.Shops.Commands;
using MojaMesara.Domain.Aggregates.Shops;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace MojaMesara.Tests.Unit.Shops.Commands;

[Trait("Category", "Unit")]
public sealed class UpdateMyShopCommandHandlerTests
{
    private static readonly Guid Owner = new("44444444-4444-4444-4444-444444444444");

    private readonly IRepository<Shop> _shopRepository = Substitute.For<IRepository<Shop>>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly ICurrentUser _currentUser = Substitute.For<ICurrentUser>();
    private readonly FakeTimeProvider _time = ShopTestData.Clock();
    private readonly UpdateMyShopCommandHandler _handler;
    private readonly Shop _stored = ShopTestData.NewShop(Owner, name: "Stara mesara", city: "Beograd");
    private Expression<Func<Shop, bool>>? _filter;

    public UpdateMyShopCommandHandlerTests()
    {
        _currentUser.UserId.Returns(Owner);
        _shopRepository.SingleOrDefaultAsync(Arg.Any<Expression<Func<Shop, bool>>?>(), Arg.Any<CancellationToken>())
            .Returns(ci =>
            {
                _filter = ci.ArgAt<Expression<Func<Shop, bool>>?>(0);
                return ShopTestData.Matches(_filter, _stored) ? _stored : null;
            });
        _time.Advance(TimeSpan.FromDays(2));
        _handler = new UpdateMyShopCommandHandler(_shopRepository, _unitOfWork, _currentUser, _time);
    }

    [Fact]
    public async Task HandleOwnerChangesTheProfileAndCommitsOnce()
    {
        var result = await _handler.Handle(new UpdateMyShopCommand(ShopTestData.ValidRequest(name: "Nova mesara")), TestContext.Current.CancellationToken);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Profile.Name.Should().Be("Nova mesara");
        _stored.Name.Should().Be("Nova mesara");
        _stored.NormalizedCity.Should().Be("NOVI SAD");
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HandleStampsChangedAtAndKeepsCreatedAt()
    {
        var result = await _handler.Handle(new UpdateMyShopCommand(ShopTestData.ValidRequest()), TestContext.Current.CancellationToken);

        result.Value!.ChangedAt.Should().Be(ShopTestData.Now.AddDays(2));
        result.Value!.CreatedAt.Should().Be(ShopTestData.Now);
        result.Value!.ShopId.Should().Be(_stored.Id.Value);
    }

    [Fact]
    public async Task HandleOwnerWithoutShopReturnsNotFoundAndDoesNotCommit()
    {
        _currentUser.UserId.Returns(Guid.NewGuid());

        var result = await _handler.Handle(new UpdateMyShopCommand(ShopTestData.ValidRequest()), TestContext.Current.CancellationToken);

        result.Error!.Value.Code.Should().Be(Error.NotFound(string.Empty).Code);
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HandleForeignOwnerCannotReachAnotherOwnersShop()
    {
        var foreignOwner = Guid.NewGuid();
        _currentUser.UserId.Returns(foreignOwner);

        var result = await _handler.Handle(new UpdateMyShopCommand(ShopTestData.ValidRequest(name: "Preuzeta")), TestContext.Current.CancellationToken);

        result.Error!.Value.Code.Should().Be(Error.NotFound(string.Empty).Code);
        ShopTestData.Matches(_filter, _stored).Should().BeFalse();
        ShopTestData.Matches(_filter, ShopTestData.NewShop(foreignOwner)).Should().BeTrue();
        _stored.Name.Should().Be("Stara mesara");
    }

    [Fact]
    public async Task HandleAnonymousCallerReturnsUnauthorizedWithoutReading()
    {
        _currentUser.UserId.Returns((Guid?)null);

        var result = await _handler.Handle(new UpdateMyShopCommand(ShopTestData.ValidRequest()), TestContext.Current.CancellationToken);

        result.Error!.Value.Code.Should().Be(Error.Unauthorized(string.Empty).Code);
        await _shopRepository.DidNotReceiveWithAnyArgs().SingleOrDefaultAsync(default, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task HandleInvalidProfileReturnsValidationAndLeavesTheShopUnchanged()
    {
        var request = ShopTestData.ValidRequest();
        request.City = " ";

        var result = await _handler.Handle(new UpdateMyShopCommand(request), TestContext.Current.CancellationToken);

        result.Error!.Value.Code.Should().Be(Error.Validation(string.Empty).Code);
        result.Error!.Value.Message.Should().Be("City is required.");
        _stored.Name.Should().Be("Stara mesara");
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HandleMissingBodyReturnsValidation()
    {
        var result = await _handler.Handle(new UpdateMyShopCommand(null!), TestContext.Current.CancellationToken);

        result.Error!.Value.Code.Should().Be(Error.Validation(string.Empty).Code);
    }

    [Fact]
    public async Task HandleCommitFailurePropagates()
    {
        _unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>()).ThrowsAsync(new InvalidOperationException("db"));

        var act = () => _handler.Handle(new UpdateMyShopCommand(ShopTestData.ValidRequest()), TestContext.Current.CancellationToken).AsTask();

        await act.Should().ThrowAsync<InvalidOperationException>();
    }

    [Fact]
    public async Task HandleCancelledReadThrowsOperationCanceled()
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();
        _shopRepository.SingleOrDefaultAsync(Arg.Any<Expression<Func<Shop, bool>>?>(), cts.Token).ThrowsAsync(new OperationCanceledException());

        var act = () => _handler.Handle(new UpdateMyShopCommand(ShopTestData.ValidRequest()), cts.Token).AsTask();

        await act.Should().ThrowAsync<OperationCanceledException>();
    }
}
