---
title: "Roslyn Navigator Calibration"
category: "tools"
tags: [tools, roslyn-navigator, antipatterns, false-positives, code-review]
summary: "TODO: one sentence, e.g. Confirmed false positives and intentional carve-outs in {{project.name}} to exclude when evaluating Roslyn Navigator detect_antipatterns results."
---

# Roslyn Navigator Calibration

<!--
FILL-IN TEMPLATE. Delete every HTML comment once the file is filled.

Purpose of this file: the Roslyn Navigator `detect_antipatterns` scan (active when
`tools.roslyn_navigator` is true) is pattern-based and reports false positives. This overlay
lists the ones a human has CONFIRMED in this repository, so agents and reviewers stop
re-flagging them. The core files [[roslyn-navigator]] and [[code-review]] tell the agent to
read this file before acting on scan output.

Rules for entries:
- Add an entry only after a human confirmed it is intentional. An unconfirmed hit is a finding.
- One entry per pattern, not per hit. Name the files; avoid line numbers that drift.
  If you must cite a line, cite the member name too so the entry survives edits.
- State WHY it is safe and what the fallback value is when it is load-bearing.
- No dates, commit hashes or issue numbers (documentation-standards: no shadow changelogs).
- Remove an entry as soon as the code it describes is gone.
-->

## Purpose

Confirmed false positives and intentional carve-outs to exclude when evaluating `detect_antipatterns` results in `{{project.name}}`. Anything not listed here is treated as a real finding and scored like any other review finding ([[code-review]]).

## Core Concepts

- **False positive:** the rule matched syntax that does not have the risky semantics (for example a property named `Result` that is not `Task<T>.Result`).
- **Intentional carve-out:** the risky construct is really there, but it is the correct behaviour in context (for example a swallowed exception whose fallback value is load-bearing). Each carve-out names its fallback and its reason.
- **Act-on list:** hits that look like carve-outs but are not suppressed; they stay findings.

## How It Works

<!--
Common false-positive classes seen in .NET codebases. Keep the ones that occur in this
repository, list the affected files under each, and delete the rest.
-->

### AP002 — `.Result` false positives

#### `Outcome.Result` in Polly v8 delegates

**Rule matched:** AP002 "Synchronous blocking via `.Result`"
**Actual code:** `args.Outcome.Result is { StatusCode: ... }`

In Polly v8, `OutcomeArguments<TResult, TArgs>.Outcome` is a `Polly.Outcome<TResult>`. `Outcome.Result` is a value property returning `TResult` (e.g. `HttpResponseMessage?`), not `Task<T>.Result`. No blocking occurs.

**Affected files:**
<!-- e.g. - `<HttpClients project>/Extensions/ServiceCollectionExtensions.cs` (`AddResilience…`) -->
- TODO

**Action:** Do not change.

<!-- Other `.Result` look-alikes to check for: custom result types with a `Result` property,
     `ValidationResult.Result`, test helpers. Add a subsection per confirmed pattern. -->

### AP007 — Empty catch blocks: intentional patterns

#### Background services — `catch (OperationCanceledException) { }`

Hosted services and consumer loops swallow `OperationCanceledException` so the loop exits cleanly when the host stops. This is graceful shutdown, not a swallowed error.

**Affected files:**
- TODO

**Action:** Do not change.

#### Streaming endpoints — client disconnect

`catch (OperationCanceledException) { }` inside a Server-Sent Events or other streaming endpoint: the client closed the connection; there is nothing to log and nothing to recover. Keep the explanatory comment next to the catch.

**Affected files:**
- TODO

**Action:** Do not change.

#### UI components — JS interop teardown

`catch (JSDisconnectedException) { }` during component disposal (camera streams, JS module disposal). The interop bridge is already gone. Only relevant when `stack.ui` is a Blazor module ([[blazor-wasm]]).

**Affected files:**
- TODO

**Action:** Do not change.

#### UI components — best-effort loads with load-bearing fallbacks

A dashboard tile, detail tile or modal that wraps an optional fetch in a catch so one failing source renders empty instead of breaking the page. Document per entry: what is fetched, the fallback value (`[]`, an empty dictionary, a blank form), and why the user is not harmed.

<!-- Entry shape:
##### `<ComponentName>` — <one-line reason>
`<File>.razor.cs`, `<MethodName>`: <what the catch guards>. Fallback: `<value>`. <Why it is safe>.
**Action:** Do not change. Do not convert to logging-only catches when the fallback is load-bearing.
-->
- TODO

#### Non-DI classes with best-effort cleanup

Classes created with `new` (no `ILogger` available) that catch failures during temp-file or resource cleanup at shutdown. Acceptable when the failure is non-critical and the catch body carries an explanatory comment.

**Affected files:**
- TODO

**Action:** Do not change.

### Patterns intentionally not suppressed (act on these)

<!-- Hits that look like carve-outs but are NOT accepted, e.g. a platform-specific project whose
     lifecycle catches still need evaluation. Each item: files + what must happen. -->
- TODO

## Related Files

- [[roslyn-navigator]] — how and when to use the navigator (core).
- [[code-review]] — the checklist the antipattern rules map onto.
- [[error-handling]] — when swallowing an exception is acceptable.
