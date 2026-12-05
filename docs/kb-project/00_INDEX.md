---
title: "Project Knowledge Base — Index"
category: "index"
tags: [index, routing, overlay]
summary: "Project task router: routing rows that add to the core index, loaded right after kb-core/00_INDEX.md; rows here extend or replace core rows for the same task."
---

# Project Knowledge Base — Index

<!-- FILL: Replace "Project" in the title with the product name ({{project.name}}). Keep this file short: it is a router, not a table of contents. -->

1. Read the core index first (`{{kb.core_dir}}/00_INDEX.md`), then this one. A row here **adds** files to the core row for the same task; it never removes core files.
2. A project file with the same basename as a core file extends it: load both (e.g. core `gotchas.md` + [gotchas](04_STANDARDS/gotchas.md)).
3. Invariants from `project.yaml → invariants` are always in force. Open an invariant doc when the task touches its `scope`.
4. A file is missing, stale or contradicted by code: **flag it**, do not work around it.

## Task routing

<!-- FILL: Keep the rows that apply, delete rows for areas the project does not have, and add one row per project-specific subsystem (02_ARCHITECTURE) and per runbook. Links are relative Markdown links in this file only; everywhere else use `[[slug]]` links. -->

| Task | Load (in addition to the core row) |
|---|---|
| Always | [what-is](01_OVERVIEW/what-is.md) once per session; the `rule` lines of `invariants:` |
| Feature end to end | [solution-structure](01_OVERVIEW/solution-structure.md), [code-examples](06_EXAMPLES/code-examples.md), the matching file in [03_FEATURES](03_FEATURES/README.md) |
| Architecture, layering | [system-architecture](01_OVERVIEW/system-architecture.md), [solution-structure](01_OVERVIEW/solution-structure.md) |
| Libraries, versions, "why not X" | [tech-stack](01_OVERVIEW/tech-stack.md) |
| Project subsystem (auth, messaging topology, integrations, ...) | the matching file in [02_ARCHITECTURE](02_ARCHITECTURE/README.md) |
| Domain term unclear | [terms](07_GLOSSARY/terms.md) |
| Touching a path in an invariant's `scope` | the invariant doc in [05_INVARIANTS](05_INVARIANTS/README.md) |
| UI, CSS, layout | [style-guide](04_STANDARDS/style-guide.md) |
| Build, run, local setup | [build-and-run](08_OPERATIONS/build-and-run.md), [configuration](08_OPERATIONS/configuration.md) |
| Production deploy, rollback | [deployment](08_OPERATIONS/deployment.md) |
| Production incident | [break-glass-runbook](08_OPERATIONS/break-glass-runbook.md) |
| Priorities, plans, "what next" | [roadmap](10_REPORTS/roadmap.md) |
| Scheduled routine | [09_ROUTINES](09_ROUTINES/README.md), then only the routine's own contract |
| Fails for no visible reason | [gotchas](04_STANDARDS/gotchas.md) (plus the core gotchas) |

## Project-only symptoms

<!-- FILL: Optional. A symptom table for operations-heavy projects ("Node not ready", "Queue backing up", "Certificate error") pointing at runbooks. Delete the section when there are none. -->

| Symptom | Load |
|---|---|
| | |

## Related Files

<!-- FILL: Nothing to add here normally. The full list of overlay files is generated into _meta/. -->

- [Core index](../kb-core/00_INDEX.md)
- [Project CLAUDE tail](CLAUDE.tail.md)
