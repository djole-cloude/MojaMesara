---
title: "UI test module — bUnit"
category: "modules/tests"
tags: [module, testing, bunit, blazor, components]
summary: "Rules for projects whose stack.ui_tests includes bunit: component tests in the Blazor test project, a shared test context with substitutes, driving the rendered component instead of private members, dispatcher-safe interaction, deterministic disposal, and coverage that includes Razor markup."
---

# UI test module — bUnit

> **Project context.** Rules here are generic. Active stack modules (`project.yaml → stack`), project invariants and `overrides:` take precedence.

## Purpose

**Activation:** this module is active when `project.yaml → stack.ui_tests` contains `bunit`. Its *Hard rules* bind every test in `{{solution.projects.tests_blazor}}`.

bUnit renders a Razor component in memory, without a browser, and lets a test click, type and inspect the markup. It is the fast layer of UI testing: parameters, lifecycle, render output, event callbacks. Real browser behaviour (WASM bootstrap, CSS, JS interop for real) belongs to browser tests ([[playwright-blazor]]).

The test stack (xUnit, NSubstitute, AwesomeAssertions) follows the module for `{{stack.tests}}`. In code blocks, `Acme` stands for `{{solution.root_namespace}}`. The domain (`Order`, `Customer`) is a neutral example.

## Hard rules

1. **Component tests live in `{{solution.projects.tests_blazor}}`** with `[Trait("Category", "Blazor")]` on every class. A lazily loaded feature module's tests go in a matching `Modules/{Feature}/` folder.
2. **At least `{{conventions.min_scenarios_per_handler}}` scenarios per non-routable component** (a meta test can enforce it, with a baseline that only shrinks).
3. **Drive the rendered component.** Click, type, raise `EventCallback`s, then assert on markup or on substitutes. Never use `BindingFlags.NonPublic`, `UnsafeAccessor` or other private-member reflection; if a member must be reached, make it `internal` and use `InternalsVisibleTo`.
4. **One shared test context** (a project base class deriving from `BunitContext`) registers substitutes for every service the UI injects: API client interfaces, state services, the viewport service, `NavigationManager` helpers. Tests override individual substitutes.
5. **Interact on the renderer's dispatcher** when anything else can re-render the component (timers, timeouts, async continuations): `await cut.InvokeAsync(() => cut.Find("button.save").Click());`.
6. **Never assert "nothing happened" right after advancing a clock or disposing.** Wait for a signal that the loop ended, or dispose deterministically with `await DisposeComponentsAsync()`.
7. **Time comes from `FakeTimeProvider`** registered in the context; never a real delay.
8. **JS interop is explicit:** the context runs JS interop in strict mode by default; set up each expected call (`JSInterop.SetupVoid("viewport.init")`) rather than switching the whole context to loose mode.
9. **Coverage must include markup:** do not exclude `CompilerGeneratedAttribute` in the coverage settings, or every lambda and every `RenderFragment` body disappears from the report.
10. **Run the suite before a PR** that touches UI projects or `*.razor` files (the matching `pr_gate.steps` entry).

## Shapes

### Shared context

```csharp
public abstract class AcmeTestContext : BunitContext
{
    protected IOrdersApiClient OrdersApi { get; } = Substitute.For<IOrdersApiClient>();
    protected IViewportService Viewport { get; } = Substitute.For<IViewportService>();   // IsCompact == false by default
    protected FakeTimeProvider Time { get; } = new(new DateTimeOffset(2026, 1, 15, 10, 0, 0, TimeSpan.Zero));

    protected AcmeTestContext()
    {
        Services.AddSingleton(OrdersApi);
        Services.AddSingleton(Viewport);
        Services.AddSingleton<TimeProvider>(Time);
        Services.AddLocalization();
        JSInterop.SetupVoid("viewport.init");
        // With a component library that needs a root wrapper (e.g. TelerikRootComponent),
        // register its services here and render components inside the wrapper.
    }
}
```

### Component test

```csharp
[Trait("Category", "Blazor")]
public sealed class OrderSummaryCardTests : AcmeTestContext
{
    [Fact]
    public void RendersOrderNumberAndTotal()
    {
        var cut = Render<OrderSummaryCard>(p => p
            .Add(c => c.Order, new OrderDto { Number = "ORD-17", Total = 120.5m }));

        cut.Find("[data-testid='order-number']").TextContent.Should().Be("ORD-17");
    }

    [Fact]
    public async Task ClickingSaveCallsApiOnce()
    {
        var cut = Render<OrderEditor>(p => p.Add(c => c.Order, new OrderDto { OrderId = 5 }));

        await cut.InvokeAsync(() => cut.Find("button.save").Click());

        await OrdersApi.Received(1).SaveOrderAsync(Arg.Is<OrderDto>(o => o.OrderId == 5), Arg.Any<CancellationToken>());
    }

    [Fact]
    public void CompactViewportStacksTiles()
    {
        Viewport.IsCompact.Returns(true);

        var cut = Render<OrderDashboard>();

        cut.FindAll(".tile").Should().OnlyContain(t => t.ClassList.Contains("full-width"));
    }
}
```

### Waiting for async render

```csharp
cut.WaitForAssertion(() => cut.FindAll("tr.order-row").Count.Should().Be(3));
cut.WaitForState(() => cut.Instance.IsLoaded);       // only when the state is internal API by design
```

## Gotchas

| Symptom | Cause | Rule |
|---|---|---|
| `UnknownEventHandlerIdException`, only under coverage or on a slow runner | `Find(...).Click()` outside the dispatcher while a timer re-rendered the component, so the handler id changed | Find and click inside `cut.InvokeAsync(...)` |
| After disposing the context and advancing the fake clock, a timer callback still runs on the "disposed" page, rarely and only in CI | bUnit 2's context `Dispose()` only queues renderer disposal when the dispatcher is busy on another thread, so the component's `Dispose` can run after the test's next line | Treat it as the real race it mirrors: callbacks re-check their cancellation token inside the callback; use `await DisposeComponentsAsync()` for deterministic disposal |
| Coverage shows no lines for a component's markup or any lambda | `CompilerGeneratedAttribute` excluded in the coverage settings | Keep it out of `ExcludeByAttribute` |
| A test passes but production renders the compact branch wrongly | The viewport substitute defaults to landscape (`IsCompact == false`) | Set `IsCompact` to `true` in the tests for compact behaviour |
| A component throws on render in tests only | A library component needs its root wrapper or registered services | Register the library's services and render inside the wrapper in the shared context |
| `JSRuntime` call not set up | Strict JS interop mode | Set up the specific call; avoid global loose mode |
| A test reaches a private field through reflection | Testing implementation, not behaviour | Drive the UI or make the member `internal` |

## Glossary

| Term | Meaning |
|---|---|
| **bUnit** | Blazor component testing library; renders components in memory. |
| **`BunitContext`** | The test context (bUnit 2; `TestContext` in bUnit 1) holding services, JS interop and the renderer. |
| **`Render<T>`** | Renders a component (bUnit 2; `RenderComponent<T>` in bUnit 1) and returns the rendered fragment `cut`. |
| **`cut`** | "Component under test": the rendered component with `Find`, `FindAll`, `Instance`, `Markup`. |
| **`InvokeAsync`** | Runs an action on the renderer's dispatcher. |
| **`WaitForAssertion` / `WaitForState`** | Re-evaluate until a render satisfies the condition or a timeout passes. |
| **Strict JS interop** | Every JS call must be set up; an unexpected call fails the test. |

## Review checklist

- [ ] Class carries the `Blazor` category and sits next to its feature or module folder.
- [ ] At least `{{conventions.min_scenarios_per_handler}}` scenarios for a new component.
- [ ] Interaction through the rendered markup; no private reflection.
- [ ] Clicks inside `InvokeAsync` when timers or async work can re-render.
- [ ] Fake time; no real delays; deterministic disposal when disposal is under test.
- [ ] Compact and landscape branches both covered when the component branches on the viewport.
- [ ] JS interop calls set up explicitly.

## Trade-offs and Decisions

- **Why bUnit over browser tests for most UI logic?** Milliseconds per test, no running app, precise failure messages. Browser tests stay for what only a browser can show.
- **Why ban private reflection?** It couples tests to implementation and lets untested markup pass; an architecture ratchet keeps the existing exceptions from growing.

## Related Files

- [[blazor-wasm]] — the components under test.
- [[playwright-blazor]] — browser tests.
- [[xunit-nsubstitute-awesomeassertions]] — the shared test stack.
- [[testing-strategy]] — where component tests sit in the pyramid.
