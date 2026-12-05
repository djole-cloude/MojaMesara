---
title: ".NET Ecosystem - Opinionated Library Guide"
category: "code-review"
tags: [code-review, dotnet, libraries, dependencies, stack]
summary: "Maps every library concern to the value chosen in project.yaml (stack.*) and its module, gives generic reasoning on the common alternatives, and sets the bar for adding any new NuGet dependency."
---

# .NET Ecosystem - Opinionated Library Guide

> **Project context.** Rules here are generic. Active stack modules (`project.yaml → stack`), project invariants and `overrides:` take precedence.

## Purpose

Where the .NET community has many options, a project should have exactly one per concern. This file shows the choice this project made (read from `stack.*` in `project.yaml`), points to the module that holds its rules, and explains the trade-offs of the alternatives so a reviewer can reject a PR that quietly introduces a second library for the same job.

## Core Concepts

### The chosen stack

A module is active when its `stack.*` value is not `none`; its `## Hard rules` bind every change. Module files live at `kb-core/modules/<area>/<value>.md`.

| Concern | Chosen in this project | Module |
|---|---|---|
| CQRS / mediator | `{{stack.cqrs}}` | `modules/cqrs/{{stack.cqrs}}.md` (e.g. [[foreach-conduit]]) |
| Result type for business failures | `{{stack.type_names.result_type}}` | defined by the CQRS module; see [[error-handling]] |
| Web API style | `{{stack.api}}` | `modules/api/{{stack.api}}.md` (e.g. [[minimal-apis]]) |
| ORM / data access | `{{stack.orm}}` | `modules/orm/{{stack.orm}}.md` (e.g. [[efcore]]) |
| Databases | `{{stack.databases}}` | covered by the ORM module and the overlay |
| Persistence seam | `{{stack.type_names.repository}}`, `{{stack.type_names.read_repository}}`, `{{stack.type_names.unit_of_work}}` over `{{stack.type_names.db_context}}` | [[persistence]] |
| UI framework | `{{stack.ui}}` | `modules/ui/{{stack.ui}}.md` (e.g. [[blazor-wasm]]) |
| UI component library | `{{stack.ui_components}}` | `modules/ui-components/{{stack.ui_components}}.md` (e.g. [[telerik-blazor]]) |
| Typed HTTP client (UI → API) | `{{stack.http_client}}` | `modules/http-client/{{stack.http_client}}.md` (e.g. [[refit]]) |
| Message broker | `{{stack.messaging}}` | `modules/messaging/{{stack.messaging}}.md` (e.g. [[rabbitmq]]) |
| Real-time push | `{{stack.realtime}}` | `modules/realtime/{{stack.realtime}}.md` (e.g. [[signalr]]) |
| Object mapping | `{{stack.mapping}}` | `modules/mapping/{{stack.mapping}}.md` (e.g. [[hand-written]]); see [[mapping]] |
| Unit test stack | `{{stack.tests}}` | `modules/tests/{{stack.tests}}.md` (e.g. [[xunit-nsubstitute-awesomeassertions]]) |
| UI / browser tests | `{{stack.ui_tests}}` | `modules/tests/<value>.md` (e.g. [[bunit]], [[playwright-blazor]]) |
| Forbidden packages | `{{stack.forbidden_packages}}` | rejected on sight in review |

The project-level picture (versions, hosting, why each choice was made) lives in the overlay [[tech-stack]].

### Concerns without a stack key

These have no module. The defaults below apply unless the overlay or `overrides:` says otherwise. Anything marked "escalate" needs an architect decision ({{project.owners.architect}}) before the first PR that uses it.

| Concern | Default | Why |
|---|---|---|
| Validation | Follow the CQRS module (in-handler or pipeline) | One place for business rules; see [[error-handling]] |
| Domain invariants | Guards in entity constructors/methods; throw only for programmer errors | Business violations travel as results |
| Authentication | JWT Bearer at the API | Stateless, works for SPA and service callers; see [[security-auth]] |
| IAM / SSO server | Escalate | Duende IdentityServer (commercial licence), Keycloak, Entra ID are product decisions |
| Retry / circuit breaker | Polly v8 via `Microsoft.Extensions.Http.Resilience` | Integrated in .NET; wire at the HTTP seam, not in handlers |
| Rate limiting | Built-in `Microsoft.AspNetCore.RateLimiting` | No extra dependency |
| Reverse proxy | Escalate (YARP when needed) | Infrastructure decision |
| Caching | Escalate; `HybridCache` / `IMemoryCache` first | A distributed cache adds an operational dependency; see [[caching]] |
| Background work | `BackgroundService` (built-in) | No dependency; see [[background-jobs]] |
| Scheduled / durable jobs | Escalate (Hangfire, Quartz, Wolverine) | Each brings storage and operational weight |
| Outbox / message bus framework | Escalate (MassTransit, Wolverine) | Only with a messaging module active |
| Structured logging | Serilog or built-in `ILogger` + OpenTelemetry | Pick one sink pipeline per project |
| Log server | Seq (dev), Loki/ELK + Grafana (prod) | Free or industry standard |
| Tracing + metrics | OpenTelemetry | Vendor-neutral |
| Trace viewer | Aspire Dashboard or Jaeger | Free, easy to run |
| API docs | `AddOpenApi()` (`Microsoft.AspNetCore.OpenApi`) | Built-in since .NET 9 |
| Client generation from OpenAPI | NSwag / Kiota, only when no typed-client module is active | Avoid two client styles |
| Server-sent events | Minimal API + `IAsyncEnumerable<T>` | Simpler than a hub for one-way streams |
| API / integration testing | `WebApplicationFactory` | Full pipeline in-process |
| Database testing | Testcontainers + Respawn | Real engine, fast reset; see [[testcontainers]] |
| Architecture enforcement | NetArchTest (or ArchUnitNET) in `{{solution.projects.tests_architecture}}` | Layer rules fail CI, not review |
| Test data | Project-internal builders | Readable, intention-revealing; see [[unit-tests]] |

## How It Works

### Notes on the alternatives

Use these when a PR proposes a different library or when a new project fills in `stack:`.

#### CQRS / mediator
- **MediatR** — the best-known mediator; pipeline behaviors for cross-cutting concerns. Since v13 it ships under a commercial licence for larger organisations, and its reflection-based dispatch hides the call graph.
- **ForEach.Conduit** — explicit query/command dispatchers with a built-in result type; handlers registered explicitly (see `conventions.handler_registration`). Rules: [[foreach-conduit]].
- **Source-generated mediators** (Mediator, Immediate.Handlers) — no runtime reflection, AOT-friendly; smaller ecosystems.
- **None** — call application services directly. Fine for small APIs; you lose a uniform place for cross-cutting behavior.

Whatever is chosen, two mediators in one solution is always a finding.

#### Web API style
- **Minimal APIs** — lightweight, fast, first-class in modern .NET; needs a folder convention to stay organised (see [[minimal-apis]] and `{{solution.paths.endpoints}}`).
- **Controllers** — rich conventions (filters, model binding, `[ApiController]`); heavier, and mixing them with Minimal APIs splits the conventions.
- **FastEndpoints** — endpoint-per-class with validation built in; an extra dependency that a disciplined Minimal-API file layout makes unnecessary.

#### ORM / data access
- **EF Core** — change tracking, migrations, LINQ translation; behind a repository seam it keeps ORM types out of Application. Rules: [[efcore]], [[ef-core-mastery]].
- **Dapper** — fastest for hand-written SQL, no change tracking, no migrations. As a second data-access path next to EF it splits transaction and mapping rules; escalate.
- **Marten / EventStoreDB** — document or event storage; a different persistence model, not a drop-in.

#### Mapping
- **Hand-written extension methods** — explicit, debuggable, refactor-safe, zero dependency. Cost: boilerplate. Rules: [[hand-written]], [[mapping]].
- **Mapperly** — source-generated, compile-time checked, no reflection; a good choice if boilerplate hurts.
- **AutoMapper** — convention-based runtime mapping; hides mistakes until runtime, makes "find references" useless and now has a commercial licence. Avoid in new code.

#### Tests
- **xUnit** is the default framework; NUnit and MSTest are fine but never mixed in one solution.
- **NSubstitute** over **Moq**: simpler syntax, and Moq's SponsorLink incident (it shipped telemetry in a minor version) made many teams drop it.
- **AwesomeAssertions** is the Apache-licensed fork of **FluentAssertions**, which moved to a commercial licence from v8. Same API, so migration is a namespace change.
- **AutoFixture** produces anonymous data quickly but makes tests harder to read; explicit builders state intent.
- Rules for the chosen stack: [[xunit-nsubstitute-awesomeassertions]]; UI tests: [[bunit]], [[playwright-blazor]].

#### UI, components, HTTP client
- **Blazor WebAssembly** vs **Blazor Server** vs a JS SPA is a product decision; a WASM client reaches the API only through the typed HTTP client, never by referencing Application or Domain ([[blazor-wasm]], [[layer-boundaries]]).
- Component suites (Telerik, MudBlazor, Radzen) differ in licence and grid capability; one suite per solution.
- **Refit** generates typed clients from interfaces; Kiota/NSwag generate from OpenAPI. One style per solution ([[refit]]).

### NuGet package evaluation

Before adding ANY new dependency, ask:
1. **Do I actually need this?** Can I solve it with 20 lines of code?
2. **Maintenance**: last commit < 6 months? Active issue responses?
3. **Adoption**: > 1M downloads? Used by Microsoft or major projects?
4. **License**: MIT/Apache/BSD? Any commercial restrictions or licence changes in recent major versions?
5. **Compatibility**: supports the target framework (`{{solution.dotnet_version}}`)? AOT/trimming friendly?
6. **Security**: any known CVEs? Trusted publisher on NuGet?
7. **Transitive deps**: how many dependencies does it bring in?
8. **Overlap**: does it duplicate a concern already covered by a `stack.*` choice? Then it is rejected.

A package listed in `{{stack.forbidden_packages}}` is never added, directly or transitively through a wrapper.

## Examples

### Central Package Management

All versions live in `{{solution.paths.central_packages}}`; `.csproj` files carry `PackageReference` without `Version`. Workflow: [[nuget-central-packages]].

```xml
<Project>
  <PropertyGroup>
    <ManagePackageVersionsCentrally>true</ManagePackageVersionsCentrally>
  </PropertyGroup>
  <ItemGroup>
    <!-- One entry per chosen stack library; versions illustrative -->
    <PackageVersion Include="Serilog.AspNetCore" Version="9.0.0" />
    <PackageVersion Include="Refit.HttpClientFactory" Version="8.0.0" />
    <PackageVersion Include="xunit.v3" Version="3.0.0" />
    <PackageVersion Include="NSubstitute" Version="5.3.0" />
    <PackageVersion Include="AwesomeAssertions" Version="9.0.0" />
    <!-- Forbidden packages are documented here as comments so nobody re-adds them -->
  </ItemGroup>
</Project>
```

## Trade-offs and Decisions

- **One library per concern** costs some flexibility but keeps conventions, review checklists and onboarding single-track.
- **Licence changes are a real risk**: MediatR, AutoMapper, FluentAssertions and Duende have all moved to commercial terms. Pin versions centrally and re-check licences on every major upgrade.
- **Escalate rather than add**: an unstandardised concern (caching, scheduling, outbox) gets an architect decision and a `stack`/overlay entry before the first use, so the second PR does not pick a different library.

## Related Files

- [[tech-stack]] — the project's own stack overview (overlay)
- [[nuget-central-packages]] — CPM workflow
- [[code-review]] — review checklist
- [[error-handling]], [[mapping]], [[persistence]], [[caching]], [[background-jobs]]
- [[security-auth]], [[testing]], [[testing-strategy]], [[testcontainers]]
- [[layer-boundaries]], [[conventions]]
