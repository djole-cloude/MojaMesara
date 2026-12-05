---
title: "Example routine — quarterly KB and harness audit"
category: "processes/routines/examples"
tags: [routine, example, audit, knowledge-base, harness, workflow]
summary: "Example contract for a mid-tier routine that on the first Monday of each quarter runs the saved kb-audit workflow and a prompt audit over CLAUDE.md, .claude/ and the knowledge base, writes the report to the reports branch and opens one issue; also how to run the workflow by hand."
---

# Example routine — quarterly KB and harness audit

## Purpose

`CLAUDE.md`, `.claude/`, `project.yaml` and the knowledge base drift away from the code: paths move, workflows get renamed, rules stop being enforced, invariants stop matching reality, and new model releases make some scaffolding unnecessary. The kb-curator checker catches dead references and schema errors; it cannot judge whether a rule is still right. This routine runs the full read-only audit once a quarter, so the drift becomes one reviewable issue instead of a surprise in an agent PR.

This is an **example**. Copy it to `{{kb.project_dir}}/09_ROUTINES/<id>.md`, fill every `<…>`, and register it in `project.yaml → routines`. Shared patterns are in the routines README (`04_PROCESSES/routines/README.md`).

## Core Concepts

| Item | Value |
|---|---|
| Kind | Cloud routine, owned by <owner account>; until created, the steps below are its spec |
| Schedule | First Monday of January, April, July and October. Cron `0 6 * 1,4,7,10 1` UTC (every Monday of those months) plus the day-of-month guard in step 0, because cron combines a restricted day-of-month and day-of-week with OR |
| Model | `{{models.mid}}`, default effort; the workflow's agents inherit it. Run by hand on `{{models.orchestrator}}` after a major model release |
| Tools | `Bash`, `Read`, `Glob`, `Grep`, `Write`, `WebSearch`, `WebFetch`, the Workflow tool |
| Workflow | `.claude/workflows/kb-audit` — parallel readers (harness config, KB structure, KB content, agent history, external practice) → one designer → one adversarial verifier per proposal → editor. Read-only |
| Output | `docs/agents/kb-audit/<YYYY-MM-DD>.md` on `agents/reports` (README §Reports branch); one issue in `{{git.repo}}` |
| Writes | The reports branch and its standing PR, the one issue, its own memory file. **No code or KB changes, no other PRs** |
| Language | `{{agent.artifact_language}}` (team-facing, lands on the git host) |
| Git identity | Harness identity; attribution per `attribution.ai_attribution_allowed` |

**Core vs overlay findings.** `{{kb.core_dir}}` is a synced copy of the template and is never edited in the project. A finding against a core file is reported as "upstream: propose to the template"; a finding against `{{kb.project_dir}}`, `project.yaml` or `.claude/` is a normal project item.

### Unverified before the first scheduled run

Invoking a saved workflow, or a prompt-audit command, from a cloud routine may not be supported by every harness version. Create the routine, press **Run now** once and check: the workflow started (its phases appear in the run), the prompt audit produced output, the issue landed. If a part cannot run in a routine, the run says so in the issue (step 5) and that part stays a manual step for a human session.

## How It Works

0. **Guard.** If today (UTC) is not a Monday with day-of-month 1–7, stop without writing anything. Read `<id>.md` on `agents/memory` if it exists; missing → continue.
1. **Prepare.** `git fetch --unshallow origin {{git.integration_branch}} 2>/dev/null || git fetch origin {{git.integration_branch}}`; `git fetch origin agents/reports`. The date is today in UTC, `YYYY-MM-DD`.
2. **Run the checker** (`.claude/skills/kb-curator/scripts/Check-KnowledgeBase.ps1`) and keep its output for the report: schema errors, missing modules or docs, unresolved placeholders, core drift.
3. **Run the workflow** `kb-audit` with args `{"date": "<YYYY-MM-DD>", "baseRef": "origin/{{git.integration_branch}}"}` (more args below). It returns `{path, report, kept, refuted, unverified, unverifiedIds, missingReaders}`; `unverified` counts proposals whose verifier failed (not refuted).
4. **Run the prompt audit** (`/doctor prompt-audit` where the harness offers it) against `CLAUDE.md`, `.claude/`, `{{kb.core_dir}}` and `{{kb.project_dir}}`; append its findings under `## Prompt audit` (or `not run: <reason>`).
5. **Write the report** to `path` on `agents/reports`; commit `<short>: KB audit <date>`; push; make sure the standing reports PR is open.
6. **Open one issue** titled `KB and harness audit <date>`: link to the report, the counts (verified, refuted, unverified with their ids, missing readers), the checker summary, the P0 items, and the stale-claim diff (new, still open, fixed since the last report). Score every proposal Value / Effort / Risk ([[agentic-workflow]] §Triage scoring). If the git host has a project board, add the issue to it; if that API is blocked in the sandbox, say so in the issue so a human adds it.
7. **Write memory.** One log line: `<UTC time> | kb-audit/<date>.md | kept N refuted N | issue #N | workflow ok/failed | prompt audit ok/not run`.

### Running the workflow by hand

In a session in the repository, ask the agent to run the saved workflow `kb-audit` with the args below, then save the returned `report` to `docs/agents/kb-audit/<date>.md` on `agents/reports`. A run spawns about 5 + 2 × (number of proposals) agents: expect a long, expensive run.

| Arg | Required | Default | Meaning |
|---|---|---|---|
| `date` | yes | — | `YYYY-MM-DD`; names the report (scripts cannot read the clock) |
| `baseRef` | no | `origin/{{git.integration_branch}}` | Ref the readers audit |
| `repo` | no | the session's working directory | Path of the checkout, when the session runs elsewhere |
| `repoSlug` | no | `{{git.repo}}` | For git-host CLI calls |
| `since` | no | last 400 commits | `git log --since` window for the history reader |
| `prLimit` | no | `120` | Merged PRs the history reader reads |
| `model` | no | inherited | Model for every agent of the run, e.g. `{{models.orchestrator}}` after a major model release |

## Trade-offs and Decisions

| Decision | Why |
|---|---|
| Quarterly, not nightly | The audit costs dozens of agent runs; KB drift is slow, and the checker in CI catches dead references in between |
| Mid tier for the routine | Reading and checking claims against the repo is checklist work; the orchestrator tier is for the post-release deep audit |
| One issue, not PRs | The plan needs team decisions; a human picks which items become PRs |
| Report on `agents/reports` | Same channel as other report routines; the next run diffs against the previous report |
| Saved workflow in the repo | The audit is repeatable and reviewable instead of living in one session |

## Related Files

- [[agentic-workflow]] — tiers, triage scoring, §After a major model release.
- [[documentation-standards]] — what the audit holds the KB to.
- [[ci-triage]] — the memory-branch conventions in a writing routine.
