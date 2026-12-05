---
title: "Domain Conventions (DDD)"
category: "standards/domain"
tags: [ddd, domain, aggregates, value-objects, ratchets, rehydrate, typed-ids]
summary: "How to write and change code in the domain project and in the Application handlers that mutate it: aggregate shapes, the write-path do/don't table, typed IDs, value objects, domain events, the must-not-grow architecture ratchets and the standing DDD decisions."
---

# Domain Conventions (DDD)

## Purpose

When `{{solution.architecture}}` is `clean-ddd`, `{{solution.projects.domain}}` is a DDD model: aggregate roots own their invariants, and every state change goes through a root's behaviour. This file is the canonical rule set for any change that **adds or edits a domain type**, or **writes an Application handler that creates or mutates domain objects**. Architecture tests in `{{solution.projects.tests_architecture}}` enforce most of it; review enforces the rest.

The project overlay (`{{kb.project_dir}}/04_STANDARDS/domain-conventions.md`) names the concrete ratchet tests and baseline files, the canonical example types, and any open aggregate-design questions. Where an analysis document disagrees with this file, this file (plus its overlay) wins.

In code blocks, `Acme` stands for `{{solution.root_namespace}}`.

## Core Concepts

| Term | Meaning |
|---|---|
| Aggregate root | `AggregateRoot<TId>`: the only type a write handler loads, mutates and saves. Raises domain events. |
| Child entity | `Entity<TId>` held in a private list of **exactly one** root, exposed as `IReadOnlyCollection<T>`, mutated only through that root. |
| Area | `Aggregates/{Area}/`: one business area with 1..n roots. Every type in it is a root, a child of a root in the same folder, or moves out. |
| Sanctioned non-aggregate categories | Folders such as `ReferenceData/`, `Configuration/`, `Auditing/`, `Integrations/`: anemic by design, may be accessed through a repository directly. |
| Typed ID | A `readonly record struct` (for example `OrderId`) with JSON and ORM value converters; `int → Id` implicit, `Id → int` via `.Value`. |
| Value object | A `record struct` (`Money`, `Percentage`, `EmailAddress`, `CountryCode`): validated on creation, value equality. |
| Smart enum | A coded type with `TryParse` (user input) and `FromTrustedData` (database). |
| Rehydration seam | `static Rehydrate(Action<RehydrationBuilder>)` on every root and child: restores persisted state **without** running invariants. For mappers, persistence and tests only. |
| Domain event | An `IDomainEvent` record raised by a root and dispatched in-process by the unit of work **after** a successful commit to an `IDomainEventHandler<T>`. |

## How It Works

### Writing a root or child (inside the domain project)

1. Derive `AggregateRoot<TId>` (root) or `Entity<TId>` (child). A **new root uses a typed ID**; create the identifier first.
2. A private parameterless constructor for the ORM; **no public setters** (`{ get; private set; }`); no public parameterless constructor.
3. Creation through a **named static factory** (`Create…`, `Register…`, `CreateDraft…`) that validates and returns a valid object. Never "new it up and set properties".
4. Every state change is an **intent-named method** (`Submit`, `Approve`, `Cancel`, `AddLine`) that checks the invariant first and throws `InvalidOperationException` / `ArgumentException` on a violation. Application catches these and maps them to a `{{stack.type_names.result_type}}` failure.
5. Collections: `private readonly List<T> _lines = [];` plus `public IReadOnlyCollection<T> Lines => _lines;`. Never a public `ICollection<T>` or `List<T>`. A child type lives in **one** root's collection only.
6. Time is an argument: the method takes `DateTime now` (from `{{stack.type_names.business_now}}` in the handler) or a `TimeProvider`. Never `DateTime.Now` / `DateTime.UtcNow` inside the domain. The root stamps its own creation and last-change dates inside the behaviour method.
7. Add a nested `RehydrationBuilder` and `static Rehydrate(...)` so ORM mapping and tests can restore state.
8. Raise a domain event **only when a real `IDomainEventHandler<T>` consumes it**; register that handler in the same PR.
9. No ORM attributes, no package or project references. Configuration lives in `{{solution.projects.infrastructure_persistence}}`.
10. Put the type in the right home: business area → `Aggregates/{Area}/`; lookup → `ReferenceData/`; settings → `Configuration/`; audit mirror or log → `Auditing/`; external-system state → `Integrations/`.

### Using the domain (Application handlers)

| Do | Don't |
|---|---|
| Load the **root** through `{{stack.type_names.repository}}`, call its method, commit on the unit of work. | Inject a repository for a child type under `Aggregates/` and edit it directly. |
| Create through the root's factory (`Order.CreateDraft(...)`). | Call `Rehydrate(...)` to build a **new** object outside the mappers folder. |
| Mutate through intent methods. | Assign properties from a handler, or `Clear()` / `Add()` on a root's collection from outside. |
| Reference another aggregate by its ID (typed where it exists) on the write path. | Mutate a second aggregate through a navigation property of the first. |
| Read with `.Select()` projections over navigation properties: navigations are the query model. | Remove an existing cross-aggregate navigation "for purity"; projections depend on it. |
| Map a domain rule violation to a result failure. | Re-implement in the handler an invariant that belongs on the root; move it into the domain. |
| Pass `{{stack.type_names.business_now}}` into the domain method. | Stamp the last-change date from the handler on an aggregate type (only on the sanctioned anemic categories). |

### Ratchets (architecture tests)

A ratchet is a "must not grow" test against a checked-in baseline file, paired with a "no stale entries" companion test, so a baseline also fails when debt is paid off and the entry is left behind. Typical DDD ratchets:

| Ratchet | Rule |
|---|---|
| Repository types | The repository type argument is a root, a sanctioned category, or baselined. |
| Entity base | Every type under `Aggregates/` derives `Entity<TId>` or `AggregateRoot<TId>`. |
| Public setters | No public setters on types under `Aggregates/`. |
| Legacy folder | A retired folder (for example an old flat `Entities/`) stays empty. |
| Single owner | A child type is exposed as a collection by exactly one root. |
| Rehydrate call sites | No `Rehydrate(` call in Application or API outside the mappers folder; the per-file count only shrinks. |
| Primitive root IDs | Aggregate roots use a typed ID, not `int` / `long` / `Guid` / `string`. |

The overlay lists which of these the project runs and where each baseline lives.

**When a ratchet fails:** fix the code. **Never add a baseline entry** without `{{project.owners.architect}}`'s explicit approval in the PR; an agent that cannot avoid it stops and asks. When a change pays off debt, delete the stale baseline line in the same PR (the companion test demands it).

## Examples

```csharp
// Acme stands for {{solution.root_namespace}}.
// Domain: an intent method guards its invariant and stamps its own dates.
public sealed class WorkOrder : AggregateRoot<WorkOrderId>
{
    private readonly List<WorkOrderLine> _lines = [];

    private WorkOrder()
    {
    }

    public WorkOrderStatus Status { get; private set; } = WorkOrderStatus.Draft;

    public DateTime LastChangeDate { get; private set; }

    public IReadOnlyCollection<WorkOrderLine> Lines => _lines;

    public void Approve(int approverId, DateTime now)
    {
        if (Status != WorkOrderStatus.Submitted)
        {
            throw new InvalidOperationException("Only a submitted work order can be approved.");
        }

        Status = WorkOrderStatus.Approved;
        LastChangeDate = now;
        Raise(new WorkOrderApprovedEvent(Id, approverId));
    }
}
```

```csharp
// Application: load the root → intent method → save. No property assignment.
var workOrder = await workOrderRepository
    .FirstOrDefaultAsync(w => w.Id == command.WorkOrderId, ct)
    .ConfigureAwait(false);
if (workOrder is null)
{
    return ValueResult<WorkOrderDto>.Failure(Error.NotFound($"Work order '{command.WorkOrderId}' was not found."));
}

try
{
    workOrder.Approve(callerId, timeProvider.GetUtcNow().UtcDateTime);   // the project's business-now call
}
catch (InvalidOperationException ex)
{
    return ValueResult<WorkOrderDto>.Failure(Error.Validation(ex.Message));
}

await unitOfWork.SaveChangesAsync(ct).ConfigureAwait(false);
```

## Trade-offs and Decisions

| Decision | Consequence |
|---|---|
| **Pragmatic navigation:** cross-aggregate navigations stay as the read model; the aggregate boundary is enforced on the write path | Reviewers do not flag an existing navigation property; they flag a write through one. A new navigation to another root is getter-only and used for projections. |
| **One folder per business area, 1..n roots** | Two closely related roots (for example `Vehicle` and `VehicleReservation`) in one folder is correct. |
| **Named homes for non-aggregate types** | Anemic types are fine in the sanctioned categories and nowhere else. |
| **Repository ratchet toward roots only** | End state: the repository interface is constrained to aggregate roots. |
| **Typed IDs for new roots** | Existing roots migrate when touched, one aggregate per PR. Never mass-retype in an unrelated PR. |
| **Events only with a consumer** | No symmetrical "just in case" events; each costs dispatch and test surface. |
| **No custom domain exception hierarchy by default** | Throw `InvalidOperationException` / `ArgumentException`; do not invent an exception hierarchy inside a feature PR. |
| **Wide or contested roots are the architect's call** | When the overlay lists a root as an open design question, do not add properties, collections or roles to it; ask before restructuring. |

## Related Files

- [[conventions]]: repositories, unit of work, mapping, time.
- [[layer-boundaries]]: the domain project depends on nothing.
- [[persistence]]: ORM configuration, value converters.
- [[mapping]]: where `Rehydrate` may be called.
- [[unit-tests]]: domain tests.
- [[code-style]]: member ordering inside aggregates.
