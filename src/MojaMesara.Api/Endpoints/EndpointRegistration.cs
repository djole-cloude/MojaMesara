using System.Reflection;

namespace MojaMesara.Api.Endpoints;

internal static class EndpointRegistration
{
    internal const string VersionPrefix = "/v1";

    /// <summary>
    /// Maps every feature by invoking each static <c>Map*Endpoints(IEndpointRouteBuilder)</c> method under
    /// <c>MojaMesara.Api.Endpoints</c> on the versioned root group. Helpers must therefore be named
    /// <c>Map*Routes</c>, never <c>Map*Endpoints</c>.
    /// </summary>
    internal static IEndpointRouteBuilder MapEndpoints(this IEndpointRouteBuilder app)
    {
        var root = app.MapGroup(VersionPrefix);

        var mappers = typeof(EndpointRegistration).Assembly.GetTypes()
            .Where(t => t is { IsAbstract: true, IsSealed: true } && t.Namespace?.StartsWith(typeof(EndpointRegistration).Namespace!, StringComparison.Ordinal) == true)
            .SelectMany(t => t.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
            .Where(m => m.Name.StartsWith("Map", StringComparison.Ordinal)
                && m.Name.EndsWith("Endpoints", StringComparison.Ordinal)
                && m.Name != nameof(MapEndpoints)
                && m.GetParameters() is [{ ParameterType: var p }] && p == typeof(IEndpointRouteBuilder));

        foreach (var mapper in mappers)
        {
            mapper.Invoke(null, [root]);
        }

        return app;
    }
}
