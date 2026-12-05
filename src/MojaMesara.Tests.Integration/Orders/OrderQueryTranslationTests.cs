using AwesomeAssertions;
using Microsoft.EntityFrameworkCore;
using MojaMesara.Application.Mappers;
using MojaMesara.Domain.Aggregates.Orders;
using MojaMesara.Domain.Aggregates.Products;
using MojaMesara.Domain.Aggregates.Shops;
using MojaMesara.Infrastructure.Persistence;
using MojaMesara.Infrastructure.Persistence.Queries.Orders;

namespace MojaMesara.Tests.Integration.Orders;

/// <summary>
/// The order reads translate to SQL in full (client evaluation is forbidden), with the ownership filter inside
/// the query. <c>ToQueryString</c> runs EF's whole translation pipeline without opening a connection.
/// </summary>
[Trait("Category", "Integration")]
public sealed class OrderQueryTranslationTests : IDisposable
{
    private readonly MojaMesaraDbContext _context = new(
        new DbContextOptionsBuilder<MojaMesaraDbContext>().UseNpgsql("Host=localhost;Database=translation_only").Options);

    [Fact]
    public void OrderableProductsFilterOnTheIdListAndTheShopInSql()
    {
        ProductId[] productIds = [ProductId.FromGuid(Guid.NewGuid()), ProductId.FromGuid(Guid.NewGuid())];
        var shopId = ShopId.FromGuid(Guid.NewGuid());

        var sql = _context.Set<Product>().AsNoTracking()
            .Where(product => productIds.Contains(product.Id) && product.ShopId == shopId)
            .Select(OrderMapper.ToOrderableProductProjection)
            .ToQueryString();

        sql.Should().Contain("p.\"Id\" = ANY (@")
            .And.Contain("p.\"ShopId\" = @")
            .And.NotContain("\"Description\"");
    }

    [Fact]
    public void CustomerListFiltersOnTheCustomerAndSortsNewestPickupFirst()
    {
        var customer = Guid.NewGuid();

        var sql = _context.Set<Order>().AsNoTracking()
            .Where(order => order.CustomerUserId == customer)
            .OrderByDescending(order => order.PickupAt).ThenByDescending(order => order.Id)
            .Select(OrderMapper.ToSummaryProjection)
            .ToQueryString();

        sql.Should().Contain("WHERE o.\"CustomerUserId\" = @")
            .And.Contain("ORDER BY o.\"PickupAt\" DESC")
            .And.Contain("count(*)", "the line count is a subquery, not loaded lines");
    }

    [Fact]
    public void ShopListFiltersOnShopAndStatusInSql()
    {
        var shopId = ShopId.FromGuid(Guid.NewGuid());
        var status = OrderStatus.Ready;

        var sql = _context.Set<Order>().AsNoTracking()
            .Where(order => order.ShopId == shopId && order.Status == status)
            .OrderByDescending(order => order.PickupAt).ThenByDescending(order => order.Id)
            .Select(OrderMapper.ToSummaryProjection)
            .ToQueryString();

        sql.Should().Contain("o.\"ShopId\" = @").And.Contain("o.\"Status\" = @");
    }

    [Fact]
    public void OrderProjectionReadsTheLinesInLineOrderWithTheOwnerFilter()
    {
        var orderId = OrderId.FromGuid(Guid.NewGuid());
        var customer = Guid.NewGuid();

        var sql = _context.Set<Order>().AsNoTracking()
            .Where(o => o.Id == orderId && o.CustomerUserId == customer)
            .Select(OrderMapper.ToDtoProjection)
            .ToQueryString();

        sql.Should().Contain("o.\"Id\" = @")
            .And.Contain("o.\"CustomerUserId\" = @")
            .And.Contain("\"OrderLines\"")
            .And.Contain("\"LineNumber\"")
            .And.NotContain("\"Products\"", "lines are a copy and never read the live product");
    }

    [Fact]
    public void CustomerEmailIsReadOnlyThroughAnOrderOfTheShop()
    {
        var sql = ShopOrderCustomerReader
            .CustomerEmailQuery(_context, OrderId.FromGuid(Guid.NewGuid()), ShopId.FromGuid(Guid.NewGuid()))
            .ToQueryString();

        sql.Should().Contain("FROM \"Orders\"")
            .And.Contain("INNER JOIN \"AspNetUsers\"")
            .And.Contain("o.\"Id\" = @")
            .And.Contain("o.\"ShopId\" = @")
            .And.NotContain("\"PasswordHash\"")
            .And.NotContain("\"PhoneNumber\"");
    }

    public void Dispose() => _context.Dispose();
}
