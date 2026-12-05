---
title: "TEMPLATE — Replace With Clear Title"
category: "path-like/category"
tags: [tag1, tag2]
summary: "One specific sentence: what this file covers and when an agent should load it."
---

# TEMPLATE — Replace With Clear Title

> Delete this banner. Replace every `TEMPLATE` string and every `<!-- FILL: ... -->` comment with real content, then delete the comments. Do not add `version`, `last_updated` or a `## Change Log`: git tracks all of that. Omit any section that would stay empty.

<!-- FILL: Choose the folder first. Generic rules that hold for any project belong in {{kb.core_dir}} (never edited inside a project). Rules for one library choice belong in a module. Everything about this product belongs in {{kb.project_dir}}. A file with the same basename as a core file extends that core file; every other basename must be unique. -->

## Purpose

<!-- FILL: One short paragraph. Why does this file exist, what problem does it solve for the reader, and which task should make an agent load it? If the answer is "none", the file should not exist. -->

## Core Concepts

<!-- FILL: The named ideas the rest of the file leans on. Define each once here and refer to it by name elsewhere. A table works best:

| Concept | Meaning | Where it lives in code |
|---|---|---|
| **Name** | One line | `Acme.Application/{Feature}/...` |

In code paths and code blocks, `Acme` stands for {{solution.root_namespace}}. In a project overlay, write the real names instead. -->

## How It Works

<!-- FILL: The mechanics. Prefer tables, numbered flows and short code blocks over prose. Link to the real file for anything longer than about 30 lines instead of copying it. -->

```csharp
// Code samples show the shape. Link to the real file for the canonical version.
```

## Examples

<!-- FILL: Concrete, copy-pastable examples. For each: what it does, what to notice, when to use it. Point at a real file in the repo when one exists ("see `src/.../WorkOrderEndpoints.cs`"). -->

## Trade-offs and Decisions

<!-- FILL: What was chosen, what was rejected, and why. This is where institutional memory lives: agents and humans need the why, not only the what. A rule without its reason gets "simplified" away by the next refactor. If a decision deviates from a core rule, also record it in `project.yaml → overrides:`. -->

| Decision | Reason | Rejected alternative |
|---|---|---|
| | | |

## Related Files

<!-- FILL: `[[slug]]` links, where slug is the basename without `.md`. A dangling link marks a doc worth writing; the checker reports it. -->

- [[documentation-standards]]
