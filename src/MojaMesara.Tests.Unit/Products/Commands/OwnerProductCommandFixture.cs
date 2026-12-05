using System.Linq.Expressions;
using Microsoft.Extensions.Time.Testing;
using MojaMesara.Application.Abstractions;
using MojaMesara.Domain.Aggregates.Products;
using MojaMesara.Domain.Aggregates.Shops;
using MojaMesara.Tests.Unit.Shops;
using NSubstitute;

namespace MojaMesara.Tests.Unit.Products.Commands;

/// <summary>
/// Shared state for the commands that change an existing product: an owner with a shop, one of their products
/// and one product of a foreign shop. The tracked product read evaluates the captured filter against both,
/// so a filter without the shop condition would hand out the foreign product.
/// </summary>
internal sealed class OwnerProductCommandFixture
{
    internal static readonly Guid Owner = new("99999999-9999-9999-9999-999999999999");
    internal static readonly Guid ForeignOwner = new("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");

    internal OwnerProductCommandFixture()
    {
        Stored = ProductTestData.NewProduct(OwnShop.Id, name: "Stari biftek");
        Foreign = ProductTestData.NewProduct(ShopTestData.NewShop(ForeignOwner).Id, name: "Tuđi biftek");
        CurrentUser.UserId.Returns(Owner);
        ProductTestData.StubOwnerShop(ShopRepository, OwnShop);
        ProductRepository.SingleOrDefaultAsync(Arg.Any<Expression<Func<Product, bool>>?>(), Arg.Any<CancellationToken>())
            .Returns(ci =>
            {
                ProductFilter = ci.ArgAt<Expression<Func<Product, bool>>?>(0);
                return new[] { Stored, Foreign }.SingleOrDefault(p => ProductTestData.Matches(ProductFilter, p));
            });
        Time.Advance(TimeSpan.FromHours(2));
    }

    internal IRepository<Product> ProductRepository { get; } = Substitute.For<IRepository<Product>>();

    internal IReadOnlyRepository<Shop> ShopRepository { get; } = Substitute.For<IReadOnlyRepository<Shop>>();

    internal IUnitOfWork UnitOfWork { get; } = Substitute.For<IUnitOfWork>();

    internal ICurrentUser CurrentUser { get; } = Substitute.For<ICurrentUser>();

    internal FakeTimeProvider Time { get; } = ProductTestData.Clock();

    internal Shop OwnShop { get; } = ShopTestData.NewShop(Owner);

    internal Product Stored { get; }

    internal Product Foreign { get; }

    internal Expression<Func<Product, bool>>? ProductFilter { get; private set; }

    /// <summary>The current user owns no shop, as a customer or a new shop owner would.</summary>
    internal void CallerWithoutShop() => CurrentUser.UserId.Returns(Guid.NewGuid());
}
