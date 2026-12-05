---
title: "Solution Structure"
category: "overview/structure"
tags: [architecture, solution, projects, layout]
summary: "TEMPLATE: authoritative project tree of the solution, what each project is for, the feature-folder mirroring rule, and the commands that regenerate this file when it drifts."
---

# Solution Structure

## Purpose

The fixed map of `{{solution.file}}`. **Never invent new top-level projects. Never rename folders.** If a new project seems genuinely needed, escalate to {{project.owners.architect}}; do not add one silently. If a listing below disagrees with the working tree, the tree wins: rerun the commands in *Regenerating this file* and fix the doc.

<!-- FILL: Keep the paragraph above. Write this file second, right after what-is.md. Do not add a "verified on <date>" stamp: it manufactures false confidence while the content rots. The regeneration commands replace it. -->

## Core Concepts

### Projects

<!-- FILL: Group the projects by role and give each one line. The role names match `solution.projects` in project.yaml; list every other project too (tools, migrators, extra hosts). Mark projects that exist on disk but are not in the solution as dormant. -->

**Core layers**

```
TEMPLATE.Domain                      Aggregates, entities, value objects. No external dependencies.
TEMPLATE.Application                 Handlers, repository and unit-of-work abstractions, mappers.
TEMPLATE.Infrastructure.Persistence  The database context and repository implementations.
```

**Hosts**

```
TEMPLATE.Api                         API host.
TEMPLATE.UI                          Shared UI components and pages.
TEMPLATE.UI.WebAssembly              UI host.
```

**Infrastructure and integrations**

```
TEMPLATE.Infrastructure.HttpClients  Typed HTTP clients the UI uses to call the API.
```

**Tests**

<!-- FILL: One line per test project with what it covers; the strategy itself is in core [[testing-strategy]]. -->

<!-- FILL: Files in the source root that matter: the solution file, `{{solution.paths.build_props}}` (analyzers, TreatWarningsAsErrors), `{{solution.paths.central_packages}}`, NuGet.Config, global.json if any. -->

## How It Works — Feature Folder Mirroring

These locations are kept in lock-step when a feature is added or changed. The patterns come from `solution.paths` in project.yaml; `{Feature}`, `{Verb}`, `{Subject}` and `{Area}` are literal tokens.

```
{{solution.paths.application_features}}{Commands|Queries}/{Verb}{Subject}{Command|Query}.cs
{{solution.paths.endpoints}}
{{solution.paths.route_handlers}}
{{solution.paths.handler_registration}}
{{solution.paths.api_clients}}I{Name}ApiClient.cs
```

<!-- FILL: Replace the placeholders above with the resolved project paths if that reads better, and add the unit-test mirror and the UI mirror. State whether UI areas mirror API features or business areas (they often differ). -->

### Feature folders (Application)

<!-- FILL: The current list, alphabetical, with the count. Add naming notes that trip agents up (renamed features, singular/plural pairs that both exist). -->

### UI areas

<!-- FILL: The current list with the count, if there is a UI. -->

### HTTP client areas

<!-- FILL: The current list with the count, if `stack.http_client` is not none. -->

## Regenerating this file

The listings rot as features land. Regenerate them from the source tree; never hand-edit from memory.

```bash
dotnet sln {{solution.file}} list
ls -d {{solution.src_root}}/{{solution.projects.application}}/*/
ls -d {{solution.src_root}}/{{solution.projects.api}}/Endpoints/*/
ls -d {{solution.src_root}}/{{solution.projects.ui}}/Features/*/
ls -d {{solution.src_root}}/{{solution.projects.infrastructure_http_clients}}/ApiClients/*/
```

<!-- FILL: Adjust the commands to the real folder layout and drop lines for layers the project does not have. -->

## Trade-offs and Decisions

<!-- FILL: Naming history that explains inconsistencies ("feature names are singular or plural by history, not by rule: match the neighbours"), why some projects exist separately, and which projects form their own bounded context. -->

## Related Files

- [[layer-boundaries]]
- [[system-architecture]]
- [[feature-implementation]]
- [[conventions]]
