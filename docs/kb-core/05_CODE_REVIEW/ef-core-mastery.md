---
title: "EF Core Mastery"
category: "code-review"
tags: [code-review, efcore, persistence, linq, migrations, performance]
summary: "Review guide for EF Core behind the persistence seam: repository/unit-of-work contracts, server-side evaluation, projections, tracking, transactions, configuration, interceptors, migrations and resiliency."
---

# EF Core Mastery

> **Project context.** Rules here are generic. Active stack modules (`project.yaml → stack`), project invariants and `overrides:` take precedence.

## Purpose

Review guide for EF Core code in `{{solution.projects.infrastructure_persistence}}` and for the handler code that reaches data through the persistence seam. It applies when `{{stack.orm}}` is `efcore`; the [[efcore]] module carries the hard rules and canonical shapes, and [[persistence]] defines the repository / unit-of-work pattern this file assumes.

In code blocks, `Acme` stands for `{{solution.root_namespace}}`, and `AcmeDbContext` for `{{stack.type_names.db_context}}`.

## Core Concepts

- **The seam.** Handlers talk to `{{stack.type_names.read_repository}}`, `{{stack.type_names.repository}}` and `{{stack.type_names.unit_of_work}}`; EF lives behind them in `{{solution.projects.infrastructure_persistence}}`.
- **Queries run in the database.** Every LINQ query must translate to SQL. Client evaluation policy: `{{conventions.ef_client_evaluation}}`.
- **Project, don't load.** Fetch only the columns the caller needs via `Select`, rather than loading entities with `Include`.
- **Read without tracking, write with one commit.** Reads are `AsNoTracking`; writes are staged on repositories and committed once by the unit of work.
- **Persistence-ignorant domain.** Mapping to tables lives in fluent configurations, never in attributes on domain entities.

## How It Works

### Forbidden Block (repository-only access)

When the project's persistence convention is repository-only access (see [[persistence]], the active ORM module [[efcore]] and the overlay), EF APIs (`DbContext`, `DbSet`, `Include`, `AsNoTracking`, `IQueryable`, `SaveChangesAsync`, `EF.Functions`) **must not appear in `{{solution.projects.application}}` or `{{solution.projects.api}}`**. Use repository methods instead, or extend the persistence layer with a dedicated query class when a needed query is missing.

Under that convention, any `using Microsoft.EntityFrameworkCore` in the Application or API project is rejected on sight, and an architecture test should enforce it ([[layer-boundaries]]). A project that deliberately lets handlers use `DbContext` directly records that in `overrides:`; the rest of this file still applies, only the location of the query code changes.

### The Repository / Unit-of-Work Seam

A single `{{stack.type_names.db_context}}` lives in `{{solution.projects.infrastructure_persistence}}` unless the overlay documents a bounded-context split. Everything outside the persistence project reaches data through interfaces defined in `{{solution.projects.application}}`:

| Interface | Purpose |
|---|---|
| `{{stack.type_names.read_repository}}` | Read-only queries; `AsNoTracking` applied automatically. |
| `{{stack.type_names.repository}}` | Writes (`Save`, `SaveRange`, `DeleteAsync`, `DeleteRange`) plus all read methods. |
| `{{stack.type_names.unit_of_work}}` | Commits (`SaveChangesAsync`) and transactions (`ExecuteInTransactionAsync`). |

The write repository extends the read repository. Both are typically backed by generic implementations; prefer **no per-entity repository subclasses** and put entity-specific queries in dedicated query classes (below). Method names above are the common shape; the [[efcore]] module and the overlay name the project's actual members.

#### How a handler uses the seam

```csharp
// Acme.Application — no EF references anywhere
public sealed class GetCustomerByIdQueryHandler(
    IReadOnlyRepository<Customer> customerRepository,
    IReadOnlyRepository<CustomerAddress> addressRepository)
    : IQueryHandler<GetCustomerByIdQuery, CustomerDto>
{
    public async ValueTask<ValueResult<CustomerDto>> Handle(
        GetCustomerByIdQuery query,
        CancellationToken cancellationToken = default)
    {
        var dto = await customerRepository.SingleOrDefaultAsync(
            c => c.CustomerId == query.CustomerId,
            c => c.MapToDto(),   // projection — only selected columns are fetched
            cancellationToken).ConfigureAwait(false);

        if (dto is null)
        {
            return ValueResult<CustomerDto>.NotFound();
        }

        var addressTypes = await addressRepository.GetArrayAsync(
            a => a.CustomerId == query.CustomerId,
            a => a.AddressTypeCode,
            cancellationToken: cancellationToken).ConfigureAwait(false);

        // ... build result ...
        return ValueResult<CustomerDto>.Success(dto with { AddressTypes = addressTypes });
    }
}
```

No `DbContext`, no `Include`, no `IQueryable`: the handler only sees repository methods. The handler and result shapes come from the CQRS module ([[foreach-conduit]]); the projection is a hand-written mapper ([[mapping]]). A projection used inside a query must itself be translatable (an expression, not an arbitrary method call), or it falls into client evaluation.

### Null Contracts

| Repository method | Null contract |
|---|---|
| `GetAsync(key)` | `null` if not found. Never throws. |
| `FirstOrDefaultAsync(pred)` | `null` if no match. |
| `SingleOrDefaultAsync(pred)` | `null` if no match. **Throws `InvalidOperationException`** if more than one row matches (EF LINQ semantics). |
| `GetArrayAsync(...)` | Empty array, never `null`. |

Review consequences: a `null` check on an array result is noise; a missing `null` check on `GetAsync` is a bug; `SingleOrDefaultAsync` on a non-unique predicate is a latent production exception. Do not stub impossible states in unit tests (e.g. `SingleOrDefaultAsync` returning a row for a predicate that would match several rows in production). See [[unit-tests]].

### Extending the Seam — Dedicated Query Classes

When a query cannot be expressed through the generic repository methods (multi-table joins, raw SQL, CTEs, bulk operations):

1. Create a query interface + implementation under `{{solution.projects.infrastructure_persistence}}/Queries/{Feature}/`.
2. Register the implementation in DI alongside the generic repositories.
3. Inject the interface into the Application handler.

Where the interface lives is a layering decision the overlay records: in the persistence project (simplest, but then Application references persistence for that interface) or in the Application project with the implementation in persistence (strict dependency inversion). Either way, the handler depends on the interface only and imports nothing from EF.

```csharp
// Interface
public interface IOpenWorkOrdersQuery
{
    Task<List<OpenWorkOrderRow>> ExecuteAsync(
        int depotId,
        string language,
        CancellationToken cancellationToken = default);
}

// Implementation — uses the DbContext directly: multi-table join + projection
public sealed class OpenWorkOrdersQuery(AcmeDbContext context) : IOpenWorkOrdersQuery
{
    public Task<List<OpenWorkOrderRow>> ExecuteAsync(
        int depotId, string language, CancellationToken cancellationToken = default)
    {
        return context.WorkOrders
            .TagWith("OpenWorkOrdersQuery.ExecuteAsync")
            .Where(wo => wo.DepotId == depotId && wo.Status == WorkOrderStatus.Open)
            .Join(context.Products, wo => wo.ProductId, p => p.ProductId,
                  (wo, p) => new { wo, p })
            .Join(context.Translations.Where(t => t.Language == language),
                  x => x.p.NameKey, t => t.Key,
                  (x, t) => new OpenWorkOrderRow
                  {
                      WorkOrderId = x.wo.WorkOrderId,
                      ProductName = t.Value ?? string.Empty,
                      PlannedHours = x.wo.PlannedHours ?? 0
                  })
            .ToListAsync(cancellationToken);
    }
}
```

### What the Repository Does on Your Behalf

EF behaviour that happens inside the persistence layer. Handlers do not configure any of it.

#### `AsNoTracking` (read queries)

The read repository calls `.AsNoTracking()` on every query. Change detection is off, the identity map is not populated, memory pressure drops. This is why reads are fast, and why a handler must never "update" an entity obtained through the read repository: nothing will be saved.

```csharp
// Inside ReadOnlyRepository<TEntity> — not in a handler
private IQueryable<TEntity> GetQueryableAsNoTracking()
    => dbContext.Set<TEntity>().AsNoTracking();
```

#### Projections via `Select`

Read overloads accept an `Expression<Func<TEntity, TDto>> select` that is translated to the SQL `SELECT` list, so only projected columns are fetched. Use them whenever the full entity is not needed:

```csharp
// Fetches only AddressTypeCode — not the full CustomerAddress row
var addressTypes = await addressRepository.GetArrayAsync(
    a => a.CustomerId == query.CustomerId,
    a => a.AddressTypeCode,
    cancellationToken: cancellationToken).ConfigureAwait(false);
```

Prefer `Select` projections over `Include`. `Include` loads whole rows of every included table and, with tracking, attaches them all.

#### `AsSplitQuery` (Cartesian explosion guard)

A query that includes several collection navigations produces a Cartesian product. In a query class, use `AsSplitQuery()` to issue one statement per collection:

```csharp
// Inside a query class — not in a handler
var results = await context.Orders
    .Include(o => o.Lines)
    .Include(o => o.Payments)
    .AsSplitQuery()
    .Where(o => o.CustomerId == customerId)
    .ToListAsync(ct);
```

Split queries are not a consistent snapshot unless run in a serializable/snapshot transaction; a projection that needs only counts or a few fields is usually better than either.

#### Compiled queries (hot paths)

For hot-path queries, compile once with `EF.CompileAsyncQuery` to skip repeated translation:

```csharp
// Inside a query class — compiled once at type initialisation
private static readonly Func<AcmeDbContext, int, CancellationToken, Task<CustomerDto?>>
    GetCustomerById = EF.CompileAsyncQuery(
        (AcmeDbContext ctx, int id, CancellationToken ct) =>
            ctx.Customers
               .Where(c => c.CustomerId == id)
               .Select(c => new CustomerDto { CustomerId = c.CustomerId, Name = c.Name })
               .FirstOrDefault());
```

Measure first ([[performance]]); EF already caches query plans, so compiled queries pay off only on very hot, simple queries.

### Server-Side Evaluation — `IQueryable` vs `IEnumerable`

The most dangerous LINQ mistake is switching from server-side to client-side evaluation. `IQueryable<T>` builds an expression tree translated to SQL. `IEnumerable<T>` runs C# in memory after the data is loaded.

```csharp
// DANGEROUS: loads the entire Orders table into memory, then filters in C#
IEnumerable<Order> orders = context.Orders;          // IEnumerable — already switched!
var open = orders.Where(o => o.Status == OrderStatus.Open).ToList();
// SQL: SELECT * FROM Orders  (no WHERE — full scan + transfer)

// CORRECT: the WHERE clause runs on the server
IQueryable<Order> orders = context.Orders;           // stays IQueryable
var open = orders.Where(o => o.Status == OrderStatus.Open).ToList();
// SQL: SELECT ... FROM Orders WHERE Status = 'Open'
```

**Materialization signals** (each executes the SQL and loads results):

| Operation | Executes query? |
|---|---|
| `ToList()`, `ToArray()`, `ToDictionary()` (and async forms) | Yes |
| `FirstOrDefault()`, `SingleOrDefault()`, `Count()`, `Any()` | Yes |
| `foreach` / `await foreach` | Yes |
| `AsEnumerable()` | Switches to client evaluation from that point |
| `Where()`, `Select()`, `OrderBy()` on `IQueryable` | No — appends to the expression tree |

**Never materialise mid-query to keep going in memory.** With `{{conventions.ef_client_evaluation}}` set to `forbidden`, every filter, join, sort and aggregate must translate; rewrite the predicate in translatable terms, inline correlated subqueries into the projection, or move the logic into a query class with raw SQL. If a query genuinely cannot be written translatably, stop and ask `{{project.owners.architect}}` instead of switching to client evaluation.

```csharp
// WRONG: AsEnumerable() before Where — loads everything, filters in memory
var results = context.WorkOrders
    .AsEnumerable()                 // full table loaded here
    .Where(wo => IsUrgent(wo))      // C# predicate, not SQL
    .ToList();

// CORRECT: express the rule in translatable terms
var results = context.WorkOrders
    .Where(wo => wo.Priority == Priority.High && wo.DueDate <= cutoff)  // SQL
    .ToList();
```

When the policy is `allowed-with-comment`, a client-side step is acceptable only **after** every translatable filter has run on the server, only on a bounded result set, and with a comment explaining why SQL cannot express it.

EF Core 3+ throws `InvalidOperationException` for an untranslatable expression anywhere except the final `Select`; client evaluation in the top-level projection is silent. Review the projection, and log translation warnings in development:

```csharp
// In the persistence DI setup — not in Application or Api
optionsBuilder.ConfigureWarnings(w =>
    w.Throw(RelationalEventId.MultipleCollectionIncludeWarning));  // forces AsSplitQuery/AsSingleQuery choice
```

### Deferred Execution Pitfalls

LINQ on `IQueryable` is deferred: the SQL runs only when results are consumed.

**Multiple enumeration (executes the query twice):**

```csharp
// BUG: two round-trips, and the two results may disagree
IQueryable<Order> query = context.Orders.Where(o => o.CustomerId == customerId);

var count = query.Count();    // SQL round-trip 1
var items = query.ToList();   // SQL round-trip 2

// FIX (bounded result): materialise once
var items = context.Orders
    .Where(o => o.CustomerId == customerId)
    .ToList();
var count = items.Count;      // in memory, free
```

For paged lists the count query and the page query are deliberately separate; the bug is enumerating the *same* unbounded query twice by accident.

**`for`-loop closure capture:**

```csharp
// BUG: every query captures i by reference — they all use its final value
var queries = new List<IQueryable<Order>>();
for (int i = 0; i < customerIds.Length; i++)
{
    queries.Add(context.Orders.Where(o => o.CustomerId == customerIds[i]));
}

// FIX: copy to a loop-local variable
for (int i = 0; i < customerIds.Length; i++)
{
    var id = customerIds[i];
    queries.Add(context.Orders.Where(o => o.CustomerId == id));
}
```

`foreach` loop variables are scoped per iteration (C# 5+), so this affects only `for` index variables. Better still: one query with `customerIds.Contains(o.CustomerId)`.

### Bulk Execute (EF Core 7+)

`ExecuteUpdateAsync` / `ExecuteDeleteAsync` bypass change tracking, interceptors and concurrency tokens. They live in a query class or repository method, never in a handler, and the reviewer checks that skipped interceptors (audit stamps, soft delete) are handled explicitly:

```csharp
// Inside a query class
await context.OrderLines
    .Where(l => l.OrderId == orderId && l.IsDeleted)
    .ExecuteDeleteAsync(ct);

var now = timeProvider.GetUtcNow();
await context.WorkOrders
    .Where(wo => wo.Status == WorkOrderStatus.Processing)
    .ExecuteUpdateAsync(s =>
        s.SetProperty(wo => wo.Status, WorkOrderStatus.Cancelled)
         .SetProperty(wo => wo.ModifiedAt, now), ct);
```

Time comes from `TimeProvider` (`{{stack.type_names.business_now}}` for business timestamps), never `DateTime.Now`/`UtcNow`.

### Change Tracking and Saving

#### Write + single commit

`Save(entity)` stages an add-or-update. `{{stack.type_names.unit_of_work}}.SaveChangesAsync` commits all staged changes across repositories in one round-trip. Batch writes into a single commit when correctness allows:

```csharp
// Acme.Application handler — one commit covering three repositories
var savedCustomer = customerRepository.Save(command.Dto.MapToEntity());
var savedAddress  = addressRepository.Save(command.Dto.MapToAddress());
var savedPrefs    = preferencesRepository.Save(command.Dto.MapToPreferences());
await unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
```

`Save` returns the tracked entity, useful for reading a database-generated key after the commit. Review red flags: `SaveChangesAsync` inside a loop, or several commits where one atomic commit was intended.

#### Transactions

Use `ExecuteInTransactionAsync` for all-or-nothing semantics across several operations. It wraps the work in EF's execution strategy (retry on transient failures):

```csharp
await unitOfWork.ExecuteInTransactionAsync(async ct =>
{
    workOrderRepository.Save(workOrder);
    taskRepository.SaveRange(tasks);
    await unitOfWork.SaveChangesAsync(ct).ConfigureAwait(false);
}, cancellationToken).ConfigureAwait(false);
```

Manual `BeginTransactionAsync` / `CommitTransactionAsync` pairs do not compose with a retrying execution strategy; prefer the delegate form. The work inside the delegate must be safe to re-run (no external side effects such as sending email).

#### Concurrency

Optimistic concurrency uses a concurrency token (row version or a last-changed timestamp) configured in the entity's fluent configuration. Review points:

- A client that refreshes and re-patches an entity must carry the token forward, or the next save fails with `DbUpdateConcurrencyException`.
- If a concurrency conflict is a valid business outcome, catch it inside the persistence class that owns the write and turn it into a conflict failure (`409`), not in the handler and not as a generic 500.
- Which entities carry a token is project knowledge: check `invariants:` and the overlay.

### Entity Configuration (Fluent API, never attributes)

Fluent configurations live in `{{solution.projects.infrastructure_persistence}}/Configurations/`. Domain entities stay **persistence-ignorant**: no `[Required]`, `[Column]` or other EF attributes on entity classes ([[domain-conventions]]).

```csharp
public class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        builder.ToTable("Customers");
        builder.HasKey(c => c.CustomerId);

        // Strongly typed ID conversion
        builder.Property(c => c.CustomerId)
               .HasConversion(id => id.Value, value => new CustomerId(value));

        // Enum as string
        builder.Property(c => c.Status)
               .HasConversion<string>()
               .HasMaxLength(50);

        // Soft-delete filter
        builder.HasQueryFilter(c => !c.IsDeleted);

        // Index
        builder.HasIndex(c => c.VatNumber);
    }
}

// Auto-discovered from the assembly
protected override void OnModelCreating(ModelBuilder modelBuilder)
    => modelBuilder.ApplyConfigurationsFromAssembly(typeof(AcmeDbContext).Assembly);
```

Global query filters are invisible at the call site: a review of a query that must include soft-deleted rows checks for `IgnoreQueryFilters()`, and a review of a new filter checks every existing query it now changes.

### Interceptors

Cross-cutting save behaviour (audit stamping, soft delete, outbox) belongs in an `ISaveChangesInterceptor` under `{{solution.projects.infrastructure_persistence}}/Interceptors/`, registered in DI — not scattered across handlers.

```csharp
public sealed class AuditInterceptor(ICurrentUser user, TimeProvider timeProvider)
    : SaveChangesInterceptor
{
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken ct)
    {
        var now = timeProvider.GetUtcNow();
        foreach (var entry in eventData.Context!.ChangeTracker.Entries<IAuditable>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.CreatedAt = now;
                entry.Entity.CreatedBy = user.Id;
            }
            entry.Entity.ModifiedAt = now;
        }
        return base.SavingChangesAsync(eventData, result, ct);
    }
}
```

If a codebase still stamps audit fields in handlers, do not mix both approaches in one change; moving to an interceptor is a separate, deliberate refactor. Remember that bulk `Execute*` calls bypass interceptors.

### Performance Monitoring

Logging, slow-query diagnostics and detailed errors are configured on the `DbContextOptions` in the persistence DI setup, never in Application code:

```csharp
// Persistence DI setup — not in Application or Api
optionsBuilder
    .LogTo(Console.WriteLine, new[] { RelationalEventId.CommandExecuted })
    .EnableSensitiveDataLogging()   // DEV ONLY — leaks parameter values
    .EnableDetailedErrors();         // DEV ONLY

// Query tagging for traceability (inside a query class)
var results = await context.OrderLines
    .TagWith("OrderLinesQuery.ExecuteAsync")
    .Where(l => l.OrderId == orderId)
    .Select(l => new OrderLineDto { /* ... */ })
    .ToListAsync(ct);
```

`EnableSensitiveDataLogging` in a production configuration is a security finding ([[security-auth]]).

### Migrations

- Migrations live in `{{solution.paths.migrations}}` and run from a dedicated migrator project or pipeline step — **never** `Migrate()` / `MigrateAsync()` at API startup in production (several instances race, and the API account should not hold DDL rights).
- Generate idempotent SQL scripts for CI/CD (safe to run more than once).
- Backward-compatible changes only: add columns as nullable, backfill in a separate step, then add the constraint. The old application version must keep working against the new schema during a rolling deploy.
- Never hand-edit generated migration code except to add custom SQL in `Up()` / `Down()`; never edit a migration that has been applied anywhere shared.
- Coordinate migration creation within the team: two branches adding migrations produce a model-snapshot conflict.
- When the project runs several database engines (`{{stack.databases}}`) or a schema shared with another system, schema-parity rules are a project invariant; check `invariants:` before approving any schema change.

```bash
# Generate a migration (<persistence> = the persistence project, <startup> = the migrator/startup project)
dotnet ef migrations add AddCustomerVatIndex -p <persistence> -s <startup>

# Remove the last migration if not yet applied
dotnet ef migrations remove -p <persistence> -s <startup>

# Generate idempotent SQL for CI/CD
dotnet ef migrations script --idempotent -p <persistence> -s <startup> -o migration.sql
```

### Execution Strategy — Connection Resiliency

Transient failures (network blips, failover, pool exhaustion) are retried by EF's execution strategy, enabled once per provider in the persistence DI setup:

```csharp
// Persistence DI registration — not in Application or Api
services.AddDbContext<AcmeDbContext>(options =>
    options.UseSqlServer(connectionString, sql =>
        sql.EnableRetryOnFailure(
            maxRetryCount: 5,
            maxRetryDelay: TimeSpan.FromSeconds(10),
            errorNumbersToAdd: null)));   // null = the provider's default transient list
// PostgreSQL (Npgsql): options.UseNpgsql(connectionString, npg => npg.EnableRetryOnFailure(...))
```

**Rules:**
- Never wrap `ExecuteInTransactionAsync` in your own retry loop: the strategy already retries the whole unit, including change tracking.
- A plain `SaveChangesAsync` outside a transaction gets the strategy automatically.
- A user-initiated transaction (`BeginTransaction`) without the strategy's `ExecuteAsync` wrapper throws when retry is enabled; use the unit-of-work delegate.
- Catch `RetryLimitExceededException` only at the outermost boundary and turn it into a failure result or let the global handler map it ([[error-handling]]).

### Database Providers

Write provider-neutral LINQ. Provider-specific SQL (raw SQL, `EF.Functions` extensions, JSON column operators) lives only in query classes and is flagged in review when the project targets more than one engine in `{{stack.databases}}`.

| Provider | Notes |
|---|---|
| SQL Server | Mature EF Core support; `EnableRetryOnFailure` built in. |
| PostgreSQL (Npgsql) | Excellent EF Core support; case-sensitive comparisons and `timestamptz` semantics differ from SQL Server. |
| SQLite | Fast in-memory tests only; translation differs from production engines, so it cannot prove a query translates. Use [[testcontainers]] for that. |

### Quick Reference — What Goes Where

| Concern | Where it lives |
|---|---|
| `DbContext` access | `{{solution.projects.infrastructure_persistence}}` only (under repository-only access) |
| Generic queries | Generic read/write repository implementations |
| Multi-table / complex / bulk queries | `{{solution.projects.infrastructure_persistence}}/Queries/{Feature}/` |
| Fluent entity configuration | `{{solution.projects.infrastructure_persistence}}/Configurations/` |
| Cross-cutting save behaviour | `{{solution.projects.infrastructure_persistence}}/Interceptors/` |
| Handler persistence calls | `{{stack.type_names.repository}}` / `{{stack.type_names.read_repository}}` / `{{stack.type_names.unit_of_work}}` only |
| Migrations | `{{solution.paths.migrations}}` |

## Trade-offs and Decisions

| Decision | Why | Cost |
|---|---|---|
| Repository/UoW seam over direct `DbContext` | Handlers stay testable with plain substitutes; EF stays in one project | Complex queries need a dedicated query class |
| Projections over `Include` | Smaller result sets, no accidental tracking | Projection expressions must stay translatable |
| No client evaluation | Predictable SQL, no full-table loads | Some logic must be rewritten in translatable terms or moved to raw SQL |
| Migrations outside API startup | No startup races, least-privilege DB account | One more deploy step |

## Related Files

- [[efcore]] — hard rules, canonical shapes and gotchas for the EF Core module
- [[persistence]] — the repository / unit-of-work pattern
- [[layer-boundaries]] — where EF may and may not appear
- [[performance]] — measuring before optimising queries
- [[testing]], [[unit-tests]], [[testcontainers]] — testing handlers and queries
- [[domain-conventions]] — persistence-ignorant entities
- [[error-handling]] — concurrency and retry failures as results
- [[code-review]] — the main review checklist
