---
title: "CLAUDE.md — Project Tail"
category: "index/claude-tail"
tags: [claude, instructions, overlay]
summary: "Project-only additions to the generic CLAUDE.md: short, binding instructions that do not fit project.yaml, invariants or any KB file; read right after CLAUDE.md."
---

# CLAUDE.md — Project Tail

> Delete this banner. The root `CLAUDE.md` is identical in every project and is never edited. This file (`{{kb.claude_tail}}`) is where the few project-only instructions go that are not a fact (→ `project.yaml`), not a binding rule about code (→ `invariants:` + `05_INVARIANTS/`), and not knowledge (→ the overlay). Most projects need fewer than 20 lines here. If the file is empty, delete it and set `kb.claude_tail` to an empty value.

## Purpose

<!-- FILL: One sentence: what this tail adds for {{project.name}}. -->

## Core Concepts

Before adding a line here, check where it really belongs:

| The instruction is ... | It belongs in |
|---|---|
| A fact (name, path, branch, command, library, owner) | `project.yaml` |
| A rule every change must obey, with a reason and a scope | `project.yaml → invariants` + a doc in `05_INVARIANTS/` |
| A deliberate deviation from a core rule | `project.yaml → overrides` + the overlay file that holds the project rule |
| A trap ("fails because ...") | `04_STANDARDS/gotchas.md` |
| How a feature or subsystem works | `03_FEATURES/` or `02_ARCHITECTURE/` |
| A path-triggered rule (applies when a file pattern is touched) | `.claude/rules/*.md` |
| A session-level behaviour that fits none of the above | **this file** |

## How It Works

The agent reads this file directly after `CLAUDE.md` and before the indexes. It has the same weight as `CLAUDE.md`. Keep each line an instruction, not an explanation; link to the KB file that explains it.

### Project instructions

<!-- FILL: Short, imperative bullets. Typical content:
- who to escalate to for a given area (by role, never a personal name);
- environment facts an agent must respect in every session ("the test database is shared with QA: never truncate it");
- temporary freezes ("until <milestone>, no schema changes without architect approval") with the condition that ends them;
- links to a legacy repository the agent may read but never change.
Delete examples that do not apply. -->

- TEMPLATE

### Temporary rules

<!-- FILL: Rules with an end condition. Each line states the condition that removes it. Review them at every release; a temporary rule without an end condition is an invariant in disguise. -->

| Rule | Ends when |
|---|---|
| | |

## Trade-offs and Decisions

- The tail exists so that `CLAUDE.md` can stay identical across projects and be re-synced from the template without merge conflicts.
- Anything longer than a bullet belongs in the KB, where it is routed, linked and checked.

## Related Files

- [[what-is]]
- [[documentation-standards]]
