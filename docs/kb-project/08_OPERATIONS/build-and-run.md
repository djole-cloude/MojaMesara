---
title: "Build and Run"
category: "operations/build"
tags: [operations, build, run, test, local-setup]
summary: "The commands to restore, build, run and test MojaMesara locally, the local ports, what each step needs (PostgreSQL for the API's data paths, a container runtime for database tests), and the gate to pass before calling a change done."
---

# Build and Run

## Purpose

The minimum set of commands a developer or agent needs to get `{{solution.file}}` building, running and tested locally. The commands themselves live in `project.yaml` (`commands`, `pr_gate`); this file adds ports, prerequisites and expected failures.

## Core Concepts

### Prerequisites

| Need | Version / source | Needed for |
|---|---|---|
| .NET SDK | 10.0.403 or a later 10.0 feature band (pinned in `global.json`) | everything |
| PostgreSQL | local instance or container | running the API against data, applying migrations |
| Container runtime (Docker Desktop) | any recent | integration tests that need a database (Testcontainers) |
| `powershell-yaml` module or Python 3 with PyYAML | current | the knowledge base checker and the hooks that read `project.yaml` |

The connection string is named `MojaMesara`. Set it as the environment variable `ConnectionStrings__MojaMesara`, never in a committed `appsettings` file. User secrets are not set up yet: no project has a `UserSecretsId`.

Local development database (throwaway values, local machine only). Port 55432, because a native PostgreSQL may already listen on 5432 and would answer instead:

```powershell
docker run -d --name mojamesara-db -e POSTGRES_USER=mojamesara -e POSTGRES_PASSWORD=mojamesara-dev -e POSTGRES_DB=mojamesara -p 55432:5432 postgres:17-alpine
$env:ConnectionStrings__MojaMesara = 'Host=localhost;Port=55432;Database=mojamesara;Username=mojamesara;Password=mojamesara-dev'
dotnet run --project src/MojaMesara.DbMigrator
dotnet run --project src/MojaMesara.Api
```

## How It Works

### Restore and build

```bash
{{commands.restore}}
{{commands.build}}
```

`TreatWarningsAsErrors` and `EnforceCodeStyleInBuild` are on in `{{solution.paths.build_props}}`: an analyzer warning, a nullable warning, an unused using or a brace-less `if` fails the build before any test runs.

{{pr_gate.build_log_rule}}

### Run

```bash
# API and UI together on http://localhost:5080
# (OpenAPI document at /openapi/v1.json in Development, health at /health)
{{commands.run_api}}
```

The API serves the WebAssembly client from the same origin, so one process runs both; the session cookie needs that ([[authentication]]). Running `MojaMesara.UI.Host` on its own still starts the client on port 5090, but it cannot sign in there.

The API starts without a connection string; the database context resolves it only when first used, so `/health`, OpenAPI, the UI shell and `GET /v1/account/me` work without PostgreSQL. Registration and sign-in then fail with "Connection string 'MojaMesara' is not configured." (the UI shows a generic error).

### Migrations

Migrations live in `{{solution.paths.migrations}}` and are applied only by the migrator:

```bash
# Apply all migrations (needs ConnectionStrings__MojaMesara)
dotnet run --project src/MojaMesara.DbMigrator

# Add a migration (dotnet-ef is a local tool: dotnet-tools.json at the repo root)
dotnet tool restore
dotnet ef migrations add <Name> --project src/MojaMesara.DbMigrator --output-dir Migrations
```

`migrations add` needs no database: `DesignTimeDbContextFactory` in the migrator supplies the model. The first migration, `InitialIdentity`, creates the Identity tables and seeds the two roles.

### Test

```bash
{{commands.test_unit}}
{{commands.test_architecture}}
{{commands.test_integration}}
dotnet test --project {{solution.src_root}}/{{solution.projects.tests_blazor}}
```

`dotnet test` runs on Microsoft.Testing.Platform (`global.json`), so it takes `--project <path>`; the old positional form fails on the .NET 10 SDK. Run the unit suite unfiltered: a trait filter silently skips nested classes without their own trait. Integration tests that need a database fail on a machine without a container runtime; that is an expected local failure, not a regression.

### Format

```bash
{{commands.format_file}} <path>
```

### Verify before calling it done

- The PR gate: every step in `pr_gate.steps` whose `when_paths` match the change, in order. Quote the counts under `{{pr_gate.pr_body_section}}` in the PR body.
- If the UI changed: run the UI host and click through the changed path. Do not claim "works" without doing it.

## Examples

```bash
# Fresh clone to a running API and UI
{{commands.restore}}
{{commands.build}} > build.log
{{commands.run_api}}            # terminal 1
{{commands.run_ui}}             # terminal 2

# Full local gate
{{commands.build}} > build.log
{{commands.test_unit}}
{{commands.test_architecture}}
dotnet test --project {{solution.src_root}}/{{solution.projects.tests_blazor}}
{{commands.test_integration}}
```

## Trade-offs and Decisions

- **Lazy connection string.** Hosts that never touch the database (health probes, API tests without data) start without configuration, and a missing string fails loud on first use instead of at startup.
- **Integration tests use real PostgreSQL through containers**, never the EF in-memory provider (an architecture test rejects it).

## Related Files

- [[configuration]]
- [[deployment]]
- [[testing-strategy]]
- [[testcontainers]]
- [[solution-structure]]
