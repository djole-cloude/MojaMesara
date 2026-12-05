---
title: "Example routine — CI watchman"
category: "processes/routines/examples"
tags: [routine, example, ci, alert, hand-off]
summary: "Example contract for a cheap mechanical-tier routine that checks every few hours for newly completed red CI runs and hands them to the triage routine; it reports only when that hand-off fails, does no analysis and writes nothing on the git host."
---

# Example routine — CI watchman

## Purpose

The triage routine ([[ci-triage]]) analyses a red nightly run in the morning. Between those mornings a red run (a manual dispatch during the day, or the nightly itself) would go unnoticed for hours. The watchman closes that gap cheaply: every few hours it looks for **newly completed red runs** of the watched pipeline on `{{git.integration_branch}}` and starts the triage routine for them at once. It does no root-cause work; that stays with triage.

This is an **example**. Copy it to `{{kb.project_dir}}/09_ROUTINES/<id>.md`, fill every `<…>`, and register it in `project.yaml → routines`. Shared patterns are in the routines README (`04_PROCESSES/routines/README.md`). Commands use GitHub (`gh`); on another `{{git.host}}`, use its pipelines CLI or MCP tools. Where the routine's prompt and this file differ on how the alarm is raised, keep them in step: the prompt holds the trigger details.

## Core Concepts

| Item | Value |
|---|---|
| Kind | Cloud routine, owned by <owner account> |
| Schedule | cron `<52 */4 * * *>` UTC — every 4 hours at an off-peak minute |
| Model | `{{models.mechanical}}`, kept minimal: short prompt, tools `Bash`, `Read`, `Grep` + a mail connector |
| Scope | Pipeline `<workflow name>` ({{git.host}} Actions / pipelines), branch `{{git.integration_branch}}`, runs **completed in the last 4 h 10 min** (scheduled and manual), every job of each run |
| Alarm | Starts the triage routine through its trigger endpoint (`<TRIAGE_FIRE_URL>`, `<TRIAGE_FIRE_TOKEN>` in the routine environment). A report only when that fails |
| Writes | None on the git host: no commits, branches, issues or PRs |
| Memory | Reads `<id>.md` on `agents/memory`; never writes it |
| Language | `{{agent.reply_language}}`; technical terms as written |

## How It Works

0. **Read memory.** `git fetch origin agents/memory` and `git show origin/agents/memory:<id>.md`. Missing → continue without it.
1. **List runs.** `gh run list --workflow "<workflow name>" --branch {{git.integration_branch}} --limit 10 --json databaseId,status,conclusion,event,createdAt,updatedAt,url`.
2. **Window.** Keep runs whose `updatedAt` falls in the last 4 h 10 min (the 10 minutes overlap so a run finishing at the boundary is not missed). None, or all green → one line `no new red runs`, no alarm, **no report**.
3. **Extract, don't analyse.** For each failed or cancelled run, read the log of each failed job (`gh run view <id> --json jobs` for job ids) and extract only: the red suite, the summary count lines (`Failed: N, Passed: N, Skipped: N`) and up to 20 failing test names. Sandbox quirk: if raw log downloads return 403, use the git host's MCP job-log tool and grep the saved file.
4. **Hand off** — one call for all red runs together. The message (per run: run id and url, job id, branch, commit, event, start/end UTC, red suite, the count lines, failing test names) goes as `{"text": ...}` in a POST to the trigger URL with `Authorization: Bearer <token>`. Success with a session URL → end with `handed off to triage - <session url>` and send **no report**; triage sends the only one. The token is never printed, logged, written to a file or put in a report.
5. **Only when the hand-off fails** (non-success status, network error, missing variables) or the runs or logs are unreadable: one plain-text report, subject `[{{project.name}} CI] watchman: triage not started - <N> failing (<suite>)` or `[{{project.name}} CI] watchman cannot read runs`. Never guess.

| Heading | Content |
|---|---|
| WHAT FAILED | Run link, branch + commit, start/end time, event (schedule / manual), per-suite counts |
| FAILING TESTS | Failing test names (max 20) |
| WHY TRIAGE WAS NOT STARTED | Status code and error body (never the token); or what was tried to read the runs, and the errors |
| LINKS | Run, job |

### Memory

`<id>.md` on `agents/memory` holds standing instructions and lessons, for example a log-reading quirk of the sandbox. The watchman only reads it, so it stays free of git-host writes; the owner edits it on the git host, or the triage routine does when the owner asks in a triage session. Memory never turns off the hand-off for a red run.

## Examples

A hand-off message (the `text` field):

```
watchman alarm
run 123456789 https://<host>/<repo>/actions/runs/123456789
job 987654321 | branch {{git.integration_branch}} | commit 1a2b3c4 | event schedule
start 2026-10-30T00:05Z end 2026-10-30T00:48Z
red suite: Integration
Failed!  - Failed: 3, Passed: 412, Skipped: 0
- Acme.Tests.Integration.Orders.SaveOrderTests.Rejects_duplicate_number [FAIL]
- ...
```

`Acme` stands for `{{solution.root_namespace}}`.

## Trade-offs and Decisions

| Decision | Why |
|---|---|
| Hand-off to triage, no issue or PR of its own | The mechanical tier is weak at root-cause analysis; two routines writing tickets for the same failure would duplicate work |
| Report only as a fallback | One report per red run, from triage; the watchman reports only when triage could not be started, so a broken hand-off is never silent |
| Time window instead of stored state | Each red run is handed off once (twice at most in the overlap); the triage log stops a second report |
| Read-only memory | Keeps the watchman free of git-host writes; its few durable facts change rarely |
| Minimal tools and reading | Most of a run's tokens are fixed start-up context; reading only the contract, memory and the run log keeps it cheap |

## Related Files

- [[ci-triage]] — the routine the watchman starts; owns analysis and the report.
- [[agentic-workflow]] — why this is a mechanical-tier routine.
