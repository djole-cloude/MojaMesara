---
title: "TEMPLATE — Feature Name"
category: "features/TEMPLATE-feature-slug"
tags: [feature, TEMPLATE]
summary: "One specific sentence: what the feature does for which user, and the one rule an agent is most likely to get wrong."
---

# TEMPLATE — Feature Name

> Delete this banner. A feature doc lives in `{{kb.project_dir}}/03_FEATURES/` and is a **map, not a manual**: it tells the reader where the moving parts live and which business rules are not obvious from the code. Conventions belong in the standards, code shapes in the active modules and in `code-examples.md`. A stub with only the locations table filled in is already useful; add depth as the feature evolves.

## Purpose

<!-- FILL: One paragraph. What the feature is for, who uses it, and where it sits in the main business flow (link to what-is.md). Name the features it hands work to or receives work from. -->

## Core Concepts

<!-- FILL: A "Concept → Reality in code" table. Map each domain concept to the exact type, command, query or table, with its path. Include **negative facts** (a type, folder or endpoint that does NOT exist) where they prevent a wrong guess, e.g. "There is no `WorkOrderHistory` type; history is the `WorkOrderEvent` ledger". -->

| Concept | Reality in code |
|---|---|
| **TEMPLATE concept** | `{{solution.projects.domain}}/...` (aggregate root / entity / value object) |
| **TEMPLATE rule holder** | `{{solution.projects.application}}/{Feature}/...` |

## How It Works

### Where the code lives

<!-- FILL: One row per layer that exists for this feature. The paths follow `solution.paths.*` in project.yaml; write the real values here. Drop rows for layers the stack does not have (no UI module, no http_client module). -->

| Layer | Location |
|---|---|
| Domain | `{{solution.projects.domain}}/...` |
| Application | `{{solution.paths.application_features}}` with the feature name filled in (commands, queries, handlers) |
| Handler registration | `{{solution.paths.handler_registration}}` |
| API | `{{solution.paths.endpoints}}`, route handlers in `{{solution.paths.route_handlers}}` |
| HTTP client | `{{solution.paths.api_clients}}` |
| UI | `{{solution.projects.ui}}/...` |
| Tests | `{{solution.projects.tests_unit}}/...`, integration, UI |

### Routes and pages

<!-- FILL: The API routes (verb, path, purpose) and, if there is a UI, the pages (route, page, purpose). A table per side. Keep it to what a reader needs to find the code. -->

| Verb | Route | Purpose |
|---|---|---|
| GET | `/TEMPLATE` | |

### Main flows

<!-- FILL: The two to five flows that matter, numbered, naming the types that carry each step. Example: "1. Planner creates the item (`Create{Subject}Command`) → 2. ... → 3. ...". -->

### Business rules that bite

<!-- FILL: Only rules that are not obvious from reading the code for 30 seconds. Each bullet: the rule, where it is enforced (type or test), and what breaks if it is ignored. State which project invariants (`project.yaml → invariants`) apply to this feature and link their docs. -->

- **TEMPLATE rule.** Enforced in `...`; covered by `...Tests`.

## Examples

<!-- FILL: Pointers to the best real files to copy from, one line each: "Create flow end to end: `Create{Subject}Command` handler and its tests". No code listings longer than about 30 lines. -->

## Trade-offs and Decisions

<!-- FILL: Why the feature has this shape. External dependencies and why they are wrapped the way they are. Decisions that look odd but are deliberate. Link an ADR when one exists. -->

### Not verified

<!-- FILL: An explicit list of claims in this file that nobody has confirmed against the code yet. Honest uncertainty beats confident rot (core Rule 12). For integration-heavy features, a wired / not-wired matrix per step is the gold standard. Delete the subsection when the list is empty. -->

- `_UNVERIFIED_`: TEMPLATE claim.

## Related Files

<!-- FILL: The feature README, the invariant docs that apply, neighbouring features, the glossary. -->

- [[feature-implementation]]
- [[domain-conventions]]
