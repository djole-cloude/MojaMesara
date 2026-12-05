---
paths:
  - "**/*.razor"
  - "**/*.razor.cs"
  - "**/*.razor.css"
---

# Razor components

Loaded when you touch a Razor component. These are the hard rules in short; the canonical text is the active UI module `{{kb.core_dir}}/modules/ui/{{stack.ui}}.md` plus the component-library module `{{kb.core_dir}}/modules/ui-components/{{stack.ui_components}}.md` (skip a module whose value is `none`). Where this file and the KB differ, the KB wins.

- The UI reaches the API only through the typed clients in `{{solution.paths.api_clients}}`. No `HttpClient` in a component.
- UI projects never reference `{{solution.projects.application}}` or `{{solution.projects.domain}}`. No business rules and no mapping in `.razor` / `.razor.cs`.
- Markup in `.razor`, logic in the `.razor.cs` partial class; `[Inject]` properties in the code-behind, not `@inject` in markup.
- No cross-page state in static fields. Navigation and links are base-relative (no leading slash).
- Save handlers never throw: catch the client exception, show the error, stay on the page.
- Every new screen is responsive from the start; static styles go in `.razor.css`.
- Component tests follow the `bunit` module when `stack.ui_tests` lists it: at least `{{conventions.min_scenarios_per_component}}` scenarios per component.
- Project UI rules (design system, invariants whose `scope` matches this path) live in `{{kb.project_dir}}`; open them before changing layout or styling.
