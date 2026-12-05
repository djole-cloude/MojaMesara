---
title: "CLAUDE.md — Project Tail"
category: "index/claude-tail"
tags: [claude, instructions, overlay, git, merge]
summary: "Project-only additions to the generic CLAUDE.md for MojaMesara: agents may squash-merge a green pull request into dev, never into main."
---

# CLAUDE.md — Project Tail

## Purpose

Adds the one session-level rule {{project.name}} needs beyond the generic `CLAUDE.md`: who may merge into `{{git.integration_branch}}`. It overrides the "Humans merge" sentence of `CLAUDE.md` and step 5 of the core feature flow; the deviation is recorded under `overrides:` in `project.yaml`.

## Core Concepts

| Branch | Who merges | How |
|---|---|---|
| `{{git.integration_branch}}` | a human **or an agent** | pull request, **{{git.merge_into_integration}}**, only when every condition below holds |
| `{{git.production_branch}}` | a human only | release process; agents never merge, push or approve here |

## How It Works

### Project instructions

- An agent may merge its own pull request into `{{git.integration_branch}}` only when **all** of these hold:
  1. the pull request targets `{{git.integration_branch}}`, never `{{git.production_branch}}`;
  2. every `pr_gate.steps` entry ran on the final commit and passed, **including** the database-backed integration tests (no step skipped, no test excluded or weakened);
  3. the pull request body carries the counts under `{{pr_gate.pr_body_section}}`;
  4. the branch is up to date with `{{git.integration_branch}}` (use the host's "update branch"; never force-push) and GitHub reports no conflicts;
  5. the merge style is **{{git.merge_into_integration}}** (GitHub "Squash and merge").
- If any condition fails, the agent stops, reports which one, and leaves the merge to a human.
- Merging happens through the pull request on the git host. Pushing directly to `{{git.integration_branch}}` or `{{git.production_branch}}` stays forbidden, and the pre-bash guard keeps blocking it.
- After merging, the agent says so in its report with the pull request number and the merge commit.

### Temporary rules

| Rule | Ends when |
|---|---|
| Agents may merge into `{{git.integration_branch}}` without a human approval (`git.approvals_required` is 0) | a second developer joins: set `approvals_required` back to 1 and remove the agent-merge permission, or keep it only after that developer's approval |

## Trade-offs and Decisions

- **Why allow it:** one developer, no second reviewer; the gate (build, analyzers, unit, architecture, bUnit, integration against real PostgreSQL) is the review that runs on every change.
- **The cost:** nothing a human has read reaches `{{git.integration_branch}}` first. `{{git.production_branch}}` stays human-only, so a release is the point where a person looks at what accumulated.

## Related Files

- [[release-process]]
- [[authentication]]
- [[what-is]]
