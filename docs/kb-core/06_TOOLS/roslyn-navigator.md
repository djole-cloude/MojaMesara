---
title: "Roslyn Navigator — MCP Tool Usage Guide"
category: "tools/mcp"
tags: [tools, mcp, roslyn, navigation, diagnostics]
summary: "When and how to use the Roslyn navigator MCP server (active when tools.roslyn_navigator is true): decision table, the tools by purpose, token savings, task recipes, workspace loading behaviour and generic false-positive patterns."
---

# Roslyn Navigator — MCP Tool Usage Guide

## Purpose

This file applies when `{{tools.roslyn_navigator}}` is `true` and the navigator server is listed in `{{tools.mcp_servers}}` (configured in `.mcp.json`, installed as a global .NET tool). The navigator answers symbol questions from the compiler's semantic model, so locating a type, its callers or its implementations costs tens of tokens instead of reading files. Typical saving is **5–10×** per lookup.

**Load when** navigating an unfamiliar symbol, reviewing a PR, fixing a build error or checking for antipatterns. **Do not load** for routine feature implementation; it is a navigation tool, not a code generator.

Project-specific false positives (reflection-registered endpoints, library types that look like antipatterns) are listed in the overlay `{{kb.project_dir}}/09_TOOLS/roslyn-calibration.md`.

## Core Concepts

### Quick decision table

| Question | Tool | Key parameters |
|---|---|---|
| Where is `SomeClass` or `SomeMethod` defined? | `find_symbol` | `symbolName` |
| What calls `SomeMethod`? | `find_callers` | `symbolName` |
| What implements `ISomeInterface`? | `find_implementations` | `symbolName` |
| What overrides `SomeVirtualMethod`? | `find_overrides` | `symbolName` |
| Where is `SomeType` referenced? | `find_references` | `symbolName` |
| Full signature, overloads, XML docs? | `get_symbol_detail` | `symbolName` |
| All public members of a type, no bodies? | `get_public_api` | `symbolName` |
| Base types and derived types? | `get_type_hierarchy` | `symbolName` |
| Which projects depend on which? | `get_project_graph` | — |
| What does a method transitively call? | `get_dependency_graph` | `symbolName` |
| Current build errors and analyzer warnings? | `get_diagnostics` | `projectFilter` |
| Which tests cover a handler? (heuristic) | `get_test_coverage_map` | `symbolName` |
| `async void`, `new HttpClient()` and similar? | `detect_antipatterns` | `projectFilter`, `severity` |
| Project or type cycles? | `detect_circular_dependencies` | — |
| Is anything unreferenced? | `find_dead_code` | `projectFilter` |

**Rule of thumb:** whenever you would open a file only to find where something is defined, call `find_symbol` first. Read the file only when you need the body.

## How It Works

### Navigation

- **`find_symbol`** — the first call when you do not know where something lives. Returns file, line and project (~30 tokens vs 500–2,000 for a recursive grep).
- **`find_callers`** — before changing a signature. Qualify the name (`GetOrderByIdQueryHandler.Handle`, not `Handle`).
- **`find_references`** — before deleting or renaming a type, property or constant.
- **`find_implementations` / `find_overrides`** — concrete types behind an interface, overriding members; scope with `projectFilter` for common names.

### Inspection

- **`get_symbol_detail`** — return type, overloads, parameters and XML summary before writing a call site (~80 tokens vs reading the interface file).
- **`get_public_api`** — the contract of a type, for example `{{stack.type_names.db_context}}` or a repository interface.
- **`get_type_hierarchy`** — before adding a base class or unsealing.

### Structure

- **`get_project_graph`** — confirms layer-boundary compliance ([[layer-boundaries]]); run when joining the codebase or after adding a project reference.
- **`get_dependency_graph`** — impact analysis of a method.
- **`detect_circular_dependencies`** — after adding a reference or reorganising namespaces.

### Quality

- **`get_diagnostics`** — before declaring a build clean, after a broad change. Scope with `projectFilter` (for example `{{solution.projects.application}}`).
- **`detect_antipatterns`** — use `severity = "error"` for a commit gate, `"warning"` for a review sweep. Expect noise; cross-check against the false-positive table below and the overlay calibration.
- **`get_test_coverage_map`** — matches test classes by naming convention only; it does not instrument coverage.
- **`find_dead_code`** — candidates only. Types used through reflection, DI scanning, Razor markup or entry points show up as unused; verify before deleting.

### Token savings

| Task | Without the navigator | With it | Saving |
|---|---:|---:|---:|
| Locate a handler class | Read ~5 files (~1,500 tok) | `find_symbol` (~30 tok) | ~98% |
| Understand an interface contract | Read the file (~800 tok) | `get_public_api` (~120 tok) | ~85% |
| Check callers before a rename | Grep + context (~2,000 tok) | `find_callers` (~150 tok) | ~93% |
| Antipattern scan of a project | Read ~30 files (~15,000 tok) | `detect_antipatterns` (~400 tok) | ~97% |
| Diagnose a build error | Error + ~4 files (~3,000 tok) | `get_diagnostics` (~200 tok) | ~93% |

### Workspace loading

The workspace loads lazily on first use. A cold first call may return a "workspace loading" status; retry after a few seconds. Later calls are fast (warm cache, file watcher for incremental updates). In large solutions pass `projectFilter` to scope calls.

## Examples

| Task | Recipe |
|---|---|
| Before modifying a handler | `find_symbol "MyQueryHandler"` → `find_callers "MyQueryHandler"` (usually a route handler) → `get_public_api "MyQueryHandler"` |
| Before adding a property to a domain entity | `find_references "Order"` (mappers, repositories, tests) → `get_type_hierarchy "Order"` |
| Before deleting a class | `find_references "ObsoleteClass"` (empty means safe) → `find_dead_code` for a wider sweep |
| PR review | `detect_antipatterns` (Application, severity error) → `detect_circular_dependencies` → `get_diagnostics` (API) → cross-check calibration |
| Build fix | `get_diagnostics` on the failing project → `find_symbol` the type in the error → `find_references` the changed symbol |

### Generic false positives

| Rule family | False-positive pattern | How to recognise it |
|---|---|---|
| Sync-over-async (`.Result`) | `Outcome<T>.Result` of a resilience library | The receiver is not a `Task<T>` |
| Sync-over-async (`.Result`) | `t.Result` inside a `ContinueWith` lambda | The task has already completed |
| Time handling | `DateTime.UtcNow` flagged as time-zone inconsistent | UTC is zone-safe; the real concern is testability, solved with `TimeProvider` |
| Missing `CancellationToken` | Middleware `InvokeAsync` | ASP.NET Core convention; use `context.RequestAborted` |
| Missing `CancellationToken` | `Program.Main` or top-level statements | Entry points are the root |
| Dead code | Endpoints, handlers or modules registered by reflection or explicit DI | Find the registration before deleting |

## Trade-offs and Decisions

- **Hints, not findings.** Scan output is triaged like any other review input: score it, and record a recurring false positive in the overlay calibration file instead of re-investigating it.
- **Navigator first, grep second.** Text search cannot tell a symbol from a word; the semantic model can. Use grep for strings, configuration keys and non-C# files.

## Related Files

- [[layer-boundaries]]
- [[gotchas]]
- [[roslyn-calibration]] (project overlay, `09_TOOLS/`)
