---
title: "UI module — Blazor WebAssembly"
category: "modules/ui"
tags: [module, ui, blazor, webassembly, razor, responsive, lazy-loading]
summary: "Rules for projects with stack.ui = blazor-wasm: page and component layout with code-behind, API access only through the typed HTTP client, no Application or Domain references, base-relative links, lazily loaded feature modules, and responsive-from-the-start layout."
---

# UI module — Blazor WebAssembly

> **Project context.** Rules here are generic. Active stack modules (`project.yaml → stack`), project invariants and `overrides:` take precedence.

## Purpose

**Activation:** this module is active when `project.yaml → stack.ui` is `blazor-wasm`. Its *Hard rules* bind every change to `{{solution.projects.ui}}`, `{{solution.projects.ui_host}}` and any Razor class library they load.

The UI is a client of the API and nothing more. It renders DTOs, calls the API through the typed client, and holds only presentation state. Component-library specifics (grids, windows, tile layouts) are in the module for `{{stack.ui_components}}`; the project's visual design system lives in the overlay.

In code blocks, `Acme` stands for `{{solution.root_namespace}}`. The domain (`Order`, `Customer`, `WorkOrder`) is a neutral example.

## Hard rules

1. **The UI reaches the API only through the typed client interfaces** in `{{solution.paths.api_clients}}` (the `{{stack.http_client}}` module). No `HttpClient` built or called directly in a component.
2. **UI projects never reference `{{solution.projects.application}}` or `{{solution.projects.domain}}`.** They use the shared DTO and view-model types; no mapping in the UI.
3. **No business rules in `.razor` or `.razor.cs`.** Rules live in the Application handler; the UI only reflects the result.
4. **Markup in `.razor`, logic in the `.razor.cs` partial class.** `@code { }` blocks hold one-liners at most.
5. **`[Inject]` properties in the code-behind**, never `@inject` in markup.
6. **Route parameters** via `[Parameter]`; query-string values via `[SupplyParameterFromQuery(Name = "...")]`. One routed page per file.
7. **No cross-page state in static fields.** Page-local state is private fields on the code-behind; shared ambient state travels through a cascading value or a scoped state service.
8. **Links and navigation are base-relative.** The same build may be served at `/`, under a sub-path (`<base href>` rewritten at deploy) or as a trimmed sub-app, so no leading slash in `NavigateTo(...)`, `href`, JS `fetch`/`a.href` targets. Home is `"./"`, never `""`. Not links: `@page "/route"` templates, API paths, absolute `https://` URLs.
9. **A `returnUrl` is followed only when `NavigationManager.IsLocalUrl(...)`** (or the project's equivalent) accepts it.
10. **Save handlers never throw.** Catch the client's API exception, show the error, stay on the page.
11. **Static styles live in the component's `.razor.css`** or the shared stylesheet; inline `style=` only for data-driven values. `::deep` only to style child-component markup.
12. **Every new screen is responsive from the start** (see *Shapes → Responsive layout*): one compact-tier boolean drives layout, no bare `calc(100vh - Npx)` heights, no viewport-relative width over `100vw`.
13. **New features with their own route prefix are lazily loaded feature modules** when the project uses that pattern (see *Shapes → Feature modules*). A feature folder inside the shared UI project is for cross-cutting areas only.
14. **Forms** use `EditContext` + a validator component; call `Validate()` before submit.

## Shapes

### Folder layout

```
{{solution.projects.ui}}/Features/{Area}/
    Pages/{PageName}.razor
    Pages/{PageName}.razor.cs        <- partial class code-behind
    Components/{ComponentName}.razor (+ .razor.cs, + .razor.css)

Acme.UI.{Feature}/                   <- a lazily loaded feature module, same layout one level up
    {Feature}Module.cs
    Pages/, Components/, Logic/, Services/
```

### Page code-behind

```csharp
public partial class OrderDetails
{
    [Inject] private IOrdersApiClient OrdersApiClient { get; set; } = null!;
    [Inject] private NavigationManager Navigation { get; set; } = null!;

    [Parameter] public int OrderId { get; set; }
    [SupplyParameterFromQuery(Name = "mode")] private string? Mode { get; set; }

    private OrderDto? _order;
    private EditContext? _editContext;
    private bool _isSaving;

    protected override async Task OnInitializedAsync()
    {
        _order = await OrdersApiClient.GetOrderByIdAsync(OrderId);
        _editContext = new EditContext(_order);
    }

    private async Task SaveAsync()
    {
        if (_order is null || _editContext is null || !_editContext.Validate())
        {
            return;
        }

        _isSaving = true;
        try
        {
            await OrdersApiClient.SaveOrderAsync(_order);
            Navigation.NavigateTo("orders");                  // base-relative: no leading slash
        }
        catch (Refit.ApiException ex)
        {
            ShowSaveError(ExtractErrorMessage(ex));            // server-side validation / business error
        }
        finally
        {
            _isSaving = false;
        }
    }
}
```

### Base-relative navigation

```csharp
Navigation.NavigateTo("orders/42");                                  // not "/orders/42"
var current = Navigation.ToBaseRelativePath(Navigation.Uri);         // compare without a leading slash
if (returnUrl is not null && Navigation.IsLocalUrl(returnUrl)) { Navigation.NavigateTo(returnUrl); }
```

CSS `url(...)` resolves against the CSS file, so keep asset URLs relative to the bundle. An architecture test that scans for new root-relative links is cheap and catches regressions.

### Render modes

| Mode | When |
|---|---|
| Interactive WebAssembly, set globally by the host | The default for a pure WASM app; no per-page `@rendermode` needed |
| `InteractiveServer` | Data-heavy pages that need immediate interactivity (Blazor Web App hosts only) |
| `InteractiveAuto` | Server first while WASM downloads |
| Static SSR | Read-only content pages without event handlers |

### Feature modules (lazy loading)

A feature module is a Razor class library that holds one feature's whole UI and is downloaded on first use.

| Rule | Mechanism |
|---|---|
| A module references the shared UI project, never the reverse, never another module | Architecture test over project references and referenced assemblies |
| A module owns its route prefixes; no page elsewhere uses them | A catalogue of modules (name, assembly, prefixes) checked by the same test |
| The host publishes the module lazily | `ProjectReference` plus `<BlazorWebAssemblyLazyLoad Include="Acme.UI.{Feature}.wasm" />` in the host csproj |
| Loading | The router's `OnNavigateAsync` loads the module's assembly on the first visit to one of its routes; the shell preloads the module of a deep-linked route |
| Feature-only services | The host container is sealed before the module arrives, so the module registers its services in its own `ConfigureServices` and pages resolve them through a module service provider (closed types only, no keyed or open-generic registrations) |
| Menu entries | Stay in the shared UI (they render before the module is downloaded) and name only routes |
| Tests | bUnit and browser tests follow the module into their own folders; coverage guards enumerate the shared UI plus every module |

A Telerik-free (or otherwise dependency-free) core library may sit under the shared UI to serve slim hosts. It has no `@page` (the main router does not scan it, and a route there would clash), and no root `_Imports.razor` when that would collide with the shared UI's.

### Responsive layout

| Concept | Rule |
|---|---|
| Compact tier | One breakpoint (for example `<= 900px`, phones and portrait tablets) exposed as a boolean `IsCompact` by a scoped viewport service fed by JS `matchMedia`. Every component-driven layout decision branches on it |
| Phone CSS breakpoint | A second, smaller breakpoint (for example `<= 640px`) only for CSS-only helpers. Do not invent a third |
| Rebuild on flip | Put `@key="@Viewport.IsCompact"` on a stateful layout component so a flip rebuilds it instead of fighting imperative state |
| Persisted layouts | Never save or restore a user's layout state while compact; a one-column state would overwrite the desktop arrangement |
| Heights | `Height="@(Viewport.IsCompact ? "auto" : "calc(100vh - 580px)")"`, never a bare `calc(100vh - N)` |
| Widths | Never a viewport-relative width over `100vw`; clamp very wide dialogs at source with `min(1700px, calc(100vw - 32px))` |

```csharp
[Inject] public IViewportService Viewport { get; set; } = null!;

protected override async Task OnInitializedAsync()
{
    Viewport.CompactChanged += OnViewportChanged;
}

protected override async Task OnAfterRenderAsync(bool firstRender)
{
    if (firstRender)
    {
        await Viewport.InitializeAsync();    // matchMedia needs JS interop, so after the first render; idempotent
        StateHasChanged();
    }
}

private void OnViewportChanged() => _ = InvokeAsync(StateHasChanged);

public void Dispose() => Viewport.CompactChanged -= OnViewportChanged;
```

## Gotchas

| Symptom | Cause | Rule |
|---|---|---|
| `MissingMethodException` at runtime after a package bump | Stale `_framework` files in `bin`/`obj` of the WASM projects | Clean `bin`/`obj` of the UI and host projects, hard-refresh the browser |
| A component tag renders as plain HTML, or `@onclick`/`@bind` does nothing | Razor resolves component tags and directive attributes from `@using` in `_Imports.razor` only; a C# global using is not enough | Add the namespace to the folder's `_Imports.razor` |
| A page in a Razor class library is never routed | The host router does not scan that assembly (or it is lazily loaded and not registered yet) | Register the assembly with the router (`AdditionalAssemblies` or the lazy loader) |
| A link leaves the app when it is hosted under a sub-path | Root-relative URL ignores `<base href>` | No leading slash (hard rule 8) |
| A page that reads the current route breaks under a sub-path | `new Uri(Nav.Uri).AbsolutePath` includes the base path | Use `ToBaseRelativePath` |
| Event handlers fire after the component is gone; `ObjectDisposedException` | A subscription to a service event was never removed | Implement `IDisposable` and unsubscribe; for a base class that is already disposable, override and call `base.Dispose()` |
| A derived page never loads its data | A new `OnInitializedAsync` override on a base that loads data skipped `await base.OnInitializedAsync()` | A brand-new override calls base first; never add a base call to an existing override that lacked one (behaviour change) |
| The UI shows the same scoped data whatever the user picks | The selection lives only in the browser, while the server reads a claim minted at login | Pass the selection explicitly with the request; the server validates it against the user's allowed scope |
| A timer callback runs on a disposed page | The callback is marshalled through `InvokeAsync` without re-checking cancellation | Re-check the lifetime token inside the callback |

## Glossary

| Term | Meaning |
|---|---|
| **Page** | A routed component (`@page`). |
| **Component** | A reusable building block without a route. |
| **Code-behind** | The `.razor.cs` partial class holding the component's C#. |
| **Cascading value** | Ambient state passed down the render tree. |
| **Render mode** | Where a component runs: WebAssembly, Server, Auto, static SSR. |
| **CSS isolation** | `{Component}.razor.css`, scoped automatically by the build. |
| **Feature module** | A lazily loaded Razor class library for one feature. |
| **Compact tier** | The viewport width range where layouts collapse to one column. |
| **Base-relative URL** | A URL resolved against `<base href>`; written without a leading slash. |

## Review checklist

- [ ] No UI reference to Application or Domain; data only through the typed client.
- [ ] No business rule or mapping in the component.
- [ ] Markup and code-behind split; `[Inject]` in code-behind; no `@inject`.
- [ ] No static cross-page state.
- [ ] Every link, `NavigateTo` and JS URL is base-relative; any `returnUrl` passes `IsLocalUrl`.
- [ ] Save path catches the API exception and stays on the page.
- [ ] Event subscriptions removed on dispose.
- [ ] Compact tier handled: heights, widths, persisted layout, stateful layouts keyed.
- [ ] New feature with its own route prefix built as a feature module (when the project uses them), and the module catalogue updated.
- [ ] Component tests added per the `{{stack.ui_tests}}` modules.

## Trade-offs and Decisions

- **Why code-behind?** Markup stays readable, C# gets full tooling, and tests drive the rendered component instead of private methods.
- **Why base-relative everywhere?** One build serves several hosts and paths; a root-relative link is a bug that only shows up on the sub-path deployment.
- **Why lazily loaded feature modules?** Start-up download stays flat as features grow. The cost is a module catalogue and a sealed host container, which the architecture tests keep honest.
- **Why one compact boolean instead of CSS media queries for layout?** Component libraries position elements with inline styles that media queries cannot override; a component-level branch is the supported path.

## Related Files

- [[telerik-blazor]] — component-library rules when `stack.ui_components` is `telerik-blazor`.
- [[refit]] — the typed API client.
- [[bunit]] and [[playwright-blazor]] — component and browser tests.
- [[layer-boundaries]] — the UI's allowed references.
- [[gotchas]] — generic .NET and tooling traps.
