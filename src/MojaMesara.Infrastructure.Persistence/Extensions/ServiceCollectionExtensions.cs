using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace MojaMesara.Infrastructure.Persistence.Extensions;

public static class ServiceCollectionExtensions
{
    public const string ConnectionStringName = "MojaMesara";

    public static IServiceCollection AddPersistenceLayer(this IServiceCollection services, string? migrationsAssembly = null)
    {
        // The connection string is resolved when the context is first created, so hosts that never
        // touch the database (health probes, tests without a database) start without one.
        services.AddDbContext<MojaMesaraDbContext>((provider, options) =>
        {
            var connectionString = provider.GetRequiredService<IConfiguration>().GetConnectionString(ConnectionStringName)
                ?? throw new InvalidOperationException($"Connection string '{ConnectionStringName}' is not configured.");

            options.UseNpgsql(connectionString, npgsql =>
            {
                if (migrationsAssembly is not null)
                {
                    npgsql.MigrationsAssembly(migrationsAssembly);
                }
            });
        });

        return services;
    }
}
