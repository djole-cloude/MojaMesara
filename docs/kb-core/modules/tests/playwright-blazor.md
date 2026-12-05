---
title: "UI test module — Playwright for Blazor"
category: "modules/tests"
tags: [module, testing, playwright, browser, blazor, e2e]
summary: "Rules for projects whose stack.ui_tests includes playwright-blazor: DOM, URL and window.Blazor waits instead of NetworkIdle, stable selectors, a traced session that fails on console errors, cached sign-in state, skip-when-app-down fixtures, tiers, and flake handling."
---

# UI test module — Playwright for Blazor

> **Project context.** Rules here are generic. Active stack modules (`project.yaml → stack`), project invariants and `overrides:` take precedence.

## Purpose

**Activation:** this module is active when `project.yaml → stack.ui_tests` contains `playwright-blazor`. Its *Hard rules* bind every test in `{{solution.projects.tests_browser}}`.

Browser tests drive a real Chromium against the running API and Blazor host. They are the slowest and most fragile layer, kept for what only a browser shows: WASM bootstrap, client routing, component-library behaviour, real JS interop. Know the difference from an in-process "E2E" suite: a `WebApplicationFactory` host plus bUnit components is **not** browser testing, has no Playwright dependency and needs no running app.

The test stack follows the module for `{{stack.tests}}`. In code blocks, `Acme` stands for `{{solution.root_namespace}}`. The domain (`Order`, `Customer`) is a neutral example.

## Hard rules

1. **Never wait for `LoadState.NetworkIdle`.** Blazor routes on the client; in-app navigation issues no page load, so `NetworkIdle` times out or resolves too early. Wait on the DOM (`WaitForSelectorAsync`, a locator's `WaitForAsync`), the URL (`WaitForURLAsync`) or a JS condition (`WaitForFunctionAsync`).
2. **Wait for `window.Blazor` before interacting** with anything a render cycle produced. Blazor renders markup before its event handlers attach; a click right after the DOM wait can be a silent no-op.
3. **Match URLs by path, not `EndsWith`.** `/login?returnUrl=...` does not end with `/login`.
4. **No fixed sleeps** (`WaitForTimeoutAsync(N)`) as synchronisation. A short render-frame buffer after `window.Blazor` is the only tolerated use, and it lives in one page object, documented.
5. **Selectors, in order of preference:** `data-testid` (`GetByTestId`) where it exists, ARIA role and accessible name, stable ids, `title`, the component library's own classes and data attributes. Never brittle positional CSS chains. New components get a `data-testid` on a wrapping element (never on a component-library tag that does not declare it).
6. **Reusable locators live in page objects.** A locator used twice moves to the page object.
7. **Every session is traced:** a session wrapper subscribes to `page.Console` (errors) and `page.PageError`, demotes a "success" to a failure when an un-ignored error was seen, and saves a trace zip and a full-page screenshot whenever the session is not a clean success. Tests end with `session.MarkSuccess()`.
8. **Skip, do not fail, when the app is down or credentials are missing:** `[SkippableFact]` + `Skip.IfNot(fixture.AppIsReachable, ...)`. Use skips only for environment preconditions, never for data the test is meant to verify.
9. **Credentials only from user secrets or environment variables.** Never commit them.
10. **Sign in once and reuse storage state,** refreshed before the access token expires; invalidate the cache after a test that kills the session.
11. **Every class:** `[Trait("Category", "Browser")]`, the browser collection fixture, and optionally a `Tier` trait (`Smoke`, `Nightly`; default `Full`).
12. **A test that writes shared data restores it** in `try/finally`, best-effort, never masking the real failure.
13. **Assert disabled state through ARIA or classes** when the component library renders `aria-disabled` instead of the native attribute.

## Shapes

### Wait strategies

```csharp
// The element that proves the page rendered
await page.Locator("h1").WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = timeoutMs });

// WASM has bootstrapped; handlers attach after this
await page.WaitForFunctionAsync("() => typeof window.Blazor !== 'undefined'",
    null, new PageWaitForFunctionOptions { Timeout = timeoutMs });

// Left the login page, matched by path
await page.WaitForURLAsync(
    url => !new Uri(url).AbsolutePath.Equals("/login", StringComparison.OrdinalIgnoreCase),
    new PageWaitForURLOptions { Timeout = timeoutMs });

// In-app navigation
await page.GetByRole(AriaRole.Link, new() { Name = "Orders" }).ClickAsync();
await page.WaitForURLAsync("**/orders");
```

### Fixture

```csharp
public sealed class BrowserFixture : IAsyncLifetime
{
    public IPlaywright Playwright { get; private set; } = null!;
    public IBrowser Browser { get; private set; } = null!;
    public bool AppIsReachable { get; private set; }

    public async Task InitializeAsync()
    {
        // bind App / Browser / TestCredentials options from appsettings.Test.json, user secrets, env vars
        // optional: start API and UI host processes when App:AutoStart is true
        Playwright = await Microsoft.Playwright.Playwright.CreateAsync();
        Browser = await Playwright.Chromium.LaunchAsync(new() { Headless = options.Headless });
        AppIsReachable = await ProbeAsync(options.BaseUrl);           // short HTTP probe, any status < 500
    }

    public Task<IBrowserContext> NewContextAsync(string? storageState = null) =>
        Browser.NewContextAsync(new() { IgnoreHTTPSErrors = true, BaseURL = options.BaseUrl, StorageState = storageState });

    public async Task DisposeAsync() { await Browser.CloseAsync(); Playwright.Dispose(); }
}

[CollectionDefinition(Name)]
public sealed class BrowserCollection : ICollectionFixture<BrowserFixture> { public const string Name = "Browser"; }
```

### Test

```csharp
[Trait("Category", "Browser")]
[Trait("Tier", "Smoke")]
[Collection(BrowserCollection.Name)]
public sealed class OrdersListFlowTests(BrowserFixture fixture)
{
    [SkippableFact]
    public async Task SignedInUserSeesOrdersGrid()
    {
        Skip.IfNot(fixture.AppIsReachable, "App not reachable; start the API and UI host.");
        Skip.If(string.IsNullOrWhiteSpace(fixture.Credentials.Username), "TestCredentials:Username not set.");

        await using var session = await AuthHelper.SignInTracedAsync(fixture, nameof(SignedInUserSeesOrdersGrid));
        var orders = new OrdersListPage(session.Page);

        await orders.GotoAsync();
        await orders.WaitForLoadedAsync();
        (await orders.Rows.CountAsync()).Should().BeGreaterThan(0);

        session.MarkSuccess();
    }
}
```

### Sign-in

Log in by waiting for the user-name field, then for `window.Blazor`, then pressing Enter in the password field rather than clicking a component-library submit button: on a cold WASM start the click can race the render cycle and silently do nothing. Cache the storage state for a few minutes **less** than the access-token lifetime: a refresh rotates the shared refresh token, and every other context built from the same cookies would then be signed out.

### Tiers

| Tier | Filter | Use for |
|---|---|---|
| `Smoke` | `Tier=Smoke` | App-unusable failures, login, auth, under about 15 s each |
| `Full` (no trait) | `Tier!=Nightly` | Feature flows, edge cases, modals |
| `Nightly` | `Tier=Nightly` | Injected slowness, visual baselines, locales, multi-user |

### Running

```bash
# start API and UI host (or enable auto-start in the test settings)
pwsh {{solution.src_root}}/{{solution.projects.tests_browser}}/bin/Debug/{{solution.dotnet_version}}/playwright.ps1 install chromium   # once per machine
dotnet test {{solution.src_root}}/{{solution.projects.tests_browser}} --filter "Tier=Smoke"
pwsh .../playwright.ps1 show-trace traces/<test>-<timestamp>.zip                                      # debug a failure
```

When the suite auto-starts the app, launch with the HTTPS launch profile (the first profile is often HTTP on another port), drain the child processes' stdout and stderr asynchronously (a full pipe buffer deadlocks), and kill the entire process tree on teardown.

## Gotchas

| Symptom | Cause | Rule |
|---|---|---|
| A click does nothing on a freshly rendered grid or form | Handlers attach after the markup renders | Wait for `window.Blazor`, then for the specific element state |
| A wait passes but the page still shows the previous record | The URL or parent element changed before child components re-rendered | Wait on content that proves the new record (its id or number in the child) |
| A test reads an empty grid while data is still loading | The wait also resolves on the "no records" placeholder, or the count is taken right after navigation | Wait for the row you expect, or assert through the API |
| A toast's text cannot be read | The toast auto-closed between two reads | Read it in a single `WaitForFunctionAsync` evaluation |
| A disabled button reads as enabled | The library renders `aria-disabled` plus a class, not `disabled` | Assert the ARIA attribute or class |
| Every test times out with "intercepts pointer events" | An overlay (license warning, error banner) covers the page | Fix the environment (see the component-library module), then rerun |
| `Wait timed out` on a component-library selector after an upgrade | Theme classes or data attributes changed | Inspect the DOM in the trace viewer and update the page object |
| Passes locally, fails on a slower runner | A fixed sleep or a wait on the wrong signal | Replace with an event-based wait; do not raise timeouts blindly |
| Many tests skip after a database reset | Baseline data missing | Run a `Baseline` precondition test first; it fails loudly |
| Browser runs leave changed images in the working tree | Screenshot or baseline artefacts written under tracked folders | Restore them before committing, or write them outside the repo |
| Killing one run stops everyone's runs | `taskkill` by image name | Kill by process id or process tree |

## Glossary

| Term | Meaning |
|---|---|
| **Playwright** | Browser automation library (`Microsoft.Playwright`). |
| **Locator** | A lazy, auto-waiting element query (`page.Locator`, `GetByRole`, `GetByTestId`). |
| **Storage state** | Serialised cookies and local storage used to start a signed-in context. |
| **Trace** | A zip with DOM snapshots, network and console per step; opened with `show-trace`. |
| **Traced session** | The wrapper that captures console and page errors and saves traces on failure. |
| **Page object** | A class holding the locators and actions for one page. |
| **Tier** | Run-depth trait: `Smoke`, `Full`, `Nightly`. |

## Review checklist

- [ ] No `NetworkIdle`, no fixed sleeps as synchronisation.
- [ ] Waits on DOM, URL path or `window.Blazor`.
- [ ] Selectors through page objects; `data-testid` or ARIA preferred.
- [ ] Session traced and `MarkSuccess()` is the last line; deliberate console errors explicitly ignored.
- [ ] `[SkippableFact]` with app and credential guards; no committed credentials.
- [ ] `Category` and collection attributes present; tier chosen deliberately.
- [ ] Shared data restored in `try/finally`.
- [ ] The test could not be written lower in the pyramid (bUnit or API level).

## Trade-offs and Decisions

- **Skip instead of fail when the app is down:** the suite can run anywhere without false reds; the price is that it gives no coverage unless someone runs it with the app live. Say so in the overlay when CI does not run it.
- **Console errors fail the test:** an uncaught Blazor exception surfaces as a JS console error, so this catches failures that never show an error banner.
- **Cached sign-in:** saves minutes per run; the cache must expire before the token does.

## Related Files

- [[bunit]] — the fast component-test layer.
- [[blazor-wasm]] — the app under test.
- [[telerik-blazor]] — component-library selectors and the license overlay.
- [[testing-strategy]] — where browser tests sit in the pyramid.
- [[xunit-nsubstitute-awesomeassertions]] — the shared test stack.
