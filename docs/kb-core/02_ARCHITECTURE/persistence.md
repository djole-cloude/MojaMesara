---
title: "Persistence — Repositories and Unit of Work"
category: "architecture/persistence"
tags: [architecture, persistence, repository, unit-of-work, projections, server-side-queries]
summary: "How Application code reads and writes data without importing the ORM: read and write repository interfaces with explicit null contracts, one unit-of-work commit per command, projections over eager loading, and the server-side query rule."
---

# Persistence — Repositories and Unit of Work

## Purpose

Define how Application code reads and writes data without ever touching the ORM. The boundary exists for testability (substitute the repositories, not the database) and to keep `{{solution.projects.application}}` and `{{solution.projects.api}}` free of ORM lifecycle concerns. ORM-specific rules (configuration, value converters, tracking, translation traps, migrations tooling) live in the module for `{{stack.orm}}`; for EF Core that is [[efcore]]. The project's own schema ownership, migration tool and database parity rules are project invariants in the overlay.

`Acme` in code blocks stands for `{{solution.root_namespace}}`.

## Core Concepts

- **One DbContext** (`{{stack.type_names.db_context}}`) in `{{solution.projects.infrastructure_persistence}}`, unless the overlay documents a split. Verify in code before believing anything else.
- **`{{stack.type_names.read_repository}}`** (reads) and **`{{stack.type_names.repository}}`** (writes) are declared in `{{solution.projects.application}}` and injected into handlers. The write repository extends the read one.
- **`{{stack.type_names.unit_of_work}}`** commits pending changes with `SaveChangesAsync(ct)`. One command, one commit.
- **The repository is the only door** when `{{conventions.persistence_access}}` is `repository-only` (the default): handlers never see the DbContext, an `IQueryable` from it, or an ORM namespace. A project that sets `direct-dbcontext` allows ORM types in Application; the projection and server-side query rules below still apply, and the overlay documents where the DbContext may be injected.

## How It Works

### Read API — the read repository

The table is the reference shape. A project may name methods differently; its overlay `persistence.md` then lists the real surface, and the **null contracts** must stay explicit either way.

| Method | Return contract | When to use |
|---|---|---|
| `SingleAsync(where?, ct)` | The single match; **throws** on 0 or >1 | Exactly one row must exist (anything else is a programming error) |
| `SingleAsync<TDto>(where, select, ct)` | Projected; **throws** on 0 or >1 | Same, without loading the entity |
| `SingleOrDefaultAsync(where?, ct)` | `null` on no match; **throws** on >1 | The row may be missing but must never be ambiguous |
| `SingleOrDefaultAsync<TDto>(where, select, ct)` | Projected variant | Same |
| `FirstOrDefaultAsync(where?, ct)` | `null` on no match; first row otherwise | Missing allowed, duplicates acceptable |
| `FirstOrDefaultAsync<TDto>(where, select, ct)` | Projected variant | Same |
| `GetArrayAsync(where?, sort?, ct)` | Array, **never null**, empty on no match | Filtered entity list |
| `GetArrayAsync<TDto>(where, select, sort?, ct)` | `TDto[]`, never null | Filtered and projected list (the most common read) |
| `GetPagedArrayAsync<TDto>(select, page?, filter?, sort?, ct)` | Paged result with total count | Grids and tables |
| `CountAsync(where?, ct)` | `int` ≥ 0 | Counts, badges, validation |
| `AnyAsync(where?, ct)` | `bool` | Existence; prefer over `CountAsync` when only a bool is needed |
| `MinAsync` / `MaxAsync` / `SumAsync` / `AverageAsync` | Aggregate value | Aggregates over one column |

> **Null contract summary.** Array reads never return null. `*OrDefault` reads return null on no match. `Single*` throws on 0 or >1. Unit tests must never stub an impossible state (an array read returning null); see [[unit-tests]].

### Write API — the write repository (additional members)

| Method | Return contract | When to use |
|---|---|---|
| `GetAsync(key, ct)` / `GetAsync(object[] keys, ct)` | Tracked entity or `null`; never throws | Load by primary key before mutating |
| `Save(entity)` | The tracked entity (synchronous) | Insert or update one entity |
| `SaveRange(entities)` | Tracked entities | Bulk insert or update |
| `DeleteAsync(key, ct)` | Deleted entity or `null` | Delete by primary key |
| `DeleteRange(entities)` | Count removed | Bulk delete of loaded entities |
| `UpdateWhereAsync(where, set, ct)` | Rows affected; runs one `UPDATE … SET … WHERE …` immediately inside the current transaction, bypassing the change tracker | **Atomic claims**: filter on the expected current state (`Id == id && Status == Pending`); exactly one concurrent caller gets `1`. See [[background-jobs]] |

Commit all pending changes with `{{stack.type_names.unit_of_work}}.SaveChangesAsync(ct)`. **Batch** several writes into one commit when correctness allows; never commit inside a loop.

### Read for write: tracked vs untracked

Read a row you are going to change through the **write** repository (a tracked read), so only the changed columns are written. Reading it through the read repository (untracked) and then calling `Save` re-attaches it as fully modified: every column is written, which loses concurrent edits to other columns and can trip provider-specific type checks. Keep the read repository for rows you only read.

### Projections over eager loading

- Read with **projections** (`select` overloads, `o => new OrderSummaryDto(...)` or a translatable mapper). Load only the columns the use case needs.
- Do not chain eager loads (`Include` in EF Core) to build DTOs. They load whole graphs, multiply rows and invite N+1 when a handler later walks navigations.
- Navigations are the query model: reading across them inside a projection is fine and translates to joins. Writing through them is not (see [[domain-conventions]]).
- The ORM module names the sanctioned exceptions (for example a root's own child collection loaded for a root-mediated write).

### Server-side query rule

Controlled by `{{conventions.ef_client_evaluation}}`:

| Value | Rule |
|---|---|
| `forbidden` (default) | Every query translates to SQL in full. Never materialise mid-query (`AsEnumerable()`, `ToList()`, `ToArray()`) to continue in memory. A correlated subquery is inlined into the projection, not called through a helper that returns a query. If a query cannot be written translatably, **stop and ask `{{project.owners.architect}}`**; do not switch to client evaluation. |
| `allowed-with-comment` | Client evaluation is permitted only after the database has filtered to a bounded set, and the line carries a comment stating why it cannot translate and the upper bound of rows. |

Why: client evaluation is silent. It works on the developer's ten rows and pulls the whole table in production. A query that fails to translate fails loudly at the first test run; that is the behaviour we want.

### Rules

- Never call the DbContext from a handler.
- Never import an ORM namespace in `{{solution.projects.application}}` or `{{solution.projects.api}}`.
- Always pass the `CancellationToken` through.
- Always `.ConfigureAwait(false)` in Application code.
- Commit through the unit of work only. Anything the unit of work does on commit (audit trail, domain-event dispatch, stamping) is skipped by a direct `SaveChanges`.

## Examples

```csharp
// Read with projection: no entity loaded.
var dto = await orderRepository.SingleOrDefaultAsync(
    o => o.OrderId == query.OrderId,
    o => o.MapToDto(),
    cancellationToken).ConfigureAwait(false);

// Load the root tracked, change it through its behaviour, one commit.
var order = await orderRepository.GetAsync(command.OrderId, cancellationToken).ConfigureAwait(false);
if (order is null)
{
    return ValueResult<OrderDto>.Failure(Error.NotFound($"Order '{command.OrderId}' was not found."));
}

order.ChangeDeliveryDate(command.DeliveryDate, timeProvider.GetUtcNow());
await unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
```

The time call stands for `{{stack.type_names.business_now}}`; the result shape for `{{stack.type_names.result_type}}`.

### Domain entity rules

- Entities are persistence-ignorant: no ORM attributes. Configuration lives in `{{solution.projects.infrastructure_persistence}}` (fluent configuration classes).
- Audit stamps (`CreatedAt`, `ChangedAt` or the project's names) are set by the aggregate inside its behaviour, from the time the handler passes in, unless the overlay documents a global interceptor.
- If the unit of work records an audit trail or dispatches domain events, that is documented in the overlay; handlers never write audit rows themselves.

## Trade-offs and Decisions

- **Why repository interfaces over direct DbContext access?** Fast unit tests with substitutes, and Application code protected from ORM lifecycle concerns (tracking, lazy loading, disposal).
- **Why no ORM namespace in Application?** A single drive-by eager load in a handler becomes N+1 in production. The boundary is mechanical so it cannot be bent under pressure.
- **Why one DbContext?** One transaction boundary, no cross-context coordination. A split is a deliberate architecture decision, recorded in the overlay.
- **Why a generic repository and not one per aggregate?** Fewer types and one null contract to learn. The cost is a broad surface; the domain conventions restrict which type arguments are allowed on the write path.

## Related Files

- [[efcore]]
- [[layer-boundaries]]
- [[mapping]]
- [[background-jobs]]
- [[domain-conventions]]
- [[unit-tests]]
- [[conventions]]
