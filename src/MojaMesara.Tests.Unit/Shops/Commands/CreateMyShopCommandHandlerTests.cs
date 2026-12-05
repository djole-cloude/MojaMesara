using System.Linq.Expressions;
using AwesomeAssertions;
using ForEach.Conduit;
using Microsoft.Extensions.Time.Testing;
using MojaMesara.Application.Abstractions;
using MojaMesara.Application.Shops.Commands;
using MojaMesara.Contracts.Account;
using MojaMesara.Contracts.Shops;
using MojaMesara.Domain.Aggregates.Shops;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace MojaMesara.Tests.Unit.Shops.Commands;

[Trait("Category", "Unit")]
public sealed class CreateMyShopCommandHandlerTests
{
    private static readonly Guid Owner = new("33333333-3333-3333-3333-333333333333");

    private readonly IRepository<Shop> _shopRepository = Substitute.For<IRepository<Shop>>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly ICurrentUser _currentUser = Substitute.For<ICurrentUser>();
    private readonly FakeTimeProvider _time = ShopTestData.Clock();
    private readonly CreateMyShopCommandHandler _handler;

    public CreateMyShopCommandHandlerTests()
    {
        _currentUser.UserId.Returns(Owner);
        _currentUser.IsInRole(AuthRoles.ShopOwner).Returns(true);
        _shopRepository.Save(Arg.Any<Shop>()).Returns(ci => ci.Arg<Shop>());
        _handler = new CreateMyShopCommandHandler(_shopRepository, _unitOfWork, _currentUser, _time);
    }

    [Fact]
    public async Task HandleValidRequestSavesTheShopForTheCurrentUserAndCommitsOnce()
    {
        var result = await _handler.Handle(new CreateMyShopCommand(ShopTestData.ValidRequest()), TestContext.Current.CancellationToken);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Profile.Name.Should().Be("Mesara Kod Mileta");
        result.Value!.CreatedAt.Should().Be(ShopTestData.Now);
        result.Value!.ChangedAt.Should().Be(ShopTestData.Now);
        _shopRepository.Received(1).Save(Arg.Is<Shop>(s => s.OwnerUserId == Owner && s.NormalizedCity == "NOVI SAD"));
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HandleMapsOpeningHoursAndClosesMissingDays()
    {
        var result = await _handler.Handle(new CreateMyShopCommand(ShopTestData.ValidRequest()), TestContext.Current.CancellationToken);

        var hours = result.Value!.Profile.OpeningHours;
        hours.Should().HaveCount(7);
        hours.Single(h => h.Day == DayOfWeek.Saturday).Should().BeEquivalentTo(
            new OpeningHoursDto { Day = DayOfWeek.Saturday, IsClosed = false, Opens = new TimeOnly(7, 0), Closes = new TimeOnly(13, 0) });
        hours.Single(h => h.Day == DayOfWeek.Wednesday).IsClosed.Should().BeTrue();
    }

    [Fact]
    public async Task HandleAnonymousCallerReturnsUnauthorizedAndDoesNotSave()
    {
        _currentUser.UserId.Returns((Guid?)null);

        var result = await _handler.Handle(new CreateMyShopCommand(ShopTestData.ValidRequest()), TestContext.Current.CancellationToken);

        result.Error!.Value.Code.Should().Be(Error.Unauthorized(string.Empty).Code);
        _shopRepository.DidNotReceive().Save(Arg.Any<Shop>());
    }

    [Fact]
    public async Task HandleCustomerReturnsUnauthorizedAndDoesNotSave()
    {
        _currentUser.IsInRole(AuthRoles.ShopOwner).Returns(false);

        var result = await _handler.Handle(new CreateMyShopCommand(ShopTestData.ValidRequest()), TestContext.Current.CancellationToken);

        result.IsSuccess.Should().BeFalse();
        result.Error!.Value.Code.Should().Be(Error.Unauthorized(string.Empty).Code);
        _shopRepository.DidNotReceive().Save(Arg.Any<Shop>());
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HandleOwnerWhoAlreadyHasAShopReturnsConflictAndDoesNotSave()
    {
        _shopRepository.AnyAsync(Arg.Any<Expression<Func<Shop, bool>>?>(), Arg.Any<CancellationToken>()).Returns(true);

        var result = await _handler.Handle(new CreateMyShopCommand(ShopTestData.ValidRequest()), TestContext.Current.CancellationToken);

        result.Error!.Value.Code.Should().Be(Error.Conflict(string.Empty).Code);
        _shopRepository.DidNotReceive().Save(Arg.Any<Shop>());
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HandleChecksExistingShopsOfTheCurrentUserOnly()
    {
        Expression<Func<Shop, bool>>? filter = null;
        _shopRepository.AnyAsync(Arg.Any<Expression<Func<Shop, bool>>?>(), Arg.Any<CancellationToken>())
            .Returns(ci =>
            {
                filter = ci.ArgAt<Expression<Func<Shop, bool>>?>(0);
                return false;
            });

        await _handler.Handle(new CreateMyShopCommand(ShopTestData.ValidRequest()), TestContext.Current.CancellationToken);

        filter.Should().NotBeNull();
        ShopTestData.Matches(filter, ShopTestData.NewShop(Owner)).Should().BeTrue();
        ShopTestData.Matches(filter, ShopTestData.NewShop(Guid.NewGuid())).Should().BeFalse();
    }

    [Fact]
    public async Task HandleOpenDayClosingBeforeOpeningReturnsValidationAndDoesNotSave()
    {
        var request = ShopTestData.ValidRequest();
        request.OpeningHours[0].Closes = new TimeOnly(7, 0);

        var result = await _handler.Handle(new CreateMyShopCommand(request), TestContext.Current.CancellationToken);

        result.Error!.Value.Code.Should().Be(Error.Validation(string.Empty).Code);
        result.Error!.Value.Message.Should().Be("On Monday the shop must open before it closes.");
        _shopRepository.DidNotReceive().Save(Arg.Any<Shop>());
    }

    [Fact]
    public async Task HandleOpenDayWithoutTimesReturnsValidation()
    {
        var request = ShopTestData.ValidRequest();
        request.OpeningHours[0].Opens = null;

        var result = await _handler.Handle(new CreateMyShopCommand(request), TestContext.Current.CancellationToken);

        result.Error!.Value.Code.Should().Be(Error.Validation(string.Empty).Code);
    }

    [Fact]
    public async Task HandleMissingNameReturnsValidationAndDoesNotCommit()
    {
        var request = ShopTestData.ValidRequest(name: " ");

        var result = await _handler.Handle(new CreateMyShopCommand(request), TestContext.Current.CancellationToken);

        result.Error!.Value.Message.Should().Be("Name is required.");
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HandleCommitFailurePropagates()
    {
        _unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>()).ThrowsAsync(new InvalidOperationException("unique index"));

        var act = () => _handler.Handle(new CreateMyShopCommand(ShopTestData.ValidRequest()), TestContext.Current.CancellationToken).AsTask();

        await act.Should().ThrowAsync<InvalidOperationException>();
    }

    [Fact]
    public async Task HandleCancelledCommitThrowsOperationCanceled()
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();
        _unitOfWork.SaveChangesAsync(cts.Token).ThrowsAsync(new OperationCanceledException());

        var act = () => _handler.Handle(new CreateMyShopCommand(ShopTestData.ValidRequest()), cts.Token).AsTask();

        await act.Should().ThrowAsync<OperationCanceledException>();
    }
}
