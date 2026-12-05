---
title: "Feature Implementation — End-to-End Checklist"
category: "processes/implementation"
tags: [processes, workflow, feature, checklist]
summary: "The fixed top-to-bottom sequence for adding or changing a feature (orient, domain, DTO, application, API, API client, UI, tests, verify, checkpoint), where each step defers its shapes to the active stack module and steps for inactive stack areas are skipped."
---

# Feature Implementation — End-to-End Checklist

## Purpose

The fixed sequence for adding or modifying a feature. Follow it top to bottom; skip a step only when its stack area is inactive (`none` in `project.yaml → stack`) or the feature genuinely does not need it, and say which steps you skipped and why.

This file owns the **order** of the work. The **shapes** (class layouts, registration, route syntax, test shape) belong to the active modules and the core standards linked from each step. Code paths below come from `solution.paths.*`; `{Feature}`, `{Subject}`, `{Verb}` and `{Area}` stay literal tokens.

## Core Concepts

| Step | Runs when | Shapes come from |
|---|---|---|
| 0 Orient | Always | [[conventions]], [[code-style]], [[layer-boundaries]] |
| 1 Domain | A new entity, value object or type code is genuinely required | [[domain-conventions]], `modules/orm/{{stack.orm}}.md` |
| 2 DTO and mapping | Data crosses a layer | [[mapping]], `modules/mapping/{{stack.mapping}}.md` |
| 3 Application | Always for behaviour changes | `modules/cqrs/{{stack.cqrs}}.md` |
| 4 API endpoint | The feature is reachable over HTTP | `modules/api/{{stack.api}}.md` |
| 5 API client | `stack.http_client` is not `none` | `modules/http-client/{{stack.http_client}}.md` |
| 6 UI | `stack.ui` is not `none` and the change is user-facing | `modules/ui/{{stack.ui}}.md`, `modules/ui-components/{{stack.ui_components}}.md` |
| 7 Tests | Always | [[testing-strategy]], [[unit-tests]], `modules/tests/{{stack.tests}}.md`, each `stack.ui_tests` module |
| 8 Verify | Always | [[release-process]] §PR gate |
| 9 Checkpoint | Always | [[core-principles]] Rule 10 |

Every step also respects the project's `invariants:`: before touching a path in an invariant's `scope`, open its `doc`.

## How It Works

### 0. Orient (Read before Write — Rule 8)

- [ ] Read [[conventions]], [[code-style]] and the active modules for the layers you will touch.
- [ ] Open the closest existing feature under `{{solution.paths.application_features}}` (with `{Feature}` = a similar feature) and skim its commands and queries.
- [ ] Open the matching endpoint folder (`{{solution.paths.endpoints}}`) for the endpoint pattern.
- [ ] Note: the feature name (singular, PascalCase), the UI area name and the route base path.
- [ ] Check the project's `features` overlay (`{{kb.project_dir}}/03_FEATURES/`) for the feature area you touch.

### 1. Domain (only if genuinely required)

- [ ] Add the entity or value object in `{{solution.projects.domain}}`: persistence-ignorant, behaviour on the aggregate ([[domain-conventions]]).
- [ ] New type codes or enumerations follow the existing pattern; do not invent string constants.
- [ ] Persistence configuration in `{{solution.projects.infrastructure_persistence}}` per the ORM module.
- [ ] Schema change: create the migration per the ORM module and `{{solution.paths.migrations}}`. Check `invariants:` for schema rules (parity scripts, shared databases). **Coordinate with a human before running a migration against any shared or production database.** A migration is orchestrator-tier work ([[agentic-workflow]]).

### 2. DTO and mapping

- [ ] Add the DTO (or view model, if UI-shaped) in the project the solution uses for contracts. No behaviour in the DTO, and no validation that belongs on the entity.
- [ ] Add the mapping in `{{solution.paths.mappers}}` per the mapping module.

### 3. Application

- [ ] Add the query and/or command and its handler under `{{solution.paths.application_features}}`, in the shape the CQRS module defines.
- [ ] Data access follows `conventions.persistence_access` (`{{conventions.persistence_access}}`). With `repository-only`, reach data only through `{{stack.type_names.repository}}` / `{{stack.type_names.read_repository}}`, commit through `{{stack.type_names.unit_of_work}}`, and use no ORM types in this layer.
- [ ] Prefer projections that the database executes; client-side evaluation is `{{conventions.ef_client_evaluation}}`.
- [ ] Validate inputs at the top of the handler and return a failure `{{stack.type_names.result_type}}` for business-rule violations. Don't throw for expected outcomes.
- [ ] "Now" comes from `{{stack.type_names.business_now}}`, never `DateTime.Now`.
- [ ] Register the handler as the project requires (`conventions.handler_registration: {{conventions.handler_registration}}`; with `explicit`, in `{{solution.paths.handler_registration}}`).

### 4. API endpoint

- [ ] Add the route handler at `{{solution.paths.route_handlers}}` in the shape the API module defines.
- [ ] Register the route in `{{solution.paths.endpoints}}`.
- [ ] A new feature group is wired in the same place existing groups are wired. Do not invent a second wiring mechanism.

### 5. API client (when `stack.http_client` is active)

- [ ] Update the client interface under `{{solution.paths.api_clients}}`.
- [ ] The client route must match the endpoint route **exactly**, including case and trailing slashes.

### 6. UI (when `stack.ui` is active and the change is user-facing)

- [ ] Add or change the page or component per the UI module (and the UI-components module when one is active).
- [ ] The UI reaches the API only through the API client; it never references `{{solution.projects.application}}` or `{{solution.projects.domain}}`.
- [ ] Validate before submit; surface API errors to the user the way the UI module prescribes.

### 7. Tests

- [ ] Handler tests in `{{solution.projects.tests_unit}}`, mirroring the feature folder.
- [ ] At least **{{conventions.min_scenarios_per_handler}} scenarios** per handler ([[unit-tests]] lists which).
- [ ] The test category or trait the project's test strategy requires ([[testing-strategy]]).
- [ ] Database-touching code gets the integration coverage [[testing-strategy]] demands.
- [ ] UI changes get component or browser tests per the active `stack.ui_tests` modules.

### 8. Verify (Rule 12 — fail loud)

- [ ] `{{commands.build}}`: zero errors, no new warnings.
- [ ] `{{commands.test_unit}}`: green, **unfiltered**.
- [ ] Every other `pr_gate.steps` entry whose `when_paths` match the change.
- [ ] If the UI changed: run it (`{{commands.run_ui}}`) and click the path through. Don't claim "works" without doing it.
- [ ] State explicitly which files you added or modified and which checks you ran.

### 9. Checkpoint summary (Rule 10)

End with three bullets:

- What was added or changed.
- What is verified (commands run, results).
- What is **not** verified, and why (e.g. "integration tests need a database, not run").

## Examples

A checkpoint for "add GET /v1/products/{id}" with an API client and a UI page:

```
- Changed: GetProductByIdQuery + handler, mapping, GetProductByIdRouteHandler, route registration,
  IProductsApiClient.GetByIdAsync, ProductDetails page, 7 handler-test scenarios.
- Verified: `{{commands.build}}` (0 errors); `{{commands.test_unit}}` (passed 418, failed 0, skipped 0);
  UI host run and the details page opened for an existing and a missing id.
- Not verified: integration suite (no database here); skipped step 1 (no new entity).
```

## Trade-offs and Decisions

- **Order over freedom.** Inside-out (domain → application → API → client → UI) means each layer compiles against something real; jumping to the UI first produces placeholder contracts that leak into tests.
- **Shapes live in modules.** Swapping a CQRS, API or UI library changes one module, not this checklist.
- **Skipped steps are declared.** A silent skip looks the same as a forgotten step in review.

## Related Files

- [[core-principles]] — the loop this checklist instantiates.
- [[agentic-workflow]] — who does which step.
- [[layer-boundaries]] — what may reference what.
- [[release-process]] — the PR gate run in step 8.
