---
title: "Solution Structure"
category: "overview/structure"
tags: [architecture, solution, projects, layout]
summary: "Authoritative project tree of src/MojaMesara.slnx: what each of the thirteen projects is for, the root build files, the feature-folder mirroring rule, and the commands that regenerate this file when it drifts."
---

# Solution Structure

## Purpose

The fixed map of `{{solution.file}}`. **Never invent new top-level projects. Never rename folders.** If a new project seems genuinely needed, escalate to {{project.owners.architect}}; do not add one silently. If a listing below disagrees with the working tree, the tree wins: rerun the commands in *Regenerating this file* and fix the doc.

## Core Concepts

### Projects

Allowed project references per project are enforced by `ProjectReferenceTests` in `{{solution.projects.tests_architecture}}`, which reads the `.csproj` files; a new project fails that suite until it gets a row there.

**Core layers**

```
MojaMesara.Domain                      Aggregates, entities, value objects. References nothing.
MojaMesara.Contracts                   DTOs shared by the API and the UI. References nothing.
MojaMesara.Application                 Conduit handlers, repository and unit-of-work abstractions, mappers.
                                       References Domain and Contracts.
MojaMesara.Infrastructure.Persistence  MojaMesaraDbContext (EF Core, PostgreSQL), entity configurations,
                                       repository implementations, query classes. References Application
                                       and Domain.
```

**Hosts**

```
MojaMesara.Api                         Minimal API host: endpoints, cookie authentication, Problem Details,
                                       OpenAPI, /health; also serves the WebAssembly client (same origin).
                                       References Application, Contracts, Persistence for DI wiring only,
                                       and UI.Host for static hosting only (overrides: in project.yaml).
MojaMesara.DbMigrator                  Console app that owns the EF migrations and applies them.
                                       The only place migrations run; references Persistence.
MojaMesara.UI                          Razor class library: router (App.razor), layout, feature pages.
MojaMesara.UI.Host                     Blazor WebAssembly host: Program.cs, wwwroot, root components.
```

**Infrastructure and integrations**

```
MojaMesara.Infrastructure.HttpClients  Refit interfaces the UI uses to call the API. References Contracts.
```

**Tests**

```
MojaMesara.Tests.Unit                  Handler and Application tests (xUnit v3, NSubstitute, AwesomeAssertions).
MojaMesara.Tests.Architecture          Layer rules: project references, forbidden packages, type dependencies.
MojaMesara.Tests.Integration           API tests through WebApplicationFactory; database tests use Testcontainers.
MojaMesara.Tests.Blazor                bUnit component tests for MojaMesara.UI.
```

**Root files**

| File | Role |
|---|---|
| `global.json` (repo root) | Pins the .NET 10 SDK and switches `dotnet test` to Microsoft.Testing.Platform |
| `.editorconfig` (repo root) | Code style authority; braces and file-scoped namespaces are errors |
| `{{solution.paths.build_props}}` | `net10.0`, nullable, `TreatWarningsAsErrors`, `latest-recommended` analyzers, `EnforceCodeStyleInBuild`; test projects get `OutputType Exe` and `using Xunit` |
| `{{solution.paths.central_packages}}` | Every package version, with transitive pinning |

## How It Works — Feature Folder Mirroring

These locations are kept in lock-step when a feature is added or changed:

```
{{solution.paths.application_features}}{Commands|Queries}/{Verb}{Subject}{Command|Query}.cs
{{solution.paths.handler_registration}}
{{solution.paths.endpoints}}
{{solution.paths.route_handlers}}
{{solution.paths.api_clients}}I{Name}ApiClient.cs
MojaMesara.Tests.Unit/{Feature}/{Verb}{Subject}{Command|Query}HandlerTests.cs
MojaMesara.UI/Features/{Area}/Pages/ and Components/
```

UI areas follow what the user sees (for example a shop page shows products), so they do not have to match Application features one to one.

### Feature folders (Application)

Three (3): `Shops` (`Commands/`, `Queries/`; see [[shop-profile]]), `Products` (`Commands/`, `Queries/`, plus `OwnerShopLookup`, which `Orders` reuses; see [[product-catalog]]) and `Orders` (`Commands/`, `Queries/`; see [[orders]]). Account work is an auth-transport exception and lives behind `IAccountService` (Application `Abstractions/`), not in a feature folder. A customer profile is the next expected area (see [[what-is]]).

Shared Application folders: `Abstractions/` (ports: `ICurrentUser`, `IAccountService`, `IShopOrderCustomerReader`, the repositories and the unit of work, see the project [[persistence]] overlay), `Mappers/`, `Extensions/`.

### Domain areas

Three (3): `Aggregates/Shops/`, `Aggregates/Products/`, `Aggregates/Orders/`. `Common/` holds the base class `AggregateRoot<TId>` and `BusinessTimeZone` (Europe/Belgrade).

### API endpoint groups

Four (4): `Account` (`/v1/account`, see [[authentication]]), `Shops` (`/v1/shops`), `Products` (`/v1/shops/{shopId}/products`, `/v1/products/{productId}` and `/v1/shops/mine/products`) and `Orders` (`/v1/orders/mine` and `/v1/shops/mine/orders`); the last two are mapped with full patterns because they span two path roots.

### UI areas

Five (5): `Account`, `Home`, `Orders`, `Products`, `Shops`. The shop page (`Shops`) embeds the `Products` component `ShopProducts`, which holds the basket controls of `Orders`.

### HTTP client areas

Four (4): `Account`, `Orders`, `Products`, `Shops`. Every request and response type is also listed in `ApiJsonContext`.

## Regenerating this file

```bash
dotnet sln {{solution.file}} list
ls -d {{solution.src_root}}/{{solution.projects.application}}/*/
ls -d {{solution.src_root}}/{{solution.projects.api}}/Endpoints/*/
ls -d {{solution.src_root}}/{{solution.projects.ui}}/Features/*/
ls -d {{solution.src_root}}/{{solution.projects.infrastructure_http_clients}}/ApiClients/*/
```

## Trade-offs and Decisions

- **Separate DbMigrator project.** The EF Core module forbids running migrations at API startup; a dedicated migrator owns the migrations (`{{solution.paths.migrations}}`) and is the only process that applies them.
- **UI split into a library and a host.** Pages and components live in `MojaMesara.UI` so bUnit tests reference a plain Razor library; `MojaMesara.UI.Host` only boots WebAssembly.
- **Architecture rules read project files.** The compiler drops unused references from assembly metadata, so assembly-based checks pass vacuously on empty layers. The project-file tests catch a wrong reference the moment it is added.

## Related Files

- [[layer-boundaries]]
- [[system-architecture]]
- [[feature-implementation]]
- [[conventions]]
- [[build-and-run]]
