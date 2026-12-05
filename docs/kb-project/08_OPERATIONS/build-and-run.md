---
title: "Build and Run"
category: "operations/build"
tags: [operations, build, run, test, local-setup]
summary: "TEMPLATE: the commands to restore, build, run and test the solution locally, what each needs (database, broker, secrets), and how to verify a change before calling it done."
---

# Build and Run

> Delete this banner. The commands themselves live in `project.yaml → commands` and `pr_gate`, and the harness (`/checkpoint`, `/verify`, hooks) runs them from there. Quote them through placeholders, as below, so this file never drifts from the YAML; add only what the YAML cannot say: ports, prerequisites, local services, expected failures.

## Purpose

The minimum set of commands a developer or agent needs to get `{{solution.file}}` building, running and tested locally.

## Core Concepts

### Prerequisites

<!-- FILL: SDK version ({{solution.dotnet_version}}), container runtime for test databases, private-feed credentials (where they come from, never the values), local services (database, broker, cache) and how to start them, trusted dev certificates. -->

| Need | Version / source | Needed for |
|---|---|---|
| .NET SDK | {{solution.dotnet_version}} | everything |
| | | |

## How It Works

### Restore and build

```bash
{{commands.restore}}
{{commands.build}}
```

<!-- FILL: Analyzer and warning policy (e.g. TreatWarningsAsErrors in {{solution.paths.build_props}}: a missing using or nullable warning fails the build before tests run). -->

{{pr_gate.build_log_rule}}

### Run

```bash
# API
{{commands.run_api}}

# UI (if any)
{{commands.run_ui}}
```

<!-- FILL: Local URLs and ports of each host, the hot-reload command for UI work, and the order to start things in. -->

### Test

```bash
{{commands.test_unit}}
{{commands.test_architecture}}
{{commands.test_integration}}
```

<!-- FILL: Which suites need a database or broker and how they get one (Testcontainers, a local instance). Say explicitly which failures are expected without that infrastructure: an integration suite failing on a machine without a database is not a regression. Name any test filter that must NOT be used (e.g. a trait filter that silently skips nested classes). -->

### Format

```bash
{{commands.format_file}} <path>
```

### Verify before calling it done (core Rule 12 — fail loud)

- The PR gate: every step in `pr_gate.steps` whose `when_paths` match the change, in order. Quote the counts under `{{pr_gate.pr_body_section}}` in the PR body.
- If the UI changed: run the host and click through the changed path. Do not claim "works" without doing it.

<!-- FILL: Any extra manual check the project needs (a smoke URL, a seed command, a migration dry run). -->

## Examples

<!-- FILL: Two or three common sequences, e.g. "fresh clone to running app", "run one test class", "reset the local database". -->

```bash
# TEMPLATE
```

## Trade-offs and Decisions

<!-- FILL: Why the local setup is what it is (e.g. "integration tests use containers, never a shared database"). -->

## Related Files

- [[configuration]]
- [[deployment]]
- [[testing-strategy]]
- [[testcontainers]]
