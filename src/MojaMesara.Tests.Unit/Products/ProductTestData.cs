using System.Linq.Expressions;
using Microsoft.Extensions.Time.Testing;
using MojaMesara.Application.Abstractions;
using MojaMesara.Contracts.Products;
using MojaMesara.Domain.Aggregates.Products;
using MojaMesara.Domain.Aggregates.Shops;
using MojaMesara.Tests.Unit.Shops;
using NSubstitute;
using DomainCategory = MojaMesara.Domain.Aggregates.Products.ProductCategory;
using DomainUnit = MojaMesara.Domain.Aggregates.Products.ProductUnit;

namespace MojaMesara.Tests.Unit.Products;

/// <summary>Builders for products and product requests, and the owner-shop stub every owner handler needs.</summary>
internal static class ProductTestData
{
    internal static readonly DateTimeOffset Now = ShopTestData.Now;

    internal static FakeTimeProvider Clock() => new(Now);

    internal static SaveProductRequest ValidRequest(string name = "Juneći biftek", decimal price = 1290m) => new()
    {
        Name = name,
        Category = Contracts.Products.ProductCategory.Beef,
        Description = "Odležao 21 dan.",
        Price = price,
        Unit = Contracts.Products.ProductUnit.Kilogram,
        IsAvailable = true,
    };

    internal static Product NewProduct(
        ShopId shopId,
        string name = "Juneći biftek",
        DomainCategory category = DomainCategory.Beef,
        decimal price = 1290m,
        bool isAvailable = true,
        DateTimeOffset? now = null) =>
        Product.Create(shopId, name, category, null, price, DomainUnit.Kilogram, isAvailable, now ?? Now);

    /// <summary>
    /// Makes the shop lookup behave like the database: the captured owner filter is evaluated against
    /// <paramref name="shop"/>, and the projection runs on a match. Returns a probe for the captured filter.
    /// </summary>
    internal static ShopLookupProbe StubOwnerShop(IReadOnlyRepository<Shop> shopRepository, Shop shop)
    {
        var probe = new ShopLookupProbe();
        shopRepository
            .FirstOrDefaultAsync(
                Arg.Any<Expression<Func<Shop, bool>>>(),
                Arg.Any<Expression<Func<Shop, ShopId?>>>(),
                Arg.Any<CancellationToken>())
            .Returns(ci =>
            {
                probe.Filter = ci.ArgAt<Expression<Func<Shop, bool>>>(0);
                var selector = ci.ArgAt<Expression<Func<Shop, ShopId?>>>(1);
                return probe.Filter.Compile()(shop) ? selector.Compile()(shop) : null;
            });
        return probe;
    }

    internal static bool Matches<T>(Expression<Func<T, bool>>? filter, T candidate) => ShopTestData.Matches(filter, candidate);

    internal sealed class ShopLookupProbe
    {
        public Expression<Func<Shop, bool>>? Filter { get; set; }
    }
}
