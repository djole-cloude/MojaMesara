---
title: "Roadmap"
category: "reports/roadmap"
tags: [reports, roadmap, plans, priorities, milestones]
summary: "TEMPLATE: the single driver of priorities — dated milestones broken into goals with owner, target, a checkable 'done when' and evidence sources, plus open decisions and the index of detailed plans."
---

# Roadmap

## Purpose

This is the **single driver of priorities** for {{project.name}}. Every goal has an id, an owner, a target date, a "done when" that can be checked, and the documents or signals that count as evidence. Humans use it to decide what to work on; a routine may grade it against the code and CI.

Rules for this file: change it by PR to `{{git.integration_branch}}`; keep goal ids stable (retire a goal by setting its state to Dropped, never by renumbering); keep "done when" verifiable; keep detailed plans elsewhere in `docs/` and only point to them from here (see Active plans).

<!-- FILL: Keep the two paragraphs. Then the current headline: the milestones in order, as a table. -->

| Date | Milestone |
|---|---|
| | |

## Core Concepts

### Status vocabulary

| State | Meaning |
|---|---|
| Done | "Done when" verified with evidence (link) |
| On track | Remaining work fits the time left at the current merge rate |
| At risk | Work remains and the evidence shows no progress for several days, or an open decision blocks it |
| Blocked | Cannot progress without a named decision, access or dependency |
| Dropped | Explicitly removed from the horizon (keep the row, say why) |

### Evidence sources

<!-- FILL: What counts as evidence: code and history on `{{git.integration_branch}}`, merged PRs, the issue board (name it), CI suites (name them), analysis documents (paths). Say which sources are snapshots that may be stale. -->

## How It Works

### Track A — TEMPLATE track name

<!-- FILL: One section per track (a release, a migration, quality, infrastructure, compliance). Goal ids are the track letter plus a number. "Done when" must be checkable by someone who did not do the work. -->

| Id | Goal | Owner | Target | Done when | Evidence | State |
|---|---|---|---|---|---|---|
| A1 | | role | YYYY-MM-DD | | | |

### Weekly checkpoints

<!-- FILL: Optional. One row per week until the next milestone: what must be true at the end of that week. Compare with reality every week and adjust targets explicitly. -->

| Week ending | Must be true |
|---|---|
| | |

### Open decisions

| Id | Decision | Owner | Needed by | Blocks |
|---|---|---|---|---|
| D1 | | {{project.owners.release_owner}} | | |

### Active plans (index)

<!-- FILL: Links to the detailed planning documents, one line each with their status. Never paste a plan body here. -->

### Working with this file

- **Agents:** read this file first when a task mentions priorities, a plan or a migration; open a linked plan only when the task targets that area.
- **Humans:** when a goal is reached, set its state to Done with the evidence link in the same PR. A new initiative gets a goal row (next free id in its track) or an Active-plans row.
- **Weekly:** compare the checkpoint row with reality and adjust targets explicitly; silent slippage is what this file exists to prevent.

## Trade-offs and Decisions

- Dated milestones instead of a list of themes: every row must answer "does this help reach the next milestone".
- Quality and infrastructure are graded tracks with dates like features, because a red suite or an open security gap blocks a release as surely as a missing screen.
- Planning documents stay outside the knowledge base; they are point-in-time artefacts, while this file is the durable contract.

<!-- FILL: Project-specific decisions about how the roadmap is run. -->

## Related Files

- [[what-is]]
- [[release-process]]
