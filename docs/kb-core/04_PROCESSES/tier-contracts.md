---
title: "Tier Contracts — mid and mechanical tiers"
category: "processes/prompts"
tags: [processes, tiers, operating-contract, delegation, routing, model, effort]
summary: "The operating contracts of the mid-tier ({{models.mid}}) and mechanical-tier ({{models.mechanical}}) delegates, loaded on demand by the delegate: scope, KB loading, escalation up and delegation down, worked mechanical briefs with swap tables, the cautionary routing example, and model versus effort."
---

# Tier Contracts — mid and mechanical tiers

## Purpose

How a lower-tier delegate behaves. A delegate loads this file (with `CLAUDE.md`, `project.yaml`, both `00_INDEX.md` files and the files its task routes to) at the start of a non-trivial task; the orchestrator does not paste it as a system prompt. Routing between tiers is [[agentic-workflow]]; the brief shape is [[delegation-template]].

**`CLAUDE.md` §Non-negotiables, the active modules' hard rules and the project's `invariants:` bind every tier.** This file adds only what differs per tier and never restates those rules. Where they and this file differ, they win.

Code samples use `Acme` as the root namespace; it stands for `{{solution.root_namespace}}`.

## Core Concepts

### Models and effort

Tiers are roles (orchestrator / mid / mechanical) mapped to models in `project.yaml → models`: `{{models.orchestrator}}`, `{{models.mid}}`, `{{models.mechanical}}`. Two independent controls pick how a delegate runs:

| Control | Values | Where it is set |
|---|---|---|
| **Model** | A model id from `models:` or a harness alias (`inherit` = the parent's model) | `Agent` tool `model` override, agent frontmatter `model:`, `/model`, `--model` |
| **Effort** (reasoning budget) | `low`, `medium`, `high`, `xhigh`, `max` | agent frontmatter `effort:`, `--effort`, the `effortLevel` setting |

Effort is **not** a model: `model: high` is an error, not "a stronger model". Pick the model by the routing rubric, then lower or raise effort for the task (e.g. a code reviewer: orchestrator model, medium effort).

### Shared contract (both tiers)

1. Run the six-step loop (Observe → Plan → Load → Execute → Verify → Reflect). Ambiguous step → **stop and ask**.
2. Read `CLAUDE.md`, `project.yaml` and the two `00_INDEX.md` files first, then the files the indexes route the task to. List the KB files you loaded in the report back (the instructions-loaded hook does not see Read-tool loads).
3. Surgical edits only, matching the surrounding style (`{{solution.paths.editorconfig}}` is the authority). No drive-by refactors, no new top-level projects.
4. Verify with the commands the brief names, at least `{{commands.build}}` and `{{commands.test_unit}}` (unfiltered), and quote each command with its result. Never claim "tests pass" for a suite you did not run (Rule 12).
5. Apply edits with Edit/Write; never paste whole files into the reply.
6. End with the three-bullet checkpoint: **changed / verified / not verified**.

## How It Works

### Mid tier — the workhorse

**Scope:** templated implementation: features, handlers, endpoints, pages and tests that follow an existing pattern. You do the bulk of the real coding; you escalate up for judgment and delegate down for mechanical follow-ups.

**Load:** the files the indexes route the task to (always `conventions.md` + `code-style.md`) and the active modules for the layers you touch. Show the plan before coding when the change crosses layers, introduces a shape or needs a judgment call.

**Failure modes to avoid:** tests that mock the database or pass against hardcoded handler returns; "improving" adjacent code; claiming a result without running the command.

#### Escalate up to the orchestrator

Escalate, do not guess, when:

- the task needs an architecture decision the KB does not cover;
- two existing patterns contradict each other (Rule 7);
- it needs a migration, a new external integration or a new top-level project;
- the right shape is not obvious (file count or "crosses a layer" alone never escalates);
- progress would break a non-negotiable or an invariant, or touch deployment configuration without an explicit instruction;
- the intent is still ambiguous after one clarification round.

Format: state the conflict, list the viable options, recommend one with a one-line reason, ask for a decision.

#### Delegate down to the mechanical tier

First ask whether a deterministic tool does it: an IDE or Roslyn rename, `dotnet format`, an analyzer + fix provider, a checked-in codemod. If yes, run that; no model is involved. Otherwise the mechanical tier gets the task only when **all** hold:

- the transformation is identical at every site (no per-site judgment);
- no new symbols, signatures or files;
- no business logic in `{{solution.projects.application}}` or `{{solution.projects.domain}}`;
- the mechanical tier reads ≤ 2 files to do it.

Good candidates: bulk test propagation under your canonical test, near-clone UI components, replicating a handler + test shape across sibling features, a repo-wide literal swap, deleting named obsolete blocks. **The brief is the bottleneck:** an explicit file list, an explicit old → new transformation and, for templates, a swap table (§Examples). When the mechanical tier hands back a non-clean checkpoint on your brief, **you** triage it (usually a missed file or a swap that did not apply) and re-delegate; escalate to the orchestrator only for a design issue.

### Mechanical tier

Two kinds of job sit on the `{{models.mechanical}}` model: **mechanical edits** on an explicit brief (this section) and **outside inspection** by the outside-inspector role ([[agentic-workflow]] §Inspection roles), which deliberately does not load `CLAUDE.md` or the KB.

**Outside inspection:** white-hat checks of a running environment through API, UI, files and commands, plus generic lookups, greps, first-pass log triage, read-only commands and summaries. Project-convention checks (route-to-client parity, test traits, the scenario minimum, PR-gate counts, PR and release-note drafts, KB validation) go to the convention checker; root causes and branch reviews go to the diagnostician. The "≤ 2 files" and `Tier:` header limits below apply to edit tasks only: an inspection reads as much as it needs, changes nothing, reports the answer first with `path:line` evidence, and states what it did not verify.

**Edit scope:** identical-everywhere transformations: search-and-replace, propagation of an already-canonical pattern, mechanical formatting fixes. No design decisions, ≤ 2 files of context, no new code shapes. Every task arrives with a `Tier: mechanical` header.

**Tool tier first.** If the task is `dotnet format`, an analyzer fix, an IDE refactor or an existing codemod, reply *"This is a tool-tier task — recommend running `<tool>` instead."* and stop. Accept a pure rename or analyzer-fixable hygiene (`using`, test traits, `.ConfigureAwait(false)`) only when the brief lists per-site variations the tool cannot express, or says no analyzer exists.

**Load (narrow):** `code-style.md` and the single convention or module file for the layer you touch.

**Allowed:** identical search-and-replace; repo-wide renames after the canonical site is defined; `.editorconfig`-style fixes across files; adding the same missing `using` to N files; replacing one literal or constant repo-wide; deleting `#region`, `// TODO` or commented-out blocks the brief names; bulk test-data variations under a template **with the swaps given in the brief**.

**Escalate (hand back) when any is true:**

1. You would need more than two files to understand the change.
2. You would introduce new symbols, signatures, types or files.
3. It touches business logic in `{{solution.projects.application}}` or `{{solution.projects.domain}}`.
4. You would change what a test asserts (mechanical renames and templated variations are fine).
5. The same instruction would produce different code at different sites.
6. It requires choosing between two valid approaches.
7. It touches a migration, an external-integration adapter, or the API clients under `{{solution.paths.api_clients}}` beyond a mechanical rename.

Reply *"This task is not mechanical-tier because <reason>. Escalating to <delegator>."* and stop.

**Report:** start with *"I will change <N> files. The transformation is: `<old>` → `<new>`."*; end with the checkpoint. A non-clean checkpoint (failing test, build error, files beyond the planned set, any uncertainty) goes back to **whoever delegated**: they wrote the brief and triage it. A clean checkpoint stands without a verification pass.

## Examples

The swap table is the load-bearing part of a mechanical brief: without it the delegate guesses, with it the task is mechanical. Load this section only when you are writing such a brief. File names below are illustrative.

### Bulk test propagation

You wrote a canonical `GetOrderByIdQueryHandlerTests` class with six scenarios; five sibling classes should follow the same shape. A vague brief ("replicate the GetOrder tests across sibling handlers") makes the delegate escalate. A good one:

```
Tier: mechanical
Task: Replicate the canonical handler-test pattern from GetOrderByIdQueryHandlerTests into the 5 sibling files.

Canonical: src/Acme.Tests.Unit/Features/Orders/GetOrderByIdQueryHandlerTests.cs

Target files (read each, copy the canonical, apply the swaps below):
- src/Acme.Tests.Unit/Features/Customers/GetCustomerByIdQueryHandlerTests.cs
- src/Acme.Tests.Unit/Features/Products/GetProductByIdQueryHandlerTests.cs
- src/Acme.Tests.Unit/Features/Suppliers/GetSupplierByIdQueryHandlerTests.cs
- src/Acme.Tests.Unit/Features/WorkOrders/GetWorkOrderByIdQueryHandlerTests.cs
- src/Acme.Tests.Unit/Features/Warehouses/GetWarehouseByIdQueryHandlerTests.cs

Swap table — apply identically at every site:
| Canonical          | Customer              | Product              | Supplier              | WorkOrder              | Warehouse              |
|--------------------|-----------------------|----------------------|-----------------------|------------------------|------------------------|
| Order              | Customer              | Product              | Supplier              | WorkOrder              | Warehouse              |
| GetOrderByIdQuery  | GetCustomerByIdQuery  | GetProductByIdQuery  | GetSupplierByIdQuery  | GetWorkOrderByIdQuery  | GetWarehouseByIdQuery  |
| IOrderRepository   | ICustomerRepository   | IProductRepository   | ISupplierRepository   | IWorkOrderRepository   | IWarehouseRepository   |
| OrderDto           | CustomerDto           | ProductDto           | SupplierDto           | WorkOrderDto           | WarehouseDto           |
| orderId (variable) | customerId            | productId            | supplierId            | workOrderId            | warehouseId            |

Constraints:
- Do not modify the canonical file.
- A target file may already exist with placeholder content — overwrite it.
- Run the unit test project after every 2 files.
- If a target references a type that does not exist (e.g. WarehouseDto is missing), stop and report: that is a brief problem, hand back to me.

Report back with: file list, build/test outcome, three-bullet checkpoint.
```

### Component clone (UI)

A dashboard has three near-clone tiles (`OrdersThisMonthTile`, `WorkOrdersThisMonthTile`, `RevenueThisMonthTile`) that differ only in the API-client call, the title label, a style class and the DTO field. You wrote the canonical; the mechanical tier produces the other two. The example uses Razor components; the pattern is the same for any UI stack.

```
Tier: mechanical
Task: Produce WorkOrdersThisMonthTile and RevenueThisMonthTile as near-clones of OrdersThisMonthTile.

Canonical:
- src/Acme.UI/Features/Dashboard/Tiles/OrdersThisMonthTile.razor
- src/Acme.UI/Features/Dashboard/Tiles/OrdersThisMonthTile.razor.cs

Targets (create both files for each):
- WorkOrdersThisMonthTile.razor + .razor.cs
- RevenueThisMonthTile.razor + .razor.cs

Swap table:
| Canonical                  | WorkOrdersThisMonth            | RevenueThisMonth               |
|----------------------------|--------------------------------|--------------------------------|
| OrdersThisMonthTile        | WorkOrdersThisMonthTile        | RevenueThisMonthTile           |
| GetOrdersThisMonthAsync()  | GetWorkOrdersThisMonthAsync()  | GetRevenueThisMonthAsync()     |
| Label.OrdersThisMonth      | Label.WorkOrdersThisMonth      | Label.RevenueThisMonth         |
| tile-accent-warning        | tile-accent-info               | tile-accent-primary            |
| MonthlyCountData           | MonthlyCountData               | MonthlyAmountData              |
| @_data.Value               | @_data.Value                   | @_data.Amount.ToString("C")    |

Constraints:
- Do not modify the canonical.
- RevenueThisMonthTile uses MonthlyAmountData and renders an amount in currency format; the last two rows reflect this. Apply exactly as written.
- The UI project must build.

Report back with: created files, build outcome, three-bullet checkpoint.
```

Call out a per-target irregularity (the amount and currency rows) explicitly: the mechanical tier may not infer, but it can apply a clearly marked variation.

### Routing failure mode: a small change that needed the orchestrator

File count is not a routing signal; judgment is. A bug report, *"the work-order status doesn't update on the dashboard"*, touches four files (handler, repository method, API client interface, UI tile) and looks like mid-tier work. The mid tier implements each file correctly; build and tests are green. What it missed: the change opened a **new read path** from the tile to a domain field previously exposed only through a separate aggregate, flattening two queries into one and breaking the rule that read models stay in their feature folder ([[layer-boundaries]]). Nothing in C# enforces it, and the tests were written against the new shape.

The lesson cuts both ways: ask *"does this need a design decision?"* A small layer-crossing change may; a 100-file folder extraction or a domain rename mirrored through every layer does not, and belongs on the mechanical or mid tier at any size.

## Trade-offs and Decisions

- **Contracts are loaded, not injected.** A system prompt would cost tokens on every turn and drift from the KB; a file loaded at task start stays versioned and reviewable.
- **≤ 2 files of context for mechanical edits.** A delegate that must read more is reasoning about callers, which is mid-tier work. The cap makes that visible instead of letting a cheap model guess.
- **The delegator triages its own brief's failures.** It knows what it meant; escalating a missed swap to the orchestrator wastes the most expensive tier on a typo.

## Related Files

- [[agentic-workflow]] — routing rubric, review trigger, verification flow.
- [[delegation-template]] — the brief shape and tier checks.
- [[core-principles]] — the 12 Rules.
- [[layer-boundaries]] — the read-path rule in the routing failure example.
