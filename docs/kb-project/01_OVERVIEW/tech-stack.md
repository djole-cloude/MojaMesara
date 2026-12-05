---
title: "Tech Stack"
category: "overview/tech-stack"
tags: [tech-stack, libraries, frameworks, packages]
summary: "TEMPLATE: the runtime, libraries and tools the project runs on beyond the stack modules, the ones it deliberately does not use, and why."
---

# Tech Stack

> Delete this banner. Most of the stack is already declared in `project.yaml → stack` and each value activates a core module that holds its rules. **Do not repeat module content here.** This file records only what the YAML cannot: versions that matter, libraries outside the module areas, deliberate refusals with their reason, and pins.

## Purpose

<!-- FILL: One sentence: the runtime ({{solution.dotnet_version}}, LangVersion {{solution.lang_version}}), the hosting model, and where to look for package versions (`{{solution.paths.central_packages}}`). -->

## Core Concepts

### Declared stack (from project.yaml)

<!-- FILL: Keep this table in sync with `stack:`; it is a reading aid, project.yaml is the authority. -->

| Area | Choice | Module |
|---|---|---|
| CQRS | `{{stack.cqrs}}` | `modules/cqrs/` |
| API | `{{stack.api}}` | `modules/api/` |
| ORM | `{{stack.orm}}` | `modules/orm/` |
| Databases | `{{stack.databases}}` | — |
| UI | `{{stack.ui}}` | `modules/ui/` |
| UI components | `{{stack.ui_components}}` | `modules/ui-components/` |
| HTTP client | `{{stack.http_client}}` | `modules/http-client/` |
| Messaging | `{{stack.messaging}}` | `modules/messaging/` |
| Realtime | `{{stack.realtime}}` | `modules/realtime/` |
| Mapping | `{{stack.mapping}}` | `modules/mapping/` |
| Tests | `{{stack.tests}}`, UI: `{{stack.ui_tests}}` | `modules/tests/` |

### Other libraries in use

<!-- FILL: Libraries outside the module areas: logging, validation, PDF, scheduling, auth, observability, resilience. One row each, with what it is used for and where it is wired. -->

| Library | Used for | Wired in |
|---|---|---|
| | | |

### Deliberately not used

The forbidden packages are listed in `stack.forbidden_packages` (`{{stack.forbidden_packages}}`); the pre-commit hook and the Architecture suite reject them.

<!-- FILL: The reason for each refusal, one row each. A refusal without a reason gets reverted. -->

| Package | Reason | Use instead |
|---|---|---|
| | | |

## How It Works

### Version pins

<!-- FILL: Packages held below their latest version, with the reason and the condition to lift the pin. The workflow for adding or bumping a package is in core [[nuget-central-packages]]. -->

| Package | Pinned at | Reason | Lift when |
|---|---|---|---|
| | | | |

### Tooling

<!-- FILL: SDK, IDE requirements, analyzers, formatters, private feeds (where the credentials come from, never the credentials), container tooling, CI platform. -->

## Trade-offs and Decisions

<!-- FILL: The big stack decisions with their reasons; link ADRs. -->

## Related Files

- [[system-architecture]]
- [[nuget-central-packages]]
- [[dotnet-ecosystem]]
