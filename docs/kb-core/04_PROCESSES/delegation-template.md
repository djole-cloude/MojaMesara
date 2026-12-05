---
title: "Delegation Template — handing work to a lower tier"
category: "processes/delegation"
tags: [processes, delegation, tiers, template, brief, environment]
summary: "The prompt shape for delegating a unit of work to the mid or mechanical tier (tier, goal, success criteria, paths, KB-first instruction, environment, constraints, report-back), the tier checks, and what each run environment can and cannot execute."
---

# Delegation Template

## Purpose

A short, copy-pasteable template for handing a unit of work to a lower tier:

- **Orchestrator → mid** (`{{models.mid}}`): typical feature work.
- **Orchestrator → mechanical** (`{{models.mechanical}}`): mechanical edits on an explicit brief.
- **Orchestrator → an inspection role**: outside inspector, convention checker or diagnostician ([[agentic-workflow]] §Inspection roles).
- **Mid → mechanical**: the mid tier wrote the canonical pattern, the mechanical tier propagates it.

It keeps delegated tasks well-scoped, with explicit success criteria, and makes the delegate load the KB itself.

## Core Concepts

### The delegate loads the KB; the brief never paraphrases it

Every delegate, any tier, any harness, starts by reading `CLAUDE.md`, `project.yaml`, `{{kb.core_dir}}/00_INDEX.md` and `{{kb.project_dir}}/00_INDEX.md` **in its own checkout or worktree**, then lazy-loads the files the indexes route its task to. A session or agent started outside the repo root does not receive `CLAUDE.md` automatically, so the brief must say so explicitly.

The brief carries only three things the KB cannot know: **the task, the success criteria and the environment**. It never restates a KB rule; it points at it. Where the brief and the KB differ, the KB wins. A paraphrase drifts the moment the KB changes and hides which version the delegate actually followed.

The only exception is the outside-inspector role, which by design loads neither `CLAUDE.md` nor the KB; its brief says so.

## How It Works

### Template

```
Tier: <mid | mechanical | outside inspector | convention checker | diagnostician>
Complexity: <trivial | standard | judgment-adjacent — if truly judgment-heavy, don't delegate>
Review type: <none (blessed-canonical propagation) | delegator checkpoint | orchestrator review (new canonical / cross-layer / domain touch)>

Task: <one-sentence goal>

Success criteria:
- <criterion 1>
- <criterion 2>

Files likely affected:
- <path 1>
- <path 2>

Before anything else: read CLAUDE.md, project.yaml, {{kb.core_dir}}/00_INDEX.md and
{{kb.project_dir}}/00_INDEX.md in your checkout/worktree and lazy-load the KB files
the indexes route this task to. They override this brief where more specific.

Required reading (the delegator's starting hints, not a limit):
- {{kb.core_dir}}/03_STANDARDS/conventions.md
- <other KB file or active module>

Environment: <cloud sandbox | local workstation | CI runner> — cannot run here: <from §Environment capabilities>

Constraints:
- Surgical change only. Do not refactor adjacent code.
- Run `{{commands.build}}` and `{{commands.test_unit}}` before declaring done.

Report back with: loaded files, plan, diff summary, test outcome, three-bullet checkpoint.

For the mechanical tier: hand back to whoever delegated only if the checkpoint is non-clean
(any failing test, build error, file count beyond the planned set, or any uncertainty).
```

### What "good" looks like

- **Tier:** explicit. Forces the sender to decide whether this is really mechanical or needs the mid tier.
- **Goal:** one sentence. Not two, not a paragraph.
- **Success criteria:** testable, not aspirational. "Endpoint returns 200 with `ProductDto` for an existing id, 404 for a missing id, 422 for an invalid query."
- **Files likely affected:** paths only, never file contents.
- **KB first:** the opening instruction is mandatory (§Core Concepts).
- **Required reading:** ≤ 4 KB files for the mid tier, ≤ 2 for the mechanical tier, as hints on top of the delegate's own index lookup. If you need more, the task is too big or the tier is wrong: split it or escalate.
- **Environment:** name where the delegate runs and what it cannot do there, so it reports "not run, because …" instead of discovering the gap mid-task.
- **Constraints:** only the "don't do X" that the surrounding code and the KB do not already forbid.

### Picking the tier

Run the change against the rubric in [[agentic-workflow]] first. The default failure mode is over-assigning: mechanical work sent to the mid tier, or feature work sent to the orchestrator. Both burn quota reserved for judgment.

**Mechanical-tier checks** (delegate to the mechanical tier only if all are true). Read-only inspection (look, check, count, list, draft) goes to an inspection role without these checks; they gate **edit** tasks.

- The transformation is identical at every site (no per-site judgment).
- No new symbols, signatures or files are introduced.
- The change does **not** touch business logic in `{{solution.projects.application}}` or `{{solution.projects.domain}}`.
- The delegate needs to read ≤ 2 files to do the work.

If any check fails, send the task to the mid tier.

**Mid-tier checks** (delegate to the mid tier only if all are true):

- The task follows an existing pattern documented in the KB or visible in a reference file.
- Scope is bounded (typically ≤ 8 files, a single layer or a well-defined layer pair).
- No architecture decision is required.

If any check fails, the orchestrator does it directly.

### Environment capabilities

Each place an agent runs has different tools. A brief names the environment so the delegate knows up front what will not run. The cells below are the **typical** situation and must be confirmed per project: record the project's real values in its `build-and-run.md` overlay, and mark a cell **unknown** until someone has checked it. Whoever finds out updates the cell.

| Capability | Cloud sandbox (cloud routines, web sessions) | Local workstation | CI runner ({{git.host}}) |
|---|---|---|---|
| .NET SDK (`dotnet`, `{{solution.dotnet_version}}`) | Often missing or the wrong version; then build and tests are "not run" | Yes | Yes when the runner image installs it |
| Private package feeds | Often unreachable (no credentials) | Yes | Yes, with feed secrets |
| Docker daemon / Testcontainers | Usually not available | Depends on the machine; a hung daemon blocks container tests | Depends on the runner type |
| Database for integration suites | No | A throwaway local container or instance | A fresh database per run, if the pipeline provisions one |
| Git host CLI (`gh`, `az`, `glab`) | Partly: some APIs may be blocked by the sandbox proxy (e.g. GraphQL or log storage); prefer REST or the host's MCP tools | Yes | Yes |
| `pwsh` (KB checker) | unknown | Yes | Usually |
| Git history | Often a shallow clone: `git fetch --unshallow origin {{git.integration_branch}}` first | Full | Per checkout step (set fetch depth) |

Which suites each environment can run for the PR gate: [[release-process]] §PR gate.

## Examples

**Mid-tier brief:**

```
Tier: mid
Complexity: standard
Review type: orchestrator review (new canonical)

Task: Add GET /v1/products/{id} returning ProductDto.

Success criteria:
- 200 with ProductDto for an existing id; 404 for a missing id.
- At least {{conventions.min_scenarios_per_handler}} handler-test scenarios, all green.
- API client method mirrors the route exactly.

Files likely affected:
- {{solution.paths.application_features}} (Products)
- {{solution.paths.route_handlers}}
- {{solution.paths.api_clients}}

Before anything else: read CLAUDE.md, project.yaml and both 00_INDEX.md files ...

Environment: local workstation — cannot run here: integration suites (no database).

Report back with: loaded files, plan, diff summary, test outcome, three-bullet checkpoint.
```

### What "bad" looks like

- ❌ "Add the Product feature." No success criteria, no scope, no tier.
- ❌ "Do whatever is needed to make the dashboard better." A judgment task; do not delegate it.
- ❌ Pasting 200 lines of existing code instead of pointing at the file.
- ❌ Restating three KB rules in the brief "to be safe". Point at the file; the delegate loads it.
- ❌ Tier mismatch: a multi-file refactor with semantic implications sent to the mechanical tier, or a one-line constant rename sent to the mid tier.

## Trade-offs and Decisions

- **KB-first over a self-contained brief.** A self-contained brief is convenient for one task but forks the rules; the delegate loading the KB costs a few files and keeps one source of truth.
- **Environment in the brief.** Delegates that discover a missing SDK mid-task tend to either stall or claim success; naming it up front turns that into an honest "not run".

## Related Files

- [[agentic-workflow]] — routing rubric and inspection roles.
- [[tier-contracts]] — what each tier does with the brief; worked mechanical briefs.
- [[feature-implementation]] — the steps a feature brief usually covers.
- [[release-process]] — the PR gate and what each environment can test.
