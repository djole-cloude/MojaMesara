---
title: "ORM module — EF Core"
category: "modules/orm"
tags: [module, orm, ef-core, persistence, linq, migrations, concurrency]
summary: "Rules for projects with stack.orm = efcore: EF types only behind the repository seam, every query translated to SQL, projections over Include, a Queries/ class for what the generic repository cannot express, migrations from a dedicated migrator, and the concurrency-token re-patch rule."
---

# ORM module — EF Core

> **Project context.** Rules here are generic. Active stack modules (`project.yaml → stack`), project invariants and `overrides:` take precedence.

## Purpose

**Activation:** this module is active when `project.yaml → stack.orm` is `efcore`. Its *Hard rules* bind every change that reads or writes the database.

The repository and unit-of-work pattern itself is core ([[persistence]]). This module says what EF Core does **behind** that seam, which EF APIs are allowed where, and which traps cost real hours. Deeper background reading (change tracking, compiled queries, interceptors) is in [[ef-core-mastery]].

In code blocks, `Acme` stands for `{{solution.root_namespace}}` and `AcmeDbContext` for `{{stack.type_names.db_context}}`. The domain (`Order`, `Customer`, `Product`, `WorkOrder`) is a neutral example.

## Hard rules

1. **EF Core lives in `{{solution.projects.infrastructure_persistence}}` only** when `conventions.persistence_access` is `repository-only` (the default). `DbContext`, `DbSet`, `Include`, `AsNoTracking`, `IQueryable` from EF, `SaveChangesAsync` on a context, `EF.Functions` and any `using Microsoft.EntityFrameworkCore` are then rejected on sight in `{{solution.projects.application}}` and `{{solution.projects.api}}`. With `direct-dbcontext`, handlers may use the context, and every other rule in this module still applies to them.
2. **One context:** `{{stack.type_names.db_context}}`. With `repository-only`, everything outside the persistence project reaches data through `{{stack.type_names.repository}}`, `{{stack.type_names.read_repository}}` and `{{stack.type_names.unit_of_work}}`.
3. **Every query runs in the database** (`conventions.ef_client_evaluation: {{conventions.ef_client_evaluation}}`). Never materialise mid-query (`AsEnumerable()`, `ToList()`, `ToArray()`) to keep going in memory; inline correlated subqueries into the projection instead. With `forbidden`, a query that cannot be written translatably is a **stop and ask {{project.owners.architect}}**, never a switch to client evaluation. With `allowed-with-comment`, the switch point carries a comment explaining why, and everything before it is filtered in SQL.
4. **Prefer `.Select()` projections over `.Include()`.** Fetch the columns the caller needs. The repository's projection overloads translate the selector to SQL.
5. **A query the generic repository cannot express** (multi-table joins, CTEs, raw SQL, bulk updates) goes into a dedicated query class under `{{solution.projects.infrastructure_persistence}}/Queries/{Feature}/`, behind an interface the handler injects. No per-entity repository subclasses.
6. **Read a row you are going to change through the tracking repository** (`{{stack.type_names.repository}}`), so only changed columns are written. Keep the read-only repository for rows you only read. Never "update" an entity obtained untracked.
7. **One commit per use case where correctness allows:** stage writes with `Save` / `SaveRange`, then one `SaveChangesAsync`. For all-or-nothing across several saves, use the unit of work's `ExecuteInTransactionAsync`, which runs inside EF's execution strategy. Never wrap it in your own retry loop.
8. **Concurrency tokens:** an entity configured with a concurrency token (a row version or a last-changed timestamp) must carry the current token value on every save. A client that refreshes an entity and then patches its local model **must re-patch the token** from the refreshed copy, or the next save fails with `DbUpdateConcurrencyException`. Which entities carry a token, and which property, is a project invariant (`invariants:`).
9. **Configuration is fluent**, in `{{solution.projects.infrastructure_persistence}}/Configurations/`, applied with `ApplyConfigurationsFromAssembly`. Domain entities stay persistence-ignorant: no `[Column]`, `[Required]`, `[Key]` or other EF attributes.
10. **Cross-cutting save behaviour** (audit stamps, kind checks) is an `ISaveChangesInterceptor` in the persistence project, not code in handlers.
11. **Migrations** run from a dedicated migrator project (`{{solution.paths.migrations}}`), never from API startup (`Migrate()` / `MigrateAsync()` in `Program.cs` is forbidden). Changes are backward-compatible: add a column nullable, backfill, then constrain. CI applies idempotent scripts. Never hand-edit a generated migration except for custom SQL in `Up()` / `Down()`.
12. **Provider-neutral queries** across `{{stack.databases}}`. No provider-specific SQL in shared code; where providers differ (collation, `DateTimeKind`), use the project's helper.
13. **Time:** values written to business-local columns come from `{{stack.type_names.business_now}}`; `*Utc` columns get UTC values. Never `DateTime.Now`.

## Shapes

### Handler side of the seam (no EF types)

```csharp
var dto = await orderRepository.SingleOrDefaultAsync(
    o => o.OrderId == query.OrderId,
    o => o.MapToDto(),                       // projection: only these columns are selected
    cancellationToken).ConfigureAwait(false);

var lineIds = await orderLineRepository.GetArrayAsync(
    l => l.OrderId == query.OrderId,
    l => l.OrderLineId,
    cancellationToken: cancellationToken).ConfigureAwait(false);
```

### Repository null contracts

| Method | Contract |
|---|---|
| `GetAsync(key)` | `null` when not found; never throws |
| `FirstOrDefaultAsync(pred)` | `null` when no match |
| `SingleOrDefaultAsync(pred)` | `null` when no match; **throws `InvalidOperationException` when more than one row matches** |
| `GetArrayAsync(...)` | Empty array, never `null` |

Unit tests must not stub states these contracts exclude (for example `GetArrayAsync` returning `null`).

### Query class for what the repository cannot express

```csharp
// Acme.Infrastructure.Persistence/Queries/Orders/OpenOrderSummaryQuery.cs
public interface IOpenOrderSummaryQuery
{
    Task<OrderSummaryRow[]> ExecuteAsync(int customerId, CancellationToken cancellationToken = default);
}

internal sealed class OpenOrderSummaryQuery(AcmeDbContext context) : IOpenOrderSummaryQuery
{
    public Task<OrderSummaryRow[]> ExecuteAsync(int customerId, CancellationToken cancellationToken = default) =>
        context.Orders
            .TagWith("OpenOrderSummaryQuery.ExecuteAsync")
            .Where(o => o.CustomerId == customerId && o.Status == OrderStatus.Open)
            .Select(o => new OrderSummaryRow
            {
                OrderId   = o.OrderId,
                LineCount = o.Lines.Count(),                         // correlated subquery, stays in SQL
                Total     = o.Lines.Sum(l => l.Quantity * l.UnitPrice),
            })
            .ToArrayAsync(cancellationToken);
}
```

Register it next to the generic repositories; the Application handler depends on the interface only.

### Fluent configuration

```csharp
internal sealed class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.ToTable("Orders");
        builder.HasKey(o => o.OrderId);
        builder.Property(o => o.OrderId).HasConversion(id => id.Value, v => new OrderId(v));
        builder.Property(o => o.Status).HasConversion<string>().HasMaxLength(50);
        builder.Property(o => o.RowVersion).IsRowVersion();      // concurrency token
        builder.HasQueryFilter(o => !o.IsDeleted);
        builder.HasOne(o => o.Customer).WithMany().HasForeignKey(o => o.CustomerId);
    }
}
```

### Transaction and bulk operations

```csharp
await unitOfWork.ExecuteInTransactionAsync(async ct =>
{
    workOrderRepository.Save(workOrder);
    taskRepository.SaveRange(tasks);
    await unitOfWork.SaveChangesAsync(ct).ConfigureAwait(false);
}, cancellationToken).ConfigureAwait(false);

// Inside a Queries/ class only: bypasses change tracking and interceptors
await context.OrderLines
    .Where(l => l.OrderId == orderId && l.IsDeleted)
    .ExecuteDeleteAsync(cancellationToken);
```

### Hot paths and multi-collection loads (inside the persistence project)

```csharp
private static readonly Func<AcmeDbContext, int, CancellationToken, Task<OrderDto?>> GetById =
    EF.CompileAsyncQuery((AcmeDbContext ctx, int id, CancellationToken ct) =>
        ctx.Orders.Where(o => o.OrderId == id)
                  .Select(o => new OrderDto { OrderId = o.OrderId, Number = o.Number })
                  .FirstOrDefault());

var graph = await context.WorkOrders
    .Include(w => w.Tasks)
    .Include(w => w.Parts)
    .AsSplitQuery()                        // avoids the Cartesian explosion of two collections
    .Where(w => w.SiteId == siteId)
    .ToListAsync(ct);
```

### Connection resiliency and diagnostics (persistence DI setup)

```csharp
services.AddDbContext<AcmeDbContext>(options =>
    options.UseNpgsql(connectionString, o => o.EnableRetryOnFailure(maxRetryCount: 5)));
// Development only:
optionsBuilder.EnableSensitiveDataLogging().EnableDetailedErrors();
```

Catch `RetryLimitExceededException` only at the outermost call site and convert it to a failure result.

### Migrations

```bash
dotnet ef migrations add AddOrderNumberIndex -p <persistence project> -s <migrator project>
dotnet ef migrations remove                  -p <persistence project> -s <migrator project>
dotnet ef migrations script --idempotent     -p <persistence project> -s <migrator project> -o migration.sql
```

Coordinate with the team before adding a migration. When the project runs more than one provider or a legacy schema, the parity rules are a project invariant; follow its doc.

## Gotchas

| Symptom | Cause | Rule |
|---|---|---|
| `The LINQ expression could not be translated` | A method returning `IQueryable` called inside a `.Select(...)` projection | Inline the correlated subquery into the projection |
| `.Contains()` over a strongly typed id does not translate | Comparing the value-converted id's `.Value` | Compare whole typed ids |
| Runtime `EmptyProjectionMember` on a grouped query | `GroupBy().Select(g => g.OrderBy().First())`, a collection `.ToArray()` inside a group, or `OrderBy(correlated subquery)` after `Distinct` | Fetch the flat rows and aggregate in memory, filtered in SQL first |
| A shadow column such as `CustomerId1` appears; the first insert fails | A navigation to an entity with a strongly typed key plus a plain `int` FK; EF invents a second FK | Type the FK and declare `HasOne(...).HasForeignKey(...)`, or delete the unused navigation |
| Save fails on PostgreSQL with `Cannot write DateTime with Kind=UTC to PostgreSQL type 'timestamp without time zone'`; passes on SQL Server | PostgreSQL enforces `DateTimeKind` per column type (`timestamp` refuses `Utc`, `timestamptz` accepts only `Utc`); SQL Server stores any kind | Business-local columns get `{{stack.type_names.business_now}}` (`Kind=Unspecified`); `*Utc` columns get UTC; tests use a fake `TimeProvider`, never `DateTime.UtcNow`, for business-local columns. A save-time kind check sees only tracked writes; `ExecuteUpdate`, raw SQL and parameters bypass it |
| On SQL Server only, an update rewrites columns the code never touched (or a kind check fails for a UTC column) | The row was read untracked and saved with `Save`, which attaches it with `Update()` and marks every column modified; SQL Server returns `datetime` as `Kind=Unspecified`, Npgsql returns `timestamptz` as `Kind=Utc` | Read rows you change through the tracking repository (rule 6); `Save()` on an already tracked row is a no-op |
| A text search matches on SQL Server but returns nothing on PostgreSQL | SQL Server compares under a case-insensitive collation; PostgreSQL is case-sensitive | Use the project's case-insensitive comparison helper (`ILIKE` with escaped `%`, `_`, `\` on PostgreSQL, a no-op on SQL Server); never hand-roll `.ToLower().Contains(...)` |
| Query is slow and loads whole graphs | `.Include()` chains | Project with `.Select()`; reserve `AutoInclude` for an aggregate root's own child collection used in root-mediated writes |
| Second save of a refreshed entity throws `DbUpdateConcurrencyException` | The client refreshed the entity but patched its model without the new concurrency token | Re-patch the token on the client model after every refresh (rule 8) |
| Two SQL round-trips for one list | The same `IQueryable` enumerated twice (`Count()` then `ToList()`) | Materialise once, count in memory |
| Queries built in a `for` loop all use the last value | The lambda captured the loop index by reference | Copy the index to a loop-local variable (`foreach` variables are per-iteration already) |
| The whole table is loaded and filtered in C# | `AsEnumerable()` or an `IEnumerable<T>` variable before `Where` | Keep it `IQueryable` until every translatable filter is applied |
| A `!= null` guard lets blank keys match every other blank key | Legacy or manual rows store `''` instead of `NULL`; SQL `IN ('')` and C# `==` both match | Guard key matches with `string.IsNullOrWhiteSpace`; store a blank typed key as `NULL` |
| An insert fails with an FK violation EF did not predict | The database has a foreign key the EF model does not express | Seed or create the referenced row first; add the relationship to the model when you own the schema |
| A query is fast in production and slow locally, or the reverse | The index inventory differs between environments | Compare the indexes and the actual plan before blaming the query shape |

## Glossary

| Term | Meaning |
|---|---|
| **`{{stack.type_names.db_context}}`** | The single EF Core context; only the persistence project sees it. |
| **Repository seam** | `{{stack.type_names.repository}}` / `{{stack.type_names.read_repository}}` / `{{stack.type_names.unit_of_work}}`; the only data access outside persistence. |
| **Query class** | An interface plus EF implementation under `Queries/{Feature}/` for queries the generic repository cannot express. |
| **Projection** | A `Select` expression translated to SQL so only the needed columns are fetched. |
| **Client evaluation** | LINQ executed in memory after materialisation; governed by `conventions.ef_client_evaluation`. |
| **Concurrency token** | A row version or timestamp EF compares on update; a mismatch throws `DbUpdateConcurrencyException`. |
| **Execution strategy** | EF's retry wrapper for transient failures (`EnableRetryOnFailure`). |
| **Split query** | `AsSplitQuery()`: one SQL statement per collection include. |
| **Interceptor** | `ISaveChangesInterceptor` / `DbCommandInterceptor` hooking EF's pipeline. |

## Review checklist

- [ ] No EF namespace or type in the Application or API project.
- [ ] Every query translates; no materialisation mid-query (or, when allowed, a comment at the switch point).
- [ ] Projections used where the full entity is not needed; no new `Include` chain without reason.
- [ ] Complex queries in a `Queries/` class behind an interface; no per-entity repository subclass.
- [ ] Rows that are changed were read through the tracking repository.
- [ ] One `SaveChangesAsync` per use case where possible; transactions through `ExecuteInTransactionAsync`; no own retry loop.
- [ ] Concurrency token carried and re-patched on refresh paths.
- [ ] Fluent configuration only; no EF attributes on domain entities.
- [ ] Migration backward-compatible, generated (not hand-written), and not applied at API startup.
- [ ] Provider differences (collation, `DateTimeKind`) handled through the project's helpers.
- [ ] Integration test covers new query translation against a real database ([[testcontainers]]).

## Trade-offs and Decisions

- **Why hide EF behind a repository?** The Application layer stays testable with substitutes and cannot leak query shapes into handlers. The cost is a `Queries/` class whenever a query outgrows the generic methods.
- **Why forbid client evaluation by default?** It is the most expensive silent mistake: a full-table load that works in development and falls over in production.
- **Why a dedicated migrator?** Migrations finish before the API starts, run once per deploy, and never race between replicas.

## Related Files

- [[persistence]] — the repository and unit-of-work pattern.
- [[ef-core-mastery]] — EF Core review guidance in depth.
- [[layer-boundaries]] — which project may reference what.
- [[testcontainers]] — integration tests against a real database.
- [[foreach-conduit]] — the handlers that consume the seam.
- [[gotchas]] — generic .NET traps outside EF.
