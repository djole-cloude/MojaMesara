---
title: "TEMPLATE — Invariant: Short Rule Name"
category: "invariants/TEMPLATE-id"
tags: [invariant, TEMPLATE]
summary: "One specific sentence that restates the rule exactly as it reads in project.yaml → invariants[].rule."
---

# TEMPLATE — Invariant: Short Rule Name

> Delete this banner. An invariant is a **project rule that binds every change** and that an agent cannot derive from the code alone. It lives in `{{kb.project_dir}}/05_INVARIANTS/<id>.md`, where `<id>` matches the `id` of its entry in `project.yaml → invariants`. That entry carries the one-line `rule` (rendered as a Non-negotiable by CLAUDE.md, always in context), the `doc` path to this file, and the `scope` globs that tell the agent when to open it. Keep the YAML one-liner and the Purpose sentence below word-for-word identical.

<!-- FILL: Register it first:
invariants:
  - id: TEMPLATE-id
    rule: "One-line rule the agent must never break."
    doc: {{kb.project_dir}}/05_INVARIANTS/TEMPLATE-id.md
    scope: ["src/**"]
The checker fails when `doc` does not exist. Keep `scope` as narrow as the truth allows: a too-wide scope makes every task open this file, a too-narrow one lets a change slip past it. -->

## Purpose

<!-- FILL: First line: the rule, verbatim from project.yaml. Then one short paragraph: what goes wrong when it is broken (data corruption, wrong money, lost updates, a failed audit) and who notices. If nothing serious goes wrong, it is a convention, not an invariant: put it in the style guide instead. -->

> **Rule:** TEMPLATE — copy `invariants[].rule` here.

## Core Concepts

<!-- FILL: The terms the rule depends on, defined precisely. Name the exact types, columns, settings or helpers involved. -->

| Term | Meaning | Where |
|---|---|---|
| **TEMPLATE** | | `...` |

## How It Works

### The rule in full

<!-- FILL: The complete rule, including its edge cases. Numbered sub-rules if there are several. Say what is allowed, not only what is forbidden. -->

### Why

<!-- FILL: The reason in two to five sentences: the business fact, the legacy constraint or the incident that made this an invariant. Without the reason, someone "simplifies" it away. -->

### Where it applies

<!-- FILL: Explain the `scope` globs in words: which layers, folders, entities or endpoints. List known exceptions explicitly, each with its reason. -->

| Area | Applies | Note |
|---|---|---|
| | yes / no | |

### How it is enforced

<!-- FILL: Every mechanism that catches a violation, strongest first: compiler or analyzer, architecture test, unit or integration test, runtime guard (interceptor, filter), pre-commit pattern (`conventions.forbidden_patterns`), review checklist. Name the test class or file. If nothing enforces it automatically, say so and add the gap to the roadmap: an invariant held only by memory will break. -->

| Mechanism | What it catches | Where |
|---|---|---|
| | | |

### Common violations

<!-- FILL: The ways people (and agents) actually break it, as Symptom / Cause / Fix rows. Add a row each time a new violation is found in review. -->

| Symptom | Cause | Fix |
|---|---|---|
| | | |

## Examples

<!-- FILL: A short correct example and the matching wrong one, each under ten lines, with the real type names. Point at a real file that does it right. -->

```csharp
// Correct
```

```csharp
// Wrong — and why
```

## Trade-offs and Decisions

<!-- FILL: Alternatives that were considered and rejected, with the reason. When the invariant should be revisited (e.g. "once the legacy system stops writing to these tables"). Who may change it ({{project.owners.architect}}), and that a change updates project.yaml, this file and the enforcing tests in one PR. -->

## Related Files

- [[conventions]]
- [[gotchas]]
