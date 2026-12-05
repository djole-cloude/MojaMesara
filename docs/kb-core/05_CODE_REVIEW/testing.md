---
title: "Testing Architecture - Complete Guide"
category: "code-review"
tags: [code-review, testing, unit-tests, test-pyramid, coverage]
summary: "Review reference for tests in a PR: the pyramid, where each kind of test lives, the per-handler scenario minimum, test-data strategy, repository null contracts, anti-patterns, coverage targets and a pre-PR checklist, with stack syntax delegated to the tests modules."
---

# Testing Architecture - Complete Guide

> **Project context.** Rules here are generic. Active stack modules (`project.yaml → stack`), project invariants and `overrides:` take precedence.

## Purpose

Use this file when reviewing the tests in a PR, or deciding which tests a change needs. It holds the stack-neutral rules. The authoritative contracts are [[unit-tests]] and [[testing-strategy]]; when in doubt, defer to them and any gold-standard reference test the project's overlay cites.

Framework syntax (boilerplate, mocking, assertions, traits, naming format) lives in the module for `{{stack.tests}}` (e.g. [[xunit-nsubstitute-awesomeassertions]]); UI tests in the modules listed in `stack.ui_tests` (e.g. [[bunit]], [[playwright-blazor]]). In paths below, `Acme` stands for `{{solution.root_namespace}}`.

## How It Works

### Test Pyramid (Enforced, Not Aspirational)
```
        /  E2E  \          5%  - Browser automation, critical user journeys only
       /  Integ  \         15% - Real database required
      /    UI     \        --  - Component tests (when stack.ui is set)
     /   Unit     \        80% - Fast, isolated — Application handlers + domain logic
```

> Integration tests need a real database (a live server or a container, see [[testcontainers]]). When the environment has none, a failure for that reason is a missing precondition, not a test failure. Decide per project which suites run on every PR and which run after merge; the PR gate is `pr_gate.steps`.

### Test Project Structure

Roles from `solution.projects`; the actual names are in the overlay [[solution-structure]].

| Role | Contents |
|---|---|
| `tests_unit` | Handler + domain logic, < 50 ms per test |
| `tests_integration` | ORM queries, DB constraints — needs a real database |
| `tests_blazor` | Component tests (when `stack.ui_tests` includes a component-test module) |
| `tests_browser` | Browser page-level flows |
| `tests_architecture` | Dependency rules (NetArchTest / ArchUnitNET) |
| shared test-support project (if any) | Builders, random-data helper, predicate assertions, fake `TimeProvider` |

### Stack

The test framework, mocking library and assertion library are chosen in `stack.tests` and described in its module, including mandatory per-file boilerplate, traits/categories and the method-naming format. Packages in `{{stack.forbidden_packages}}` are never added, even "just for one test". Prefer manual construction plus builders over auto-generated fixtures: it keeps the scenario readable.

### Mandatory Boilerplate

Every unit test file follows the module's boilerplate. Generic requirements regardless of stack:

- One test class per handler, named `{HandlerName}Tests.cs`, namespace mirroring the source namespace.
- The constructor (or the framework's per-test setup) creates the test doubles and the system under test; no shared static state.
- Whatever category / trait mechanism CI uses to select suites is applied consistently (see the module).
- If a domain type collides with a framework type name (e.g. an entity called `Task`), the file aliases the framework type explicitly; record the collision in the overlay [[gotchas]].

### Naming

A test name states **scenario and expected outcome** and reads cold. The exact format is the module's; the shape is "handler / unit → scenario → outcome":

```
Handle_ValidInput_SucceedsAndSaves
Handle_OrderNotFound_ReturnsFailure
Handle_ProductNotFound_ReturnsFailure
Handle_PaymentProviderFails_RollsBackAndReturnsFailure
Handle_DuplicateOrderLine_DoesNotInsertSecond
Handle_CancelledToken_ThrowsOperationCanceledException
```

### Scenario Minimum Per Handler

Every handler needs at least `{{conventions.min_scenarios_per_handler}}` scenarios. The canonical six:

1. **Happy path** — valid input → success + the write called with the expected entity.
2. **Not-found / null branch** — repository returns `null`; handler takes the correct branch.
3. **Invariant / business-rule violation** — returns a failure, no writes.
4. **External dependency failure** — the faked service returns a failure; the handler propagates it and does not commit.
5. **Cancellation** — pass a cancelled `CancellationToken`; assert `OperationCanceledException`.
6. **Idempotency / duplicate guard** — re-running with the same input does not double-insert.

Add a test for every additional `if`/branch in the handler. The minimum is the floor, not the target.

### Test Data Strategy

Priority order — use whichever fits, in this order:

1. **Builders** from the shared test-support project — whenever the entity has more than ~2 required fields (`new OrderBuilder().WithCustomerId(1).WithStatus(OrderStatus.Open).Build()`).
2. **Inline object initializers** for small DTOs with 1–3 fields (`new OrderDto { CustomerId = 1, Reference = "PO-1" }`).
3. **A random-data helper** (one static class wrapping e.g. Bogus) for realistic values: `RandomData.Email()`, `RandomData.String("PREFIX-")`, `RandomData.Int()`.

Do **not** wire up a faker (`Faker<T>`) directly in test files — that is the helper's job — and do not use auto-fixture libraries that hide what the scenario depends on. Concrete builder / helper names: the overlay and the `{{stack.tests}}` module.

### Test Doubles

Mocking syntax is in the `{{stack.tests}}` module. Generic rules for any library:

- Stub `null` explicitly for the not-found branch; echo saved entities back when the handler uses the return value; stamp an ID on save when the handler reads it.
- Verify writes with a **business-intent predicate** and an exact call count (`once`), never a bare "was called".
- Assert that something did **not** happen with the library's explicit "did not receive" form.
- Let the library wrap async return values; don't hand-wrap them unless the module says so.

### Repository Null Contracts

Stubs must respect the real contract of `{{stack.type_names.repository}}` / `{{stack.type_names.read_repository}}`. The typical contract (confirm against [[persistence]] and the ORM module):

| Method                      | Null contract                                             |
|-----------------------------|-----------------------------------------------------------|
| `GetAsync(id)`              | Returns `null` if not found. Never throws.               |
| `FirstOrDefaultAsync(pred)` | Returns `null` if no match.                              |
| `SingleOrDefaultAsync(pred)`| Returns `null` if no match; **throws if >1 match**.      |
| `ListAsync(pred)`           | Returns **empty list**, never null.                       |

Stubbing a list method → `null` asserts a state that cannot happen in production — it masks real bugs. Always stub it to an empty or real list.

### Predicate Verification

When a handler passes a filter lambda (`Expression<Func<T, bool>>`) to a repository method and that filter is business logic, capture it in the stub and evaluate it against one instance that **should** match and one that **should not** (e.g. `new Order { CustomerId = 42 }` vs `new Order { CustomerId = 99 }`). Keep a shared helper (e.g. `ExpressionAssert.Matches(captured, shouldMatch, shouldNotMatch)`) in the test-support project rather than repeating the compile-and-invoke code.

### Assertion Style

- Outcome first — never read the result's value before asserting success (on failure you get a confusing null-reference error).
- On failure, assert the error is present and carries the expected kind or message fragment.
- Repository interaction — assert the business intent, not every property.
- DateTimes — assert relative to the injected `TimeProvider`, not against wall-clock values.
- Do **not** mix two assertion styles (framework `Assert.*` and a fluent library) in the same class. In a legacy file that uses one style, match local style.

### Async Patterns

- Test methods are `async Task` — never `async void`.
- `await` every async call. Never `.Result`, `.Wait()` or `.GetAwaiter().GetResult()`.
- Cancellation: `using var cts = new CancellationTokenSource(); cts.Cancel();` then assert the async call throws `OperationCanceledException`.
- Clock-dependent code: inject `TimeProvider` and use a fake time provider (e.g. `FakeTimeProvider` from `Microsoft.Extensions.TimeProvider.Testing`) — never `DateTime.Now` / `DateTime.UtcNow`. Business "now" is `{{stack.type_names.business_now}}`.

### Test Anti-Patterns

- Verifying a write with a bare "was called" — use a predicate and a count.
- Mocking `DbContext` or `IQueryable` — use integration tests instead.
- Sleeping / `Task.Delay` to "wait for async".
- Catching exceptions in the test body — let the framework surface them, or use its async-throws assertion.
- Asserting on log output unless logging is the behaviour under test.
- Reading `DateTime.Now` / `DateTime.UtcNow` directly — inject `TimeProvider`.
- Testing private methods via reflection.
- Parameterised tests that mash several distinct scenarios into one method (one scenario = one test).
- Asserting the value before asserting success.
- Stubbing a list method → `null`.

### FIRST Principles

| Principle    | What it means                                                      |
|--------------|--------------------------------------------------------------------|
| **F**ast     | Unit tests < 50 ms. No real I/O, no `Thread.Sleep`.               |
| **I**ndependent | One test, one behaviour. No shared mutable state between tests. |
| **R**epeatable | Deterministic — no `DateTime.Now`, no random without seed.      |
| **S**elf-validating | Has at least one assertion that can fail.                  |
| **T**imely   | Written alongside the handler, not after the sprint is done.       |

Most .NET test frameworks create a fresh class instance per test — use per-test setup, never share mutable state via static fields.

### Where to Put a Test

| What changed                                          | Test project (role)                          |
|-------------------------------------------------------|----------------------------------------------|
| New handler under `{{solution.paths.application_features}}` | `tests_unit`, mirrored folder, `{Handler}Tests.cs` |
| New ORM query / repository method                     | `tests_integration` (real database)          |
| New component logic                                   | `tests_blazor` (component-test module)       |
| Page-level user flow                                  | `tests_browser` (browser module)             |
| Cross-system contract                                 | E2E suite, if the project has one            |
| Architectural rule (e.g. "Domain has no ORM refs")    | `tests_architecture`                         |

### Coverage Targets (Application Layer)

| Target                                                     | Goal    | Hard floor |
|------------------------------------------------------------|---------|------------|
| Line coverage                                              | 85%     | 70%        |
| Branch coverage                                            | 80%     | 65%        |
| Mission-critical areas (money, core aggregates, external sync — list them in the overlay) | 85–90%  | 80%        |
| Query-only handlers without side effects                   | 60–70%  | 50%        |
| Critical paths (auth, money, persistence)                  | 100%    | 100%       |

Branch coverage of failure paths matters more than line coverage.

### Running Tests

The commands come from `project.yaml`:

```bash
{{commands.test_unit}}                 # unit, unfiltered
{{commands.test_architecture}}         # architecture rules
{{commands.test_integration}}          # needs a database
dotnet test {{solution.file}} /p:CollectCoverage=true /p:CoverletOutputFormat=opencover
```

Run the unit suite **unfiltered** unless the module says a filter is safe: some category mechanisms (e.g. xUnit traits) are not inherited by nested classes, so a filter silently skips tests. The PR gate is `pr_gate.steps`; quote the counts in `{{pr_gate.pr_body_section}}`.

### Integration Testing

Integration tests cover ORM behaviour that mocked repositories cannot: query translation, projections, DB constraints, concurrency tokens. They use the real `{{stack.type_names.db_context}}` against a real database.

- `WebApplicationFactory` for API-level tests; Testcontainers for a disposable database ([[testcontainers]]).
- Respawn (or equivalent) for fast DB reset between tests.
- Missing database = missing precondition, not a red test. Document which pipeline runs these suites.

ORM specifics: the `{{stack.orm}}` module (e.g. [[efcore]]).

### Architecture Tests

`tests_architecture` enforces layer boundaries mechanically (see [[architecture]] for the dependency rules). Typical rules:

```csharp
// Syntax follows the {{stack.tests}} module; the rule shapes are generic.
public void DomainShouldNotReferenceApplication()
{
    Types.InAssembly(typeof(SomeDomainEntity).Assembly)
        .ShouldNot()
        .HaveDependencyOn(typeof(SomeCommand).Assembly.GetName().Name)
        .GetResult().IsSuccessful.Should().BeTrue();
}

public void HandlersShouldBeSealed()
{
    Types.InAssembly(typeof(SomeCommandHandler).Assembly)
        .That().HaveNameEndingWith("Handler")
        .Should().BeSealed()
        .GetResult().IsSuccessful.Should().BeTrue();
}
```

### Pre-PR Checklist

- [ ] Every public branch in the handler has a named test.
- [ ] At least `{{conventions.min_scenarios_per_handler}}` scenarios per handler.
- [ ] Every external-failure mode (`null`, throws, returns empty) has a test.
- [ ] At least one cancellation-token test exists.
- [ ] No test relies on `DateTime.Now`, real I/O, or sleeping.
- [ ] Every write verification has an exact count — "once", not a bare "was called".
- [ ] "Did not happen" assertions use the explicit negative form.
- [ ] Test names describe the scenario and outcome — readable cold.
- [ ] The module's mandatory boilerplate (category / trait, aliases) is present in every file.
- [ ] No mixing of assertion styles within a single class.
- [ ] Module review checklist for `{{stack.tests}}` passed.

### Reference Files

The overlay names the project's gold-standard tests (a handler test showing builders and predicate capture, a test showing the naming style, the predicate helper, the builders folder, the random-data helper). Add them to the project's [[unit-tests]] extension.

## Related Files

- [[unit-tests]] — authoritative unit-test contract
- [[testing-strategy]] — pyramid, suites, categories
- [[testcontainers]] — disposable databases for integration tests
- [[architecture]] — dependency rules the architecture suite enforces
- [[persistence]] — repository contracts the stubs must respect
- [[code-review]] — main review checklist
- [[gotchas]] — test-runner traps
- Modules: [[xunit-nsubstitute-awesomeassertions]], [[bunit]], [[playwright-blazor]], [[efcore]]
