# kb-core — Table of Contents

Generated from `_meta/file-manifest.json`; do not edit by hand. Regenerate with
`pwsh .claude/skills/kb-curator/scripts/Check-KnowledgeBase.ps1 -WriteToc`. Task routing: [00_INDEX](../00_INDEX.md).

## 01 Principles

- [Core Principles — The 12 Rules](../01_PRINCIPLES/core-principles.md) — The twelve non-negotiable rules every agent and every human contributor follows on {{project.name}}, plus the six-step agentic loop (Observe, Plan, Load, Execute, Verify, Reflect) that every non-trivial task runs.

## 02 Architecture

- [Authorization Layers](../02_ARCHITECTURE/authorization-layers.md) — The independent enforcement layers every request passes (authentication fallback, API route policy, data-scope filter, handler checks, UI route guard), which layer is authoritative for what, how policies combine, and the session rules that keep authentication from logging users out by mistake.
- [Background Jobs — Run Once Across Instances](../02_ARCHITECTURE/background-jobs.md) — How hosted services behave when the API runs on several instances: a job gate with one leader lease per singleton job, the lease lifecycle and failure modes, which services stay per instance, and atomic conditional-UPDATE claims that keep database-backed queues exactly-once.
- [Caching — Per-Process Caches and Cross-Instance Invalidation](../02_ARCHITECTURE/caching.md) — How per-process caches stay correct when the API runs on several instances: an invalidation bus that evicts locally first and broadcasts best-effort, a mandatory expiry as the safety net, which caches may stay per instance, and the ETag pattern for browser caching of files.
- [Clean Architecture](../02_ARCHITECTURE/clean-architecture.md) — The generic Clean Architecture + DDD layering every project on this template follows, the role each solution project plays, and how a client tier consumes the API end to end.
- [External Integrations](../02_ARCHITECTURE/external-integrations.md) — Each third-party system gets its own Infrastructure.External.* project plus one Shared plumbing project; Application talks to them only through interfaces it declares itself, with a vendor-neutral abstraction where a vendor may be swapped, and side effects run after the local commit.
- [Layer Boundaries](../02_ARCHITECTURE/layer-boundaries.md) — The one-way dependency graph between solution project roles, the imports that are rejected on sight, and the hard don'ts that apply to every change regardless of stack.
- [Mapping — Extension Methods and Mapper Adapters](../02_ARCHITECTURE/mapping.md) — How DTOs and entities are mapped: hand-written extension methods (entity.MapToDto(), dto.MapToEntity()) by default, an injectable mapper-adapter interface only where generic handlers or substitutes need it, and where mapping may and may not happen.
- [Persistence — Repositories and Unit of Work](../02_ARCHITECTURE/persistence.md) — How Application code reads and writes data without importing the ORM: read and write repository interfaces with explicit null contracts, one unit-of-work commit per command, projections over eager loading, and the server-side query rule.

## 03 Standards

- [Code Style](../03_STANDARDS/code-style.md) — Formatting, naming, member ordering, language features, async and comment rules for C#, plus the forbidden constructs and how much of it the build actually enforces.
- [Conventions](../03_STANDARDS/conventions.md) — The operational checklist every change follows before any code is written: request/handler shape, repositories and unit of work, smart enums, constants, errors as results, external integrations, domain entity rules, business-local versus UTC time, and write-boundary validation.
- [Documentation Standards](../03_STANDARDS/documentation-standards.md) — The shape of every knowledge-base file in both roots (kb-core and kb-project): the two-root model and same-basename extension rule, {{ }} placeholders, required frontmatter, standard sections, link style, length budget, and the per-root index, manifest and TOC.
- [Domain Conventions (DDD)](../03_STANDARDS/domain-conventions.md) — How to write and change code in the domain project and in the Application handlers that mutate it: aggregate shapes, the write-path do/don't table, typed IDs, value objects, domain events, the must-not-grow architecture ratchets and the standing DDD decisions.
- [Gotchas](../03_STANDARDS/gotchas.md) — Traps that cost real hours in any .NET 10 / EF Core / Blazor / dotnet tooling solution, grouped by area, each as symptom, cause and rule; projects add their own in a same-named overlay file.
- [Standards Compliance Register](../03_STANDARDS/standards-compliance.md) — The shape of the project's register of external standards (codes, banking, tax, security, privacy, e-invoicing): the status vocabulary, what each row must name, how to add or promote a row, and generic guidance for running static application security testing.
- [Integration Testing with Testcontainers](../03_STANDARDS/testcontainers.md) — How integration tests get a real database engine through Testcontainers: per-class and shared-fixture containers, WebApplicationFactory wiring, the PostgreSQL and SQL Server variants, Docker-gated skipping and the rules that keep container tests isolated.
- [Testing Strategy](../03_STANDARDS/testing-strategy.md) — Test pyramid by project role, the unit-versus-integration decision rule, the in-memory database ban, coverage ratchets and targets, CRAP as a review heuristic, where each test goes, the mock-the-boundary policy, isolation rules, scope-negative tests and the hard rules.
- [Unit Tests — Contract](../03_STANDARDS/unit-tests.md) — The stack-neutral contract for every unit test: file and class shape, method naming, the mandatory scenarios per handler, test-data priority, async and verification rules, repository null contracts, anti-patterns, the edge-case probe and the pre-PR pass.

## 04 Processes

- [Agentic Workflow — orchestrator, mid and mechanical tiers](../04_PROCESSES/agentic-workflow.md) — How the three model tiers ({{models.orchestrator}} orchestrator, {{models.mid}} mid tier, {{models.mechanical}} mechanical tier) split work on {{project.name}}: routing rubric, cost discipline, review trigger, verification flow, fast path, triage scoring and anti-patterns.
- [Delegation Template — handing work to a lower tier](../04_PROCESSES/delegation-template.md) — The prompt shape for delegating a unit of work to the mid or mechanical tier (tier, goal, success criteria, paths, KB-first instruction, environment, constraints, report-back), the tier checks, and what each run environment can and cannot execute.
- [Feature Implementation — End-to-End Checklist](../04_PROCESSES/feature-implementation.md) — The fixed top-to-bottom sequence for adding or changing a feature (orient, domain, DTO, application, API, API client, UI, tests, verify, checkpoint), where each step defers its shapes to the active stack module and steps for inactive stack areas are skipped.
- [Release Process](../04_PROCESSES/release-process.md) — How code travels from a feature branch to production, driven by project.yaml: branch roles, train or on-demand cadence, versioning, the PR gate, merge rules, the hotfix recipe with its same-day back-merge, attribution, and what agents may and may not do in git.

## 04 Processes / routines

- [Routines — scheduled agents and their contracts](../04_PROCESSES/routines/README.md) — How scheduled agents (routines) are registered in project.yaml, what their contract file must define, and the shared patterns every routine follows: load-only-when-called, cost tier, memory branch, reports branch, hand-off between routines, report format, git identity and silence on success.

## 04 Processes / routines / examples

- [Example routine — nightly CI triage](../04_PROCESSES/routines/examples/ci-triage.md) — Example contract for a mid-tier routine that triages a red nightly CI run every morning: finds the run, reads the failures, classifies each one, files one issue, opens a tests-only fix PR when safe, sends one plain-text report and keeps a run log on the memory branch.
- [Example routine — CI watchman](../04_PROCESSES/routines/examples/ci-watchman.md) — Example contract for a cheap mechanical-tier routine that checks every few hours for newly completed red CI runs and hands them to the triage routine; it reports only when that hand-off fails, does no analysis and writes nothing on the git host.
- [Example routine — quarterly KB and harness audit](../04_PROCESSES/routines/examples/kb-audit.md) — Example contract for a mid-tier routine that on the first Monday of each quarter runs the saved kb-audit workflow and a prompt audit over CLAUDE.md, .claude/ and the knowledge base, writes the report to the reports branch and opens one issue; also how to run the workflow by hand.

## 04 Processes

- [Tier Contracts — mid and mechanical tiers](../04_PROCESSES/tier-contracts.md) — The operating contracts of the mid-tier ({{models.mid}}) and mechanical-tier ({{models.mechanical}}) delegates, loaded on demand by the delegate: scope, KB loading, escalation up and delegation down, worked mechanical briefs with swap tables, the cautionary routing example, and model versus effort.

## 05 Code Review

- [API Design Mastery](../05_CODE_REVIEW/api-design.md) — Stack-neutral REST design rules for review: URL shape, status codes, Problem Details, pagination, versioning, OpenAPI metadata, security, idempotency and serialization defaults.
- [Architecture - Deep Reference](../05_CODE_REVIEW/architecture.md) — Review reference for Clean Architecture + DDD layering: the dependency rule, layer contracts, forbidden imports, feature-folder lock-step, aggregate rules, SOLID across the boundary and the classic architecture pitfalls.
- [Cloud Design Patterns - Complete Catalog](../05_CODE_REVIEW/cloud-patterns-catalog.md) — Quick-reference catalog of 40+ cloud design patterns (Microsoft Azure Architecture Center plus industry patterns), each with problem, solution, C# use and when to apply it.
- [Cloud Patterns - Architecture at Scale](../05_CODE_REVIEW/cloud-patterns.md) — Background reading on cloud design principles, compute, data, messaging, resilience, observability and migration patterns, with guidance on which ones apply to the project's chosen architecture.
- [Code Review - Expert Checklist & Refactoring Catalog](../05_CODE_REVIEW/code-review.md) — Main entry point for reviewing a .NET change: generic PR checklist, refactoring catalog, severity guide, and the stack/project checklist assembled from active modules and invariants.
- [Code Smells Catalog](../05_CODE_REVIEW/code-smells.md) — Kent Beck's four rules of simple design, YAGNI/KISS, the five smell families with C# handler examples, and intention-revealing naming rules, for design-quality review of a PR.
- [C# Patterns, Idioms & Advanced Techniques](../05_CODE_REVIEW/csharp-patterns.md) — Modern C# idioms, SOLID in practice, generic and functional patterns, and the C# anti-patterns reviewers flag most often (business exceptions, DateTime.Now, dropped CancellationTokens).
- [.NET Ecosystem - Opinionated Library Guide](../05_CODE_REVIEW/dotnet-ecosystem.md) — Maps every library concern to the value chosen in project.yaml (stack.*) and its module, gives generic reasoning on the common alternatives, and sets the bar for adding any new NuGet dependency.
- [EF Core Mastery](../05_CODE_REVIEW/ef-core-mastery.md) — Review guide for EF Core behind the persistence seam: repository/unit-of-work contracts, server-side evaluation, projections, tracking, transactions, configuration, interceptors, migrations and resiliency.
- [Error Handling Philosophy & Patterns](../05_CODE_REVIEW/error-handling.md) — The two-path error model (expected failures returned as {{stack.type_names.result_type}}, unexpected errors thrown to a global exception handler) plus validation placement, structured logging, ConfigureAwait and cleanup rules for review.
- [Microservices & Distributed Systems](../05_CODE_REVIEW/microservices.md) — Background reading on distributed-systems fallacies, service communication, data ownership, sagas, resilience and observability, and how to decide whether the project's architecture calls for any of it.
- [Performance - Deep Optimization Guide](../05_CODE_REVIEW/performance.md) — Measurement-first .NET performance guide: allocation control, collections, strings, async, EF Core query tuning, in-process and hybrid caching, HTTP and red flags to catch in review.
- [Security & Authentication Architecture](../05_CODE_REVIEW/security-auth.md) — Reference for reviewing authentication and authorization code: JWT, cookie and BFF patterns, policy- and resource-based authorization, and OWASP Top 10 defences in ASP.NET Core.
- [Serialization](../05_CODE_REVIEW/serialization.md) — System.Text.Json source-generator pattern, wire-compatibility rules and serialization pitfalls for API, HTTP-client and message payloads.
- [Source Generators & Roslyn](../05_CODE_REVIEW/source-generators.md) — How compile-time source generators and Roslyn analyzers work, which built-in generators to prefer, how to write an incremental generator, and how to vet community generators against the project stack.
- [Testing Architecture - Complete Guide](../05_CODE_REVIEW/testing.md) — Review reference for tests in a PR: the pyramid, where each kind of test lives, the per-handler scenario minimum, test-data strategy, repository null contracts, anti-patterns, coverage targets and a pre-PR checklist, with stack syntax delegated to the tests modules.

## 06 Tools

- [NuGet — Central Package Management](../06_TOOLS/nuget-central-packages.md) — How package versions are managed with Central Package Management (one Directory.Packages.props), the two-step add workflow, the stable-only rule, how deliberate pins and forbidden packages are recorded, and the checklist for adding a dependency.
- [Roslyn Navigator — MCP Tool Usage Guide](../06_TOOLS/roslyn-navigator.md) — When and how to use the Roslyn navigator MCP server (active when tools.roslyn_navigator is true): decision table, the tools by purpose, token savings, task recipes, workspace loading behaviour and generic false-positive patterns.

## _templates

- [TEMPLATE — ADR: Decision in a Few Words](../_templates/adr.md) — One specific sentence stating the decision itself, not the topic: 'X is used for Y because Z'.
- [TEMPLATE — Replace With Clear Title](../_templates/component.md) — One specific sentence: what this file covers and when an agent should load it.
- [TEMPLATE — Feature Name](../_templates/feature.md) — One specific sentence: what the feature does for which user, and the one rule an agent is most likely to get wrong.
- [TEMPLATE — Personal Data and GDPR Register](../_templates/gdpr-register.md) — Template for the project's GDPR / Art. 32 register: personal-data inventory, recipient map, existing controls, the ranked gap register (G-nn), the prioritised mitigation plan (M-nn, P0–P4), and the decisions and legal questions that block it.
- [TEMPLATE — Gotcha Entry](../_templates/gotcha-entry.md) — The shape of one gotcha: a Symptom / Cause / Rule row, plus the long form for traps a single row cannot carry, and where each gotcha belongs.
- [TEMPLATE — Invariant: Short Rule Name](../_templates/invariant.md) — One specific sentence that restates the rule exactly as it reads in project.yaml → invariants[].rule.
- [<Area> module — <Library or choice>](../_templates/module.md) — Rules for projects with stack.<area> = <choice>: <the two or three rules an agent must never break, in one specific sentence>.
- [<ID> (<SHORT>) — <routine name>](../_templates/routine.md) — Operating contract of <ID> (<SHORT>), the <tier> routine that <does what> <when>; <its outputs>. Load only when <ID> (short <SHORT>) is called.
- [TEMPLATE — Runbook: Situation Name](../_templates/runbook.md) — One specific sentence: which situation this runbook handles, who runs it, and what it never does.

## modules / api

- [API module — Minimal APIs](../modules/api/minimal-apis.md) — Rules for projects with stack.api = minimal-apis: per-feature Endpoints file plus one static route handler per route, a handler body of bind, dispatch and result.ToHttpResult(), Map*Routes for private helpers, OpenAPI metadata, and the two blessed exceptions.

## modules / cqrs

- [CQRS module — ForEach.Conduit](../modules/cqrs/foreach-conduit.md) — Rules for projects with stack.cqrs = foreach-conduit: one record plus handler per file, IQuery<T>/ICommand<T> dispatched through IQueryDispatcher/ICommandDispatcher, every expected failure returned as ValueResult<T>, and handler registration per conventions.handler_registration.

## modules / http-client

- [HTTP client module — Refit](../modules/http-client/refit.md) — Rules for projects with stack.http_client = refit: every API endpoint the UI consumes is mirrored by a Refit interface method whose attribute matches the server route exactly, updated in the same change, registered through IHttpClientFactory, and its ApiException handled in the caller.

## modules / mapping

- [Mapping module — hand-written mappers](../modules/mapping/hand-written.md) — Rules for projects with stack.mapping = hand-written: MapToDto/MapToEntity extension methods in the mappers folder, usable inside repository projections, mapping only in Application handlers and projections, and IEntityMapper adapters only for generic handlers or substitution.

## modules / messaging

- [Messaging module — RabbitMQ](../modules/messaging/rabbitmq.md) — Rules for projects with stack.messaging = rabbitmq: topology declared idempotently in code, topic exchange with per-event queues and a dead-letter exchange, a prefetch on every consumer, retry-once-then-dead-letter, deferral by republish, and a self-healing consumer loop.

## modules / orm

- [ORM module — EF Core](../modules/orm/efcore.md) — Rules for projects with stack.orm = efcore: EF types only behind the repository seam, every query translated to SQL, projections over Include, a Queries/ class for what the generic repository cannot express, migrations from a dedicated migrator, and the concurrency-token re-patch rule.

## modules / realtime

- [Realtime module — SignalR](../modules/realtime/signalr.md) — Rules for projects with stack.realtime = signalr: one authorized hub with named groups, Application-side notifier abstractions with no-op defaults, best-effort post-commit pushes, an IDOR guard on every group join, a shared client connection, and the scale-out backplane.

## modules / tests

- [UI test module — bUnit](../modules/tests/bunit.md) — Rules for projects whose stack.ui_tests includes bunit: component tests in the Blazor test project, a shared test context with substitutes, driving the rendered component instead of private members, dispatcher-safe interaction, deterministic disposal, and coverage that includes Razor markup.
- [UI test module — Playwright for Blazor](../modules/tests/playwright-blazor.md) — Rules for projects whose stack.ui_tests includes playwright-blazor: DOM, URL and window.Blazor waits instead of NetworkIdle, stable selectors, a traced session that fails on console errors, cached sign-in state, skip-when-app-down fixtures, tiers, and flake handling.
- [Test module — xUnit, NSubstitute, AwesomeAssertions](../modules/tests/xunit-nsubstitute-awesomeassertions.md) — Rules for projects with stack.tests = xunit-nsubstitute-awesomeassertions: the file skeleton, underscore-free naming, the Category trait and the unfiltered unit run, the mandatory scenarios per handler, NSubstitute and predicate-capture patterns, fake time, and the async traps.

## modules / ui-components

- [UI components module — Telerik UI for Blazor](../modules/ui-components/telerik-blazor.md) — Rules for projects with stack.ui_components = telerik-blazor: prefer Telerik components, license and feed setup through NuGet.Config and a license file, the always-rendered window, responsive TileLayout and modal handling, and the component traps that throw on first render.

## modules / ui

- [UI module — Blazor WebAssembly](../modules/ui/blazor-wasm.md) — Rules for projects with stack.ui = blazor-wasm: page and component layout with code-behind, API access only through the typed HTTP client, no Application or Domain references, base-relative links, lazily loaded feature modules, and responsive-from-the-start layout.
