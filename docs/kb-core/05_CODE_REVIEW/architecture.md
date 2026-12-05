---
title: "Architecture - Deep Reference"
category: "code-review"
tags: [code-review, architecture, clean-architecture, ddd, solid]
summary: "Review reference for Clean Architecture + DDD layering: the dependency rule, layer contracts, forbidden imports, feature-folder lock-step, aggregate rules, SOLID across the boundary and the classic architecture pitfalls."
---

# Architecture - Deep Reference

> **Project context.** Rules here are generic. Active stack modules (`project.yaml → stack`), project invariants and `overrides:` take precedence.

## Purpose

Use this file when a PR adds projects, types, references or features and you need to judge whether the layering still holds. It describes the generic Clean Architecture + DDD shape the core assumes; the project's real tree lives in the overlay [[solution-structure]], and the architecture style is `{{solution.architecture}}`.

Stack specifics come from the active modules: CQRS dispatch from the `{{stack.cqrs}}` module (e.g. [[foreach-conduit]]), endpoint shape from `{{stack.api}}` (e.g. [[minimal-apis]]), the UI-to-API seam from `{{stack.http_client}}` (e.g. [[refit]]), persistence from `{{stack.orm}}` (e.g. [[efcore]]) and mapping from `{{stack.mapping}}` (e.g. [[hand-written]]).

In code blocks and trees below, `Acme` stands for `{{solution.root_namespace}}`.

## How It Works

### Clean Architecture — the shape the core assumes

#### Dependency Rule (Inviolable)

```
UI ──▶ Infrastructure.HttpClients ──▶ Api ──▶ Application ──▶ Domain
                                                     ▲
                                Infrastructure.Persistence ┘
                                Infrastructure.External.*  ┘
```

Nothing in an inner layer references an outer layer. `{{solution.projects.domain}}` has **zero** external dependencies.

#### Layer Contracts

| Role (`solution.projects.*`) | Holds | Never holds |
|---|---|---|
| `domain` | Entities, aggregates, value objects, enums, domain events | ORM types, DI, CQRS or mapping libraries |
| `application` | CQRS handlers, repository / unit-of-work interfaces, mappers, application-service interfaces | ORM types (`DbContext`, `DbSet`, `IQueryable` from the ORM), HTTP types |
| `infrastructure_persistence` | `{{stack.type_names.db_context}}`, ORM configuration, repository implementations | Business rules |
| `infrastructure_http_clients` | Typed HTTP clients the UI uses to reach the API | Business rules, references to Application or Domain |
| `Infrastructure.External.*` (one project per vendor) | Vendor integrations behind an Application-defined abstraction | Leaking vendor types inward |
| `api` | Endpoint registration and route handlers only: bind → dispatch → map result to HTTP | Business logic, ORM calls |
| shared DTO / ViewModel project (if any) | Anemic DTOs and ViewModels shared across tiers | Business logic |
| `ui` / `ui_host` | Pages, components, client-side state | References to Application, Domain or Persistence |

Endpoint shape: the `{{stack.api}}` module. Vendor-project rule: [[external-integrations]].

#### Project tree

The concrete list of projects, hosts and test suites is project-specific: see the overlay [[solution-structure]]. When reviewing, check that a new project fits one of the roles above; a project that fits none is a design discussion, not a drive-by addition.

### Cross-Layer Seams

Two kinds of project deliberately bridge layers — they carry data between them:

| Project | Role |
|---|---|
| **Shared DTO project** (when the solution has one) | DTOs and ViewModels shared between API responses, Application handler I/O and all UI tiers. Anemic — no business logic. |
| **`{{solution.projects.infrastructure_http_clients}}`** | Typed client interfaces (e.g. `IOrderApiClient`). The **only** mechanism by which the UI talks to the API. Never bypass it with direct HTTP calls or by referencing Application directly. Details: the `{{stack.http_client}}` module. |

### Forbidden Imports — Rejection on Sight

> The rules below are non-negotiable. Violating them corrodes the dependency graph for every future change. `{{solution.projects.tests_architecture}}` should enforce as many of them as possible mechanically (see [§Architecture Testing](#architecture-testing-enforced-in-ci)).

- `{{solution.projects.domain}}` importing **anything** else.
- UI projects importing `{{solution.projects.application}}`, `{{solution.projects.domain}}` or `{{solution.projects.infrastructure_persistence}}`.
- `{{solution.projects.api}}` constructing a `DbContext` or calling the ORM directly.
- `{{solution.projects.application}}` containing ORM usings (for EF Core: `using Microsoft.EntityFrameworkCore`).
- Any project adding a package from `{{stack.forbidden_packages}}`, or an endpoint style other than `{{stack.api}}`.
- Any project introducing a mapping library the `{{stack.mapping}}` module does not allow (mappers live in `{{solution.paths.mappers}}`).
- Domain namespaces imported inside any UI project.

### The 10 Hard Don'ts

1. Don't create new top-level projects or rename folders.
2. Don't add a second CQRS / mediator library — use the `{{stack.cqrs}}` module's dispatcher exclusively.
3. Don't add ORM or repository code in `{{solution.projects.application}}` or `{{solution.projects.api}}`.
4. Don't reference `{{solution.projects.application}}` from any UI project.
5. Don't throw exceptions for expected failure paths — return a failed `{{stack.type_names.result_type}}` (see [[error-handling]]).
6. Don't put business logic in route handlers, components or DTOs.
7. Don't add an endpoint style other than the one the `{{stack.api}}` module defines.
8. Don't introduce a mapping library; follow the `{{stack.mapping}}` module.
9. Don't import Domain namespaces inside UI projects.
10. Don't refactor adjacent code. Surgical changes only.

The full generic list lives in [[layer-boundaries]] and [[conventions]].

### Feature Folder Layout (example: `Orders`)

Three locations must stay in lock-step for every feature: Application handlers, API endpoints, unit tests.

```
Acme.Application/Orders/                 ← {{solution.paths.application_features}}
  Commands/
    CancelOrderCommand.cs
    DeleteOrderCommand.cs
    SaveOrderCommand.cs
    SaveOrderLinesCommand.cs
    AddOrderAttachmentCommand.cs
  Queries/
    GetAllOrdersQuery.cs
    GetOrderByIdQuery.cs
    GetOrderGridDataQuery.cs
    SearchOrdersQuery.cs
    SearchOrdersPagedQuery.cs
    ... (others)

Acme.Api/Endpoints/Orders/               ← {{solution.paths.endpoints}}
  OrdersEndpoints.cs
  Handlers/                              ← {{solution.paths.route_handlers}}
    GetAllOrdersRouteHandler.cs
    GetOrderGridItemsRouteHandler.cs
    SearchOrdersRouteHandler.cs
    SearchOrdersPagedRouteHandler.cs
    ... (others)

Acme.Tests.Unit/Orders/
  Commands/
    CancelOrderCommandTests.cs
    DeleteOrderCommandTests.cs
    SaveOrderCommandTests.cs
    ... (others)
  Queries/
    GetAllOrdersQueryTests.cs
    GetOrderByIdQueryTests.cs
    SearchOrdersQueryTests.cs
    ... (others)
```

UI features mirror the **business area**, not the API feature name:

```
Acme.UI/Features/Sales/                  ← covers Orders, Customers, Quotes
  Pages/
    OrderDetails.razor
    OrderDetails.razor.cs
  Components/
    ...

Acme.Infrastructure.HttpClients/ApiClients/
  Sales/IOrderApiClient.cs               ← {{solution.paths.api_clients}}
```

A PR that adds a handler without the endpoint, the client method (when a UI consumes it) or the tests is incomplete. Handler registration follows `conventions.handler_registration` (`{{conventions.handler_registration}}`) at `{{solution.paths.handler_registration}}`.

### CQRS — in-process dispatch

All in-process dispatching goes through the `{{stack.cqrs}}` module ([[foreach-conduit]] for the reference stack). Whatever the library, the review expects these roles:

| Role | Purpose |
|---|---|
| Query contract | Read-side request |
| Command contract | Write-side request |
| Query handler | Implements one query |
| Command handler | Implements one command |
| Dispatcher(s) | Used by API route handlers to send queries and commands |
| `{{stack.type_names.result_type}}` | Result wrapper carrying success value or failure |

Check the module for whether pipeline behaviours exist and how domain events are published. A common, simple shape: domain events are not dispatched via a bus — an aggregate root raises them, and the unit of work dispatches them in-process after a successful commit to the domain-event handlers in `{{solution.projects.application}}`.

### End-to-End Flow (canonical example)

```
Acme.UI/Features/Sales/Pages/OrderDetails.razor.cs
   └─▶ injects IOrderApiClient  (Acme.Infrastructure.HttpClients)
         └─▶ HTTP GET /v1/order/{id}
               └─▶ Acme.Api/Endpoints/Orders/Handlers/GetOrderByIdRouteHandler.cs
                     └─▶ dispatcher sends new GetOrderByIdQuery(orderId)
                           └─▶ Acme.Application/Orders/Queries/GetOrderByIdQuery.cs (handler)
                                 └─▶ IReadOnlyRepository<Order>
                                       └─▶ Acme.Infrastructure.Persistence (ORM, AcmeDbContext)
```

A route handler does three things only: bind the input, dispatch, map the result to HTTP. The canonical code shape is in the `{{stack.api}}` module (e.g. [[minimal-apis]]).

Anything that short-circuits this chain — e.g. UI referencing `{{solution.projects.application}}` to call a handler directly — is rejected.

### DDD Aggregate Design Rules

Canonical rules: [[domain-conventions]]. Review the diff for:

1. Invariants live on the root: a handler that checks a business rule the root could guard, or assigns domain properties, is a finding.
2. Write path through the root: a new `{{stack.type_names.repository}}` of a child type, a rehydration call outside the mappers, or a mutation of a second aggregate through a navigation property.
3. Shape: new aggregate types derive the solution's aggregate-root / entity base types; new roots use a typed ID; no public setters or public mutable collections; a child is owned by one root.
4. Navigation properties to other aggregates are **allowed as the read model**. Flag a write through one, not its existence.
5. A domain event without a consuming handler in the same PR.
6. Any growth of an architecture-test baseline / allowlist file is a **Blocker** unless the PR body records {{project.owners.architect}}'s approval.
7. Delete cascades stay within the aggregate boundary.

### SOLID in Layered Context

| Principle | What it means | Application in this architecture |
|-----------|--------------|-------------------|
| **SRP** | A class has one reason to change | Each handler handles one query or command. Mappers live separately from handlers. Route handlers only bind → dispatch → return. |
| **OCP** | Open for extension, closed for modification | New query variants and new codes add new handlers without modifying existing ones. The dispatcher routes by type. |
| **LSP** | Subtypes substitutable for their base type | `{{stack.type_names.repository}}` / `{{stack.type_names.read_repository}}` implementations must be substitutable. Test doubles rely on this — if a fake breaks a real contract, the test is lying. |
| **ISP** | Don't depend on interfaces you don't use | `{{stack.type_names.read_repository}}` (read only) vs `{{stack.type_names.repository}}` (read + write). Read-only query handlers inject the read repository, not the full one. |
| **DIP** | Depend on abstractions, not concretions | **This is the mechanism of the entire layer boundary.** `{{solution.projects.application}}` defines the repository and `{{stack.type_names.unit_of_work}}` interfaces; `{{solution.projects.infrastructure_persistence}}` implements them. Application never references Infrastructure — the dependency is inverted. |

**DIP crossing the boundary:**

```
Application defines:
  IQueryHandler<GetOrderByIdQuery, OrderDto>            ← interface (from the CQRS library)
  IReadOnlyRepository<Order>                            ← interface

Implementations:
  GetOrderByIdQueryHandler : IQueryHandler<...>         ← concrete, in Application (not Infrastructure)
  OrderRepository : IReadOnlyRepository<Order>          ← concrete, in Infrastructure

The dispatcher (DI container) resolves the handler at runtime.
Application code never imports Acme.Infrastructure.Persistence.
```

### Architecture Review Pitfalls

Adapted from Robert C. Martin's Clean Architecture — pitfalls that look like good architecture but aren't.

#### 1. Over-obsession with layers

Layer separation is a means, not a goal. Adding an `OrderApplicationService` that does nothing but forward calls from the route handler to the repository is a middle-man smell (see [[code-smells]]). The handler *is* the application service — don't create a layer between them.

#### 2. Over-abstraction

An interface with a single, known-forever implementation is a net negative: it adds indirection, hides the concrete type, and provides no value unless you need to substitute a different implementation. For example:

- `{{stack.type_names.repository}}` earns its place — a test double substitutes it in every unit test.
- A hypothetical `IPriceCalculatorStrategy` with one concrete `DefaultPriceCalculatorStrategy` does not earn its place until a second strategy genuinely exists.

**Test:** can you name two different implementations that will ever exist? If no, the interface is speculative.

#### 3. Superficial adoption

Passing architecture review while violating the spirit of the dependency rule. Practical test questions:

- Can you rename a type in `{{solution.projects.application}}` without touching `{{solution.projects.infrastructure_persistence}}`?
- Can you swap `IReadOnlyRepository<Order>` with a stub in a test without touching the handler?
- Does `{{solution.projects.domain}}` have zero non-BCL `using` statements?

If the answer to any of these is no, the dependency rule is broken somewhere.

#### 4. Over-engineering for the future

YAGNI applies to architecture too. Check `{{solution.architecture}}`: for a monolith or modular monolith with one database, bounded-context isolation, event sourcing and sagas do not apply to a feature that can be a single handler + repository call — they add distributed-system complexity with no current payoff. Introduce them only when a real second deployment unit or data owner exists, and record the decision.

### Architecture Testing (Enforced in CI)

`{{solution.projects.tests_architecture}}` uses an architecture-test library (e.g. NetArchTest or ArchUnitNET) to enforce layer boundaries mechanically. Assertion syntax follows the `{{stack.tests}}` module.

```csharp
[Fact]
public void DomainShouldNotHaveAnyDependencies()
{
    Types.InAssembly(typeof(SomeDomainEntity).Assembly)
        .ShouldNot()
        .HaveDependencyOnAny("Microsoft.EntityFrameworkCore", "MediatR")
        .GetResult()
        .IsSuccessful.Should().BeTrue();
}

[Fact]
public void UiShouldNotReferenceApplicationOrDomain()
{
    Types.InAssembly(typeof(SomeBlazorPage).Assembly)
        .ShouldNot()
        .HaveDependencyOnAny("Acme.Application", "Acme.Domain")
        .GetResult()
        .IsSuccessful.Should().BeTrue();
}
```

Feed `{{stack.forbidden_packages}}` and `conventions.forbidden_patterns` into these tests so the suite and the pre-commit hook enforce the same list.

## Related Files

- [[clean-architecture]] — the generic layering this review checks
- [[layer-boundaries]] — dependency graph and the full list of don'ts
- [[domain-conventions]] — aggregate rules
- [[conventions]] — generic don'ts
- [[code-review]] — the main review checklist
- [[code-smells]] — middle-man, speculative generality
- [[error-handling]] — result vs exception
- [[persistence]] — repository / unit-of-work pattern
- [[mapping]] — mapper placement
- [[external-integrations]] — one project per vendor
- [[solution-structure]] — the project's actual tree (overlay)
- Modules: [[foreach-conduit]], [[minimal-apis]], [[refit]], [[efcore]], [[hand-written]]
