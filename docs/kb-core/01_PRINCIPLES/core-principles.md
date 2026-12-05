---
title: "Core Principles — The 12 Rules"
category: "principles"
tags: [principles, rules, agentic-loop, method]
summary: "The twelve non-negotiable rules every agent and every human contributor follows on {{project.name}}, plus the six-step agentic loop (Observe, Plan, Load, Execute, Verify, Reflect) that every non-trivial task runs."
---

# Core Principles

## Purpose

These rules apply to every agent and every contributor, regardless of seniority or model tier. They exist to protect the codebase from drift, silent assumptions and well-intentioned but corrosive "improvements". If a rule conflicts with what feels cleaner, **the rule wins**; disagreement is a separate conversation.

They are the heart of the method. Every other file in `{{kb.core_dir}}` and `{{kb.project_dir}}` applies them to a specific area; none of them overrides them. A project may record a deliberate deviation from a core rule in `project.yaml → overrides:`, but never from Rule 7 or Rule 12.

## Core Concepts

### The 12 Rules

1. **Think Before Coding.** No silent assumptions. Surface trade-offs. Push back when a simpler approach exists.
2. **Simplicity First.** Minimum code that solves the problem. No speculative features. No abstractions for single-use code.
3. **Surgical Changes.** Touch only what you must. No "improvements" to adjacent code, comments or formatting.
4. **Goal-Driven Execution.** Define success criteria. Loop until verified.
5. **Prefer deterministic tools over the LLM.** If `dotnet format`, a Roslyn analyzer, an IDE refactor or a checked-in codemod script can apply the change, run that; no LLM tier is involved. Promote a transformation to a checked-in codemod the second time a mechanical-tier task does it.
6. **Load only what you can justify.** Open the files your task actually needs. Don't `Read` to be safe. The modular KB exists so you load two or three files, not a dozen.
7. **Surface conflicts, don't average them.** Two contradicting patterns → pick the more recent / more tested, explain why, flag the other.
8. **Read before you write.** Open the file, its callers, the shared utilities. Don't add to code you don't understand.
9. **Tests verify intent, not just behavior.** A test must fail when business logic breaks, not when implementation details change.
10. **Checkpoint after every significant step.** Summarize: done / verified / left. Don't continue from a state you can't describe back.
11. **Match the codebase's conventions, even if you disagree.** Disagreement is a separate conversation. Don't fork silently.
12. **Fail loud.** "Tests pass" is wrong if you skipped any. Default to surfacing uncertainty.

Two rules override everything, even on the fast path ([[agentic-workflow]] §Fast path): **Rule 7** and **Rule 12**.

### The agentic loop (Observe → Plan → Load → Execute → Verify → Reflect)

Every non-trivial task runs this loop:

1. **Observe.** Restate the goal in one sentence. List explicit success criteria. If they are missing → ask.
2. **Plan.** Identify the files to touch and the order. If the change requires a real judgment call (new shape, conflicting patterns, ambiguous intent), surface the plan first. Neither file count nor "crosses a layer" alone is a trigger: a large mechanical refactor, or a no-brainer cross-layer rename, is still a single decision.
3. **Load.** Open the relevant knowledge-base files: the core file the index routes to, each active stack module it names, and the overlay file with the same basename. **Skipping this step is a failure.** If the harness logs loaded instruction files (`harness.hooks.instructions_loaded_log`), that log shows which `CLAUDE.md` and rules files loaded; subagents list the KB files they read in their report ([[delegation-template]]).
4. **Execute.** Surgical edits. Match existing style. No drive-by refactors.
5. **Verify.** Run `{{commands.build}}` and the targeted tests. Quote the exact commands and results.
6. **Reflect.** Three bullets: what changed / what is verified / what is **not** verified.

If any step is ambiguous, **stop and ask**. Silent assumptions are the largest defect source in any codebase an agent works on.

### Configuration is a fact, not a guess

Every double-brace placeholder in this KB resolves from `project.yaml`. A key that is missing or empty when the task needs it is a Rule 12 event: say which key is missing and ask. Never substitute a plausible value.

## How It Works

- **Before** you write: state the goal and load the relevant `.md` files (step 3 of the loop).
- **During**: match style, keep changes surgical, checkpoint after every significant step (Rule 10).
- **After**: run the build and tests, then write the three-bullet checkpoint.

| Situation | Rule that decides |
|---|---|
| Two existing patterns contradict each other | 7: pick the more recent / more tested, say why, flag the other |
| A suite could not run in this environment | 12: report it as "not run, because …", never as passed |
| A cleaner design exists but the code does it differently | 11: follow the code; propose the change separately |
| The same mechanical edit is requested a second time | 5: turn it into a codemod or analyzer fix |
| You want to open a file "just in case" | 6: don't; name why you need it first |
| The brief is ambiguous after one clarification round | Loop step 1: stop and ask |

## Examples

**Checkpoint after a change (Rule 10, loop step 6):**

```
- Changed: added GetOrderByIdQuery + handler, route handler, API client method, 6 unit tests.
- Verified: `{{commands.build}}` (0 warnings, 0 errors); `{{commands.test_unit}}` (412 passed, 0 failed, 0 skipped).
- Not verified: integration tests (need a live database, not available here); UI not clicked through.
```

**Surfacing a conflict (Rule 7):**

```
Two patterns for loading a Customer with its orders: CustomerQueries uses a projection,
OrderQueries uses eager loading. Following the projection (newer, covered by tests,
matches the ORM module). Flagging OrderQueries for a separate change.
```

## Trade-offs and Decisions

- **Rule 5 (deterministic tools first)** means "no LLM tier" is itself a valid tier choice. The tool path (`dotnet format`, Roslyn analyzers, IDE refactors, checked-in codemods) is checked *before* delegating to the mechanical tier.
- **Rule 6 (load only what you can justify)** is enforced by the modular KB: load a few files, not a dozen. The orchestrator may ask "why did you read that?"; an agent that can't answer has failed the rule.
- **Rule 11 (match conventions)** sometimes conflicts with "best practices" from outside the project. The convention wins. If a convention is wrong, change it deliberately and update the relevant doc, or record an `overrides:` entry for a core rule.
- **Rules 7 and 12 are never overridable.** Every other rule can be refined by a project; these two are what makes a refinement visible in the first place.

## Related Files

- [[agentic-workflow]] — how the orchestrator, mid and mechanical tiers split the work.
- [[tier-contracts]] — operating contracts for the mid and mechanical tiers, loaded on demand.
- [[delegation-template]] — the brief shape when handing work to a lower tier.
- [[feature-implementation]] — the loop applied end to end to add a feature.
