---
title: "<ID> (<SHORT>) — <routine name>"
category: "routines"
tags: [routine, <ID>, <SHORT>, <topic>]
summary: "Operating contract of <ID> (<SHORT>), the <tier> routine that <does what> <when>; <its outputs>. Load only when <ID> (short <SHORT>) is called."
---

# <ID> (<SHORT>) — <routine name>

> Template. Copy to `{{kb.project_dir}}/09_ROUTINES/<ID>.md`, replace every `<…>`, delete these guidance quotes, and add the routine to `project.yaml → routines`. Shared patterns (memory branch, reports branch, hand-off, report format, git identity) are defined once in `{{kb.core_dir}}/04_PROCESSES/routines/README.md`; link to them, don't copy them. Examples: [[ci-triage]], [[ci-watchman]], [[kb-audit]].

## Purpose

> Two short paragraphs. What gap does this routine close, and what happens if it does not run? End with: "This file is <SHORT>'s operating contract and its source of truth; the routine's prompt points here."

<What it watches or produces, and why a scheduled agent rather than a human or a CI job.>

This file is <SHORT>'s operating contract and its **source of truth**. The routine's prompt points here; change behaviour by changing this file through a PR to `{{git.integration_branch}}`.

## Core Concepts

| Item | Value |
|---|---|
| Kind | <cloud routine / CI-scheduled agent / saved workflow>, owned by <role or account> |
| Routine id | <harness id and link, or "not created yet: the steps below are the spec"> |
| Schedule | cron `<expr>` UTC — <local time in summer / winter>; <guard, if any> |
| Triggers | <the cron; other routines that may start it, and the message they pass> |
| Model | <`{{models.mechanical}}` / `{{models.mid}}` / `{{models.orchestrator}}`>, effort <level> — <one-line reason> |
| Tools | <minimal list, plus connectors such as mail or the git host's MCP tools> |
| Scope | Repo `{{git.repo}}`, branch <branch>, <workflow / paths / issues it reads> |
| Writes | <exact list: branches, issues, PRs, report files>. Everything else is forbidden |
| Output | <issue / PR / report file / email>, and when each is produced (silence on success?) |
| Memory | `<ID>.md` on `agents/memory` — <read and write / read only> |
| Language | Human-facing text in `{{agent.reply_language}}`; commits and code in `{{agent.artifact_language}}` |
| Git identity | Per `attribution.*` and the routines README §Git identity |

**Failure classes** (when the routine classifies something):

| Class | Meaning | <SHORT> may |
|---|---|---|
| <CLASS A> | <meaning> | <fix it narrowly and open a PR> |
| <CLASS B> | <meaning> | Describe it only — a human decides |

## How It Works

> Numbered steps, each one action with its exact command or tool. Step 0 reads memory (and applies any schedule guard). The last step writes memory. Every "cannot read / cannot run" path ends in a report that says what was tried, never a guess.

0. **Read memory.** `git fetch origin agents/memory` and `git show origin/agents/memory:<ID>.md`. Missing → continue without it and say so in the report, if one is sent.
1. **<Find the input>.** <command>. Nothing to do → log one line and stop, no report.
2. **<Read the evidence>.** <command; known sandbox workarounds>.
3. **Dedupe.** <search open issues/PRs and the memory log; reuse, never duplicate>.
4. **<Analyse / classify>.** <with evidence>.
5. **<Act>.** <only within Writes; branch naming; checks to run; "not run, because …" when the environment lacks them>.
6. **Report.** <channel, recipients configured in the routine>. Format below.
7. **Write memory.** One log line every run, plus lessons when the run taught something durable.

### Report format

Subject: `[{{project.name}} <topic>] <verdict in one phrase>`

| Heading | Content |
|---|---|
| VERDICT | 2–4 sentences: what is broken, urgency, exactly what the reader must do |
| <EVIDENCE> | <what failed / what was found, with ids and links> |
| WHAT I DID | Every action with its link and exact results |
| NOT VERIFIED | Explicit list; never "all fine" unless it was run |
| NEXT STEPS | Numbered, concrete, each with a link |
| LINKS | <all relevant links> |

## Trade-offs and Decisions

| Decision | Why |
|---|---|
| <schedule choice> | <why this frequency and not another> |
| <tier choice> | <why this tier is the cheapest that is correct> |
| <write limits> | <why the routine may not do more> |

## Related Files

- <other routines it hands off to or from>
- [[agentic-workflow]] — tiers and cost discipline.
- [[release-process]] — git rules for every agent.
