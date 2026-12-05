using System.Linq.Expressions;
using Microsoft.Extensions.Time.Testing;
using MojaMesara.Application.Abstractions;
using MojaMesara.Contracts.Account;
using MojaMesara.Contracts.Orders;
using MojaMesara.Domain.Aggregates.Orders;
using MojaMesara.Domain.Aggregates.Shops;
using MojaMesara.Tests.Unit.Products;
using MojaMesara.Tests.Unit.Shops;
using NSubstitute;
using DomainStatus = MojaMesara.Domain.Aggregates.Orders.OrderStatus;

namespace MojaMesara.Tests.Unit.Orders;

/// <summary>
/// Shared state for the order handlers: a shop owner with a shop, a customer, and three stored orders: the
/// customer's order with that shop, another customer's order with that shop, and the customer's order with a
/// foreign shop. Pickups: mine +3h, the foreign shop's +4h, the other customer's +5h. Every repository stub evaluates the captured filter against all three, so a filter that
/// forgets the customer or the shop condition hands out someone else's order and the test sees it.
/// </summary>
internal sealed class OrderHandlerFixture
{
    internal static readonly Guid Owner = new("99999999-9999-9999-9999-999999999999");
    internal static readonly Guid ForeignOwner = new("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");

    internal OrderHandlerFixture()
    {
        Mine = OrderTestData.NewOrder(OrderTestData.Customer, OwnShop.Id);
        OtherCustomers = OrderTestData.NewOrder(OrderTestData.ForeignCustomer, OwnShop.Id, pickupAt: OrderTestData.Now.AddHours(5));
        ForeignShops = OrderTestData.NewOrder(OrderTestData.Customer, ForeignShop.Id, pickupAt: OrderTestData.Now.AddHours(4));

        ProductTestData.StubOwnerShop(ShopRepository, OwnShop);

        OrderRepository.SingleOrDefaultAsync(Arg.Any<Expression<Func<Order, bool>>?>(), Arg.Any<CancellationToken>())
            .Returns(ci =>
            {
                OrderFilter = ci.ArgAt<Expression<Func<Order, bool>>?>(0);
                return All.SingleOrDefault(o => OrderTestData.Matches(OrderFilter, o));
            });
        ReadRepository.FirstOrDefaultAsync(
                Arg.Any<Expression<Func<Order, bool>>>(),
                Arg.Any<Expression<Func<Order, OrderDto>>>(),
                Arg.Any<CancellationToken>())
            .Returns(ci =>
            {
                OrderFilter = ci.ArgAt<Expression<Func<Order, bool>>>(0);
                var selector = ci.ArgAt<Expression<Func<Order, OrderDto>>>(1).Compile();
                return All.Where(o => OrderTestData.Matches(OrderFilter, o)).Select(selector).FirstOrDefault();
            });
        ReadRepository.GetArrayAsync(
                Arg.Any<Expression<Func<Order, bool>>>(),
                Arg.Any<Expression<Func<Order, OrderSummaryDto>>>(),
                Arg.Any<Func<IQueryable<Order>, IOrderedQueryable<Order>>?>(),
                Arg.Any<CancellationToken>())
            .Returns(ci =>
            {
                OrderFilter = ci.ArgAt<Expression<Func<Order, bool>>>(0);
                var selector = ci.ArgAt<Expression<Func<Order, OrderSummaryDto>>>(1);
                var sort = ci.ArgAt<Func<IQueryable<Order>, IOrderedQueryable<Order>>?>(2);
                var filtered = All.AsQueryable().Where(OrderFilter);
                var sorted = sort is null ? filtered : sort(filtered);
                return sorted.Select(selector).ToArray();
            });
        CustomerReader.FindCustomerEmailAsync(Arg.Any<OrderId>(), Arg.Any<ShopId>(), Arg.Any<CancellationToken>())
            .Returns(ci =>
            {
                var order = All.SingleOrDefault(o => o.Id == ci.ArgAt<OrderId>(0) && o.ShopId == ci.ArgAt<ShopId>(1));
                return order is null ? null : $"{order.CustomerUserId:N}@example.test";
            });

        AsCustomer();
        Time.Advance(TimeSpan.FromMinutes(30));
    }

    internal IRepository<Order> OrderRepository { get; } = Substitute.For<IRepository<Order>>();

    internal IReadOnlyRepository<Order> ReadRepository { get; } = Substitute.For<IReadOnlyRepository<Order>>();

    internal IReadOnlyRepository<Shop> ShopRepository { get; } = Substitute.For<IReadOnlyRepository<Shop>>();

    internal IShopOrderCustomerReader CustomerReader { get; } = Substitute.For<IShopOrderCustomerReader>();

    internal IUnitOfWork UnitOfWork { get; } = Substitute.For<IUnitOfWork>();

    internal ICurrentUser CurrentUser { get; } = Substitute.For<ICurrentUser>();

    internal FakeTimeProvider Time { get; } = OrderTestData.Clock();

    internal Shop OwnShop { get; } = ShopTestData.NewShop(Owner);

    internal Shop ForeignShop { get; } = ShopTestData.NewShop(ForeignOwner, name: "Tuđa mesara");

    internal Order Mine { get; }

    internal Order OtherCustomers { get; }

    internal Order ForeignShops { get; }

    internal Order[] All => [Mine, OtherCustomers, ForeignShops];

    internal Expression<Func<Order, bool>>? OrderFilter { get; private set; }

    internal void AsCustomer(Guid? customer = null)
    {
        CurrentUser.UserId.Returns(customer ?? OrderTestData.Customer);
        CurrentUser.IsInRole(AuthRoles.Customer).Returns(true);
        CurrentUser.IsInRole(AuthRoles.ShopOwner).Returns(false);
    }

    internal void AsOwner(Guid? owner = null)
    {
        CurrentUser.UserId.Returns(owner ?? Owner);
        CurrentUser.IsInRole(AuthRoles.Customer).Returns(false);
        CurrentUser.IsInRole(AuthRoles.ShopOwner).Returns(true);
    }

    internal void Anonymous() => CurrentUser.UserId.Returns((Guid?)null);

    internal static void Move(Order order, DomainStatus status) => OrderTestData.MoveTo(order, status);
}
