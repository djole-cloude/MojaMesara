---
title: "Gotchas"
category: "standards/gotchas"
tags: [standards, gotchas, dotnet, ef-core, blazor, tests, build, tooling]
summary: "Traps that cost real hours in any .NET 10 / EF Core / Blazor / dotnet tooling solution, grouped by area, each as symptom, cause and rule; projects add their own in a same-named overlay file."
---

# Gotchas

## Purpose

Durable lessons that are not derivable from the code and that each burn a session when met cold. Read this page the first time something fails for no visible reason. Every row states the **symptom** you will see, the **cause**, and the **rule** that avoids it.

This core file holds only traps true for any project on this stack. Traps of one library live in its module's `## Gotchas` section (for example [[efcore]], [[blazor-wasm]], [[telerik-blazor]], [[signalr]], [[rabbitmq]], [[bunit]]). Traps of this product (schema quirks, legacy data, vendor switches) go into `{{kb.project_dir}}/04_STANDARDS/gotchas.md`, which extends this file. If you discover a new trap, add it to the right one of those three places rather than a personal note.

## Core Concepts

### Build and tooling

| Symptom | Cause | Rule |
|---|---|---|
| `dotnet build` "fails" with a truncated log and no error | Build output piped into `head` / `Select-Object -First N`; closing the pipe terminates the build | Redirect build output to a file (`> build.log`), then filter the file. {{pr_gate.build_log_rule}} |
| A test run reports fewer tests than exist, all green | A category filter (`--filter "Category=Unit"`) selects by trait; nested test classes and classes without the trait are silently skipped | Run the unit project **unfiltered** (`{{commands.test_unit}}`); put the category trait on every class of the suites that are filtered |
| `NU1008` after adding a package | `dotnet add package` writes a `Version` attribute, which Central Package Management forbids | Add the version to `{{solution.paths.central_packages}}` and a version-less reference to the csproj ([[nuget-central-packages]]) |
| Build fails on a test method name with an underscore | `CA1707` with `TreatWarningsAsErrors=true` | Concatenated PascalCase test names, no underscores ([[unit-tests]]) |
| `.resx` or `*.Designer.cs` diff shows the whole file changed | The file is UTF-8 **with BOM** and CRLF; scripted read-modify-write drops the BOM or normalises line endings | Detect the BOM from bytes, write it back, keep the original line endings; verify with a diff and by loading the XML |
| A restore fails in CI after a `NuGet.Config` edit | A credential placeholder that CI substitutes was removed or renamed | Never edit the placeholder token; keep real local credentials out of the committed file |
| An agent worktree starts on a very old commit | Worktree provisioning checked out a stale base | Verify the base commit before working; never recover with `reset --hard` |
| A dead-code sweep gives wrong answers | Name-counting misses domain-word component names; usage-shaped matching misses fully qualified Razor element names and `@layout` references | Treat every candidate as a hint; read its references before deleting |

### EF Core and queries

| Symptom | Cause | Rule |
|---|---|---|
| `InvalidOperationException: The LINQ expression could not be translated` | A method that returns `IQueryable` is called inside a `.Select(...)` projection | Inline the correlated subquery in the projection; never materialise mid-query ([[persistence]] §Server-side query rule) |
| `.Contains()` over a list of strongly typed ids does not translate | The query compares `.Value` of a value-converted id | Compare the whole typed id, not its `.Value` |
| Runtime `EmptyProjectionMember` or translation failure on a grouped query | `GroupBy().Select(g => g.OrderBy().First())`, a collection `.ToArray()` inside a group, or ordering by a correlated subquery after `Distinct` | Fetch the flat rows with a projection, aggregate in memory over that bounded set |
| A shadow column `CustomerId1` appears; the first insert fails | A navigation to a root with a strongly typed key next to a plain `int` FK; EF invents a second FK | Type the FK and declare the relationship explicitly, or remove the unused navigation |
| A query is slow and loads whole graphs | Chained `.Include()` to build a DTO | Use `.Select()` projections ([[persistence]]) |
| An update writes every column, or a provider type check fails on a column the code never set | The row was read untracked (read repository / `AsNoTracking`) and saved with `Save`, which re-attaches it as fully modified | Read rows you will change through the write repository (tracked) |
| `DbUpdateConcurrencyException` on the second save of an edited record | The client refreshed the record after the first save but kept the old concurrency token | After every refresh-and-patch on the client, re-patch the concurrency token |
| An interceptor, audit trail or kind check did not run for a write | `ExecuteUpdate` / `ExecuteDelete` and raw SQL bypass the change tracker and `SaveChanges` interceptors | Use bulk operations only where that is intended; test those paths against a real database |
| Saving a `DateTime` fails on PostgreSQL but passes on SQL Server | PostgreSQL enforces `DateTimeKind` per column type (`timestamp` refuses `Utc`, `timestamptz` accepts only `Utc`); SQL Server stores any kind | Business-local columns get `Unspecified` values, `*Utc` columns get `Utc`; use `TimeProvider`, never `DateTime.UtcNow` in seeds for local columns |
| A text search matches on SQL Server and returns nothing on PostgreSQL | SQL Server compares under a case-insensitive collation, PostgreSQL is case-sensitive | Use one shared case-insensitive comparison helper (`ILIKE` with escaped wildcards on PostgreSQL); do not hand-roll `.ToLower().Contains(...)` |
| A query fast in production is slow locally, or the reverse | Index inventory differs between environments | Compare indexes and the actual plan before blaming the query shape |
| Seeding a row fails with an FK violation the model does not show | The database has a foreign key the EF model does not express | Seed the real parent row first; consider mapping the relationship |

### Data shape

| Symptom | Cause | Rule |
|---|---|---|
| A record matches every other record that has no value | Legacy or manual data stores `''` instead of `NULL`; a `!= null` guard lets `''` in, and both SQL `IN ('')` and C# `==` match every empty value | Guard identifier matches with `string.IsNullOrWhiteSpace`; store blank input as `NULL` |
| Calls for id `0`, links to `/orders/0` | An unsaved new record has id `0` and the UI fires record-scoped calls | Gate every record-scoped call on a saved id |
| Timestamps off by one or two hours | The database stores business-local time and code mixed in UTC (or the reverse) | Follow the project's time invariant; `{{stack.type_names.business_now}}` for business values, UTC only for `*Utc` members |

### API and hosting

| Symptom | Cause | Rule |
|---|---|---|
| Browser shows `Failed to fetch` / a bare 400 for large requests only, with nothing in the app log | On IIS, HTTP.sys rejects a decoded URL path segment over 260 characters before the app runs (visible only in `HTTPERR`) | Never put a variable-length id list in a route segment; use a scoped route or a POST body |
| Users are signed out during every deploy | The client treats "server unreachable" (503, network error) as a rejected refresh | Branch on the refresh outcome; only a server rejection signs out ([[authorization-layers]]) |
| An endless redirect loop on the login page | An authenticated call fires from code that also runs on anonymous pages; 401 → refresh fails → navigate to login → call again | Gate startup and layout calls behind `IsAuthenticated` |
| The acting user resolves to id `0` | Reading a claim type the token does not carry (`ClaimTypes.NameIdentifier` when the id is in a custom claim) | Read the user id through one helper; guard against the wrong claim type with an architecture test |
| Every call to a vendor fails for 30 s after a burst of 429s | The resilience pipeline retried the throttle and the circuit breaker counted it, then opened | Exclude 429 from retry and breaker; defer on `Retry-After` ([[external-integrations]]) |

### Blazor (any component library)

| Symptom | Cause | Rule |
|---|---|---|
| `MissingMethodException` at runtime after a package bump | Stale `_framework` assemblies in `bin`/`obj` of the WASM projects or the browser cache | Clean `bin`/`obj` of `{{solution.projects.ui}}` and `{{solution.projects.ui_host}}`, hard-refresh the browser |
| A component compiles, then throws on first render | An attribute the component does not declare as `[Parameter]` and it does not capture unmatched values (a typo, or `data-testid` on a library component) | Put test anchors on `Class` or a wrapping element; guard with an architecture test over component usages |
| A render batch dies and the page stays half-drawn | An exception in one component's first render | Check the browser console first; keep first renders free of unchecked nulls |

### Tests

| Symptom | Cause | Rule |
|---|---|---|
| The integration test project cannot see a handler | Application and API internals are not visible to it | Drive the system through HTTP or the dispatcher, not handler classes |
| An integration test finds rows it did not write | A product `BackgroundService` ticked inside the test host | Remove the product's hosted services from test hosts; test a sweep by dispatching its command |
| A test reads configuration the host does not have, or the host loses its own | The test registered a second `IConfiguration` over the host's | Put test settings into the host (`UseSetting`, `ConfigureAppConfiguration`); never register a second `IConfiguration` |
| A retry loop under test advances once on `FakeTimeProvider.Advance`, then stalls | `Task.Delay(…, timeProvider)` with `ConfigureAwait(false)` resumes on the thread pool under xUnit's `SynchronizationContext`, after the test already moved the clock | Advance the clock with no `SynchronizationContext` on the thread |
| `Substitute.For<TimeProvider>()` makes time helpers throw | The substitute's `LocalTimeZone` is null | Use `FakeTimeProvider` only |
| A "today" assertion is red only just after local midnight | The seed and the handler disagree about which day "an hour ago" belongs to | Pin the host's clock for the test run and seed relative to the pinned time |
| Coverage shows no lines for Razor markup or any lambda | `CompilerGeneratedAttribute` in coverlet's `ExcludeByAttribute`; every lambda and every `RenderFragment` body is compiler-generated | Keep `CompilerGeneratedAttribute` out of the exclusions; exclude generated files by path (`**/obj/**`) instead |
| A PR merged green, the nightly is red | The PR gate does not run the database suites, or not on every provider in `{{stack.databases}}` | Run the database suites you touched locally, on each target provider, before merging |

## Trade-offs and Decisions

- **One page, grouped by area, not per feature.** Agents read it when something is already failing; one scan beats hunting across feature docs.
- **Rows state rules, not history.** Who found a trap and when is in git.
- **Rows shrink when code enforces them.** When an architecture test or analyzer catches a trap, shorten its row to name the guard.
- **Three homes.** Generic here, library-specific in the module, product-specific in the overlay. A row that names a vendor, a table or a legacy system does not belong in core.

## Related Files

- [[persistence]]
- [[authorization-layers]]
- [[external-integrations]]
- [[testing-strategy]]
- [[unit-tests]]
- [[code-style]]
- [[nuget-central-packages]]
- [[roslyn-navigator]] — tool false positives belong there and in the project's calibration file.
