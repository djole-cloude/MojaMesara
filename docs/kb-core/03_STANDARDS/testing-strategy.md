---
title: "Testing Strategy"
category: "standards/testing"
tags: [standards, testing, pyramid, coverage, ratchets, mocking, crap]
summary: "Test pyramid by project role, the unit-versus-integration decision rule, the in-memory database ban, coverage ratchets and targets, CRAP as a review heuristic, where each test goes, the mock-the-boundary policy, isolation rules, scope-negative tests and the hard rules."
---

# Testing Strategy

## Purpose

What kind of test goes where, and which guards stop coverage from eroding. The unit-test contract is [[unit-tests]]; the concrete test stack is the module for `{{stack.tests}}` (for example [[xunit-nsubstitute-awesomeassertions]]), plus the UI test modules listed in `{{stack.ui_tests}}` ([[bunit]], [[playwright-blazor]]). The project inventory, trait vocabulary, CI topology and how to run database suites locally live in the overlay (`{{kb.project_dir}}/08_OPERATIONS/testing.md`); this file does not repeat them.

## Core Concepts

### Pyramid

| Layer | Share | Project role | Speed | Requires |
|---|---|---|---|---|
| Unit | ~80% | `{{solution.projects.tests_unit}}` | < 50 ms per test | nothing |
| Integration (handlers, repositories, HTTP contract) | ~15% | `{{solution.projects.tests_integration}}` | seconds | a real database |
| Component (UI) | — | `{{solution.projects.tests_blazor}}` | fast | nothing (when `bunit` is in `{{stack.ui_tests}}`) |
| Browser / E2E | ~5% | `{{solution.projects.tests_browser}}` | slow | a running app |
| Architecture | — | `{{solution.projects.tests_architecture}}` | fast | nothing |

A project may split integration further (an HTTP-contract suite, an external-adapter suite gated on credentials). The overlay names those projects and their traits.

### Unit versus integration — the decision

Write a **unit test** when:

- the behaviour lives in a handler, a domain method or a pure function;
- collaborators can be expressed as interfaces (`{{stack.type_names.repository}}`, `{{stack.type_names.unit_of_work}}`, current-user services, external clients, `TimeProvider`);
- you verify **branches, side effects or returned values**, not SQL.

Write an **integration test** when:

- the behaviour depends on ORM translation (a complex `IQueryable`, projections, joins);
- you need to assert a database constraint, a provider difference or the HTTP contract (auth gating, model binding, result-to-status mapping).

When in doubt, write a unit test. Integration tests are slower and need a database.

**Run one database suite at a time against a given database**, never several in parallel.

### The in-memory database ban

Do not use an in-memory ORM provider (EF Core `UseInMemoryDatabase`) in any test. It accepts LINQ that a real provider rejects, ignores constraints and has different NULL semantics, so it hides exactly the client-evaluation traps the persistence rules exist to catch. An architecture test should fail on it. A handler that genuinely needs a queryable database is tested in the integration suite against a real engine ([[testcontainers]]).

### Coverage ratchets

A ratchet counts something, compares it with a checked-in baseline and fails when the count gets worse. The baseline only shrinks: ship the missing tests with the new code instead of adding the gap to the list. Each ratchet has a maximum-debt constant that only goes down.

| Guard | Demands |
|---|---|
| Handler coverage (unit) | Every Application command/query handler has a unit-test class with at least `{{conventions.min_scenarios_per_handler}}` test methods |
| Integration handler coverage | Every database-bound handler has a dispatcher-driven integration class with at least `{{conventions.min_scenarios_per_handler}}` methods |
| Endpoint coverage | Every typed API client interface is exercised by at least one HTTP-contract test (a looser bar: it guards the transport contract) |
| Component coverage | Every non-routable UI component has a component-test class with at least `{{conventions.min_scenarios_per_handler}}` methods |
| Page coverage | Every routable page has an E2E or browser class |
| Database code on every provider | When `{{stack.databases}}` lists more than one engine, every DB read and write runs at least once against each engine in the integration suites |

Baselines live in a `Meta/` folder of the project that owns the guard. To regenerate after paying down debt, run the guard with its refresh switch, then lower the debt constant. Non-ratchet guards worth having: every test class carries its category trait (a class without it is never selected by a filtered CI step), and UI tests do not reflect on private members (drive behaviour through the rendered component, or make the member `internal` with `InternalsVisibleTo`).

### Coverage targets (Application layer)

| Target | Goal | Hard floor |
|---|---|---|
| Line coverage | **85%** | 70% |
| Branch coverage | **80%** | 65% |
| Mission-critical areas (money, customer data, integrations) | 85–90% | 80% |
| Query-only handlers without side effects | 60–70% | 50% |
| Critical paths (auth, money, persistence) | **100%** | 100% |

Say honestly whether a CI gate enforces these numbers. When none does, they are review guidance: what a reviewer holds you to, not what the build catches. Exclude generated code and migrations from the numbers.

**Measure lambdas and component markup.** Do not put `CompilerGeneratedAttribute` in coverlet's `ExcludeByAttribute`: the compiler marks every lambda with it, and Razor compiles child-content bodies to lambdas, so excluding it silently drops most UI markup and every lambda body from the report. Exclude generated files by path (`**/obj/**`) instead.

Branch coverage of failure paths beats line coverage. Coverage is a smoke detector, not a thermostat: a handler with one happy-path test and 100% line coverage is still under-tested when its not-found branch is unverified.

### CRAP score — risk-weighted coverage

`CRAP(m) = complexity(m) × (1 − coverage(m))²`

| Score | Risk | Action |
|---|---|---|
| < 5 | Low | No action |
| 5–30 | Medium | Add tests for uncovered branches |
| > 30 | High | Refactor and test; block the merge on a critical path |

A method with complexity 10 and 0% coverage scores 100; with 80% coverage it scores 4. Coverlet does not emit CRAP; unless the project wires a tool, apply the formula as a review heuristic when touching a complex handler.

## How It Works

### Where to put a test

| What changed | Where the test goes |
|---|---|
| New handler in `{{solution.paths.application_features}}` | `{{solution.projects.tests_unit}}`, mirroring the source folder: `{Handler}Tests.cs` |
| New repository method or ORM query | `{{solution.projects.tests_integration}}` (real database) |
| New API endpoint (HTTP contract) | The integration or HTTP-contract suite (`WebApplicationFactory`) |
| New UI component logic | `{{solution.projects.tests_blazor}}` |
| Page-level user flow | `{{solution.projects.tests_browser}}` |
| Architectural rule ("Domain has no ORM reference") | `{{solution.projects.tests_architecture}}` |

### Mocking policy — mock the boundary, not the inside

| Mock | Don't mock |
|---|---|
| `{{stack.type_names.repository}}`, `{{stack.type_names.read_repository}}` | The result type `{{stack.type_names.result_type}}`: use the real type |
| `{{stack.type_names.unit_of_work}}` | DTOs and view models |
| External service interfaces and typed HTTP clients | Domain entities: use builders |
| Current-user and dispatcher interfaces | Pure utility methods, value objects |
| `TimeProvider`: use `FakeTimeProvider`, never a mocking-library substitute | The system under test |

- **Never** mock the `DbContext` or `IQueryable`. Mock-the-database tests mask exactly the migration and translation bugs that reach production. Use an integration test.
- Prefer real domain entities; use builders from a shared test-common project for complex graphs.

### Test data and isolation

- Builders and factories live in a shared test-common project. Reuse before adding.
- One test, one behaviour. Two assertions on one outcome are fine; two scenarios in one method are not.
- The test framework typically builds a fresh class instance per test: use the constructor for setup and never share mutable state through static fields.
- No file I/O, no `Thread.Sleep`, no real `DateTime.Now` / `DateTime.UtcNow` in unit tests.
- An integration test sets up its own state (its own seeded rows, a pinned `TimeProvider`) and never relies on what an earlier test left behind.
- Hosted background services of the product do not run inside a test host; test a job by dispatching its command.

### Required scenarios per handler

At least `{{conventions.min_scenarios_per_handler}}` scenarios per handler. The canonical list is [[unit-tests]] §Mandatory scenarios. Add one per additional branch.

### Scope-negative tests (tenant and ownership)

Every route that takes a tenant- or owner-scoped resource id (a site, tenant, company, customer or order id, in the route or the body) has at least one **foreign-scope negative test** in the HTTP-contract suite: seed the resource in a scope outside the caller's token, call the route, and assert the documented status (403 or 404). For writes, also assert the row did not change, and keep a positive own-scope control so the 4xx cannot come from a broken seed. A fix for a scope hole ships its negative test in the same PR.

### CI notes

- The PR gate is defined once, in `pr_gate.steps` and [[release-process]]. Run the unit suite **unfiltered**: a category filter can silently skip nested test classes whose trait is not inherited.
- `TreatWarningsAsErrors=true` means a missing `using`, an unused variable or a nullable warning fails before any test runs.
- Tests are deterministic. A flaky test is fixed or deleted, not quarantined.

### Hard rules

- ❌ Skipping a failing test to make CI green: fix or delete it.
- ❌ Mocking the database or using an in-memory provider.
- ❌ Hard-coded paths, dates or ports. Inject `TimeProvider`; use `FakeTimeProvider`.
- ✅ Every test class carries the category trait of its tier.

## Trade-offs and Decisions

- **Unit-heavy pyramid.** Handlers are the bulk of the logic and are cheap to test against interfaces; the database is tested where translation matters, not everywhere.
- **Real database over fakes.** Slower integration runs are the price of catching provider differences before production.
- **Ratchets over thresholds.** A global percentage can be met while new code ships untested; a per-item ratchet cannot.

## Related Files

- [[unit-tests]]
- [[testcontainers]]
- [[conventions]]
- [[persistence]]
- [[xunit-nsubstitute-awesomeassertions]]
- [[bunit]]
- [[playwright-blazor]]
- [[release-process]]
