---
title: "Project Architecture Docs — How They Are Organised"
category: "architecture/index"
tags: [architecture, index, subsystems, overlay]
summary: "What goes in the overlay 02_ARCHITECTURE folder: one file per project-specific subsystem (auth specifics, messaging topology, integrations inventory, caching and job inventory, personal data, ADRs), never a copy of the core patterns."
---

# Project Architecture Docs — How They Are Organised

## Purpose

Core `02_ARCHITECTURE/` holds the **patterns** (clean architecture, layer boundaries, persistence, caching, background jobs, external integrations, authorization layers). This folder holds the **project specifics** those patterns leave open: which roles exist, which queues and exchanges, which vendors, which jobs, which caches, which personal data. One file per subsystem. If a file would only restate a core pattern, do not write it.

<!-- FILL: Delete rows below that do not apply and add rows for subsystems unique to the project. Create each file from core `_templates/component.md`. -->

## Core Concepts

### Typical files

| File | Holds | Core pattern it extends |
|---|---|---|
| `authentication.md` | Token flow, cookie or header choice, lifetimes, refresh, identity provider | [[authorization-layers]], [[security-auth]] |
| `roles-and-access.md` | The role and permission catalogue, which layer enforces what | [[authorization-layers]] |
| `messaging-topology.md` | Exchanges, queues, routing keys, consumers, retry and dead-letter policy | the messaging module |
| `integrations.md` | Vendor inventory: one row per external system, direction, project, credentials location | [[external-integrations]] |
| `jobs-and-caching.md` | Every hosted service and cache: schedule, gate or lease, invalidation | [[background-jobs]], [[caching]] |
| `personal-data-gdpr.md` | Personal-data inventory, gap register, mitigation plan | core `_templates/gdpr-register.md` |
| `decisions/adr-NNN-*.md` | Architecture decision records | core `_templates/adr.md` |

### Naming

- A file here must not share a basename with a core file unless it deliberately **extends** that core file; the agent then loads both. Example: an overlay `caching.md` extends core `caching.md`. Prefer that only when the project file is a direct supplement to the core file; otherwise pick a distinct name.
- Every other basename must be unique across core, modules and overlay; the checker enforces it.

## How It Works

1. When a task touches a subsystem, the project index routes the agent to the matching file here.
2. The file describes only what is true for this project, with type names and paths, and links the core pattern for the why.
3. Deviations from a core pattern are listed in `project.yaml → overrides:` with a link to the file here that holds the project rule.

### Status

<!-- FILL: List the subsystems that exist in the code but have no doc yet, so agents do not mistake "no doc" for "no subsystem". -->

| Subsystem | Code location | Doc |
|---|---|---|
| | | missing |

## Trade-offs and Decisions

- Patterns and inventories are split because they change at different speeds: the pattern is stable across projects, the inventory changes with every integration or job.
- A short file per subsystem beats one long architecture file: the index can route a task to exactly the part it needs.

## Related Files

- [[system-architecture]]
- [[clean-architecture]]
- [[external-integrations]]
