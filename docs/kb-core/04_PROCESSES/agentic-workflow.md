---
title: "Agentic Workflow — orchestrator, mid and mechanical tiers"
category: "processes/workflow"
tags: [processes, agentic, tiers, routing, orchestration, triage]
summary: "How the three model tiers ({{models.orchestrator}} orchestrator, {{models.mid}} mid tier, {{models.mechanical}} mechanical tier) split work on {{project.name}}: routing rubric, cost discipline, review trigger, verification flow, fast path, triage scoring and anti-patterns."
---

# Agentic Workflow — orchestrator, mid and mechanical tiers

## Purpose

One page on using the three-tier setup efficiently. Each tier has a job; route every task to the **cheapest tier that can do it correctly**, and prefer a deterministic tool over any tier.

## Core Concepts

### Tiers are roles, not model pins

| Tier | Model (`project.yaml → models`) | Job |
|---|---|---|
| **Orchestrator** | `{{models.orchestrator}}` | Orchestrates, routes, makes architecture calls, owns changes that need genuine design judgment: conflicting patterns, new shapes, ambiguous intent, migrations, new integrations |
| **Mid** | `{{models.mid}}` | Default workhorse for feature work that follows an established pattern |
| **Mechanical** | `{{models.mechanical}}` | Identical search-and-replace edits on an explicit brief; self-verifies; escalates only on a non-clean state |
| **Tool** (no model) | — | `dotnet format`, Roslyn analyzers and fix providers, IDE refactors, checked-in codemods (Rule 5) |

When models change, only `models:` in `project.yaml` changes; nothing in this KB does. The orchestrator role may run on a newer model than the one named; the role mapping still holds.

**Judgment is the trigger, not scope and not layer alone.** A 100-file mechanical extraction is mechanical-tier work. A no-brainer cross-layer rename or a trivial domain field tweak is also mechanical-tier work. A 3-file change where the *right shape is unclear* is the orchestrator's.

Flow: the orchestrator delegates down to the mid tier (features) or the mechanical tier (edits on an explicit brief). The mid tier can delegate down to the mechanical tier. Each tier self-verifies; failures bubble back to whoever delegated. The orchestrator re-verifies mechanical output only when its checkpoint is non-clean. The KB is loaded on demand by every tier and is the single source of truth for conventions.

### Inspection roles

Read-only work (look, check, count, list, draft) has three generic roles. A project may wire them as named agents in `.claude/agents/`, or spawn a plain subagent with the matching model and effort:

| Role | Model / effort | Knows the project? | Typical jobs |
|---|---|---|---|
| **Outside inspector** | `{{models.mechanical}}`, medium effort | No, on purpose: does not load `CLAUDE.md` or the KB | White-hat checks of a running environment as a stranger (API, UI, files, commands), generic lookups, greps, first-pass log triage, summaries, short drafts |
| **Convention checker** | `{{models.mid}}`, low effort | Yes | Project-convention checks, PR-gate runs with counts, PR and release-note drafts, KB validation runs, staleness checks |
| **Diagnostician** | `{{models.mid}}`, high effort; read-only | Yes | Root cause of failures nobody understands yet; review of an agent branch before a PR. Writes findings, never code |

None of them does security assessments, architecture or design calls, cross-cutting refactors that need caller reasoning, or anything that writes to production. Those stay with the mid tier or the orchestrator.

### Cost discipline

Per-tier cost matters. The failure mode is sending mechanical work to the mid tier or the orchestrator and burning the upper-tier quota. Before delegating, ask: *what is the cheapest tier that can do this correctly?*

**Before any mechanical-tier delegation, the delegator must check: is this `dotnet format`, a Roslyn analyzer, an IDE refactor or a codemod already in the repo? If yes, run that; no model is involved.** When the same mechanical task shows up a second time, promote it to a checked-in codemod so the next occurrence skips the LLM entirely.

## How It Works

### Which tier

| Task | Send to |
|---|---|
| "How should we model X?" / "Is this the right layer?" | Orchestrator |
| "What pattern do we use for Y?" | Orchestrator (routes to KB) |
| Change requiring genuine design judgment (new shape, conflicting patterns) | Orchestrator, directly |
| Cross-layer or domain change where the *design* needs reasoning | Orchestrator |
| Large but mechanical refactor (folder extract, file split, repo-wide rename), even cross-layer | Mechanical, any file count |
| No-brainer cross-layer or domain edit (add a field, rename, mirror a value through layers) | Mechanical or mid, not the orchestrator |
| Migration, new external integration, new project | Orchestrator |
| "Add a Get/Save/Delete endpoint for Order" | Mid |
| "Wire up a new page that calls /v1/orders" | Mid |
| "Write the first unit test for handler X" | Mid |
| "Refactor this 80-line method" | Mid (orchestrator reviews) |
| "Copy that test pattern across 10 input variations" | Mechanical (mid wrote the template) |
| Rename a symbol across the repo after the canonical site is defined | Mechanical |
| Apply an `.editorconfig` fix across many files | Mechanical, or the tool |
| Replace constant X with constant Y repo-wide | Mechanical |
| "Why are these two patterns different?" | Orchestrator |
| Find files, symbols or callers; grep for a literal | Outside inspector |
| First-pass CI or test-log triage (failing tests + first errors) | Outside inspector; root cause goes to the diagnostician |
| Route-to-client parity, test trait and `{{conventions.min_scenarios_per_handler}}`-scenario checks | Convention checker |
| Collect test counts for the PR body (gate run) | Convention checker |
| Draft a PR description or release notes from `git log` | Convention checker |
| KB link and frontmatter validation, doc staleness check | Convention checker |
| Outside check of the running test environment | Outside inspector |
| Review of an agent branch before a PR; root cause of an unexplained failure | Diagnostician |
| "Plan a multi-feature migration" | Orchestrator → splits into mid and mechanical tasks |

Rule of thumb: **judgment and design → orchestrator. Templated implementation → mid. Pure search-and-replace → mechanical.** And for read-only work: **outside inspector when it needs no project knowledge; convention checker when it needs the project; diagnostician for root cause and branch reviews.**

### Quick routing rubric

| Question | Yes → tier |
|---|---|
| Does the change require an architecture decision or a judgment call (new shape, conflicting patterns)? | **Orchestrator** |
| Does it cross layers or touch `{{solution.projects.domain}}` in a way that requires *design reasoning*? | **Orchestrator** |
| Is it a large but mechanical refactor with one identical transformation at each site? | **Mechanical** (any file count, even cross-layer) |
| Is it a no-brainer cross-layer or domain edit (mirror a field, rename, trivial wiring)? | **Mechanical / mid**, not the orchestrator |
| Is it a new feature, handler, endpoint or page following an existing pattern? | **Mid** |
| Does the task need understanding of the surrounding code or callers? | **Mid** |
| Is the transformation identical at every site, with no semantic judgment? | **Mechanical** |
| Has a higher tier already defined the canonical pattern, and the job is to propagate it? | **Mechanical** |

### Orchestrator review trigger

The orchestrator does **not** review every pattern-follow diff. It reviews:

- **New canonical**: the first instance of any new shape, the first handler in a new feature folder, the first endpoint that touches a new layer pair. Once blessed, later propagations of that template are not re-reviewed.
- **Cross-layer changes**: any diff that adds a code path between two layers (handler ↔ API client ↔ UI counts even if it is one file in each).
- **New-shape changes**: anything that isn't 1:1 with an existing pattern.
- **Domain touches**: anything in `{{solution.projects.domain}}`, or anything that adds or modifies an aggregate, value object or domain event.

Propagations of an already-blessed canonical are accepted on the lower tier's own checkpoint. That is the trade: full attention on canonicals, none on their clones.

### Verification flow

- **Orchestrator** verifies its own work and reviews mid-tier output on non-trivial scope.
- **Mid** runs the full loop, self-verifies the build and the unit suite (unfiltered), reports a three-bullet checkpoint. The orchestrator reviews the diff.
- **Mechanical** runs the build and the unit suite and writes its own checkpoint. **It hands back only when the checkpoint is non-clean** (any failing test, build error, file count beyond the planned set, or any uncertainty). Clean mechanical checkpoints stand without an orchestrator pass.

### The shared six-step loop (all tiers)

1. **Observe**: restate the goal in one sentence.
2. **Plan**: list the files that will change.
3. **Load KB**: open the relevant files from `{{kb.core_dir}}`, active modules and `{{kb.project_dir}}`. State what was loaded. The mechanical tier's budget is tight: typically `code-style.md` plus the one relevant convention file.
4. **Execute**: surgical edits.
5. **Verify**: `{{commands.build}}` and `{{commands.test_unit}}` (unfiltered).
6. **Reflect**: three bullets, changed / verified / not verified.

Canonical definition: [[core-principles]]. Every delegation carries a `Tier:` field ([[delegation-template]]); what each tier does with it: [[tier-contracts]].

### Fast path: when to skip the full loop

The full loop exists for substantial work; it is overhead for trivial turns.

**Fast-path-eligible** (skip *Load KB* and *Reflect*; collapse Observe and Plan into one sentence):
- Question answering with no file edits ("what does X do?", "where is Z defined?").
- A single-line edit with obvious correctness (typo, literal swap, missing semicolon).
- Confirming a fact from the project tree (file count, directory listing, git status).
- Re-running a build or test the user just asked about.

**Not fast-path-eligible** (run the full loop):
- Anything that introduces or removes a symbol, type or file.
- Anything touching business logic in `{{solution.projects.application}}` or `{{solution.projects.domain}}`.
- Anything that crosses a layer boundary.
- Anything where the orchestrator review trigger would fire.
- Anything framed as non-trivial, or where the answer is non-obvious.

Rules 7 and 12 apply on the fast path too. When in doubt, run the full loop: an unnecessary checkpoint is cheap, a silently missed convention is not.

### Routing failure modes

File count is **not** in the rubric. Cross-layer and domain touches are *signals* of possible judgment, not automatic escalations. The real orchestrator trigger is: **does this require a design decision?** The inverse also holds: a *small* layer-crossing change can still need the orchestrator if the right shape is unclear. Worked example: [[tier-contracts]] §Routing failure mode.

### Triage scoring: reviews and change proposals

Every review (`/code-review`, the `code-reviewer` agent, a PR review, an audit) and every list of proposed changes scores each issue before anything is fixed:

| Score | Scale | Meaning |
|---|---|---|
| **Value** | 1 (low) – 5 (high) | What fixing it buys: correctness, data safety, user impact, removed risk |
| **Effort** | 1 (low) – 5 (high) | Work to fix and verify it, tests included |
| **Risk** | 1 – 4 | Chance the fix itself breaks something (1 = isolated, 4 = shared behaviour, data or schema) |

- **Fix only issues with Value ≥ 4, Effort ≤ 2 and Risk ≤ 2.** Work through them highest Value first, re-score what is left after each fix, and **stop when no issue remains above the threshold**.
- Everything below the threshold is still **reported** with its three scores (Rule 12) and left for a human to decide; it is never fixed silently and never dropped from the report.
- Show the scores in the output, e.g. `V5 E1 R1 — missing null check in OrderMapper.MapToDto`.

### Harness capabilities this workflow relies on

- **Subagent with a model override** (`Agent` tool `model`, or agent frontmatter `model:`): spawning a lower tier from the orchestrator or a mid-tier parent. If a model id is rejected, check the harness's current model list and update `models:`.
- **Path-scoped rules** (`.claude/rules/*.md` with `paths:` frontmatter): load when a matching file is read or edited, and again after compaction. Each holds a few hard rules and links its canonical KB file, which wins on any difference. `CLAUDE.md` also reloads after compaction.
- **Agent frontmatter** (`.claude/agents/*.md`): `tools`, `disallowedTools`, `model`, `effort`, `maxTurns`, `background`. `model` takes an alias or id; `effort` is a separate reasoning-budget control ([[tier-contracts]] §Models and effort). A reviewer agent runs on the orchestrator's model with `disallowedTools: Write, Edit`, so it reports and the caller fixes.
- **Instructions-loaded log** (`harness.hooks.instructions_loaded_log`): records every loaded `CLAUDE.md` or rules file with its load reason. It does not see KB files read with the Read tool, which is why briefs ask the receiver to list them.
- **Saved workflows** (`.claude/workflows/<name>`): scripts that fan work out to many agents with deterministic control flow. A script cannot read the clock or the filesystem, so dates and paths come in through `args` and the caller saves the result. The KB audit is one ([[kb-audit]]).

## Examples

**"Add a GET /v1/products/{id} endpoint, then expose it in 5 sibling features."**

1. The orchestrator reads the request and decides the mid tier handles the canonical Product endpoint.
2. The mid tier replies: `Loaded: conventions.md, code-style.md, feature-implementation.md, modules/api/{{stack.api}}.md, modules/cqrs/{{stack.cqrs}}.md`.
3. It writes the query + handler, the route handler, the endpoint registration, the API client method and `{{conventions.min_scenarios_per_handler}}` unit-test scenarios.
4. It runs `{{commands.build}}` and `{{commands.test_unit}}` (unfiltered) and reports the three-bullet checkpoint. The orchestrator reviews it as a new canonical.
5. The mid tier delegates: *"Tier: mechanical — copy this pattern into Customer, Supplier, Warehouse, Vehicle and WorkOrder. Files: listed. Tests: replicate ProductTests verbatim with the swap table."*
6. The mechanical tier does the five replications, runs build and tests, reports a clean checkpoint. No orchestrator pass is needed.
7. A human opens the diff and verifies: minutes, not hours.

## Trade-offs and Decisions

- **No tier-mix targets and no hand-kept tier log.** Route each task by the rubric. If the split ever needs measuring, use the harness telemetry (Claude Code's OpenTelemetry export: the `model` attribute on the `claude_code.token.usage` metric), not counts the agent writes.
- **Canonicals get full review, clones none.** Reviewing every propagation would cost more than the defects it catches; reviewing no canonical would let a wrong shape be copied everywhere.
- **Inspection roles are split by knowledge, not by size.** An outsider finds what a stranger sees; an insider checks conventions. Mixing the two produces checks that are neither independent nor informed.

### Anti-patterns

- ❌ Pasting big code samples into the prompt. Point the lower tier at file paths.
- ❌ Sending mechanical work to the mid tier or the orchestrator. Burns quota reserved for judgment.
- ❌ Sending mid-tier work to the mechanical tier. It can't reason about callers; you get half-broken code.
- ❌ Routing by file count. Judgment, layer-crossing design and new shapes are the signals; mechanical extractions and renames belong on the mechanical tier at any size.
- ❌ Asking the mid or mechanical tier open-ended design questions.
- ❌ Letting any tier declare "done" without quoting the build and test outcome. Always require the checkpoint.
- ❌ Running the full loop on fast-path-eligible tasks.
- ❌ Editing KB files casually. They are the contract; treat changes like code review. Never edit `{{kb.core_dir}}` locally: put the change in the overlay or upstream in the template.

### Extending the knowledge base

Follow the `kb-curator` skill: add the file with frontmatter and sections under `{{kb.project_dir}}` (or upstream in the template for core), update the manifest and TOC, and add a routing row to the matching `00_INDEX.md` only when the file answers a task no row covers yet. Link it from [[feature-implementation]] when it affects feature work.

### After a major model release

1. Audit `CLAUDE.md`, `.claude/` and the KB for prompt scaffolding (`/doctor prompt-audit` where the harness offers it).
2. Remove scaffolding the new model no longer needs (prose rules it follows unprompted, workarounds for old failure modes); keep the rules that CI or a hook enforces.
3. Update `models:` in `project.yaml`.
4. Re-run the `kb-curator` evals if the project has them, and run the KB audit by hand on `{{models.orchestrator}}` ([[kb-audit]]).

## Related Files

- [[core-principles]] — the 12 Rules and the loop.
- [[tier-contracts]] — the mid and mechanical operating contracts, worked briefs.
- [[delegation-template]] — the brief shape and tier checks.
- [[feature-implementation]] — the loop applied to a feature.
- [[kb-audit]] — the periodic instruction-health audit.
