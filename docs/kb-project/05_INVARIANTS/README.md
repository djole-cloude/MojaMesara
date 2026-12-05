---
title: "Invariants — How They Work"
category: "invariants/index"
tags: [invariants, index, non-negotiables, overlay]
summary: "What a project invariant is, how it is registered in project.yaml with id, rule, doc and scope, when an agent opens its doc, and the index of this project's invariants."
---

# Invariants — How They Work

## Purpose

An invariant is a **project rule that binds every change** and that an agent cannot derive from the code alone: a time-zone convention, a concurrency token, a tenant boundary, a legacy table nobody may write to. CLAUDE.md renders every invariant's one-line `rule` as a Non-negotiable, so it is always in context. The doc in this folder holds the reasoning, the scope, the enforcement and the common violations.

## Core Concepts

| Part | Where | Purpose |
|---|---|---|
| `id` | `project.yaml → invariants[].id` | Stable kebab-case name; equals this folder's file basename |
| `rule` | `project.yaml → invariants[].rule` | One line, always in the agent's context |
| `doc` | `project.yaml → invariants[].doc` | Path to the file in this folder; the checker fails when it is missing |
| `scope` | `project.yaml → invariants[].scope` | Globs; the agent opens the doc when a task touches a matching path |

### Invariant, convention or gotcha?

| It is ... | When |
|---|---|
| An **invariant** | Breaking it corrupts data, money, history or security, and a reviewer cannot spot it from the diff alone |
| A **convention** | It is about consistency and readability; breaking it is ugly but safe → style guide or core conventions |
| A **gotcha** | It is a trap of the tools, not a rule of the product → `04_STANDARDS/gotchas.md` |

## How It Works

1. Write the doc from core `_templates/invariant.md` as `05_INVARIANTS/<id>.md`.
2. Register it in `project.yaml`:

```yaml
invariants:
  - id: <id>
    rule: "One line, word-for-word the same as the doc's Purpose."
    doc: {{kb.project_dir}}/05_INVARIANTS/<id>.md
    scope: ["src/**"]
```

3. Add the enforcement: an architecture or integration test, a runtime guard, or a `conventions.forbidden_patterns` entry. An invariant that only memory enforces will break.
4. Run the checker; it confirms every `doc` exists.

Changing or removing an invariant needs {{project.owners.architect}}. The YAML entry, the doc and the enforcing tests change in one PR.

### Index of invariants

<!-- FILL: One row per entry in project.yaml → invariants. Keep the order of the YAML. -->

| Id | Rule (short) | Scope |
|---|---|---|
| | | |

## Trade-offs and Decisions

- The one-liner lives in the YAML so it is always loaded at near-zero cost; the doc is loaded only when the scope matches, which keeps context small.
- Fewer is better. Five well-enforced invariants beat twenty that nobody reads. Promote a rule to an invariant only after it has been broken, or when breaking it would be irreversible.

## Related Files

- [[invariant]]
- [[conventions]]
- [[core-principles]]
