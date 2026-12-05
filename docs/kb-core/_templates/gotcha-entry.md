---
title: "TEMPLATE — Gotcha Entry"
category: "templates/gotcha"
tags: [template, gotchas]
summary: "The shape of one gotcha: a Symptom / Cause / Rule row, plus the long form for traps a single row cannot carry, and where each gotcha belongs."
---

# TEMPLATE — Gotcha Entry

> This is not a file to copy whole. It shows how to add **one** entry to a `gotchas.md`. A gotcha is a durable lesson that is not derivable from the code and that has burned at least one session. If it is derivable from the code in 30 seconds, it is not a gotcha. If it is a rule everyone must follow on every change, it is an invariant or a convention.

## Purpose

Gotchas save the next session the hours the last one lost. A good entry lets a reader who sees the symptom find the row by searching for the exact error text, understand the cause in one sentence, and apply the rule without further research.

## Core Concepts

| Part | What to write |
|---|---|
| **Symptom** | What the reader sees, with the **exact** error text or exception type, so a search finds it. Include where it shows up ("only on PostgreSQL", "only after a package bump", "only in CI"). |
| **Cause** | The mechanism in one or two sentences. Not "a bug", but why the framework behaves that way. |
| **Rule** | The action that avoids or fixes it, stated as an instruction. Name the helper, setting or test that enforces it, if any. |

### Where an entry belongs

| The trap is caused by | Put it in |
|---|---|
| .NET, C#, EF Core, Blazor or tooling in general, true for any project | core `03_STANDARDS/gotchas.md` (via a template PR, never edited inside a project) |
| One library choice (the CQRS library, the UI component library, the ORM) | that module's `## Gotchas` section |
| This product: its schema, legacy data, hosting, integrations, conventions | `{{kb.project_dir}}/04_STANDARDS/gotchas.md` |

The overlay `gotchas.md` has the same basename as the core one, so it **extends** it: agents load both. Do not repeat a core entry in the overlay; add only what is specific to the project.

## How It Works

### Short form — one table row (default)

Add a row to the table of the matching area (build and tooling, persistence, UI, auth, tests, ...):

```markdown
| Symptom | Cause | Rule |
|---|---|---|
| `InvalidOperationException: The LINQ expression ... could not be translated` | A method returning `IQueryable` is called inside a `.Select(...)` projection | Inline the subquery into the projection; never materialise mid-query |
```

### Long form — when a row is not enough

Use it when the trap has several symptoms, a non-obvious diagnosis, or a fix with steps. Add an H3 under the area section:

```markdown
### Short name of the trap

**Symptom.** Exact error text; where and when it appears.

**Cause.** The mechanism, in two to four sentences.

**Rule.** What to do, as numbered steps if needed. Which test or guard catches it.

**Seen in.** The file, feature or kind of change where it happened (no issue numbers that only make sense today).
```

## Examples

| Symptom | Cause | Rule |
|---|---|---|
| `dotnet build` appears to fail with a truncated log and no error | Build output piped into `head` or `Select-Object -First N` ends the build process early | Redirect build output to a file, then filter the file |
| `DbUpdateConcurrencyException` on the second save of a refreshed entity | The client refreshed the entity but did not copy the new concurrency token into its edit model | Re-patch the concurrency token after every refresh |

## Trade-offs and Decisions

- Tables over prose: readers scan gotchas under stress, and a row is searchable.
- Exact error text over paraphrase: the reader searches for what the screen shows.
- No dates and no ticket numbers in the entry: they rot, and git history already has them.
- A gotcha that keeps recurring should become an automated check (analyzer, architecture test, pre-commit pattern in `conventions.forbidden_patterns`). Then the row says which check catches it.

## Related Files

- [[gotchas]]
- [[documentation-standards]]
