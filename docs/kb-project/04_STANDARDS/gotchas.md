---
title: "Gotchas — Project"
category: "standards/gotchas"
tags: [standards, gotchas, overlay, tests, tooling, git]
summary: "MojaMesara-specific traps that cost real time, grouped by area, each with symptom, cause and rule; extends the core gotchas file."
---

# Gotchas — Project

## Purpose

Durable lessons that are not derivable from the code and that have each burned at least one session. Read this page, together with the core gotchas, the first time something fails for no visible reason. Each row states the symptom you will see, the cause, and the rule that avoids it. When you discover a new one, add it here rather than in a personal note.

## How It Works

### Build and tooling

| Symptom | Cause | Rule |
|---|---|---|
| `Cannot parse YAML: neither the 'powershell-yaml' module nor Python 3 with PyYAML is available` from the KB checker or a hook | The checker and hooks read `project.yaml` and need a YAML parser | Install `powershell-yaml` for the current user (`Install-Module powershell-yaml -Scope CurrentUser`); on a fresh Windows PowerShell 5.1 install the NuGet package provider first |
| Files show up with CRLF after checkout and the KB checker or a bash hook fails | A developer's global `core.autocrlf=true` | `.gitattributes` pins LF; do not remove it. If a file slipped through, run `git add --renormalize .` and commit the result |
| `git push` returns 403 for a different GitHub account than the repo owner | Git Credential Manager reuses a cached account for github.com | Pin the account per repo: username in the `origin` URL and `credential.https://github.com.username` in the local config |

### Tests

| Symptom | Cause | Rule |
|---|---|---|
| `Testing with VSTest target is no longer supported by Microsoft.Testing.Platform on .NET 10 SDK and later` | xUnit v3 runs on Microsoft.Testing.Platform; the .NET 10 SDK refuses the VSTest bridge | `global.json` selects the MTP runner. Call `dotnet test --project <path>`; do not add `Microsoft.NET.Test.Sdk`, `xunit.runner.visualstudio` or `coverlet.collector` back |
| `xUnit.net v3 test projects must be executable` | xUnit v3 test projects are executables | `Directory.Build.props` sets `OutputType Exe` for every `*.Tests.*` project; a new test project must follow that naming |
| `The type or namespace name 'Fact' could not be found` | xUnit v3 adds no implicit `using Xunit` | `Directory.Build.props` adds a global `using Xunit` to `*.Tests.*` projects |
| `Cannot apply indexing with [] to an expression of type 'TheoryDataRow<...>'` | xUnit v3 `TheoryData<T1, T2>` yields typed rows, not `object[]` | Read row values through `row.Data.Item1`, `row.Data.Item2` |
| An architecture rule passes although a project references a forbidden layer | The compiler drops unused references from assembly metadata, so assembly-based rules see nothing on empty layers | Reference rules read the `.csproj` files (`ProjectReferenceTests`); keep them there and add a row for every new project |

### Persistence and schema

| Symptom | Cause | Rule |
|---|---|---|
| `Connection string 'MojaMesara' is not configured.` on the first data request | The context resolves the connection string lazily; none is set locally | Set `ConnectionStrings:MojaMesara` in user secrets or `ConnectionStrings__MojaMesara` in the environment ([[build-and-run]]) |
| `dotnet ef migrations add` puts the migration in the wrong project or cannot find the context | Migrations belong to `MojaMesara.DbMigrator`, not to Persistence | Always pass `--project src/MojaMesara.DbMigrator`; the migrator registers the context with that migrations assembly |

## Trade-offs and Decisions

- Tables over prose: gotchas are read under stress, and a row is searchable.
- A gotcha that keeps recurring should become an automated check (analyzer, architecture test, or a `conventions.forbidden_patterns` entry); the row then names the check.

## Related Files

- [[gotchas]]
- [[gotcha-entry]]
- [[configuration]]
- [[build-and-run]]
