---
title: "Integration Testing with Testcontainers"
category: "standards/testing"
tags: [standards, testing, integration, testcontainers, database, docker]
summary: "How integration tests get a real database engine through Testcontainers: per-class and shared-fixture containers, WebApplicationFactory wiring, the PostgreSQL and SQL Server variants, Docker-gated skipping and the rules that keep container tests isolated."
---

# Integration Testing with Testcontainers

## Purpose

Integration tests need the real database engine of `{{stack.databases}}`, not a fake. Testcontainers starts a throwaway container per class or per collection, so every run gets a clean schema built by the project's own migrations. This page gives the patterns. Whether the project uses them everywhere, or only in some suites while others read a connection string from CI, is stated in the overlay (`{{kb.project_dir}}/08_OPERATIONS/testing.md`).

Why a real engine and not the alternatives:

- **An in-memory ORM provider is forbidden** ([[testing-strategy]]): no constraints, different NULL semantics, and it accepts LINQ the real provider rejects.
- **A long-lived shared development database** is brittle, pollutes tests across runs and cannot catch provider-specific failures.

In code blocks, `Acme` stands for `{{solution.root_namespace}}`; `AcmeDbContext` stands for `{{stack.type_names.db_context}}`.

## Core Concepts

### Packages

Under Central Package Management the project reference is version-less; the version lives in `{{solution.paths.central_packages}}` ([[nuget-central-packages]]).

```xml
<ItemGroup>
  <PackageReference Include="Testcontainers.PostgreSql" />
  <!-- or Testcontainers.MsSql, one per engine in stack.databases -->
  <PackageReference Include="Microsoft.AspNetCore.Mvc.Testing" />
</ItemGroup>
```

### Choosing a pattern

| Pattern | Use when | Cost |
|---|---|---|
| Per-class container | Tests mutate data heavily; isolation matters more than speed | One container start per class |
| Shared container (collection fixture) | Read-heavy tests, or tests that roll back their own transaction | Tests must clean up after themselves |
| `WebApplicationFactory` + container | The HTTP contract: routing, auth, binding, serialisation, status mapping | Slowest; most realistic |

## How It Works

### Pattern 1: per-class container

```csharp
[Trait("Category", "Integration")]
public sealed class OrderRepositoryTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _db = new PostgreSqlBuilder("postgres:16-alpine").Build();
    private AcmeDbContext _context = null!;

    public async Task InitializeAsync()
    {
        await _db.StartAsync();
        var options = new DbContextOptionsBuilder<AcmeDbContext>()
            .UseNpgsql(_db.GetConnectionString())
            .Options;
        _context = new AcmeDbContext(options);
        // Apply the schema with the project's own migration mechanism (see the ORM module).
    }

    public async Task DisposeAsync()
    {
        await _context.DisposeAsync();
        await _db.DisposeAsync();
    }

    [Fact]
    public async Task GetArrayAsyncReturnsEmptyWhenCustomerHasNoOrders()
    {
        _context.Customers.Add(new Customer { CustomerId = 1, Name = "Test" });
        await _context.SaveChangesAsync();
        var repository = new ReadOnlyRepository<Order>(_context);

        var orders = await repository.GetArrayAsync(o => o.CustomerId == 1);

        orders.Should().BeEmpty();
    }
}
```

### Pattern 2: shared container (collection fixture)

```csharp
public sealed class DatabaseFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _db = new PostgreSqlBuilder("postgres:16-alpine").Build();

    public string ConnectionString { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await _db.StartAsync();
        ConnectionString = _db.GetConnectionString();
        // Migrate once: every test in the collection shares the schema.
    }

    public async Task DisposeAsync() => await _db.DisposeAsync();
}

[CollectionDefinition("Database")]
public sealed class DatabaseCollection : ICollectionFixture<DatabaseFixture>
{
}
```

Isolation with a shared container: each test cleans up its own rows, or wraps its work in a transaction that it rolls back in a `finally` block, so nothing is ever committed.

```csharp
await using var context = CreateContext();
await using var transaction = await context.Database.BeginTransactionAsync();
try
{
    context.Orders.Add(new Order { OrderId = 7, CustomerId = 1 });
    await context.SaveChangesAsync();
    (await context.Orders.AnyAsync(o => o.OrderId == 7)).Should().BeTrue();
}
finally
{
    await transaction.RollbackAsync();
}
```

### Pattern 3: WebApplicationFactory with a container

```csharp
public sealed class AcmeWebFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _db = new PostgreSqlBuilder("postgres:16-alpine").Build();

    // Start the container FIRST: touching Services builds the host, and ConfigureWebHost must see a live container.
    public async Task InitializeAsync()
    {
        await _db.StartAsync();
        using var scope = Services.CreateScope();
        // Migrate through the host's own registration so the replaced database is the one migrated.
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(DbContextOptions<AcmeDbContext>));
            if (descriptor is not null)
            {
                services.Remove(descriptor);
            }

            services.AddDbContext<AcmeDbContext>(o => o.UseNpgsql(_db.GetConnectionString()));
        });
        builder.UseEnvironment("Testing");
    }

    // WebApplicationFactory already has a ValueTask DisposeAsync; IAsyncLifetime needs a Task one.
    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();
        await _db.DisposeAsync();
    }
}
```

Test settings go into the host (`UseSetting`, `ConfigureAppConfiguration`), never into a second `IConfiguration` registration: the host would read its own configuration and silently ignore yours. Remove the product's hosted background services from the test host; test a job by dispatching its command.

### Engine variants

Swap the builder: `PostgreSqlBuilder` with `UseNpgsql`, `MsSqlBuilder` with `UseSqlServer`. The interface is identical. When `{{stack.databases}}` lists more than one engine, the DB suites run against each, because SQL translation, string collation and `DateTime` kinds differ between them (see [[gotchas]]).

### Docker-gated skipping

A container test needs a Docker daemon. Without one it must **skip, not fail**: wrap `Build()` / `StartAsync()` and convert the "Docker not available" exception into the framework's skip (for xUnit, a skippable fact). Give such classes a category that CI can include or exclude on purpose.

## Examples

```bash
# Needs Docker; skips without it
dotnet test {{solution.src_root}}/{{solution.projects.tests_integration}} --filter "Category=Integration"

# Unit only: no database, no Docker
{{commands.test_unit}}
```

## Trade-offs and Decisions

| Rule | Why |
|---|---|
| Docker-dependent tests skip without Docker | A developer without Docker still gets a green unit run; CI decides where containers run |
| Category trait on every class | CI filters by category; a class without one is never selected |
| `IAsyncLifetime`, never `IDisposable` | Containers start and stop asynchronously |
| Migrate in `InitializeAsync` with the project's own migrations | The schema under test is the schema that ships |
| Random host ports (the default) | Parallel runs do not collide |
| Pin the image tag | A floating `latest` changes the engine under you |
| Never mock the `DbContext` in an integration test | The database is what you are testing |

## Related Files

- [[testing-strategy]]
- [[unit-tests]]
- [[persistence]]
- [[efcore]]
- [[nuget-central-packages]]
- [[gotchas]]
