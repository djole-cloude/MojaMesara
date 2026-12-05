using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MojaMesara.Application.Abstractions;
using MojaMesara.Infrastructure.Persistence.Identity;
using MojaMesara.Infrastructure.Persistence.Queries.Orders;
using MojaMesara.Infrastructure.Persistence.Repositories;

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

        // The only door to data for Application code (persistence_access: repository-only).
        services.AddScoped(typeof(IReadOnlyRepository<>), typeof(ReadOnlyRepository<>));
        services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        // Query classes for reads the generic repository cannot express (ORM module, hard rule 5).
        services.AddScoped<IShopOrderCustomerReader, ShopOrderCustomerReader>();

        return services;
    }

    /// <summary>Identity user store, password rules and lockout, plus the account service behind the auth endpoints.</summary>
    public static IServiceCollection AddIdentityStores(this IServiceCollection services)
    {
        services
            .AddIdentityCore<ApplicationUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.Password.RequiredLength = 8;
                options.Password.RequireNonAlphanumeric = false;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
                options.Lockout.AllowedForNewUsers = true;
            })
            .AddRoles<IdentityRole<Guid>>()
            .AddErrorDescriber<SerbianIdentityErrorDescriber>()
            .AddEntityFrameworkStores<MojaMesaraDbContext>();

        services.AddScoped<IAccountService, AccountService>();
        return services;
    }
}
