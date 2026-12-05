---
title: "Gotchas — Project"
category: "standards/gotchas"
tags: [standards, gotchas, overlay]
summary: "TEMPLATE: project-specific traps that cost real hours, grouped by area, each with symptom, cause and rule; extends the core gotchas file."
---

# Gotchas — Project

> Delete this banner. This file has the same basename as core `03_STANDARDS/gotchas.md`, so it **extends** it: agents load both. Add only traps specific to this project (its schema, legacy data, hosting, integrations, local conventions). A trap that is true for any .NET project belongs in the core file (via a template change); a trap of one library belongs in its module. Entry format: core `_templates/gotcha-entry.md`.

## Purpose

Durable lessons that are not derivable from the code and that have each burned at least one session. Read this page, together with the core gotchas, the first time something fails for no visible reason. Each row states the symptom you will see, the cause, and the rule that avoids it. When you discover a new one, add it here rather than in a personal note.

<!-- FILL: Keep the paragraph. Delete the area sections below that stay empty; add areas the project needs. Use the exact error text in the Symptom column so a search finds it. -->

## How It Works

### Build and tooling

<!-- FILL: Private feeds and credential placeholders, generated files, encoding traps in resource files, CI-only failures, worktree or checkout quirks. -->

| Symptom | Cause | Rule |
|---|---|---|
| | | |

### Persistence and schema

<!-- FILL: Database-provider differences (collation, date-time kinds, case sensitivity), shadow properties, concurrency tokens, migrations, data shared with other systems. Link the invariant doc when a row is the symptom of breaking an invariant. -->

| Symptom | Cause | Rule |
|---|---|---|
| | | |

### Legacy data and integrations

<!-- FILL: Records written by a legacy system or a vendor that break assumptions; webhook and token quirks; rate limits; test versus production endpoints. -->

| Symptom | Cause | Rule |
|---|---|---|
| | | |

### UI

<!-- FILL: Component-library quirks specific to this project's usage, layout traps, state and refresh problems, browser-cache traps after deploys. -->

| Symptom | Cause | Rule |
|---|---|---|
| | | |

### Auth and realtime

| Symptom | Cause | Rule |
|---|---|---|
| | | |

### Tests

<!-- FILL: Test filters that skip tests, shared fixtures, time-dependent tests, database-backed tests that need local setup. -->

| Symptom | Cause | Rule |
|---|---|---|
| | | |

### Hosting and deployment

| Symptom | Cause | Rule |
|---|---|---|
| | | |

## Trade-offs and Decisions

- Tables over prose: gotchas are read under stress, and a row is searchable.
- A gotcha that keeps recurring should become an automated check (analyzer, architecture test, or a `conventions.forbidden_patterns` entry); the row then names the check.

## Related Files

- [[gotchas]]
- [[gotcha-entry]]
- [[configuration]]
