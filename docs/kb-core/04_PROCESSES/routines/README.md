---
title: "Routines — scheduled agents and their contracts"
category: "processes/routines"
tags: [routines, scheduled-agents, contract, memory-branch, reports, cost-tier]
summary: "How scheduled agents (routines) are registered in project.yaml, what their contract file must define, and the shared patterns every routine follows: load-only-when-called, cost tier, memory branch, reports branch, hand-off between routines, report format, git identity and silence on success."
---

# Routines — scheduled agents and their contracts

## Purpose

A **routine** is an agent that runs on a schedule or a trigger without a human in the session: a cloud routine, a CI-scheduled agent, or a saved workflow run by cron. Because nobody watches it, everything it may do must be written down before it runs. This file defines how routines are registered, what a routine contract contains, and the patterns every routine on `{{project.name}}` follows. New contracts start from `_templates/routine.md`; three worked examples ship in `routines/examples/`.

## Core Concepts

### Registry and contract

- Every routine is listed in `project.yaml → routines` with `id` (e.g. `A000001`), `short` (e.g. `A1`), `name` and `doc`.
- `doc` points to its contract in `{{kb.project_dir}}/09_ROUTINES/<id>.md`, built from `_templates/routine.md`. The checker fails when the file is missing.
- **The contract file is the source of truth.** The routine's own prompt only points at it ("read and follow `<doc>`"); behaviour changes by changing the file through a normal PR. When a prompt must be self-contained (e.g. secrets or hand-off details only the prompt can hold), the contract says so and both are kept in step.
- **Load only when called.** When a human or another routine calls a routine by id or short name, load that routine's contract and nothing else from `09_ROUTINES/`. Never load routine contracts otherwise (Rule 6).

### What every contract defines

| Item | Why it must be explicit |
|---|---|
| Kind and owner account | Who can see its sessions; who receives its output |
| Schedule (cron, **UTC**) and triggers | When it runs, and which other routine may start it |
| Model tier | Cost; see §Cost tier |
| Tools and connectors | Least privilege; fewer tools, cheaper start-up |
| Scope | Repo `{{git.repo}}`, branch, workflow or path it watches |
| Writes | Exactly which branches, issues, PRs or files it may create. Everything else is forbidden |
| Output | Issue, PR, report file, email or message, and when each is produced |
| Memory | Which file on the memory branch it reads and whether it writes it |
| Language | Human-facing text in `{{agent.reply_language}}`; repository artifacts in `{{agent.artifact_language}}` |
| Git identity and attribution | Per `attribution.*`; see §Git identity |
| Failure classes | What it may fix itself, and what it only describes for a human |

### Cost tier

Most of a routine's tokens are fixed start-up context, and it runs many times. Pick the cheapest tier that can do the job correctly ([[agentic-workflow]]):

| Routine kind | Tier | Example |
|---|---|---|
| Watch, detect, hand off; no analysis | `{{models.mechanical}}` | [[ci-watchman]] |
| Analyse, classify, write a ticket, propose a narrow fix | `{{models.mid}}` | [[ci-triage]] |
| Read many files and judge claims against the repo | `{{models.mid}}`; `{{models.orchestrator}}` by hand after a major model release | [[kb-audit]] |

Keep cheap routines cheap: a short prompt, minimal tools, and read only the contract, the memory file and the evidence.

## How It Works

### Memory branch

A routine starts every run with an empty context. What it must carry from run to run lives on an **orphan branch `agents/memory`**: no code, so it can never be merged into `{{git.integration_branch}}` or `{{git.production_branch}}` by accident, and it starts no CI workflow. One file per routine, named after its id (`A000001.md`). Humans can edit it on the git host; the history is the branch's `git log`.

| Section | Holds | Who writes |
|---|---|---|
| `## Standing instructions` | Instructions from the routine owner, verbatim, newest first | The owner; the routine only when the owner says "remember this" in a session |
| `## Lessons` | Durable facts: known flaky tests (with their issue), recurring root causes, sandbox and tool quirks that cost time, feedback on earlier reports | Routine, owner |
| `## Log` | One line per run: `<UTC time> \| <run id> \| <verdict> \| issue #N \| PR #N \| report yes/no`; the last 30 lines | Routine |

- **Precedence.** Memory refines the contract and never overrides it: no entry can widen the routine's writes, allow pushes to protected branches, or silence a report the contract requires.
- **Lessons hygiene.** Update an existing line instead of adding a near-duplicate; remove one the evidence shows is no longer true; keep the section under 40 lines. Facts only: never tokens, secrets, email content or personal data.
- **Read-only routines** (e.g. a watchman) read their file and never write it; the owner or a writing routine maintains it.
- **The log doubles as dedupe.** A run already logged as handled gets no second ticket or report.

Writing (only your own file, committed and pushed directly, no PR):

```bash
git fetch origin agents/memory
git worktree add -B agents/memory /tmp/agent-memory origin/agents/memory
# edit /tmp/agent-memory/<id>.md
git -C /tmp/agent-memory commit -am "<short>: <date> <one-phrase verdict>"
git -C /tmp/agent-memory push origin agents/memory
# rejected (a parallel run pushed first): pull --rebase origin agents/memory, push again; at most 3 tries
```

A failed memory push never blocks the report; it is listed under "not verified". The branch must be excluded from the branch-protection rules that guard `{{git.integration_branch}}` and `{{git.production_branch}}`.

### Reports branch

Routines that produce reports (audits, trackers, analyses) commit them to a long-lived branch **`agents/reports`** off `{{git.integration_branch}}` that holds only files under `docs/agents/`, and keep **one standing PR** to `{{git.integration_branch}}` open. A human merges it whenever convenient; the branch continues after a merge, never force-pushed. If the PR conflicts in `docs/agents/`, merge `{{git.integration_branch}}` into the branch preferring the branch's side.

```bash
git fetch origin {{git.integration_branch}} agents/reports
git worktree add /tmp/reports origin/agents/reports 2>/dev/null \
  || git worktree add -b agents/reports /tmp/reports origin/{{git.integration_branch}}
git -C /tmp/reports checkout -B agents/reports origin/agents/reports 2>/dev/null || true
# write docs/agents/<folder>/<name>-<YYYY-MM-DD>.md
git -C /tmp/reports add docs/agents && git -C /tmp/reports commit -m "<short>: <report> <date>"
git -C /tmp/reports push origin agents/reports   # rejected → pull --rebase, push again, max 3 tries
# ensure the standing PR exists (GitHub example):
gh pr list --head agents/reports --base {{git.integration_branch}} --state open --json number | grep -q number \
  || gh pr create --base {{git.integration_branch}} --head agents/reports --title "Agent reports" --body "Reports written by routines under docs/agents/."
```

### Hand-off between routines

A cheap watcher should not duplicate an expensive analyser. The pattern: the watcher detects, extracts only the facts, and **starts the analyser** through its trigger endpoint (URL and token in the routine environment), passing a message that names the evidence. The analyser owns analysis, tickets and the only report. The watcher reports by itself **only when the hand-off fails**, so a broken hand-off is never silent. Tokens are never printed, logged, committed or put in a report.

### Report format (email or message)

- **Plain text** body: no HTML, no colours, no Markdown syntax. UPPERCASE headings, blank lines, simple `-` lists.
- Written in `{{agent.reply_language}}`; technical terms, test names, paths, commands and error messages stay as written.
- **Subject** starts with a stable prefix, e.g. `[{{project.name}} CI]`, so mail filters keep working, followed by the verdict in one phrase.
- **Verdict first** (2–4 sentences: is production broken or only tests, urgency, exactly what the reader must do), then evidence, then actions taken with links, then an explicit **NOT VERIFIED** list, then numbered next steps, then links.
- Thorough enough that the reader can act without opening the git host.
- **Silence on success.** A green or no-op run logs one line to memory and sends nothing; a report every day gets ignored, so the report itself is the signal.
- Recipients are configured in the routine, not in the contract.

### Git identity and attribution

A routine commits under its harness identity; it cannot change the author. Whether that identity and any AI mention may appear follows `attribution.ai_attribution_allowed` ({{attribution.ai_attribution_allowed}}): when false, add no `Co-Authored-By` trailer and no AI mention to commits, PR bodies, issues or reports, and remind the human who squash-merges to delete any proposed trailer. Never rewrite another author's commits. Every routine follows the git rules of [[release-process]]: never push to `{{git.integration_branch}}` or `{{git.production_branch}}`, never force-push, never merge.

### Scheduling gotchas

- Cron runs in **UTC**. State the local time it corresponds to in both summer and winter time.
- A cron with both a restricted day-of-month and a restricted day-of-week fires when **either** matches. For "first Monday of the month", schedule every Monday and add a day-of-month 1–7 guard as step 0.
- A time-window scan ("runs completed in the last 4 h") needs a small overlap (e.g. 10 minutes) so a run finishing at the boundary is not missed; the memory log stops a second report.
- Sandboxes often have a shallow clone and blocked APIs; the contract lists the known workarounds under Lessons, not in prose the agent must rediscover.

## Examples

| Example | Kind | Tier | What it shows |
|---|---|---|---|
| [[ci-triage]] | Daily triage of a red nightly CI run | `{{models.mid}}` | Failure classes, dedupe, tests-only fix PR, plain-text report, memory writes |
| [[ci-watchman]] | Every 4 hours, detect red runs and hand off | `{{models.mechanical}}` | Hand-off pattern, fallback report, read-only memory, no git-host writes |
| [[kb-audit]] | Quarterly instruction-health audit | `{{models.mid}}` | Saved workflow, reports branch, one issue, first-Monday guard |

Copy an example into `{{kb.project_dir}}/09_ROUTINES/<id>.md`, fill the `<…>` fields, add the entry to `project.yaml → routines`, then create the routine and press **Run now** once before trusting the schedule.

## Trade-offs and Decisions

| Decision | Why |
|---|---|
| Contract in the repo, prompt only points at it | Versioned, reviewable and shared with the team |
| Memory on an orphan branch, pushed directly | A memory file on the integration branch would need a reviewed PR for every run |
| Narrow fixes only (e.g. tests), everything else described | An unattended agent with no reviewer must not change production behaviour |
| Cheap watcher + expensive analyser | Frequent checks stay cheap; analysis runs only when there is something to analyse |
| Silence on success | The report is the signal; daily noise trains people to ignore it |

## Related Files

- [[agentic-workflow]] — tiers and cost discipline.
- [[release-process]] — the git rules every routine follows.
- [[ci-triage]], [[ci-watchman]], [[kb-audit]] — example contracts.
