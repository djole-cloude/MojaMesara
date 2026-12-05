---
title: "<Area> module — <Library or choice>"
category: "modules/<area>"
tags: [module, <area>, <library>]
summary: "Rules for projects with stack.<area> = <choice>: <the two or three rules an agent must never break, in one specific sentence>."
---

<!--
HOW TO USE THIS TEMPLATE
- Save as kb-core/modules/<area>/<choice>.md. <area> is the key under `stack:` in project.yaml
  (cqrs, api, orm, ui, ui_components → folder ui-components, http_client → http-client, messaging,
  realtime, mapping, tests, ui_tests → folder tests, hosting). <choice> is the exact value that activates it.
- The basename (<choice>) must be unique across kb-core and the overlay; it is the slug other files use in double-bracket links.
- Add <choice> to the allowed values for stack.<area> in project.schema.json and remove its "not authored" mark.
- A module must be self-sufficient for its library: someone who loads only this file plus core can work correctly.
- Project facts are double-brace placeholders (full key path from the YAML root) that exist in project.yaml.template; a missing key is added to
  the template and schema first, never invented in prose. Single braces ({Feature}, {Verb}, {id}) are literal tokens.
- Code blocks use the literal namespace `Acme` and a neutral domain (Order, Customer, Product, WorkOrder).
- Generic rules that hold for every library choice belong in core, not here. Project-specific facts
  (concrete queues, hubs, routes, inventories) belong in the overlay, not here.
- Keep 40–500 lines. Delete every comment block before committing.
-->

# <Area> module — <Library or choice>

> **Project context.** Rules here are generic. Active stack modules (`project.yaml → stack`), project invariants and `overrides:` take precedence.

## Purpose

**Activation:** this module is active when `project.yaml → stack.<area>` is `<choice>` (for list-valued keys: contains `<choice>`). Its *Hard rules* then bind every change to <the projects or paths it governs, as placeholders, e.g. `{{solution.projects.api}}`>. With any other value this file is not loaded and none of its rules apply.

<Two to four sentences: what the library does in this architecture, where it sits in the layers, and what it is not used for. Point to the core file that holds the stack-neutral rule this module makes concrete.>

In code blocks, `Acme` stands for `{{solution.root_namespace}}`. The domain (<neutral entities>) is a neutral example.

## Hard rules

<!-- Numbered, imperative, each enforceable in review or by a test. These are what CLAUDE.md
     binds when the module is active. State the rule, then the reason in the same item when it
     is not obvious. Reference config through placeholders, e.g. {{conventions.handler_registration}}. -->

1. **<Rule>.** <Reason or mechanism that enforces it.>
2. **<Rule>.** <…>

## Shapes

<!-- The canonical code: the smallest complete example of each shape an agent will write
     (file layout, class shape, registration, configuration, test). Real, compilable-looking code;
     comments only where a line is non-obvious. -->

### <Shape name>

```csharp
// <path as a placeholder, e.g. {{solution.paths.endpoints}}>
```

## Gotchas

<!-- Traps that cost real hours with this library, each with symptom, cause and rule.
     Generic .NET traps go to core gotchas; project traps go to the overlay gotchas. -->

| Symptom | Cause | Rule |
|---|---|---|
| <What you see> | <Why it happens> | <What to do instead> |

## Glossary

<!-- The library's own vocabulary as used in this KB. Domain terms belong in the overlay glossary. -->

| Term | Meaning |
|---|---|
| **<Term>** | <One line.> |

## Review checklist

<!-- One checkbox per hard rule that a reviewer can verify in a diff, plus the tests that must exist. -->

- [ ] <Check>
- [ ] <Check>

## Trade-offs and Decisions

- **Why <choice> rather than <alternative>?** <The reason, and the cost accepted.>

## Related Files

- [[<core-file>]] — <the stack-neutral rule this module makes concrete>.
- [[<other-module>]] — <a module this one interacts with>.
