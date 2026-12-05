---
title: "UI components module — Telerik UI for Blazor"
category: "modules/ui-components"
tags: [module, ui, telerik, blazor, grid, window, tilelayout, license]
summary: "Rules for projects with stack.ui_components = telerik-blazor: prefer Telerik components, license and feed setup through NuGet.Config and a license file, the always-rendered window, responsive TileLayout and modal handling, and the component traps that throw on first render."
---

# UI components module — Telerik UI for Blazor

> **Project context.** Rules here are generic. Active stack modules (`project.yaml → stack`), project invariants and `overrides:` take precedence.

## Purpose

**Activation:** this module is active when `project.yaml → stack.ui_components` is `telerik-blazor`. It extends the UI module for `{{stack.ui}}` with the rules for Telerik components. Telerik is a commercial library with a private NuGet feed and a license key; both cause build and runtime traps that look unrelated.

In code blocks, `Acme` stands for `{{solution.root_namespace}}`. The domain (`Order`, `WorkOrder`) is a neutral example.

## Hard rules

1. **Prefer Telerik components over hand-rolled ones:** `TelerikGrid`, `TelerikUpload`, `TelerikNotification`, `TelerikButton`, `TelerikComboBox`, `TelerikWindow`. Search the shared UI for an existing wrapper (grid column management, export, virtualisation) before writing another.
2. **File upload uses `TelerikUpload`.** No JavaScript-interop file pickers.
3. **Errors and confirmations surface through `TelerikNotification`** (or the project's wrapper), not `alert()`.
4. **A dependency-free core library never references Telerik**, directly or transitively, when the project has one. An architecture test walks project references and the assets file to enforce it.
5. **Never put an attribute on a `Telerik*` tag that the component does not declare as a `[Parameter]`**, including `data-testid`. Most Telerik components do not capture unmatched attributes and throw on first render. Put test anchors on `Class` or on a wrapping element.
6. **Windows are always rendered and bound:** `<TelerikWindow @bind-Visible="_isOpen">`, never `@if (open) { <TelerikWindow Visible="true"> }`. Guard the content inside and null-safe the title.
7. **Never set `Top`/`Left` to centre a window.** Telerik centres it; a calculated `Left` goes negative on narrow screens.
8. **`TelerikTileLayout` in the compact tier:** clamp `Columns` **and** every tile's `ColSpan`, disable `Resizable`/`Reorderable`, and key the layout on the compact flag.
9. **The license key never lands in the repository.** The private feed credentials in `NuGet.Config` are a placeholder that CI substitutes; never remove or rename the placeholder.
10. **Bind the types the component expects:** `TimeOnly?` for `TelerikTimePicker`, matching key types for combo `Value` and `Data`, a class (not a struct) as the item type of a `Data`-bound grid.

## Shapes

### Feed and license setup

```xml
<!-- NuGet.Config next to the solution: the password is a placeholder CI replaces -->
<packageSources>
  <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
  <add key="telerik" value="https://nuget.telerik.com/v3/index.json" />
</packageSources>
<packageSourceCredentials>
  <telerik>
    <add key="Username" value="api-key" />
    <add key="ClearTextPassword" value="%TELERIK_NUGET_KEY%" />   <!-- or a placeholder token CI rewrites -->
  </telerik>
</packageSourceCredentials>
```

- CI replaces the placeholder from a secret before `restore`. Developers keep real credentials in a local copy marked `skip-worktree`, or in an environment variable, never in a commit.
- The **license key** is read at build time. Prefer `TELERIK_LICENSE_PATH` pointing at a license file (for example `%APPDATA%\Telerik\telerik-license.txt`) over the `TELERIK_LICENSE` variable: Windows truncates long environment variables at 4095 characters.
- Check the build log for the "subscription is active" line after any license change.

### Always-rendered window

```razor
<TelerikWindow @bind-Visible="_isEditOpen" Width="min(900px, calc(100vw - 32px))" Modal="true">
    <WindowTitle>@(_editing?.Number ?? string.Empty)</WindowTitle>
    <WindowContent>
        @if (_editing is not null)
        {
            <OrderEditor Order="_editing" OnSaved="CloseEditor" />
        }
    </WindowContent>
</TelerikWindow>
```

A global CSS guard that clamps every `.k-window` to the viewport in the compact tier and re-centres it (`left: 50%` plus `translateX(-50%)`) fixes all dialogs at once; an opt-in class can make true full-screen dialogs (scanner, camera) win by specificity on phones.

### Responsive TileLayout

```razor
<TelerikTileLayout @ref="_tileLayout"
                   @key="@Viewport.IsCompact"
                   Columns="@ResponsiveTiles.Columns(Viewport.IsCompact, 36)"
                   Resizable="@(!Viewport.IsCompact)"
                   Reorderable="@(!Viewport.IsCompact)">
    <TileLayoutItems>
        @foreach (var tile in _visibleTiles)
        {
            <TileLayoutItem ColSpan="@ResponsiveTiles.Span(Viewport.IsCompact, tile.ColSpan)" RowSpan="@tile.RowSpan">
                ...
            </TileLayoutItem>
        }
    </TileLayoutItems>
</TelerikTileLayout>
```

```csharp
public static class ResponsiveTiles
{
    public static int Columns(bool isCompact, int wide, int compact = 1) => isCompact ? compact : wide;
    public static int Span(bool isCompact, int wide, int compact = 1) => isCompact ? Math.Min(compact, wide) : wide;
}
```

Pages that persist the tile arrangement (`GetState`/`SetState` plus local storage) restore it only when not compact, reset an "applied" flag on every flip, and return early from the reorder and resize handlers while compact.

### Grid loading

```razor
<TelerikGrid TItem="OrderRow" OnRead="@ReadOrders" Height="@(Viewport.IsCompact ? "auto" : "calc(100vh - 300px)")">
```

Load inside `OnRead`, or call `Rebind()` after a lifecycle fetch finishes; `OnRead` fires once at first render.

### Scheduler default view by tier

```csharp
private SchedulerView _view = SchedulerView.Week;
// after the viewport is initialised on first render:
if (Viewport.IsCompact) { _view = SchedulerView.Day; }
```

Bind with `@bind-View="_view"`; a hard-coded `View=` also breaks the toolbar's view switcher. Switch Week to Day only when entering compact; never override the user's choice going back.

## Gotchas

| Symptom | Cause | Rule |
|---|---|---|
| Every page shows a "No license found" toast; browser tests time out with "intercepts pointer events" | A truncated `TELERIK_LICENSE` variable (Windows cuts at 4095 characters) only warns at build time | Use `TELERIK_LICENSE_PATH` with the variable unset; check for "subscription is active" in the log |
| CI restore fails after a `NuGet.Config` edit | The credentials placeholder CI substitutes was removed or renamed | Never touch the placeholder; local credentials live outside the commit |
| `MissingMethodException` after a Telerik upgrade | Stale WASM `_framework` files | Clean `bin`/`obj` of the UI and host projects, hard-refresh |
| Component compiles, throws on first render | An undeclared attribute (a typo, or `data-testid`) on a `Telerik*` tag | Anchor tests on `Class` or a wrapper; an architecture test can scan for it |
| Dialogs stack or will not close | `@if (...) { <TelerikWindow Visible="true"> }` | Always render the window and `@bind-Visible` |
| First render throws and the whole render batch dies silently | `TelerikTimePicker` bound to `TimeSpan?` | Bind `TimeOnly?`; convert with `TimeOnly.FromTimeSpan` / `ToTimeSpan` |
| Grid shows "No records available" on cold load only | `OnRead` fired before the lifecycle fetch completed | Load inside `OnRead` or `Rebind()` after the fetch |
| A disabled button is reported as enabled by a browser test | `Enabled=false` renders `aria-disabled` and `k-disabled`, not the native `disabled` attribute | Assert on the ARIA attribute or class |
| A combo box clears its bound value on load | A `Value` set while `Data` is still empty is wiped; int keys never match a string value | Render the combo after its lookup data is loaded; keep key types consistent |
| A `Data`-bound grid throws before rendering | Struct item type (for example `KeyValuePair<string,string>`) | Project onto a small class; `OnRead` grids are unaffected |
| Column overlays land on the wrong columns after a state round-trip | `GridColumnState.Field` is null after JSON serialisation | Match columns by declaration order |
| `Columns="1"` on a TileLayout has no effect | The effective column count derives from the widest tile's `ColSpan` | Clamp every `ColSpan` too |
| A window is half off-screen on a phone | Telerik writes inline `width`/`left` at open time; a CSS `max-width` alone leaves a stale `left` | The global modal guard re-centres with a transform |
| A grid header selector broke after an upgrade | Newer versions dropped `data-field` on header cells | Use `data-col-index` or ARIA attributes in tests |
| A Telerik Reporting test fails on Linux | The Windows package build has no drawing backend on a non-Windows host | Skip such tests when the drawing backend is unavailable, or build with the cross-platform graphics package |
| A printed report shows the wrong record | A report that binds only by a parent id falls back to the first child without an explicit render scope | Pass the chosen record through the renderer's scope; do not add a new data-source parameter, every stored template would need a re-import |

## Glossary

| Term | Meaning |
|---|---|
| **Telerik UI for Blazor** | The commercial component library (`Telerik.UI.for.Blazor`). |
| **Kendo theme** | The CSS theme Telerik components use; classes start with `k-` (`k-grid`, `k-window`, `k-disabled`). |
| **`TelerikRootComponent`** | The root wrapper every Telerik component needs above it (in the layout, and in component tests). |
| **`OnRead`** | Grid data callback for server-style paging, sorting and filtering. |
| **TileLayout** | A draggable, resizable dashboard grid of tiles. |
| **License key** | The build-time key from `TELERIK_LICENSE_PATH` or `TELERIK_LICENSE`. |

## Review checklist

- [ ] An existing Telerik component or shared wrapper used where one fits.
- [ ] No undeclared attribute on a `Telerik*` tag.
- [ ] Windows always rendered with `@bind-Visible`; no manual `Top`/`Left`.
- [ ] TileLayout: `Columns` and every `ColSpan` clamped, keyed on the compact flag, layout persistence skipped while compact.
- [ ] Grid heights use the compact ternary; grids load in `OnRead` or rebind.
- [ ] Bound types match (`TimeOnly?`, key types, class item types).
- [ ] No Telerik reference in a dependency-free core library.
- [ ] No license key or feed credential in the diff.

## Trade-offs and Decisions

- **Why prefer the library over hand-rolled widgets?** Accessibility, keyboard handling and theming come for free; the cost is that layout must follow the library's inline-style model instead of media queries.
- **Why an always-rendered window?** Conditional rendering fights the component's own open/close state and leaves orphaned overlays.
- **Why a license file over an environment variable?** The file survives Windows' variable length limit and is per-user, never in the repo.

## Related Files

- [[blazor-wasm]] — the UI rules this module extends.
- [[bunit]] — component tests (the Telerik root wrapper).
- [[playwright-blazor]] — selecting Telerik markup in browser tests.
- [[nuget-central-packages]] — package versions and feeds.
