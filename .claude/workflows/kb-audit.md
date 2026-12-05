---
name: kb-audit
description: Quarterly read-only audit of CLAUDE.md, project.yaml, .claude/ and the knowledge base against the code, the git history and current practice. Produces one report with verified, scored proposals. Run by the KB-audit routine or by hand.
---

# kb-audit — quarterly KB and harness audit

Read-only. The workflow changes no code, no KB file and no configuration; it produces one Markdown report. The routine contract that schedules it is the project's copy of `{{kb.core_dir}}/04_PROCESSES/routines/examples/kb-audit.md` (registered under `routines:`); the same contract says how to run it by hand.

## Arguments

| Arg | Required | Default | Meaning |
|---|---|---|---|
| `date` | yes | — | `YYYY-MM-DD`; names the report |
| `baseRef` | no | `origin/{{git.integration_branch}}` | Ref the readers audit |
| `repo` | no | working directory | Checkout path |
| `repoSlug` | no | `{{git.repo}}` | For git-host CLI calls |
| `since` | no | last 400 commits | `git log --since` window for the history reader |
| `prLimit` | no | 120 | Merged PRs the history reader samples |
| `model` | no | inherited | Model for every agent of the run, e.g. `{{models.orchestrator}}` after a major model release |

Output: `{ path, report, kept, refuted, unverified, unverifiedIds, missingReaders }`, with `path = docs/agents/kb-audit/<date>.md` (the caller commits it to `{{git.agent_reports_branch}}`).

## Phase 0 — deterministic baseline

Run `.claude/skills/kb-curator/scripts/Check-KnowledgeBase.ps1` at `baseRef` and keep its full output. Every error and warning is a finding with no model judgement needed; readers must not re-derive them.

## Phase 1 — parallel readers

Each reader bootstraps from `CLAUDE.md` and `project.yaml`, reads only its own area and returns findings as `{ id, area, file, claim, evidence, severity }`. Evidence is a command and its output, or a quoted line with its path; a finding without evidence is dropped.

| Reader | Looks at | Typical findings |
|---|---|---|
| Harness | `CLAUDE.md`, `.claude/settings.json`, hooks, rules, commands, agents, skills | rules no hook or test enforces; hooks wired but disabled in `harness.hooks`; commands that call keys `commands:` no longer defines; `rules/*.md` whose `paths:` globs match nothing |
| KB structure | `{{kb.core_dir}}`, `{{kb.project_dir}}`, `_meta/` | routing gaps in the two `00_INDEX.md` files; overlay files that duplicate core instead of extending it; `overrides:` entries whose reason no longer holds; invariants without a doc or with a stale `scope` |
| KB content | overlay files against the code at `baseRef` | paths, type names, project names and commands that no longer exist; rules the code base visibly breaks everywhere (either the rule or the code is wrong: say which is more recent and tested, Rule 7) |
| History | `git log` over `since`, the last `prLimit` merged PRs and their review comments | the same review comment repeated across PRs (a missing rule or hook); reverts and hotfixes that point at a missing invariant; agent PRs that had to be corrected by hand |
| External practice | current documentation of the libraries in `stack.*` and of the agent harness | deprecated APIs the modules still recommend; harness features that would replace custom scaffolding; scaffolding a newer model no longer needs |

A reader that fails is listed in `missingReaders`; the run continues.

## Phase 2 — designer

One agent merges and de-duplicates the findings and turns them into proposals. Each proposal states:

- the target: **project** (`{{kb.project_dir}}`, `project.yaml`, `.claude/`) or **upstream** (`{{kb.core_dir}}` or a module, never edited in the project: propose it to the template);
- the exact change (file, section, before / after in a sentence or two);
- Value (1–5), Effort (1–5), Risk (1–4) per `{{kb.core_dir}}/04_PROCESSES/agentic-workflow.md` §Triage scoring;
- priority: P0 (an agent following the KB today would do harm), P1 (wrong or stale), P2 (gap or improvement).

## Phase 3 — adversarial verification

One verifier per proposal, in parallel, with the instruction to **refute** it: re-run the evidence at `baseRef`, look for the code, test or doc that makes the proposal wrong or unnecessary, and check it against `overrides:` and the invariants. Verdict: `kept`, `refuted` (with the counter-evidence) or `unverified` (the verifier failed; not the same as refuted). Only `kept` proposals reach the report body; refuted ones go to an appendix with one line each.

## Phase 4 — editor

One agent writes the report in `{{agent.artifact_language}}`:

1. Summary: counts (kept, refuted, unverified with ids, missing readers) and the checker totals from phase 0.
2. P0 items, then P1, then P2, each with target, change, scores and evidence.
3. Stale-claim diff against the previous report on `{{git.agent_reports_branch}}`: new, still open, fixed since.
4. Upstream proposals collected in one section, ready to file against the template.
5. Appendix: refuted proposals, checker output.

## Cost and safety

A run starts about 5 + 2 × (number of proposals) agents: long and expensive. Keep readers on `{{models.mid}}` unless the caller passes `model`. The workflow never writes outside the report path, never opens PRs and never changes `project.yaml`; acting on a proposal is a separate, human-approved task.
