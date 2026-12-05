---
title: "Unit Tests — Contract"
category: "standards/testing/unit"
tags: [standards, testing, unit-tests, scenarios, mocking, edge-cases]
summary: "The stack-neutral contract for every unit test: file and class shape, method naming, the mandatory scenarios per handler, test-data priority, async and verification rules, repository null contracts, anti-patterns, the edge-case probe and the pre-PR pass."
---

# Unit Tests — Contract

## Purpose

The contract every test in `{{solution.projects.tests_unit}}` follows, whatever the test libraries. Read [[testing-strategy]] first for where unit tests fit. The concrete framework, mocking and assertion APIs, the file skeleton in that stack and its library-specific traps live in the module for `{{stack.tests}}` (for example [[xunit-nsubstitute-awesomeassertions]]). Packages in `{{stack.forbidden_packages}}` are never introduced in tests either.

In code blocks, `Acme` stands for `{{solution.root_namespace}}`.

## Core Concepts

### File and class shape

- One test class per handler: `{HandlerName}Tests.cs`. The namespace mirrors the source (`Acme.Tests.Unit.Orders.Commands`).
- The class carries the unit category trait, so a filtered run can select it.
- Collaborators are created once per test in the constructor (the framework builds a fresh instance per test). The system under test is built from those collaborators by hand: no container, no auto-mocking.
- Shared default stubs (for example "save echoes the entity back") go in the constructor; scenario-specific stubs go in the test.

### Method naming

- **Concatenated PascalCase, no underscores:** `<MethodUnderTest><Scenario><ExpectedOutcome>`.
- With analyzer `CA1707` active and `TreatWarningsAsErrors=true`, an underscore in a test method name **fails the build**. Check `{{solution.paths.build_props}}`; match the existing tests either way.
- Examples: `HandleValidInputSucceedsAndSaves`, `HandleOrderNotFoundReturnsFailure`, `HandleExternalSyncFailsDoesNotCommit`, `HandleDuplicateLineDoesNotInsertSecond`.

### Mandatory scenarios

At least `{{conventions.min_scenarios_per_handler}}` per handler. The default six:

1. **Happy path**: valid input; assert success and the persistence calls.
2. **Not found / null branch**: the repository returns null; the handler takes the right branch.
3. **Invariant or business-rule violation**: returns a failure and writes nothing.
4. **External dependency failure**: a collaborator returns a failure or throws; the handler propagates it and does not commit.
5. **Cancellation**: a cancelled token; assert `OperationCanceledException` or that the token reached the collaborator.
6. **Idempotency / duplicate guard**: re-running with the same input does not double-insert.

Add a test for every additional `if` or branch.

### Test data, in priority order

1. **Builders** from the shared test-common project (`new OrderBuilder().WithCustomerId(1).WithLineCount(3).Build()`). Use one whenever the entity has more than about two required fields.
2. **Inline object initializers** for small DTOs with one to three fields.
3. **A randomiser** for values whose content does not matter (email, phone, a unique string).
4. **No auto-fixture libraries.** If a builder is missing for an entity you need repeatedly, add it to test-common or mention it; do not inline a one-off in a test.

## How It Works

### Verification rules

- Verify repository and unit-of-work interactions with an **exact count** (`received once`, not "received at least once") and an argument predicate that states the **business intent**, not every property.
- "Did not happen" is asserted explicitly (`did not receive Save`), especially on failure paths.
- Assert `IsSuccess` before reading `Value`: on failure, reading the value first gives a confusing null-reference failure.
- Do not assert exact timestamps; pin the clock with `FakeTimeProvider` and compare against it.
- Use one assertion style per class. When adding to an older file in a different style, match the file.

### Predicate verification

Repository calls take expression predicates. Capture the predicate the handler passed and evaluate it against a matching and a non-matching entity, instead of trusting `any predicate`:

```csharp
// Shape only; the capture syntax comes from the mocking library of the active tests module.
Expression<Func<Order, bool>>? captured = null;
// ... stub SingleOrDefaultAsync to store its first argument in `captured` and return null ...

await handler.Handle(new GetOrderByIdQuery(42));

ExpressionAssert.Matches(
    captured,
    shouldMatch: new Order { OrderId = 42 },
    shouldNotMatch: new Order { OrderId = 99 });
```

A small `ExpressionAssert` helper (compile the expression, run it on both samples) belongs in test-common.

### Async rules

- Test methods return `Task` (`public async Task`), never `async void`.
- `await` every async call. Never `.Result`, `.Wait()` or `.GetAwaiter().GetResult()` in a test.
- Cancellation: create a `CancellationTokenSource`, pass its token, and assert the collaborator received **that** token.
- Stubbing an async method usually needs only the value; most mocking libraries wrap it in `Task` / `ValueTask` for you.

### Repository null contracts

Mirror of [[persistence]]; if they differ, `persistence.md` wins. Kept here because stubbing against the wrong null contract is the most common mock-setup bug.

| Repository method | Null contract |
|---|---|
| `GetAsync(id)` | `null` when not found; never throws |
| `FirstOrDefaultAsync(predicate)` | `null` when nothing matches |
| `SingleOrDefaultAsync(predicate)` | `null` when nothing matches; **throws** on more than one |
| `GetArrayAsync(predicate)` | **Empty array**, never null |

Stubbing `GetArrayAsync` to return null tests a state production cannot reach and masks real bugs.

### Edge-case probe — before declaring "tested"

Give each item a yes / no / not-applicable answer with a reason:

1. Null or empty inputs: null command or DTO, null optional fields, empty strings and collections. Assert the failure **and** that nothing was saved.
2. Boundary values: `0`, `-1`, `int.MaxValue`, exactly at a limit, single-item collections.
3. Uniqueness and duplicates: duplicate keys, idempotent retry, already-exists upsert.
4. Missing parent or foreign key.
5. Authorization: caller lacks the role, or is outside the resource's tenant / owner scope.
6. Concurrency: the commit throws a concurrency exception.
7. Illegal state transitions: closing a closed entity, status moving backwards.
8. Time: past, future, end of month, DST change, business-local versus UTC.
9. Collections: empty, one, many, internal duplicates, null versus empty.
10. Numbers: division by zero, overflow, decimal rounding, negative amounts.
11. Strings: null, empty, whitespace, unicode, maximum length, control characters.
12. Cancellation before the call.
13. Repository failures: not found, the repository throws.
14. Side effects: the commit is called exactly once on success and zero times on failure.
15. Predicates and regexes: captured and evaluated, not accepted blindly.

### Pre-PR pass

- [ ] Every public branch of the handler has a named test.
- [ ] Every external failure mode (null, throws, empty) has a test.
- [ ] At least one cancellation test exists.
- [ ] No test depends on the real clock, real I/O or sleeping.
- [ ] Every interaction count is exact.
- [ ] "Did not happen" assertions are explicit.
- [ ] Each test name states the scenario and the outcome and reads cold.

### Anti-patterns

- ❌ A bare "save was called" check without an argument predicate.
- ❌ Mocking the `DbContext` or `IQueryable`.
- ❌ Sleeping or `Task.Delay` to "wait for async".
- ❌ Catching exceptions in the test body; let the framework surface them or use its throws-assertion.
- ❌ Asserting on log output unless logging is the behaviour under test.
- ❌ Reading `DateTime.Now` / `DateTime.UtcNow`.
- ❌ Testing private methods through reflection.
- ❌ One parameterised test that mashes several distinct scenarios together.

## Examples

```csharp
// Shape of a handler test class; the API calls are illustrative. Acme stands for {{solution.root_namespace}}.
namespace Acme.Tests.Unit.Orders.Commands;

[Trait("Category", "Unit")]
public sealed class SubmitOrderCommandHandlerTests
{
    private readonly IRepository<Order> _orderRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly FakeTimeProvider _time = new();
    private readonly SubmitOrderCommandHandler _handler;

    public SubmitOrderCommandHandlerTests()
    {
        _orderRepository = /* substitute from the mocking library */;
        _unitOfWork = /* substitute */;
        _handler = new SubmitOrderCommandHandler(_orderRepository, _unitOfWork, _time);
    }

    [Fact]
    public async Task HandleOrderNotFoundReturnsFailureAndDoesNotCommit()
    {
        // arrange: GetAsync returns null
        var result = await _handler.Handle(new SubmitOrderCommand(42));

        // assert: result is a failure; SaveChangesAsync was not received
    }
}
```

The fully working version of this skeleton, in the concrete stack, is in the tests module.

## Trade-offs and Decisions

- **Hand-built SUTs, no auto-mocking.** Every dependency is visible in the test; a new constructor parameter breaks the tests that should notice it.
- **Builders over auto-fixture.** Test data says what matters to the scenario; random graphs hide it.
- **Six scenarios as a floor.** It forces the failure branches into view; the ratchet in [[testing-strategy]] keeps the floor from eroding.

## Related Files

- [[testing-strategy]]
- [[persistence]]
- [[conventions]]
- [[xunit-nsubstitute-awesomeassertions]]
- [[testcontainers]]
