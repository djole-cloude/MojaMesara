---
title: "Clean Architecture"
category: "architecture/overview"
tags: [architecture, clean-architecture, ddd, layers, request-flow]
summary: "The generic Clean Architecture + DDD layering every project on this template follows, the role each solution project plays, and how a client tier consumes the API end to end."
---

# Clean Architecture

## Purpose

A one-page mental model of how a solution built on this template is organised. It names the layers by **role**, not by project name: the concrete project for each role comes from `project.yaml → solution.projects`. The exact dependency rules are in [[layer-boundaries]]; the project's own diagram, project list and anything outside the standard roles live in the overlay (`{{kb.project_dir}}/01_OVERVIEW/system-architecture.md` and `solution-structure.md`).

The architecture style is set by `{{solution.architecture}}`. This file describes `clean-ddd`, the default. A project that sets another style records the deviations in its overlay and in `overrides:`.

## Core Concepts

### Layers and roles

```
                       ┌───────────────────────────────────────┐
   Client tier         │  {{solution.projects.ui_host}}        │
   (optional)          │     └─▶ {{solution.projects.ui}}      │
                       └──────────────────┬────────────────────┘
                                          │  typed HTTP client
                                          │  ({{solution.projects.infrastructure_http_clients}})
                                          ▼
                       ┌───────────────────────────────────────┐
   API tier            │  {{solution.projects.api}}            │
                       │  thin route handlers                  │
                       └──────────────────┬────────────────────┘
                                          │  query / command dispatch
                                          ▼
                       ┌───────────────────────────────────────┐
   Application tier    │  {{solution.projects.application}}    │
                       │  use-case handlers, mappers,          │
                       │  ports (repository, UoW, vendor APIs) │
                       └──────────────────┬────────────────────┘
                                          │ implemented by
              ┌───────────────────────────┴─────────────────────────┐
              ▼                                                     ▼
   ┌─────────────────────────────────────┐        ┌──────────────────────────────┐
   │ Persistence infrastructure          │        │ Infrastructure.External.*    │
   │ (ORM, DbContext,                    │        │ one project per vendor       │
   │ repositories, unit of work)         │        │ + a Shared plumbing project  │
   └──────────────────┬──────────────────┘        └──────────────────────────────┘
                      ▼
   ┌─────────────────────────────────────┐
   │ {{solution.projects.domain}}        │
   │ entities, value objects, enums —    │
   │ depends on nothing                  │
   └─────────────────────────────────────┘
```

| Role (`solution.projects.*`) | Owns | Never owns |
|---|---|---|
| `domain` | Aggregates, entities, value objects, smart enums, domain events, invariants | Persistence attributes, DI, HTTP, any package with infrastructure concerns |
| `application` | Use-case handlers (queries and commands), mappers, ports: repository, unit of work, external-service interfaces | ORM types, HTTP clients, vendor SDKs |
| `api` | Endpoint registration, route handlers, auth policies, host wiring (DI composition root) | Business logic, ORM calls, mapping |
| `infrastructure_persistence` | ORM configuration, the DbContext (`{{stack.type_names.db_context}}`), repository and unit-of-work implementations | Business rules |
| `infrastructure_http_clients` | Typed HTTP client interfaces the client tier uses to reach the API | Anything server-side |
| `ui` / `ui_host` | Pages, components, client state | Domain or Application types |
| External integrations | One project per third-party system, plus a Shared project for cross-vendor plumbing | Application contracts (those live in `application`) |

### Cross-cutting seams

Two kinds of project legitimately carry data across layers:

- **Shared contracts** — DTOs and view models used by API responses, Application inputs and outputs, and the client tier. Anemic by design: no behaviour, no persistence concerns. Whether this is a separate project or a folder is a project decision recorded in the overlay `solution-structure.md`.
- **Typed HTTP clients** (`{{solution.projects.infrastructure_http_clients}}`) — the only way the client tier reaches the API. The active module for `{{stack.http_client}}` defines their shape.

Do not invent new seams. If data needs to cross a boundary, it travels through one of these two.

## How It Works

The canonical request path, from a client action to the database and back:

1. The client tier calls a method on a typed HTTP client (for example `IOrdersApiClient.GetOrderByIdAsync`). Interfaces live under `{{solution.paths.api_clients}}`.
2. The HTTP call hits a route in `{{solution.paths.endpoints}}`, implemented by a route handler in `{{solution.paths.route_handlers}}`.
3. The route handler does **three things only**: bind the input, dispatch a query or command, and translate the result to an HTTP response. The active API module (`{{stack.api}}`) defines the exact shape.
4. The Application handler (under `{{solution.paths.application_features}}`) orchestrates reads and writes through `{{stack.type_names.repository}}`, `{{stack.type_names.read_repository}}` and `{{stack.type_names.unit_of_work}}`, calls external systems through Application-layer interfaces, and returns `{{stack.type_names.result_type}}`. The active CQRS module (`{{stack.cqrs}}`) defines handler and dispatcher shapes.
5. Persistence is implemented in `{{solution.projects.infrastructure_persistence}}` ([[persistence]]); external systems in their own vendor projects ([[external-integrations]]).
6. The result travels back as a DTO built by a hand-written mapper ([[mapping]]) and is turned into an HTTP response at the API edge.

### Where each concern is decided

| Concern | Decided in | Not in |
|---|---|---|
| Business invariant | Domain aggregate method | Handler, route handler, component |
| Use-case orchestration | Application handler | Route handler, component |
| Authorization | API policy + data filter; client tier mirrors it for UX only ([[authorization-layers]]) | Domain |
| HTTP status mapping | API edge (one shared result-to-HTTP translator) | Application handler |
| Query shape and projection | Application handler via repository projection | Route handler, component |
| Transaction boundary | One `SaveChangesAsync` on the unit of work per command | Repository methods |

## Examples

A neutral end-to-end read (`Acme` stands for `{{solution.root_namespace}}`):

```
Acme.UI/Features/Orders/Pages/OrderDetails.razor.cs
   └─▶ injects IOrdersApiClient                      (Acme.Infrastructure.HttpClients)
         └─▶ GET /v1/orders/{id}
               └─▶ Acme.Api/Endpoints/Orders/Handlers/GetOrderByIdRouteHandler.cs
                     └─▶ dispatch GetOrderByIdQuery
                           └─▶ Acme.Application/Orders/Queries/GetOrderByIdQuery.cs handler
                                 └─▶ IReadOnlyRepository<Order>.SingleOrDefaultAsync(where, select)
                                       └─▶ implemented in Acme.Infrastructure.Persistence
```

Full file-level worked examples (query handler, command handler, route handler, typed client method, page) belong in the overlay `{{kb.project_dir}}/06_EXAMPLES/code-examples.md`, using real code from the repository. Each active module carries short canonical shapes in its `## Shapes` section.

## Trade-offs and Decisions

- **One DbContext unless the overlay says otherwise.** A single context gives one transaction boundary and no cross-context coordination. Splitting into bounded-context contexts is a project decision; if the project made it, the overlay says so. Never infer a split from memory or an old PR — verify in code.
- **Thin API edge.** Route handlers that only bind, dispatch and translate are trivially reviewable and testable; logic in the edge gets duplicated across endpoints and escapes unit tests.
- **Ports in Application, adapters in Infrastructure.** The Application layer declares what it needs; Infrastructure provides it. This keeps handlers testable with substitutes and stops vendor or ORM upgrades from rippling inward.
- **Hand-written mapping by default.** Compile-time safety, no reflection, mapping bugs visible in review. See [[mapping]] and the module for `{{stack.mapping}}`.
- **Library choices live in modules.** Which CQRS library, API style, ORM or UI stack is used is a `stack.*` decision; this file only fixes the layering, so it survives a library swap.

## Related Files

- [[layer-boundaries]]
- [[persistence]]
- [[mapping]]
- [[external-integrations]]
- [[authorization-layers]]
- [[caching]]
- [[background-jobs]]
