using AwesomeAssertions;
using ForEach.Conduit.DependencyInjection;
using ForEach.Conduit.Dispatching;
using Microsoft.Extensions.DependencyInjection;
using MojaMesara.Application.Abstractions;
using MojaMesara.Application.Extensions;
using MojaMesara.Domain.Aggregates.Orders;
using MojaMesara.Domain.Aggregates.Products;
using MojaMesara.Domain.Aggregates.Shops;
using NSubstitute;

namespace MojaMesara.Tests.Unit.Application;

[Trait("Category", "Unit")]
public sealed class ApplicationLayerRegistrationTests
{
    [Fact]
    public void AddApplicationLayerRegistersTheQueryDispatcher()
    {
        using var provider = new ServiceCollection().AddApplicationLayer().BuildServiceProvider();

        provider.GetService<IQueryDispatcher>().Should().NotBeNull();
    }

    [Fact]
    public void EveryQueryAndCommandInApplicationHasARegisteredHandler()
    {
        var services = new ServiceCollection().AddApplicationLayer();
        services.AddSingleton(Substitute.For<IReadOnlyRepository<Shop>>());
        services.AddSingleton(Substitute.For<IRepository<Shop>>());
        services.AddSingleton(Substitute.For<IReadOnlyRepository<Product>>());
        services.AddSingleton(Substitute.For<IRepository<Product>>());
        services.AddSingleton(Substitute.For<IReadOnlyRepository<Order>>());
        services.AddSingleton(Substitute.For<IRepository<Order>>());
        services.AddSingleton(Substitute.For<IShopOrderCustomerReader>());
        services.AddSingleton(Substitute.For<IUnitOfWork>());
        services.AddSingleton(Substitute.For<ICurrentUser>());
        services.AddSingleton(TimeProvider.System);
        using var provider = services.BuildServiceProvider();

        var act = () => provider.ValidateConduitHandlers(typeof(MojaMesara.Application.Extensions.ServiceCollectionExtensions).Assembly);

        act.Should().NotThrow();
    }

    [Fact]
    public void AddApplicationLayerRegistersTheCommandDispatcher()
    {
        using var provider = new ServiceCollection().AddApplicationLayer().BuildServiceProvider();

        provider.GetService<ICommandDispatcher>().Should().NotBeNull();
    }
}
