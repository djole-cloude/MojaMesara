---
title: "Persistence — Project Surface"
category: "architecture/persistence"
tags: [persistence, repository, unit-of-work, efcore, postgresql, overlay]
summary: "The real repository and unit-of-work surface of MojaMesara (where the generic interfaces live, how their signatures differ from the core reference table, how Save decides insert versus update) and the known gaps."
---

# Persistence — Project Surface

## Purpose

Extends core [[persistence]]. The core page gives the reference shape of the repository seam; this page lists the surface as it exists in {{project.name}}, the places where a signature had to differ from the reference table, and the gaps an agent must not paper over.

## Core Concepts

| Part | Where | Notes |
|---|---|---|
| `{{stack.type_names.read_repository}}` | `{{solution.projects.application}}/Abstractions/IReadOnlyRepository.cs` | Untracked reads |
| `{{stack.type_names.repository}}` | `{{solution.projects.application}}/Abstractions/IRepository.cs` | Extends the read interface; every inherited read is **tracked** |
| `{{stack.type_names.unit_of_work}}` | `{{solution.projects.application}}/Abstractions/IUnitOfWork.cs` | `SaveChangesAsync`, `ExecuteInTransactionAsync` |
| Implementations | `{{solution.projects.infrastructure_persistence}}/Repositories/` | `ReadOnlyRepository<T>`, `Repository<T>`, `UnitOfWork`; registered open-generic in `AddPersistenceLayer` |
| Paging types | `PageRequest`, `PagedResult<T>` in `{{solution.projects.contracts}}/Common/` | The one paging shape, also returned by the API |
| Context | `{{stack.type_names.db_context}}` (Identity tables plus domain tables) | Configurations in `Configurations/`, migrations in the DbMigrator project |

## How It Works

### Differences from the core reference table

| Core reference | Here | Why |
|---|---|---|
| `select` parameter | `selector` | `CA1716` rejects `Select` as a parameter name on interface members |
| `sort?` | `Func<IQueryable<T>, IOrderedQueryable<T>>? sort` | Plain `System.Linq`; composes `OrderBy` / `ThenBy` without an ORM type |
| `UpdateWhereAsync(where, set, ct)` | `UpdateWhereAsync(where, propertySelector, value, ct)`, one column per call | EF Core 10's update-setters builder is an ORM type and cannot appear in Application |
| `Min` / `Max` / `Sum` / `Average` | `MinAsync<TResult>` / `MaxAsync<TResult>` (throw on an empty set unless `TResult` is nullable), `SumAsync` over `decimal` (0 on empty), `AverageAsync` over `decimal?` (null on empty) | Only the shapes with an obvious empty-set contract |
| `GetAsync(key)` returns the entity | Returns `Task<T?>`; pass the typed id (for example a `ShopId`) as the key | `FindAsync` matches the CLR key type |

### Save: insert or update

`Save` is a no-op for an entity the context already tracks (its changes go out on commit). A detached entity is **inserted**, unless its key is store-generated and already set, in which case it is attached as modified. Aggregates with client-generated keys (`ShopId` is a Guid v7) are therefore always inserted by `Save`: change them by reading them through `{{stack.type_names.repository}}` and calling their intent method, never by saving a detached copy.

### Projections

Pass an `Expression<Func<T, TDto>>` built from member assignments (see `ShopMapper`). An extension-method call in a projection is not translated: EF Core loads the full entity and maps it in memory, silently. A translation test with `ToQueryString()` (no database needed) guards each projection; `ShopQueryTranslationTests` is the pattern.

### Known gaps

- **Unique-constraint races.** A concurrent duplicate insert reaches a unique index as `DbUpdateException`, which Application cannot catch, so it surfaces as a 500. No translation to a Conflict result exists yet.
- **No retry strategy.** `EnableRetryOnFailure` is not configured; `ExecuteInTransactionAsync` still runs inside the (non-retrying) execution strategy so it keeps working when retries are switched on.
- **No interceptors.** Audit stamps are set by aggregates from the handler's `now`; nothing stamps globally.

## Trade-offs and Decisions

- **Generic repository, no per-aggregate classes.** A query the generic surface cannot express goes into a query class under the persistence project's `Queries/{Feature}/`, behind a port in Application `Abstractions/`, as the ORM module prescribes. One exists: `ShopOrderCustomerReader` (order joined to the identity user, see [[orders]]); it is registered in `AddPersistenceLayer` and guarded by a `ToQueryString()` test.
- **Owned child tables are changed in place.** Replacing an owned row with a new instance under the same key trips EF's identity tracking; roots keep their child rows and copy new values into them (`Shop.ChangeProfile`).

## Related Files

- [[persistence]]
- [[efcore]]
- [[shop-profile]]
- [[solution-structure]]
- [[gotchas]]
- [[orders]]
