using AwesomeAssertions;
using ForEach.Conduit.Dispatching;
using Microsoft.Extensions.DependencyInjection;
using MojaMesara.Application.Extensions;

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
    public void AddApplicationLayerRegistersTheCommandDispatcher()
    {
        using var provider = new ServiceCollection().AddApplicationLayer().BuildServiceProvider();

        provider.GetService<ICommandDispatcher>().Should().NotBeNull();
    }
}
