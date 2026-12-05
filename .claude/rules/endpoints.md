---
paths:
  - "**/Endpoints/**"
---

# API endpoints

Loaded when you touch an endpoint or route handler. Hard rules in short; the canonical text is the active API module `{{kb.core_dir}}/modules/api/{{stack.api}}.md`, with REST design in `{{kb.core_dir}}/05_CODE_REVIEW/api-design.md`. Where this file and the KB differ, the KB wins.

- Layout per feature: `{{solution.paths.endpoints}}` registers the group; each route has its own handler at `{{solution.paths.route_handlers}}`.
- A handler binds, dispatches and returns the result through the project's result-to-HTTP conversion. No business logic, mapping, validation or hand-built status results in the handler.
- Dependencies arrive as method parameters; always accept and forward `CancellationToken`.
- Every handler carries OpenAPI metadata (response types, summary); the tag goes once on the route group.
- Routes are lowercase, kebab-case, under `{{conventions.api_route_prefix}}`. Never silently change an existing route; a breaking change gets a new version.
- No per-endpoint middleware or filters without explicit instruction.
- When `stack.http_client` is not `none`, mirror every endpoint the UI consumes in the typed client (`{{solution.paths.api_clients}}`) in the same change.
- Commands and queries are registered as `conventions.handler_registration` says ({{conventions.handler_registration}}), at `{{solution.paths.handler_registration}}`.
