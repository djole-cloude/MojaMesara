---
title: "Project Routines"
category: "routines/index"
tags: [routines, scheduled-agents, overlay, ci, self-healing]
summary: "The index of MojaMesara's routines: CI watchman (A1), CI triage (A2) and KB audit (A3), run on demand from a session for now, watching the GitHub Actions workflow CI; how they are called and what they may write."
---

# Project Routines

## Purpose

{{project.name}} runs three routines that keep `{{git.integration_branch}}` healthy between human sessions: a watchman that notices a red `CI` run, a triage routine that finds the cause and proposes a narrow fix, and a weekly audit that keeps the knowledge base true to the code. For now they run **on demand from a Claude Code session** on the developer's machine; the contracts are written so that moving them to scheduled cloud routines later changes the Kind row and the trigger, nothing else.

## Core Concepts

| Part | Where |
|---|---|
| Registration | `project.yaml → routines[]`: `id`, `short`, `name`, `doc` |
| Contract | `{{kb.project_dir}}/09_ROUTINES/<id>.md`, from core `_templates/routine.md` |
| Watched workflow | `.github/workflows/ci.yml`, name `CI` (`git.ci_workflow_names`) |
| Memory | one file per routine on the orphan branch `{{git.agent_memory_branch}}` |
| Reports | `docs/agents/` on `{{git.agent_reports_branch}}` (A3 only) |

### Prerequisites

| Need | Why | Who |
|---|---|---|
| GitHub CLI `gh`, signed in as **djole-cloude** (`gh auth login`) | A1 and A2 read workflow runs; A2 opens issues and PRs | the developer, once |
| Branch `{{git.agent_memory_branch}}` on origin | run memory | created with the first routine commit |
| Docker running | A2 reproduces integration failures locally | the developer |

Before any write to GitHub, a routine checks `gh api user --jq .login` and stops unless the answer is `djole-cloude`: no other GitHub account may ever act on this project.

## How It Works

- Call a routine in a session by id or short name ("pokreni A2", "run A1"). The agent loads **only** that routine's `doc` and acts by it; routine contracts are never loaded otherwise.
- A1 hands off to A2 in the same session when it finds a red run.
- Ids are stable and never reused; a retired routine keeps its row with the state Retired.
- A routine never gets more rights than an interactive agent: the git rules in `project.yaml` (`git.agents_may_*`), `CLAUDE.tail.md` and the hooks apply. **No routine merges anything**, not even into `{{git.integration_branch}}`: the owner decided that routine pull requests always wait for a human.

### Index

| Id | Short | Name | Trigger | Model tier | State |
|---|---|---|---|---|---|
| A000001 | A1 | CI watchman | on demand ("pokreni A1") | `{{models.mechanical}}` | Active (local) |
| A000002 | A2 | CI triage | on demand, or A1's hand-off | `{{models.mid}}` | Active (local) |
| A000003 | A3 | KB audit | on demand, intended weekly | `{{models.mid}}` | Active (local) |

## Trade-offs and Decisions

- **Local first.** Cloud routines need a GitHub connection that can only be authorised as djole-cloude by the owner; until then the same contracts run from a session.
- **Detection, analysis and fixes are separate routines**, so the cheap tier does the frequent watching and the mid tier runs only when something is red.
- **Fix PRs, never merges.** A routine works without anyone watching; a human reviews before anything reaches `{{git.integration_branch}}`.
- Contracts are files in the repo, not prompts in a scheduler, so they are reviewed, versioned and checked like code.

## Related Files

- [[routine]]
- [[agentic-workflow]]
- [[A000001]]
- [[A000002]]
- [[A000003]]
