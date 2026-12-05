# Core Knowledge Base — Index

1. Find your task below and load only the files its row names. Then do the same in the project index (`{{kb.project_dir}}/00_INDEX.md`).
2. Rows marked *module* load the module for the matching `stack.*` value, e.g. `modules/cqrs/{{stack.cqrs}}.md`. Skip them when the value is `none`.
3. No row fits: the [table of contents](_meta/TOC.md).
4. A file is missing, stale or contradicted by code: **flag it**, do not work around it. A core file is never edited inside a project: record a deviation in `project.yaml → overrides:` and put the project rule in the overlay. KB edits: [documentation-standards](03_STANDARDS/documentation-standards.md).

## Task routing

| Task | Load |
|---|---|
| Always | [conventions](03_STANDARDS/conventions.md), [code-style](03_STANDARDS/code-style.md) |
| Feature end to end | [feature-implementation](04_PROCESSES/feature-implementation.md), [layer-boundaries](02_ARCHITECTURE/layer-boundaries.md); *module* cqrs, api, ui |
| Architecture, layering | [clean-architecture](02_ARCHITECTURE/clean-architecture.md), [layer-boundaries](02_ARCHITECTURE/layer-boundaries.md) |
| Domain, DDD | [domain-conventions](03_STANDARDS/domain-conventions.md) |
| Query / command handler | *module* cqrs; [error-handling](05_CODE_REVIEW/error-handling.md) |
| API / endpoint | *module* api, http_client; [api-design](05_CODE_REVIEW/api-design.md) |
| UI / components | *module* ui, ui_components |
| Persistence, queries, migrations | [persistence](02_ARCHITECTURE/persistence.md); *module* orm; [ef-core-mastery](05_CODE_REVIEW/ef-core-mastery.md) |
| Mapping | [mapping](02_ARCHITECTURE/mapping.md); *module* mapping |
| Auth, roles, permissions | [authorization-layers](02_ARCHITECTURE/authorization-layers.md), [security-auth](05_CODE_REVIEW/security-auth.md) |
| Jobs, caching, scale-out | [background-jobs](02_ARCHITECTURE/background-jobs.md), [caching](02_ARCHITECTURE/caching.md) |
| Messaging, realtime | *module* messaging, realtime; [external-integrations](02_ARCHITECTURE/external-integrations.md) |
| Third-party integration | [external-integrations](02_ARCHITECTURE/external-integrations.md) |
| Unit tests | [unit-tests](03_STANDARDS/unit-tests.md), [testing-strategy](03_STANDARDS/testing-strategy.md); *module* tests |
| DB and browser tests | [testcontainers](03_STANDARDS/testcontainers.md); *module* ui_tests |
| Branching, PR gate, release, hotfix | [release-process](04_PROCESSES/release-process.md) |
| Delegating to a lower tier | [agentic-workflow](04_PROCESSES/agentic-workflow.md), [delegation-template](04_PROCESSES/delegation-template.md), [tier-contracts](04_PROCESSES/tier-contracts.md) |
| Scheduled routine (new or called) | [routines](04_PROCESSES/routines/README.md) |
| PR review, code quality | [code-review](05_CODE_REVIEW/code-review.md), [code-smells](05_CODE_REVIEW/code-smells.md), [architecture](05_CODE_REVIEW/architecture.md) |
| Performance | [performance](05_CODE_REVIEW/performance.md) |
| NuGet package, JSON wire format | [nuget-central-packages](06_TOOLS/nuget-central-packages.md), [serialization](05_CODE_REVIEW/serialization.md) |
| Code navigation (`tools.roslyn_navigator`) | [roslyn-navigator](06_TOOLS/roslyn-navigator.md) |
| Fails for no visible reason | [gotchas](03_STANDARDS/gotchas.md) + the project's `gotchas.md` |
| Writing or changing KB files | [documentation-standards](03_STANDARDS/documentation-standards.md), `_templates/` |
