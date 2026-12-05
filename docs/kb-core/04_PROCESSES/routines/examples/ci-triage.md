---
title: "Example routine — nightly CI triage"
category: "processes/routines/examples"
tags: [routine, example, ci, integration-tests, triage]
summary: "Example contract for a mid-tier routine that triages a red nightly CI run every morning: finds the run, reads the failures, classifies each one, files one issue, opens a tests-only fix PR when safe, sends one plain-text report and keeps a run log on the memory branch."
---

# Example routine — nightly CI triage

## Purpose

Many projects run their slow suites (database integration, API, end-to-end) in a **nightly pipeline** on `{{git.integration_branch}}` rather than on every PR. A PR can therefore merge green and break those suites overnight. This routine makes sure no red nightly run is ignored: every morning it reads the latest run, finds the root cause, files the ticket, proposes a tests-only fix where that is safe, and sends the owner a report they can act on without opening the git host.

This is an **example**. Copy it to `{{kb.project_dir}}/09_ROUTINES/<id>.md`, fill every `<…>`, and register it in `project.yaml → routines`. Shared patterns are in the routines README (`04_PROCESSES/routines/README.md`). The commands use GitHub (`gh`); on another `{{git.host}}`, use its pipelines CLI or MCP tools for the same steps.

## Core Concepts

| Item | Value |
|---|---|
| Kind | Cloud routine, owned by <owner account> |
| Schedule | cron `<0 4 * * *>` UTC — after the nightly run has finished, with margin |
| Triggers | The morning cron, and [[ci-watchman]] when it finds a red run: that session starts with a hand-off message naming the run(s) |
| Model | `{{models.mid}}`: root-cause analysis and a narrow fix need caller reasoning; detection alone would not |
| Tools | Bash, Read, Write, Edit, Glob, Grep, the git host's MCP tools, a mail connector |
| Scope | Repo `{{git.repo}}`, works from `origin/{{git.integration_branch}}`; pipeline `<nightly workflow name>` ({{git.host}} Actions / pipelines) and all its jobs |
| Writes | One issue per red run; optionally one tests-only PR to `{{git.integration_branch}}` from `fix/ci-<slug>`; its own memory file. Nothing else |
| Output | Issue, optional PR, one plain-text report. Green run → no report |
| Memory | `<id>.md` on `agents/memory`, read at the start and written at the end of every run |
| Language | Report, issue and PR text in `{{agent.reply_language}}`; commit messages and code comments in `{{agent.artifact_language}}` |
| Git identity | Harness identity; attribution per `attribution.ai_attribution_allowed` |

**Failure classes**: every failing test gets exactly one.

| Class | Meaning | The routine may |
|---|---|---|
| TEST OUT OF DATE | An intended change (usually a merged PR) made the test's expectation wrong | Fix the test and open a PR |
| REAL REGRESSION | Production code is broken | Describe it only — a human decides |
| FLAKY / INFRA | Database, runner, timeout, network, ordering | Describe it only — a human decides |

## How It Works

0. **Read memory.** `git fetch origin agents/memory` and `git show origin/agents/memory:<id>.md`. Apply it for the whole run. Missing or unreadable → continue without it and say so in the report, if one is sent.
1. **Find the run.** The latest `<nightly workflow name>` run on `{{git.integration_branch}}` (`gh run list --workflow "<name>" --branch {{git.integration_branch}}`); when the watchman started the session, the run(s) named in its message.
   - A run whose test jobs were all **skipped** (e.g. a gate job let a sibling cron entry through) is not a result: take the previous real run.
   - A run already in the memory log as handled → stop with one line, **no second report**.
   - Green → log one line and stop, **no report**.
   - Older than <30> hours → report that the nightly did not run.
   - Logs unreadable → report what was tried and the errors, then stop; never guess.
2. **Read the failures.** List the jobs (`gh run view <id> --json jobs`) and read the log of each failed job. Grep for the runner's failure markers (`[FAIL]`, `Error Message:`, `Failed!  -` / `Passed!  -`, `##[error]`) and the step that names the red suite. **Sandbox quirk:** in cloud sandboxes the egress proxy often blocks the host's log storage, so `gh run view --log-failed` and raw log downloads fail with 403; use the git host's MCP job-log tool and grep the file it saves.
3. **Dedupe.** Search open issues and PRs for the run id and the failing test names. If something already covers them, reference it; never open a duplicate.
4. **Root cause.** Read each failing test and the code in its stack trace on `origin/{{git.integration_branch}}`; find the culprit with `git log origin/{{git.integration_branch}} -- <file>` among commits since the last green run. Classify each failure with evidence.
5. **Ticket.** One issue, title `[CI] <workflow> red on {{git.integration_branch}}: <N> failing in <suite> (<culprit PR>)`, sections: Failing run / First bad commit / Classification / Table of failing tests (test, error, cause) / Proposed fix / Acceptance criteria (suite green locally and a re-run green on `{{git.integration_branch}}`).
6. **Fix — only when every failure is TEST OUT OF DATE.** Branch `fix/ci-<slug>` from `origin/{{git.integration_branch}}`, tests only, follow [[code-style]] and `{{solution.paths.editorconfig}}`. Try `{{commands.build}}` and the affected tests; open a PR with `Fixes #<issue>` and the gate results under `{{pr_gate.pr_body_section}}`. If the SDK, a private feed or the database is unreachable in the sandbox, say so in the PR — never claim tests passed that did not run.
7. **Report.** One message through the mail connector (recipients configured in the routine). Format below.
8. **Write memory.** Every run, green ones included: one log line `<UTC time> | run <id> | green / red / did not run / blocked | issue #N | PR #N | report yes/no`, plus lessons when the run taught something durable (README §Memory branch).

### Report format

Plain text, headings in uppercase, written in `{{agent.reply_language}}`. Subject: `[{{project.name}} CI] <workflow> red: <N> failing (<suite>) - <verdict in one phrase>`.

| Heading | Content |
|---|---|
| VERDICT | 2–4 sentences: production broken or only tests; urgency (URGENT TODAY / can wait / nothing to do); exactly what the reader must do |
| WHAT FAILED | Workflow, run id + link, branch + short commit, start/end time, per-suite passed/failed/skipped |
| WHY IT FAILED | The root cause as a short story: which PR changed what, why that broke the tests, why it was not caught earlier; quote the decisive error or line |
| EVERY FAILING TEST | Per test (theory cases grouped, with count): name, quoted error, file:line, cause and fix in plain words |
| WHAT I DID | Every action with its link: issue, PR (branch, files), commands and exact results; anything that failed or was skipped |
| NOT VERIFIED | Explicit list |
| RISKS AND PROPOSALS | Follow-ups the evidence supports |
| NEXT STEPS | Numbered, concrete, each with a link |
| LINKS | Run, job, issue, PR, culprit, routine page |

## Trade-offs and Decisions

| Decision | Why |
|---|---|
| Morning cron instead of a pipeline-completion trigger | No secrets or workflow changes; the result is a session the owner can continue. Cost: a delay of a few hours. A webhook on the failed run is the upgrade path |
| Tests-only fixes | A night-time agent with no reviewer must not change production behaviour; regressions and flakes need a human |
| Green run → silence | A report every morning would be ignored; the signal is the report itself |
| The run log doubles as dedupe | The watchman may start this routine for a run the morning cron would analyse again; a logged run gets no second report |
| Never pushes to protected branches, never force-pushes | Same git rules as every agent ([[release-process]]) |

## Related Files

- [[ci-watchman]] — the cheap watcher that hands red runs to this routine.
- [[agentic-workflow]] — why this is a mid-tier routine.
- [[testing-strategy]] — what the nightly suites cover.
- [[release-process]] — git rules and the PR gate.
