using AwesomeAssertions;
using Microsoft.EntityFrameworkCore;
using MojaMesara.Application.Mappers;
using MojaMesara.Domain.Aggregates.Shops;
using MojaMesara.Infrastructure.Persistence;

namespace MojaMesara.Tests.Integration.Shops;

/// <summary>
/// The shop reads translate to SQL in full (client evaluation is forbidden) and select only the projected
/// columns. <c>ToQueryString</c> runs EF's whole translation pipeline against the real model without opening
/// a connection, so these tests need no database.
/// </summary>
[Trait("Category", "Integration")]
public sealed class ShopQueryTranslationTests : IDisposable
{
    private readonly MojaMesaraDbContext _context = new(
        new DbContextOptionsBuilder<MojaMesaraDbContext>().UseNpgsql("Host=localhost;Database=translation_only").Options);

    [Fact]
    public void ListQueryFiltersSortsAndPagesInSql()
    {
        var city = Address.NormalizeCity("Novi Sad");

        var sql = _context.Set<Shop>().AsNoTracking()
            .Where(shop => shop.NormalizedCity == city)
            .OrderBy(shop => shop.Name).ThenBy(shop => shop.Id)
            .Skip(20).Take(20)
            .Select(ShopMapper.ToSummaryProjection)
            .ToQueryString();

        sql.Should().Contain("WHERE s.\"NormalizedCity\" = @")
            .And.Contain("ORDER BY s.\"Name\"")
            .And.Contain("LIMIT")
            .And.Contain("OFFSET");
    }

    [Fact]
    public void ListProjectionSelectsOnlyTheSummaryColumns()
    {
        var sql = _context.Set<Shop>().AsNoTracking().Select(ShopMapper.ToSummaryProjection).ToQueryString();

        sql.Should().NotContain("\"Description\"")
            .And.NotContain("\"ShopOpeningHours\"")
            .And.NotContain("\"CreatedAt\"");
    }

    [Fact]
    public void DetailProjectionLoadsOpeningHoursThroughAJoin()
    {
        var shopId = ShopId.FromGuid(Guid.NewGuid());

        var sql = _context.Set<Shop>().AsNoTracking()
            .Where(shop => shop.Id == shopId)
            .Select(ShopMapper.ToDtoProjection)
            .ToQueryString();

        sql.Should().Contain("\"ShopOpeningHours\"")
            .And.Contain("WHERE s.\"Id\" = @")
            .And.NotContain("\"OwnerUserId\"", "the public profile carries no owner data");
    }

    [Fact]
    public void MyShopProjectionFiltersOnTheOwnerInSql()
    {
        var owner = Guid.NewGuid();

        var sql = _context.Set<Shop>().AsNoTracking()
            .Where(shop => shop.OwnerUserId == owner)
            .Select(ShopMapper.ToMyShopProjection)
            .ToQueryString();

        sql.Should().Contain("WHERE s.\"OwnerUserId\" = @").And.Contain("\"ShopOpeningHours\"");
    }

    [Fact]
    public void ExistenceCheckForAnOwnerTranslates()
    {
        var owner = Guid.NewGuid();

        var sql = _context.Set<Shop>().Where(shop => shop.OwnerUserId == owner).Select(shop => shop.Id).ToQueryString();

        sql.Should().Contain("\"OwnerUserId\" = @");
    }

    public void Dispose() => _context.Dispose();
}
