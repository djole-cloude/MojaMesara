using Microsoft.EntityFrameworkCore;
using MojaMesara.Infrastructure.Persistence;
using Testcontainers.PostgreSql;

namespace MojaMesara.Tests.Integration.Infrastructure;

/// <summary>
/// One PostgreSQL container per test collection, migrated once with the real migrations from
/// MojaMesara.DbMigrator. Needs a container runtime (Docker); without one these tests fail by design.
/// </summary>
public sealed class PostgresFixture : IAsyncLifetime
{
    private const string MigrationsAssembly = "MojaMesara.DbMigrator";

    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:17-alpine").Build();

    public string ConnectionString { get; private set; } = string.Empty;

    public async ValueTask InitializeAsync()
    {
        await _container.StartAsync();
        ConnectionString = _container.GetConnectionString();

        var options = new DbContextOptionsBuilder<MojaMesaraDbContext>()
            .UseNpgsql(ConnectionString, npgsql => npgsql.MigrationsAssembly(MigrationsAssembly))
            .Options;
        await using var context = new MojaMesaraDbContext(options);
        await context.Database.MigrateAsync();
    }

    public async ValueTask DisposeAsync() => await _container.DisposeAsync();
}

[CollectionDefinition(Name)]
public sealed class DatabaseTestGroup : ICollectionFixture<PostgresFixture>
{
    public const string Name = "Database";
}
