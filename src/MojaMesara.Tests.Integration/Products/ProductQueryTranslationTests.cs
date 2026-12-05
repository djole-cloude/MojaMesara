using AwesomeAssertions;
using Microsoft.EntityFrameworkCore;
using MojaMesara.Application.Mappers;
using MojaMesara.Domain.Aggregates.Products;
using MojaMesara.Domain.Aggregates.Shops;
using MojaMesara.Infrastructure.Persistence;

namespace MojaMesara.Tests.Integration.Products;

/// <summary>
/// The product reads translate to SQL in full (client evaluation is forbidden) and select only the projected
/// columns. <c>ToQueryString</c> runs EF's whole translation pipeline without opening a connection.
/// </summary>
[Trait("Category", "Integration")]
public sealed class ProductQueryTranslationTests : IDisposable
{
    private readonly MojaMesaraDbContext _context = new(
        new DbContextOptionsBuilder<MojaMesaraDbContext>().UseNpgsql("Host=localhost;Database=translation_only").Options);

    [Fact]
    public void ShopListFiltersByShopAndCategoryAndSortsAvailableFirstInSql()
    {
        var shopId = ShopId.FromGuid(Guid.NewGuid());
        var category = ProductCategory.Lamb;

        var sql = _context.Set<Product>().AsNoTracking()
            .Where(product => product.ShopId == shopId && product.Category == category)
            .OrderByDescending(product => product.IsAvailable).ThenBy(product => product.Name).ThenBy(product => product.Id)
            .Select(ProductMapper.ToDtoProjection)
            .ToQueryString();

        sql.Should().Contain("p.\"ShopId\" = @")
            .And.Contain("p.\"Category\" = @")
            .And.Contain("ORDER BY p.\"IsAvailable\" DESC, p.\"Name\"");
    }

    [Fact]
    public void PublicProjectionReadsTheEnumColumnsAsStored()
    {
        var sql = _context.Set<Product>().AsNoTracking().Select(ProductMapper.ToDtoProjection).ToQueryString();

        sql.Should().Contain("p.\"Category\"")
            .And.Contain("p.\"Unit\"")
            .And.Contain("p.\"Price\"")
            .And.NotContain("CASE", "the enum cast maps numbers one to one and needs no SQL");
    }

    [Fact]
    public void OwnerProjectionFiltersOnTheShopInSql()
    {
        var shopId = ShopId.FromGuid(Guid.NewGuid());

        var sql = _context.Set<Product>().AsNoTracking()
            .Where(product => product.ShopId == shopId)
            .OrderBy(product => product.Name).ThenBy(product => product.Id)
            .Select(ProductMapper.ToMyProductProjection)
            .ToQueryString();

        sql.Should().Contain("WHERE p.\"ShopId\" = @").And.Contain("ORDER BY p.\"Name\"");
    }

    [Fact]
    public void OwnedProductLookupFiltersOnIdAndShopTogether()
    {
        var productId = ProductId.FromGuid(Guid.NewGuid());
        var shopId = ShopId.FromGuid(Guid.NewGuid());

        var sql = _context.Set<Product>()
            .Where(p => p.Id == productId && p.ShopId == shopId)
            .ToQueryString();

        sql.Should().Contain("p.\"Id\" = @").And.Contain("p.\"ShopId\" = @");
    }

    [Fact]
    public void ShopOfOwnerLookupSelectsOnlyTheShopId()
    {
        var owner = Guid.NewGuid();

        var sql = _context.Set<Shop>().AsNoTracking()
            .Where(shop => shop.OwnerUserId == owner)
            .Select(shop => (ShopId?)shop.Id)
            .ToQueryString();

        sql.Should().Contain("WHERE s.\"OwnerUserId\" = @")
            .And.NotContain("\"Name\"")
            .And.NotContain("\"ShopOpeningHours\"");
    }

    [Fact]
    public void ProductByIdSelectsNoOtherTable()
    {
        var productId = ProductId.FromGuid(Guid.NewGuid());

        var sql = _context.Set<Product>().AsNoTracking()
            .Where(product => product.Id == productId)
            .Select(ProductMapper.ToDtoProjection)
            .ToQueryString();

        sql.Should().Contain("FROM \"Products\"").And.NotContain("JOIN");
    }

    public void Dispose() => _context.Dispose();
}
