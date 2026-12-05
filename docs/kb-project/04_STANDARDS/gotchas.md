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
| A `using` disappears right after a file is written, then the build fails with CS0246 or CS1061 | The post-edit hook runs `dotnet format`, which removes usings it cannot resolve (a package not restored yet) or that nothing uses yet (IDE0005). It emptied `GlobalUsings.cs` in Application because no handler uses Conduit yet | Restore before writing code that uses a new package; restore the Conduit global usings together with the first handler; re-check usings when a build fails right after an edit |
| `IServiceCollection does not contain a definition for 'AddRefitClient'` | Refit 17 renamed it | Use `AddRefitGeneratedClient<T>(ApiJsonContext.Default)`; the refit module text still shows the old name |
| `These JSON serializer options have no type metadata, and core Refit never builds it by reflection` (in the browser, at the first call) | Refit 17 needs source-generated JSON metadata | Add every request and response type to `ApiJsonContext` in the HTTP-client project; `AccountApiClientWireTests` shows the pattern that catches it in a test |
| `The type 'Program' exists in both 'MojaMesara.Api' and 'MojaMesara.DbMigrator'` | A test project references both hosts | Reference the migrator with `Aliases="migrator"`; only its migrations assembly is needed |
| Build fails on IDE0161, CA1861 or IDE0005 inside `Migrations/` | Generated migration code meets the style analyzers | `.editorconfig` marks `**/Migrations/*.cs` as generated code; never hand-edit a migration to satisfy a rule |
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
| `ASP0016: The method used to create a RequestDelegate returns Task<IResult>` | A route handler whose only parameter is `HttpContext` matches the `RequestDelegate` signature, so its result would be discarded | Give every handler a `CancellationToken` parameter (the API module requires it anyway) |
| `Failed to connect to Docker endpoint at 'npipe://./pipe/docker_engine'` in integration tests | Database tests start PostgreSQL through Testcontainers | Start Docker Desktop; without it these tests fail by design, the other integration tests still run |
| `Connection string 'MojaMesara' is not configured.` on the first data request | The context resolves the connection string lazily; none is set locally | Set the environment variable `ConnectionStrings__MojaMesara` ([[build-and-run]]) |

## Trade-offs and Decisions

- Tables over prose: gotchas are read under stress, and a row is searchable.
- A gotcha that keeps recurring should become an automated check (analyzer, architecture test, or a `conventions.forbidden_patterns` entry); the row then names the check.

## Related Files

- [[gotchas]]
- [[gotcha-entry]]
- [[configuration]]
- [[build-and-run]]
