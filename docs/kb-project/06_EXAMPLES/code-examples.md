---
title: "Code Examples — Worked from Real Files"
category: "examples/code"
tags: [examples, handlers, api, tests, overlay]
summary: "TEMPLATE: end-to-end worked examples copied from real files in this repository — query handler, command handler, endpoint, route handler, HTTP client, UI page and unit tests — each ending with its source path."
---

# Code Examples — Worked from Real Files

> Delete this banner. The active modules carry short **generic** shapes. This file carries **real code from this repository**, so an agent can copy the house style exactly. Every example ends with the path of the file it was taken from; when that file changes shape, update the example in the same PR. Drop the sections for layers the stack does not have.

## Purpose

Copy the **shape**, not the literal content. Each example is drawn from a real file in the repository. Use this file as the first place to look when you need a template for a new handler, endpoint, client, page or test.

<!-- FILL: Add one or two paragraphs on house-wide facts that apply to every example: handler visibility (e.g. `internal sealed` plus InternalsVisibleTo for the unit-test project), file-per-type rules, naming, where registrations happen. Count the exceptions if there are any, and say they are drift, not pattern. -->

## Examples

### Example 1 — Query handler

<!-- FILL: A real query + handler, 20–40 lines. Below it: "What to notice" (2–4 bullets) and "Source: `path`". -->

```csharp
// TEMPLATE
```

### Example 2 — Command handler

<!-- FILL: A real command handler that loads, mutates through the domain, commits through the unit of work and returns the project's result type. Show any post-commit side effect (domain event, message, realtime notification). -->

### Example 3 — Route handler

<!-- FILL: A real route handler: binding, dispatch, result-to-HTTP mapping. -->

### Example 4 — Endpoint registration

<!-- FILL: A real `{Feature}Endpoints` class: route group, authorization, filters, mapping of route handlers. -->

### Example 5 — HTTP client methods

<!-- FILL: The typed client interface methods that mirror the endpoints above. -->

### Example 6 — UI page

<!-- FILL: A real page or code-behind: loading, saving, error and conflict handling. -->

### Example 7 — Unit test (query handler)

<!-- FILL: A real test class with the house arrange/act/assert style and the scenario names. -->

### Example 8 — Unit test (command handler)

<!-- FILL: A real command-handler test covering success, not found, validation failure and a persistence failure; together with the others at least {{conventions.min_scenarios_per_handler}} scenarios. -->

## Trade-offs and Decisions

### Anti-examples — do not copy

<!-- FILL: Real or typical code that looks like a pattern but is drift, with the reason and the file to copy instead. -->

| Looks like a pattern | Why not | Copy instead |
|---|---|---|
| | | |

## Related Files

- [[feature-implementation]]
- [[solution-structure]]
- [[unit-tests]]
