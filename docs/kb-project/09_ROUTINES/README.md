---
title: "Project Routines"
category: "routines/index"
tags: [routines, scheduled-agents, overlay]
summary: "TEMPLATE: the index of this project's scheduled agent routines — one contract file per entry in project.yaml routines, written from the core routine template — and how they are called."
---

# Project Routines

> Delete this banner. A routine is a scheduled or on-call agent with a written contract: trigger, inputs, allowed actions, outputs, memory branch, cost tier. The contract shape and the rules every routine follows are in core [[routine]] and the core routines README (this file shares its basename and therefore extends it). Core also ships example contracts (CI triage, CI watchman, KB audit) that a project may adopt as they are.

## Purpose

<!-- FILL: One sentence: which routines this project runs and why. If it runs none, delete this folder and keep `routines: []` in project.yaml. -->

## Core Concepts

| Part | Where |
|---|---|
| Registration | `project.yaml → routines[]`: `id` (A000001 …), `short` (A1 …), `name`, `doc` |
| Contract | `{{kb.project_dir}}/09_ROUTINES/<id>.md`, from core `_templates/routine.md` |
| Adopted core example | `doc` may point at a core example contract instead of a project copy, as long as it is used unchanged |

## How It Works

- When a human calls a routine by id or short name, the agent loads **only** that routine's `doc` and acts by it. Routine contracts are never loaded otherwise; they would waste context.
- Ids are stable and never reused; a retired routine keeps its row with the state Retired.
- A routine never gets more rights than an interactive agent: the git rules in project.yaml (`git.agents_may_*`) and the hooks apply.

### Index

<!-- FILL: One row per entry in project.yaml → routines, in id order. -->

| Id | Short | Name | Trigger | Model tier | State |
|---|---|---|---|---|---|
| | | | | | |

## Trade-offs and Decisions

<!-- FILL: Why these routines exist and what they replaced (manual checks, a person's morning routine). Note the cost tier per routine and the budget, if one exists. -->

- Contracts are files in the repo, not prompts in a scheduler, so they are reviewed, versioned and checked like code.

## Related Files

- [[routine]]
- [[agentic-workflow]]
- [[roadmap]]
