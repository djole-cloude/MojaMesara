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
| `IDE0005: Using directive is unnecessary` on `global using ForEach.Conduit.Dispatching;` in Application | Nothing in Application dispatches, and the build enforces IDE0005 on global usings too | Keep only the Conduit namespaces Application uses (`ForEach.Conduit`, `.Commands`, `.Queries`); add `.Dispatching` with the first type that needs it. The cqrs module lists it among the global usings |
| `'Result<T>' does not contain a definition for 'ToHttpResult'` in a route handler | In ForEach.Conduit 1.0.0, `QueryAsync` / `SendAsync` return the class `Result<T>`; `Query` / `Send` return `ValueTask<ValueResult<T>>` | Dispatch with `dispatcher.Query(...)` / `dispatcher.Send(...)`; the cqrs and minimal-apis modules still show `QueryAsync` / `SendAsync` |
| `'Error?' does not contain a definition for 'Code'` in a test | ForEach.Conduit's `Error` is a struct, so `result.Error` is `Nullable<Error>` and `!` does not unwrap it | Read `result.Error!.Value.Code` after asserting `IsSuccess` is false |
| `git push` returns 403 for a different GitHub account than the repo owner | Git Credential Manager reuses a cached account for github.com | Pin the account per repo: username in the `origin` URL and `credential.https://github.com.username` in the local config |

### Tests

| Symptom | Cause | Rule |
|---|---|---|
| `Testing with VSTest target is no longer supported by Microsoft.Testing.Platform on .NET 10 SDK and later` | xUnit v3 runs on Microsoft.Testing.Platform; the .NET 10 SDK refuses the VSTest bridge | `global.json` selects the MTP runner. Call `dotnet test --project <path>`; do not add `Microsoft.NET.Test.Sdk`, `xunit.runner.visualstudio` or `coverlet.collector` back |
| `xUnit.net v3 test projects must be executable` | xUnit v3 test projects are executables | `Directory.Build.props` sets `OutputType Exe` for every `*.Tests.*` project; a new test project must follow that naming |
| `The type or namespace name 'Fact' could not be found` | xUnit v3 adds no implicit `using Xunit` | `Directory.Build.props` adds a global `using Xunit` to `*.Tests.*` projects |
| `Cannot apply indexing with [] to an expression of type 'TheoryDataRow<...>'` | xUnit v3 `TheoryData<T1, T2>` yields typed rows, not `object[]` | Read row values through `row.Data.Item1`, `row.Data.Item2` |
| `EndpointProtectionTests` lists `/v1/shops/` although the route was mapped as the group root | `MapGet("", ...)` on a group gives the raw pattern text a trailing slash; routing still matches `/v1/shops` | Copy the raw text the test prints into the allowlist; the Refit attribute keeps `/v1/shops` |
| A price shows as "1290.00" or "1 290,00" depending on the browser, or a bUnit test of a formatted number fails on another machine | Culture-based formatting follows the current culture, and WebAssembly may not ship `sr-Latn` culture data at all | Format money with the hand-built `NumberFormatInfo` in `ProductText` (group `.`, decimal `,`), never with `CultureInfo("sr-Latn-RS")` or the current culture |
| An owner types "1.290" and gets a "two decimals" error | `PriceInput` treats a lone `.` or `,` as the decimal separator; thousands groups count only next to a separator of the other kind | Intended: guessing would turn 1.29 into 1290 for someone else. Type "1290" or "1.290,00"; `PriceInputTests` lists every accepted form |
| `ArgumentOutOfRangeException: Cannot go back in time` from a test that sets several "now" values | `FakeTimeProvider.SetUtcNow` only moves forward, and a shared clock field already starts later than the date the test wants | Give each test that needs its own dates its own `new FakeTimeProvider(start)` (`PickupSlotRuleTests`); keep shared clocks for tests that only advance |
| `CS0104: 'TestContext' is an ambiguous reference between 'Bunit.TestContext' and 'Xunit.TestContext'` in a bUnit test | bUnit 2 still ships a `TestContext` type, and every test project has a global `using Xunit` | Write `Xunit.TestContext.Current.CancellationToken` in classes that also use `Bunit` |
| A screen reader announces "1proizvod u korpi"; the bUnit text assertion shows the missing space | Razor drops the leading whitespace of an element's content, so `<span> @text</span>` renders no space | Put the space inside the expression: `<span>@($" {text}")</span>` (`MainLayout` basket badge) |
| An architecture rule passes although a project references a forbidden layer | The compiler drops unused references from assembly metadata, so assembly-based rules see nothing on empty layers | Reference rules read the `.csproj` files (`ProjectReferenceTests`); keep them there and add a row for every new project |

### Persistence and schema

| Symptom | Cause | Rule |
|---|---|---|
| A repository read is correct but slow, and the SQL selects every column of the table | The projection was `s => s.MapToDto()`: EF Core cannot look inside an extension method, so it loads the entity and maps it in memory without any warning | Projections are `Expression<Func<T, TDto>>` properties on the mapper (`ShopMapper.ToDtoProjection`); guard each with a `ToQueryString()` test (`ShopQueryTranslationTests`, no database needed) |
| A time typed into `<input type="time">` disappears in the browser right after it changes, while the bUnit test for the same binding passes | Seen with `@bind="day.Opens" @bind:format="HH:mm"` on a `TimeOnly?`; the exact cause was not found (no console error, culture ruled out by test) | Bind time inputs explicitly: `value="@FormatTime(x)"` (invariant `HH:mm`) and `@onchange` with invariant `TimeOnly.TryParse` (`OpeningHoursEditor`); click through any new time input in a real browser |
| A "not found" lookup returns an object with an empty id instead of null, and the handler carries on with `Guid.Empty` | `FirstOrDefaultAsync<TDto>` / `SingleOrDefaultAsync<TDto>` return `Task<TDto?>` with an unconstrained `TDto`; for a struct such as `ShopId`, `TDto?` is the struct itself, so no match gives `default(ShopId)` | Project to the nullable type: `shop => (ShopId?)shop.Id` (`OwnerShopLookup`), then test for null |
| A new enum member is stored but comes back as a number nobody knows, or a filter silently matches nothing | Product enums exist twice (Domain and Contracts) and are mapped by a cast on the number (`ProductMapper`) | Add the member to both enums with the same explicit number, and to `ProductText` for its Serbian name and image |
| `IRepository<T>.DeleteAsync(key)` deletes another owner's row | It deletes by primary key only; there is no ownership filter in it | For owned data load the row with id **and** owner filter, then `DeleteRange([entity])` (`DeleteMyProductCommand`) |
| After a failed save, a checkbox that triggers a server call keeps showing the new state although nothing changed; the bUnit test passes | The browser flips the checkbox itself; the bound value did not change, so Blazor's diff (against its last render, not the DOM) sends no update | For a control whose change calls the server, use a `<button role="switch" aria-checked=…>` with state text (`MyProducts` availability switch), not a checkbox |
| A new header link makes the brand text run into the first nav link at 56–64rem, while every bUnit test passes and the header still looks like one line | The desktop header has a fixed budget between the menu breakpoint (56rem) and the email cut-off (80rem); bUnit has no layout | Measure in a browser before adding a header link: a borderless same-origin iframe exactly 896px wide (a default iframe border shifts the viewport by 4px) and the gap between `.brand-name` and the first `.nav-link`. Shorten labels or tighten padding in the 56–64rem band rather than allow wrapping (the owner's products link reads "Ponuda") |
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
