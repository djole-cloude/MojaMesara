---
title: "Layer Boundaries"
category: "architecture/boundaries"
tags: [architecture, layers, dependencies, rules, hard-donts]
summary: "The one-way dependency graph between solution project roles, the imports that are rejected on sight, and the hard don'ts that apply to every change regardless of stack."
---

# Layer Boundaries

## Purpose

A Clean Architecture solution is only as good as its dependency graph. One project reaching inward the wrong way (UI into Application, API touching the ORM, Domain depending on anything) corrodes the value of everything else. These rules are non-negotiable. Project roles resolve from `project.yaml → solution.projects`; the layering they implement is described in [[clean-architecture]].

## Core Concepts

### Dependency direction

```
ui ──▶ infrastructure_http_clients ──▶ (HTTP) ──▶ api ──▶ application ──▶ domain
                                                              ▲
                                  infrastructure_persistence ─┘
                                  Infrastructure.External.*  ─┘
```

| Role | May reference | Must never reference |
|---|---|---|
| `{{solution.projects.domain}}` | Nothing (base class library only) | Any other project; ORM, DI, CQRS or HTTP packages |
| `{{solution.projects.application}}` | `domain`, the shared contracts project, the CQRS library of the active module | ORM namespaces, HTTP clients, vendor SDKs, `api`, any Infrastructure project |
| `{{solution.projects.api}}` | `application`, the shared contracts project; Infrastructure projects **only for DI wiring** in the composition root | The DbContext or ORM calls inside endpoints or route handlers |
| `{{solution.projects.infrastructure_persistence}}` | `application`, `domain` | `api`, `ui` |
| Infrastructure.External.* | `application`, `domain`, the External Shared project | `api`, `ui`, another vendor project |
| `{{solution.projects.infrastructure_http_clients}}` | The shared contracts project | `application`, `domain`, `infrastructure_persistence` |
| `{{solution.projects.ui}}` / `{{solution.projects.ui_host}}` | `infrastructure_http_clients`, the shared contracts project | `application`, `domain`, `infrastructure_persistence` |

- **Domain depends on nothing.** No persistence attributes, no CQRS interfaces, no DI.
- **Application declares ports; Infrastructure implements them.** Persistence and vendor projects implement Application or Domain interfaces and are wired in DI at the API host.
- **The client tier sees only contracts and typed clients.** It never references Application or Domain, even "just to reuse an enum". Shared enums belong in the shared contracts project.
- **Inside the client tier**, feature modules depend on the shared UI project, which depends on its core; never the reverse and never module to module. The host references modules only through registration, not by naming their types. Details live in the module for `{{stack.ui}}`.

## How It Works

### Forbidden imports (rejected on sight)

- `{{solution.projects.domain}}` importing any other project or an infrastructure package.
- `{{solution.projects.ui}}*` importing `{{solution.projects.application}}`, `{{solution.projects.domain}}` or `{{solution.projects.infrastructure_persistence}}`.
- `{{solution.projects.api}}` constructing a DbContext or calling the ORM from an endpoint or route handler.
- `{{solution.projects.application}}` containing an ORM namespace import (for EF Core: `using Microsoft.EntityFrameworkCore`; see [[efcore]]) — when `{{conventions.persistence_access}}` is `repository-only` (the default). With `direct-dbcontext`, Application may use ORM types; the API edge still may not.
- Any project referencing a package listed in `{{stack.forbidden_packages}}`.

### Hard don'ts

1. Don't create new top-level projects or rename project folders without an architect decision.
2. Don't add a second CQRS, mapping or mocking library next to the one the active modules name. `stack.forbidden_packages` lists the ones a project has excluded.
3. Don't add ORM or repository-implementation code in `api`, nor in `application` while `{{conventions.persistence_access}}` is `repository-only`.
4. Don't reference `application` or `domain` from any client-tier project.
5. Don't throw exceptions for expected failure paths. Return `{{stack.type_names.result_type}}` with a failure; exceptions are for programmer errors.
6. Don't put business logic in route handlers, components or DTOs. Invariants belong on the aggregate, orchestration in the Application handler.
7. Don't introduce a second API style next to `{{stack.api}}` (for example controllers next to minimal APIs).
8. Don't introduce a mapping library unless `{{stack.mapping}}` names it. See [[mapping]].
9. Don't let a client-tier file import a Domain namespace, directly or through a global using.
10. Don't refactor adjacent code. **Surgical changes only.**

If you are about to violate any of these, **stop and ask** `{{project.owners.architect}}`.

### Enforcement

| Mechanism | What it catches |
|---|---|
| Architecture test suite (`{{solution.projects.tests_architecture}}`) | Project and namespace references per role, forbidden packages, forbidden types in layers, endpoint shape rules |
| Pre-commit hook (`conventions.forbidden_patterns`) | Source-level anti-patterns in `conventions.forbidden_patterns_scope` |
| Code review (this file is the checklist) | Logic in the wrong layer, new seams, drive-by refactors |

Architecture tests catch references mechanically; they cannot catch logic placed in the wrong layer. Review must.

## Examples

A correct end-to-end write (`Acme` stands for `{{solution.root_namespace}}`):

```
Acme.UI/Features/Orders/Pages/OrderEdit.razor.cs
   └─▶ injects IOrdersApiClient                      (Acme.Infrastructure.HttpClients)
         └─▶ PUT /v1/orders/{id}
               └─▶ Acme.Api/Endpoints/Orders/Handlers/UpdateOrderRouteHandler.cs
                     └─▶ dispatch UpdateOrderCommand
                           └─▶ Acme.Application/Orders/Commands/UpdateOrderCommand.cs handler
                                 ├─▶ IRepository<Order>.GetAsync(id)      (Acme.Infrastructure.Persistence)
                                 ├─▶ order.ChangeDeliveryDate(...)        (Acme.Domain, invariant checked here)
                                 └─▶ IUnitOfWork.SaveChangesAsync()
```

Rejected shortcuts:

| Shortcut | Why it is rejected |
|---|---|
| A page references `Acme.Application` to call the handler directly | Bypasses auth, the HTTP contract and the client tier boundary |
| A route handler injects the DbContext to "just read one row" | ORM in the API edge; untestable without a database; skips the read model |
| A handler calls a vendor SDK directly | Vendor concerns leak into Application; see [[external-integrations]] |
| A component computes a discount | Business logic in the UI; duplicated, untested, bypassed by other clients |

## Trade-offs and Decisions

- **Why so strict?** One drive-by violation costs little; a hundred make an unmaintainable graph. Mechanical enforcement means the rule cannot be bent under deadline pressure.
- **Where can cross-layer code legitimately live?** Only in the shared contracts project and the typed HTTP clients project. Use those; do not invent new seams.
- **API references Infrastructure for wiring only.** The composition root has to name the implementations. That reference is not a licence to call them from endpoints; the architecture suite should check the namespaces route handlers use.

## Related Files

- [[clean-architecture]]
- [[persistence]]
- [[mapping]]
- [[external-integrations]]
- [[conventions]]
