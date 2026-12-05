---
title: "Test module — xUnit, NSubstitute, AwesomeAssertions"
category: "modules/tests"
tags: [module, testing, xunit, nsubstitute, awesomeassertions, unit-tests]
summary: "Rules for projects with stack.tests = xunit-nsubstitute-awesomeassertions: the file skeleton, underscore-free naming, the Category trait and the unfiltered unit run, the mandatory scenarios per handler, NSubstitute and predicate-capture patterns, fake time, and the async traps."
---

# Test module — xUnit, NSubstitute, AwesomeAssertions

> **Project context.** Rules here are generic. Active stack modules (`project.yaml → stack`), project invariants and `overrides:` take precedence.

## Purpose

**Activation:** this module is active when `project.yaml → stack.tests` is `xunit-nsubstitute-awesomeassertions`. Its *Hard rules* bind every test in `{{solution.projects.tests_unit}}`, `{{solution.projects.tests_architecture}}` and `{{solution.projects.tests_integration}}`.

The stack-neutral contract (what a unit test is, the pyramid, which scenarios every handler needs) is core: [[unit-tests]] and [[testing-strategy]]. This module gives the concrete shapes for this library trio.

In code blocks, `Acme` stands for `{{solution.root_namespace}}`. The domain (`Order`, `Customer`, `WorkOrder`) is a neutral example.

## Hard rules

1. **Stack:** xUnit (`[Fact]`, `[Theory]`, `[InlineData]`), NSubstitute, AwesomeAssertions. Nothing from `{{stack.forbidden_packages}}` (typically Moq, FluentAssertions, NUnit, AutoFixture). Test data comes from builders and small inline initialisers.
2. **Every test class carries `[Trait("Category", "<tier>")]`** (`Unit`, `Integration`, `Architecture`, …). A trait is **not inherited** from a base class and a class's own trait hides the base's, so every class states its own.
3. **Run the unit project unfiltered:** `{{commands.test_unit}}`. A `--filter "Category=Unit"` run silently skips nested test classes that carry no trait of their own.
4. **Method names are concatenated PascalCase without underscores:** `<MethodUnderTest><Scenario><ExpectedOutcome>`, for example `HandleOrderNotFoundReturnsFailure`. When `CA1707` is active with `TreatWarningsAsErrors` (see `{{solution.paths.build_props}}`), an underscore fails the build.
5. **At least `{{conventions.min_scenarios_per_handler}}` scenarios per handler,** one `[Fact]` per scenario: happy path, not-found branch, business-rule violation (no writes), external dependency failure (no commit), cancellation, idempotency or duplicate guard. Add one per extra branch.
6. **One assertion style per class:** AwesomeAssertions `.Should()`. Match the local style when adding to an older file that uses `Assert.*`, but never mix both in one class.
7. **Assert the outcome before the value:** `result.IsSuccess.Should().BeTrue();` before `result.Value…`.
8. **Verify with intent:** `Received(1).Save(Arg.Is<Order>(o => …))` with the business-relevant predicate and an exact count; `DidNotReceive()` for "must not happen".
9. **Async all the way:** `public async Task` methods; never `async void`, `.Result`, `.Wait()` or `.GetAwaiter().GetResult()`.
10. **No real clock:** inject `TimeProvider`; tests use `FakeTimeProvider` (or the project's test time provider). Never `DateTime.Now` or `DateTime.UtcNow`.
11. **Respect repository null contracts** ([[efcore]] / [[persistence]]): never stub a state production cannot produce, such as an array method returning `null`.
12. **When the domain has a type named `Task`**, every test file adds `using Task = System.Threading.Tasks.Task;`.

## Shapes

### File skeleton

```csharp
using AwesomeAssertions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Xunit;
using Acme.Application.Orders.Commands;
using Acme.Domain.Orders;
using Task = System.Threading.Tasks.Task;   // only when the domain defines a Task type

namespace Acme.Tests.Unit.Orders.Commands;

[Trait("Category", "Unit")]
public sealed class SaveOrderCommandHandlerTests
{
    private readonly IRepository<Order> _orderRepository = Substitute.For<IRepository<Order>>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly SaveOrderCommandHandler _handler;

    public SaveOrderCommandHandlerTests()
    {
        _orderRepository.Save(Arg.Any<Order>()).Returns(ci => ci.Arg<Order>());
        _handler = new SaveOrderCommandHandler(_orderRepository, _unitOfWork);
    }

    [Fact]
    public async Task HandleValidOrderPersistsAndReturnsSuccess()
    {
        var dto = new OrderDtoBuilder().WithCustomerId(7).Build();

        var result = await _handler.Handle(new SaveOrderCommand(dto));

        result.IsSuccess.Should().BeTrue();
        _orderRepository.Received(1).Save(Arg.Is<Order>(o => o.CustomerId == 7));
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HandleMissingCustomerReturnsFailureAndDoesNotSave()
    {
        var dto = new OrderDtoBuilder().WithCustomerId(0).Build();

        var result = await _handler.Handle(new SaveOrderCommand(dto));

        result.IsSuccess.Should().BeFalse();
        _orderRepository.DidNotReceive().Save(Arg.Any<Order>());
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HandleCancelledTokenThrowsOperationCanceled()
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();
        _unitOfWork.SaveChangesAsync(cts.Token).Throws(new OperationCanceledException());

        var act = () => _handler.Handle(new SaveOrderCommand(new OrderDtoBuilder().Build()), cts.Token).AsTask();

        await act.Should().ThrowAsync<OperationCanceledException>();
    }
}
```

xUnit creates a fresh class instance per test: set up in the constructor, never share mutable state through static fields. Files mirror the source path (`Acme.Tests.Unit/{Feature}/{Commands|Queries}/{Handler}Tests.cs`).

### NSubstitute patterns

```csharp
repo.GetAsync(Arg.Any<int>(), Arg.Any<CancellationToken>()).Returns((Order?)null);      // explicit null
repo.Save(Arg.Any<Order>()).Returns(ci => ci.Arg<Order>());                            // echo
repo.Save(Arg.Any<Order>()).Returns(ci => { var o = ci.Arg<Order>(); o.OrderId = 42; return o; });  // stamp id
repo.Save(Arg.Any<Order>()).Throws(new InvalidOperationException("db"));               // needs ExceptionExtensions
repo.DidNotReceive().Save(Arg.Any<Order>());
```

Async members: `.Returns(value)` is enough; NSubstitute wraps it in `Task` / `ValueTask`. Do not wrap with `Task.FromResult` yourself.

### Predicate capture

When a handler passes a filter lambda to a repository, the filter is business logic. Capture it and evaluate it against matching and non-matching samples:

```csharp
Expression<Func<Order, bool>>? filter = null;
repo.SingleOrDefaultAsync(Arg.Any<Expression<Func<Order, bool>>>(), Arg.Any<CancellationToken>())
    .Returns(ci => { filter = ci.ArgAt<Expression<Func<Order, bool>>>(0); return (Order?)null; });

await handler.Handle(new GetOrderByIdQuery(42));

ExpressionAssert.Matches(filter, shouldMatch: new Order { OrderId = 42 }, shouldNotMatch: new Order { OrderId = 99 });
```

`ExpressionAssert` is a small helper in the shared test project (compile the expression, assert true and false).

### Test data, in priority order

1. **Builders** in the shared test project for any entity with more than about two required fields.
2. **Inline initialisers** for small DTOs.
3. **A random-value helper** (wrapping Bogus) for realistic strings, emails, numbers. Do not wire `Faker<T>` in test files.

A missing builder for a frequently used entity is worth mentioning, not silently inventing inside one test.

### Architecture tests

```csharp
[Trait("Category", "Architecture")]
public sealed class LayerTests
{
    [Fact]
    public void ApplicationDoesNotReferenceEntityFramework() =>
        Types.InAssembly(typeof(SaveOrderCommand).Assembly)
             .ShouldNot().HaveDependencyOn("Microsoft.EntityFrameworkCore")
             .GetResult().IsSuccessful.Should().BeTrue();
}
```

## Gotchas

| Symptom | Cause | Rule |
|---|---|---|
| A large number of unit tests never run | `--filter "Category=Unit"` skips nested classes; the trait is not inherited | Run the unit project unfiltered |
| An integration class never runs in the nightly | The nightly filters by category; the class has no trait of its own, or its own secondary trait hides the base class's | `[Trait("Category", "Integration")]` on every class; a meta test that fails on a missing trait closes the gap |
| The build fails on a test method name | `CA1707` with warnings as errors rejects underscores | Concatenated PascalCase |
| A retry loop under test advances once on `FakeTimeProvider.Advance`, then stalls | Under xUnit's `SynchronizationContext` the continuation after `Task.Delay(…, timeProvider).ConfigureAwait(false)` is queued, not inlined, so the loop re-arms its delay after the test already moved the clock | Advance with no synchronisation context on the thread (a small helper that clears `SynchronizationContext.Current` around `Advance`) |
| A test that runs the real auth or signing service gets no token in a test host | The test registered a second `IConfiguration` over the host's own | `TryAdd` test configuration; put settings into the host (`UseSetting`, `ConfigureAppConfiguration`) |
| An integration test finds rows it did not write | A hosted background service ticked inside the test host | Remove the product's hosted services from test hosts; test a sweep by dispatching its command |
| A "today" assertion is red only just after local midnight | Seed data clamped "an hour ago" into today | Pin the host's `TimeProvider` to a fixed time of day and seed relative to it |
| A `DateTime` assertion is off by the local offset | Business-local versus UTC confusion | `FakeTimeProvider`; compare business-local values |
| A platform-dependent test fails on Linux CI | It needs a Windows-only native dependency | `Skip.IfNot(...)` with a clear reason (`Xunit.SkippableFact`) |
| `NullReferenceException` instead of a readable failure | `result.Value` read before `IsSuccess` | Assert the outcome first |

## Glossary

| Term | Meaning |
|---|---|
| **xUnit** | Test framework: `[Fact]` (one case), `[Theory]` + `[InlineData]` (parameterised). |
| **Trait** | `[Trait("Category", "...")]`; how runners and CI select tests. |
| **NSubstitute** | Mocking library: `Substitute.For<T>()`, `.Returns(...)`, `.Received(n)`, `.DidNotReceive()`, `Arg.Is/Any/Do`. |
| **AwesomeAssertions** | Fluent assertion library with the `.Should()` surface; a different package from FluentAssertions. |
| **`FakeTimeProvider`** | `Microsoft.Extensions.Time.Testing` time source you advance by hand. |
| **`ExpressionAssert`** | Helper that evaluates a captured LINQ predicate against sample entities. |
| **Builder** | Fluent test-data factory (`new OrderDtoBuilder().WithCustomerId(7).Build()`). |

## Review checklist

- [ ] Class has its own `Category` trait; no forbidden package.
- [ ] Names are underscore-free and describe scenario plus outcome.
- [ ] At least `{{conventions.min_scenarios_per_handler}}` scenarios; one per extra branch.
- [ ] Every external failure mode (null, throws, empty) and a cancellation test present.
- [ ] `Received(n)` with exact counts and intent predicates; `DidNotReceive()` for absent calls.
- [ ] Outcome asserted before value; one assertion style per class.
- [ ] No real clock, no I/O, no sleeping, no `.Result`.
- [ ] Stubs respect repository null contracts.
- [ ] No reflection on private members; no mocking of `DbContext` or `IQueryable`.

## Trade-offs and Decisions

- **Why NSubstitute and AwesomeAssertions?** A compact, readable syntax with licences that suit commercial use; the move away from the alternatives is recorded in `stack.forbidden_packages`.
- **Why no AutoFixture?** Explicit builders keep the data a test depends on visible.
- **Why one `[Fact]` per scenario rather than a big `[Theory]`?** Each scenario gets its own name and its own failure message.

## Related Files

- [[unit-tests]] — the stack-neutral unit-test contract.
- [[testing-strategy]] — the pyramid and where each test belongs.
- [[testcontainers]] — integration tests against real infrastructure.
- [[foreach-conduit]] — the handlers under test.
- [[bunit]] — component tests on the same stack.
