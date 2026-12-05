using System.Reflection;
using AwesomeAssertions;
using MojaMesara.Infrastructure.Persistence;
using NetArchTest.Rules;

namespace MojaMesara.Tests.Architecture;

/// <summary>
/// Type-level layer rules. They become meaningful as code lands in each layer; the project-file
/// rules in <see cref="ProjectReferenceTests"/> guard the empty layers until then.
/// </summary>
[Trait("Category", "Architecture")]
public sealed class LayerDependencyTests
{
    private static readonly Assembly DomainAssembly = Assembly.Load("MojaMesara.Domain");
    private static readonly Assembly ApplicationAssembly = Assembly.Load("MojaMesara.Application");
    private static readonly Assembly ApiAssembly = typeof(Program).Assembly;
    private static readonly Assembly UiAssembly = Assembly.Load("MojaMesara.UI");
    private static readonly Assembly PersistenceAssembly = typeof(MojaMesaraDbContext).Assembly;

    [Fact]
    public void DomainDependsOnNoOtherLayerOrInfrastructurePackage()
    {
        var result = Types.InAssembly(DomainAssembly)
            .ShouldNot()
            .HaveDependencyOnAny("MojaMesara.Application", "MojaMesara.Infrastructure", "MojaMesara.Api",
                "Microsoft.EntityFrameworkCore", "Microsoft.Extensions.DependencyInjection", "ForEach.Conduit")
            .GetResult();

        result.FailingTypeNames.Should().BeNullOrEmpty();
    }

    [Fact]
    public void ApplicationDoesNotUseTheOrm()
    {
        var result = Types.InAssembly(ApplicationAssembly)
            .ShouldNot()
            .HaveDependencyOnAny("Microsoft.EntityFrameworkCore", "MojaMesara.Infrastructure", "MojaMesara.Api")
            .GetResult();

        result.FailingTypeNames.Should().BeNullOrEmpty();
    }

    [Fact]
    public void ApiEndpointsDoNotUseTheOrm()
    {
        var result = Types.InAssembly(ApiAssembly)
            .That().ResideInNamespace("MojaMesara.Api.Endpoints")
            .ShouldNot()
            .HaveDependencyOnAny("Microsoft.EntityFrameworkCore", "MojaMesara.Infrastructure.Persistence")
            .GetResult();

        result.FailingTypeNames.Should().BeNullOrEmpty();
    }

    [Fact]
    public void UiDoesNotReachApplicationDomainOrPersistence()
    {
        var result = Types.InAssembly(UiAssembly)
            .ShouldNot()
            .HaveDependencyOnAny("MojaMesara.Application", "MojaMesara.Domain", "MojaMesara.Infrastructure.Persistence")
            .GetResult();

        result.FailingTypeNames.Should().BeNullOrEmpty();
    }

    [Fact]
    public void NoAssemblyUsesTheInMemoryOrmProvider()
    {
        Assembly[] assemblies = [ApplicationAssembly, ApiAssembly, PersistenceAssembly];

        var result = Types.InAssemblies(assemblies)
            .ShouldNot()
            .HaveDependencyOn("Microsoft.EntityFrameworkCore.InMemory")
            .GetResult();

        result.FailingTypeNames.Should().BeNullOrEmpty();
    }
}
