---
title: "System Architecture"
category: "overview/architecture"
tags: [architecture, overview, deployment-units, diagram]
summary: "TEMPLATE: one specific sentence on how the project's deployable units, data stores and external systems fit together, and which architecture style it follows."
---

# System Architecture

> Delete this banner. The generic layering rules live in core [[clean-architecture]] and [[layer-boundaries]]; do not repeat them. This file is the **project picture**: which deployable units exist, how they talk, where data lives, and where this project deviates from the generic shape (`solution.architecture` = `{{solution.architecture}}`).

## Purpose

<!-- FILL: One paragraph: the architecture style in one sentence, the number of deployable units, and the one or two facts that most often surprise newcomers (e.g. "two installations of the same product", "the UI talks to the API only through typed clients", "a legacy system writes to the same database"). -->

## Core Concepts

### Deployable units

<!-- FILL: One row per thing that runs: API hosts, UI hosts, workers, migrators, scheduled jobs. -->

| Unit | Project | Runs as | Talks to |
|---|---|---|---|
| API | `{{solution.projects.api}}` | | |
| UI | `{{solution.projects.ui_host}}` | | API |

### Data stores

<!-- FILL: Databases (`stack.databases`), caches, blob storage, queues. Who owns each, who else reads or writes it. -->

| Store | Technology | Owner | Other readers / writers |
|---|---|---|---|
| | | | |

### External systems

<!-- FILL: One line per external system with direction (in / out / both) and protocol. Details belong in 02_ARCHITECTURE. -->

## How It Works

### Diagram

<!-- FILL: An ASCII diagram of units, stores and external systems, with arrows for the main calls. Keep it under 30 lines. -->

```
┌──────────┐   HTTPS    ┌──────────┐   SQL   ┌──────────┐
│    UI    │ ─────────▶ │   API    │ ──────▶ │    DB    │
└──────────┘            └──────────┘         └──────────┘
```

### Request path

<!-- FILL: The path of a typical write, layer by layer, naming the project at each step: UI page → HTTP client → endpoint → handler → repository → database, plus any post-commit side effects (messages, realtime notifications, integration sync). The active modules define each step's shape; link them instead of describing it. -->

1. TEMPLATE

### Cross-cutting concerns

<!-- FILL: Where authentication, authorization, logging, caching, background jobs and time handling are wired. One line each with the project and the type. Link the core file for the pattern. -->

| Concern | Where | Pattern |
|---|---|---|
| Authorization | | [[authorization-layers]] |
| Background jobs | | [[background-jobs]] |
| Caching | | [[caching]] |

## Trade-offs and Decisions

<!-- FILL: Deviations from the generic architecture and why. Each deviation from a core rule is also an entry in `project.yaml → overrides:`. Link ADRs. -->

## Related Files

- [[clean-architecture]]
- [[layer-boundaries]]
- [[solution-structure]]
- [[tech-stack]]
