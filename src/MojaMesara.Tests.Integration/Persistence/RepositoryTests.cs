using System.Net.Http.Json;
using AwesomeAssertions;
using Microsoft.Extensions.DependencyInjection;
using MojaMesara.Application.Abstractions;
using MojaMesara.Contracts.Account;
using MojaMesara.Contracts.Common;
using MojaMesara.Domain.Aggregates.Shops;
using MojaMesara.Tests.Integration.Infrastructure;

namespace MojaMesara.Tests.Integration.Persistence;

/// <summary>The generic repository and unit of work against real PostgreSQL, through the API's own DI container.</summary>
[Trait("Category", "Integration")]
[Collection(DatabaseTestGroup.Name)]
public sealed class RepositoryTests(PostgresFixture database) : IAsyncDisposable
{
    private static readonly DateTimeOffset Now = new(2026, 3, 2, 9, 30, 0, TimeSpan.Zero);
    private static readonly string[] UnsortedNames = ["C", "A", "B"];

    private readonly ApiFactory _factory = new(database);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task SavedShopRoundTripsWithOpeningHoursAndUtcInstants()
    {
        var shop = NewShop(await NewOwnerAsync(), "Okrugla");
        await InScopeAsync(async (repository, unitOfWork) =>
        {
            repository.Save(shop);
            await unitOfWork.SaveChangesAsync(Ct);
        });

        await InScopeAsync(async (repository, _) =>
        {
            var loaded = await repository.GetAsync(shop.Id, Ct);
            loaded!.Name.Should().Be("Okrugla");
            loaded.CreatedAt.Should().Be(Now);
            loaded.OpeningHours.Should().HaveCount(7);
            loaded.OpeningHours.Single(h => h.Day == DayOfWeek.Monday).Closes.Should().Be(new TimeOnly(16, 0));
        });
    }

    [Fact]
    public async Task TrackedChangeIsWrittenOnCommit()
    {
        var shop = NewShop(await NewOwnerAsync(), "Prvo ime");
        await InScopeAsync(async (repository, unitOfWork) =>
        {
            repository.Save(shop);
            await unitOfWork.SaveChangesAsync(Ct);
        });

        await InScopeAsync(async (repository, unitOfWork) =>
        {
            var tracked = await repository.SingleOrDefaultAsync(s => s.Id == shop.Id, Ct);
            tracked!.ChangeProfile("Drugo ime", tracked.Address, null, null,
                [DailyOpeningHours.Open(DayOfWeek.Friday, new TimeOnly(9, 0), new TimeOnly(12, 0))], Now.AddDays(1));
            await unitOfWork.SaveChangesAsync(Ct);
        });

        await InScopeAsync(async (repository, _) =>
        {
            var name = await repository.SingleAsync(s => s.Id == shop.Id, s => s.Name, Ct);
            name.Should().Be("Drugo ime");
            var friday = await repository.SingleAsync(s => s.Id == shop.Id, s => s.OpeningHours.Single(h => h.Day == DayOfWeek.Friday).Opens, Ct);
            friday.Should().Be(new TimeOnly(9, 0));
        });
    }

    [Fact]
    public async Task PagedReadCountsAllMatchesAndReturnsOnePage()
    {
        var city = $"Paging-{Guid.NewGuid():N}";
        await InScopeAsync(async (repository, unitOfWork) =>
        {
            foreach (var name in UnsortedNames)
            {
                repository.Save(NewShop(await NewOwnerAsync(), name, city));
            }

            await unitOfWork.SaveChangesAsync(Ct);
        });
        var normalized = Address.NormalizeCity(city);

        await InScopeAsync(async (repository, _) =>
        {
            var page = await repository.GetPagedArrayAsync(
                s => s.Name, new PageRequest(2, 2), s => s.NormalizedCity == normalized, q => q.OrderBy(s => s.Name), Ct);

            page.TotalCount.Should().Be(3);
            page.Items.Should().Equal("C");
        });
    }

    [Fact]
    public async Task UpdateWhereChangesOnlyMatchingRows()
    {
        var shop = NewShop(await NewOwnerAsync(), "Prije");
        await InScopeAsync(async (repository, unitOfWork) =>
        {
            repository.Save(shop);
            await unitOfWork.SaveChangesAsync(Ct);
        });

        await InScopeAsync(async (repository, _) =>
        {
            (await repository.UpdateWhereAsync(s => s.Id == shop.Id && s.Name == "Prije", s => s.Name, "Poslije", Ct)).Should().Be(1);
            (await repository.UpdateWhereAsync(s => s.Id == shop.Id && s.Name == "Prije", s => s.Name, "Opet", Ct)).Should().Be(0);
        });
    }

    [Fact]
    public async Task FailedTransactionRollsBackEveryWrite()
    {
        var shop = NewShop(await NewOwnerAsync(), "Nikad");

        await InScopeAsync(async (repository, unitOfWork) =>
        {
            var act = () => unitOfWork.ExecuteInTransactionAsync(
                async ct =>
                {
                    repository.Save(shop);
                    await unitOfWork.SaveChangesAsync(ct);
                    throw new InvalidOperationException("abort");
                },
                Ct);
            await act.Should().ThrowAsync<InvalidOperationException>();
        });

        await InScopeAsync(async (repository, _) => (await repository.AnyAsync(s => s.Id == shop.Id, Ct)).Should().BeFalse());
    }

    [Fact]
    public async Task DeleteRemovesTheRowOnCommit()
    {
        var shop = NewShop(await NewOwnerAsync(), "Brisanje");
        await InScopeAsync(async (repository, unitOfWork) =>
        {
            repository.Save(shop);
            await unitOfWork.SaveChangesAsync(Ct);
        });

        await InScopeAsync(async (repository, unitOfWork) =>
        {
            (await repository.DeleteAsync(shop.Id, Ct)).Should().NotBeNull();
            await unitOfWork.SaveChangesAsync(Ct);
            (await repository.CountAsync(s => s.Id == shop.Id, Ct)).Should().Be(0);
        });
    }

    public async ValueTask DisposeAsync() => await _factory.DisposeAsync();

    private static Shop NewShop(Guid owner, string name, string city = "Novi Sad") =>
        Shop.Create(owner, name, Address.Create("Ulica 1", city, "21000"), null, null,
            [DailyOpeningHours.Open(DayOfWeek.Monday, new TimeOnly(8, 0), new TimeOnly(16, 0))], Now);

    private async Task<Guid> NewOwnerAsync()
    {
        using var client = _factory.CreateClient();
        using var response = await client.PostAsJsonAsync(
            "/v1/account/register",
            new RegisterRequest { Email = $"owner-{Guid.NewGuid():N}@example.test", Password = "Correct-horse-1", Role = AuthRoles.ShopOwner },
            Ct);
        return await response.Content.ReadFromJsonAsync<Guid>(Ct);
    }

    private async Task InScopeAsync(Func<IRepository<Shop>, IUnitOfWork, Task> work)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        await work(scope.ServiceProvider.GetRequiredService<IRepository<Shop>>(), scope.ServiceProvider.GetRequiredService<IUnitOfWork>());
    }
}
