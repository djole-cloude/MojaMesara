---
title: "TEMPLATE — ADR: Decision in a Few Words"
category: "architecture/decisions"
tags: [adr, decision, TEMPLATE]
summary: "One specific sentence stating the decision itself, not the topic: 'X is used for Y because Z'."
---

# TEMPLATE — ADR: Decision in a Few Words

> Delete this banner. An architecture decision record captures **one** significant decision: one that is expensive to reverse, that a newcomer would question, or that deviates from a core rule. It lives in `{{kb.project_dir}}/02_ARCHITECTURE/decisions/` as `adr-NNN-short-slug.md` (numbers are never reused). An accepted ADR is not edited to change its decision: write a new ADR that supersedes it and set the old one's status to Superseded. If the decision overrides a core rule, also add an entry to `project.yaml → overrides:` that points to this file.

## Purpose

<!-- FILL: The decision in one or two sentences, then the status line. -->

**Decision:** TEMPLATE.

| Status | Decided by | Supersedes | Superseded by |
|---|---|---|---|
| Proposed / Accepted / Superseded / Rejected | role, e.g. {{project.owners.architect}} | ADR-NNN or — | ADR-NNN or — |

## Core Concepts

### Context

<!-- FILL: The situation that forced a decision: the problem, the constraints (legacy system, team size, hosting, regulation, deadline), and the forces pulling in different directions. Facts, not arguments. A reader in two years must understand why this was hard. -->

### Decision drivers

<!-- FILL: The criteria the options were judged on, most important first. -->

1. TEMPLATE

## How It Works

<!-- FILL: What the decision means in practice: which projects, layers or modules it touches, which rule agents now follow, which `stack.*` or `conventions.*` value in project.yaml reflects it. Short code shape if it helps. -->

## Examples

<!-- FILL: Where the decision is visible in the code: one or two real files that show it applied. -->

## Trade-offs and Decisions

### Options considered

<!-- FILL: Every serious option, including the chosen one, scored against the drivers. -->

| Option | Pros | Cons | Verdict |
|---|---|---|---|
| A — chosen | | | Accepted |
| B | | | Rejected: reason |

### Consequences

<!-- FILL: What becomes easier, what becomes harder, what new risks appear, and what follow-up work it creates. Be honest about the costs: they are the reason the decision may be revisited. -->

- **Positive:**
- **Negative:**
- **Follow-up:**

### Revisit when

<!-- FILL: The concrete condition that should trigger a new ADR, e.g. "the legacy system stops writing to the shared tables", "a second tenant needs isolated data". -->

## Related Files

- [[clean-architecture]]
- [[core-principles]]
