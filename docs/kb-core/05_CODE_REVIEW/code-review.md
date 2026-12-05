---
title: "Code Review - Expert Checklist & Refactoring Catalog"
category: "code-review"
tags: [code-review, checklist, refactoring, pr-review, severity]
summary: "Main entry point for reviewing a .NET change: generic PR checklist, refactoring catalog, severity guide, and the stack/project checklist assembled from active modules and invariants."
---

# Code Review - Expert Checklist & Refactoring Catalog

> **Project context.** Rules here are generic. Active stack modules (`project.yaml → stack`), project invariants and `overrides:` take precedence.

## Purpose

The entry point for every code review. Work through the generic checklist below, then the **Stack and project checklist** at the end, which pulls in the `## Review checklist` of every active stack module and every invariant in `project.yaml`. Generic items still apply; where a module, an invariant or an `overrides:` entry conflicts with them, the more specific source wins (core Rule 7: name the conflict, don't average it).

Companion files:
- Design quality: [[code-smells]] (Beck/Fowler smells catalog) and [[architecture]] (SOLID + Clean Architecture pitfalls).
- Dimension deep-dives: [[error-handling]], [[performance]], [[security-auth]], [[ef-core-mastery]], [[api-design]], [[testing]], [[serialization]], [[csharp-patterns]].
- **Automated static analysis:** when `tools.roslyn_navigator` is true, the navigator's `detect_antipatterns` scan maps onto this checklist ([[roslyn-navigator]]). Before acting on its output, read the project's [[roslyn-calibration]] overlay for confirmed false positives and carve-outs; treat the scan as hints, not findings.
- **Scoring:** score every finding Value / Effort / Risk before proposing a fix ([[agentic-workflow]] §Triage scoring).

## How It Works

### Review Mindset
- **Correctness first**, then clarity, then performance
- Every review comment should cite a principle or specific risk
- Suggest, don't dictate. Explain *why*, not just *what*.
- If something looks unusual, ask before flagging - it might be intentional

### Architecture & Design
- [ ] Dependency rule respected (inner layers don't reference outer)
- [ ] New types in correct layer (Entity in Domain, DTO in Application, etc.)
- [ ] Aggregate boundaries not violated (no cross-aggregate references by nav property)
- [ ] No circular dependencies between namespaces/projects
- [ ] New abstraction justified (single implementation = no interface needed yet)
- [ ] Public API surface minimized (`internal` by default, `public` when needed)

### C# Code Quality
- [ ] Nullability annotations consistent (`#nullable enable`)
- [ ] `sealed` on non-inherited classes
- [ ] `readonly` on fields that don't change post-construction
- [ ] No `async void` (except event handlers)
- [ ] `ConfigureAwait(false)` in library code
- [ ] `IDisposable`/`IAsyncDisposable` properly implemented and called
- [ ] No `Task.Result` or `.Wait()` (deadlock risk, thread starvation)
- [ ] Return `IReadOnlyList<T>` / `IReadOnlyCollection<T>` from public APIs
- [ ] `CancellationToken` propagated through async chains
- [ ] No mutable public properties on entities (use methods for behavior)
- [ ] Value objects used instead of primitives for domain concepts
- [ ] Guard clauses at method entry (fail fast, early return)
- [ ] Pattern matching used instead of type-checking chains

### Security (Non-Negotiable)
- [ ] No SQL concatenation (parameterized queries / EF Core only)
- [ ] Input validated at the boundary the CQRS module prescribes; expected failures return a failed `{{stack.type_names.result_type}}`, not an exception
- [ ] No secrets in source code (connection strings, API keys, tokens)
- [ ] Authorization on all non-public endpoints
- [ ] CORS configured for specific origins (not `AllowAnyOrigin`)
- [ ] No sensitive data in logs (PII, tokens, passwords)
- [ ] HTTP-only, Secure, SameSite flags on cookies
- [ ] Rate limiting on public endpoints
- [ ] File upload: validate type, size, scan content

### Performance
- [ ] No N+1 queries (check eager loading or projections)
- [ ] Pagination on list endpoints (no unbounded queries)
- [ ] Read-only queries do not track entities (EF Core: `AsNoTracking()`, see [[ef-core-mastery]])
- [ ] String concatenation in loops uses `StringBuilder`
- [ ] LINQ `.ToList()` only when materialization is needed
- [ ] No allocations in hot paths (`Span<T>`, `stackalloc`, pooling)
- [ ] `HttpClient` via `IHttpClientFactory` (no `new HttpClient()`)
- [ ] Heavy computation not on request thread (background service / queue)
- [ ] Caching considered for expensive, stable data
- [ ] Database indexes exist for filtered/sorted columns
- [ ] Queries translate to SQL; no mid-query materialisation (`conventions.ef_client_evaluation`: `{{conventions.ef_client_evaluation}}`)

### Error Handling
- [ ] Business failures return a failed `{{stack.type_names.result_type}}` — not exceptions for flow control ([[error-handling]])
- [ ] Domain invariant violations throw domain exceptions
- [ ] Infrastructure exceptions logged and wrapped appropriately
- [ ] Global exception handler returns proper Problem Details
- [ ] No swallowed exceptions (empty catch blocks)
- [ ] `catch (Exception)` only at top-level boundaries with logging

### Testing
- [ ] New business logic has unit tests
- [ ] New endpoints have integration tests
- [ ] Edge cases covered (null, empty, boundary, invalid)
- [ ] Test names describe behavior, not implementation
- [ ] No test interdependencies (each test is isolated)
- [ ] Test data built with builders/fakers (not hardcoded magic values)

### Refactoring Catalog

#### Extract Method (Most Common)
**Trigger**: Method > 20 lines or does multiple things
```csharp
// Before
public async Task ProcessOrder(Order order) {
    // validate (10 lines)
    // calculate totals (8 lines)
    // update inventory (6 lines)
    // send notification (5 lines)
}

// After
public async Task ProcessOrder(Order order) {
    Validate(order);
    CalculateTotals(order);
    await UpdateInventory(order);
    await SendNotification(order);
}
```

#### Replace Conditional with Polymorphism
**Trigger**: switch/if chain on type or status that grows with new cases
```csharp
// Before
decimal CalculateDiscount(Order order) => order.CustomerType switch {
    "Gold" => order.Total * 0.2m,
    "Silver" => order.Total * 0.1m,
    _ => 0
};

// After
interface IDiscountStrategy { decimal Calculate(Order order); }
class GoldDiscount : IDiscountStrategy { ... }
// Register strategies in DI, resolve by customer type
```

#### Introduce Parameter Object
**Trigger**: Method has > 4 parameters
```csharp
// Before
Task CreateOrder(Guid customerId, List<Item> items, string address,
    string city, string zip, bool express) { }

// After
record CreateOrderRequest(Guid CustomerId, List<Item> Items,
    ShippingAddress Address, bool Express);
Task CreateOrder(CreateOrderRequest request) { }
```

#### Replace Magic Values with Constants/Enums
**Trigger**: Literal strings or numbers with business meaning
```csharp
// Before
if (order.Status == "SHIPPED") { }
if (retryCount > 3) { }

// After
if (order.Status == OrderStatus.Shipped) { }
if (retryCount > MaxRetryAttempts) { }
```

#### Replace Inheritance with Composition
**Trigger**: Deep inheritance hierarchy, "is-a" used where "has-a" is more accurate
```csharp
// Before
class AdminUser : User : BaseEntity { }  // 3-level hierarchy

// After
class User : Entity {
    public Role Role { get; }
    public Permissions Permissions { get; }
}
```

#### Extract Interface at Use Site
**Trigger**: Class is mocked in tests -> extract the interface the test needs
```csharp
// Test needs to mock only GetById, not the full repository
// Extract focused interface
interface IOrderReader { Task<Order?> GetByIdAsync(Guid id, CancellationToken ct); }
// Full repo can implement both IOrderReader and IOrderWriter
```

### Smells Severity Guide

#### Critical (Block PR)
- SQL injection, XSS, hardcoded secrets
- `async void` (except event handlers)
- Missing authorization on endpoints
- Swallowed exceptions with no logging

#### Major (Request Change)
- N+1 queries
- Missing input validation at the prescribed boundary
- Breaking dependency rule (Domain -> Infrastructure)
- `Task.Result` / `.Wait()` in async context
- Public mutable properties on domain entities

#### Minor (Suggest)
- Missing `sealed` keyword
- Missing `CancellationToken` propagation
- Could use pattern matching instead of if-chain
- Test name doesn't describe behavior
- Magic number/string without named constant

#### Nitpick (Comment Only)
- Naming conventions (suggest, don't block)
- Code formatting (should be automated)
- Comment style preferences

---

### Stack and project checklist

This part is assembled per project. Work through each block that applies; skip a block whose `stack.*` key is `none`.

#### Layer boundaries (always)
- [ ] `{{solution.projects.application}}` and `{{solution.projects.api}}` contain no ORM types or usings when [[persistence]] says data access goes through `{{stack.type_names.repository}}` / `{{stack.type_names.read_repository}}` / `{{stack.type_names.unit_of_work}}`.
- [ ] `{{solution.projects.ui}}` (when set) reaches the API only through the HTTP client layer (`{{solution.projects.infrastructure_http_clients}}`) and shared DTO contracts, never `{{solution.projects.application}}` or `{{solution.projects.domain}}`.
- [ ] Full dependency graph and the hard don'ts: [[layer-boundaries]].

#### Active stack modules
Open each active module and run its `## Review checklist`:

| `stack` key | Value in this project | Module checklist covers |
|---|---|---|
| `cqrs` | `{{stack.cqrs}}` | Handler shape and visibility, dispatcher use, result type, validation placement, explicit vs scanned registration (`{{conventions.handler_registration}}`) — e.g. [[foreach-conduit]] |
| `api` | `{{stack.api}}` | Endpoint file layout (`{{solution.paths.endpoints}}`, `{{solution.paths.route_handlers}}`), handler body shape, OpenAPI metadata — e.g. [[minimal-apis]] |
| `orm` | `{{stack.orm}}` | Repository null contracts, unit-of-work commit, tracking, projections, migrations — e.g. [[efcore]] |
| `http_client` | `{{stack.http_client}}` | Client mirror for every UI-facing endpoint under `{{solution.paths.api_clients}}` — e.g. [[refit]] |
| `mapping` | `{{stack.mapping}}` | Where mappers live (`{{solution.paths.mappers}}`) and their naming — e.g. [[hand-written]] |
| `ui` / `ui_components` | `{{stack.ui}}` / `{{stack.ui_components}}` | Component structure, render-mode traps, component-library usage — e.g. [[blazor-wasm]], [[telerik-blazor]] |
| `messaging` / `realtime` | `{{stack.messaging}}` / `{{stack.realtime}}` | Message contracts, idempotency, hub usage — e.g. [[rabbitmq]], [[signalr]] |
| `tests` / `ui_tests` | `{{stack.tests}}` / `{{stack.ui_tests}}` | Test framework, traits, naming, mocking and assertion libraries — e.g. [[xunit-nsubstitute-awesomeassertions]], [[bunit]], [[playwright-blazor]] |

- [ ] No package from `{{stack.forbidden_packages}}` added, directly or transitively by intent.
- [ ] No match for any `conventions.forbidden_patterns` regex inside `conventions.forbidden_patterns_scope`.

#### Tests (always)
- [ ] At least `{{conventions.min_scenarios_per_handler}}` scenarios per handler ([[unit-tests]]).
- [ ] Test names describe behaviour; the naming pattern comes from the `{{stack.tests}}` module.
- [ ] Unit test project run **unfiltered** as in `pr_gate.steps`; counts quoted under `{{pr_gate.pr_body_section}}`.

#### Project invariants and overrides
- [ ] For every entry in `invariants:` whose `scope` matches a changed path: the change keeps its `rule`, checked against its `doc`.
- [ ] Any deviation from a core rule is either listed in `overrides:` or flagged as a finding — never silently accepted.
- [ ] Project review additions in the overlay `code-review.md` (same basename) applied when it exists.

#### Code style (always)
- [ ] `{{solution.paths.editorconfig}}` respected; braces on every control-flow body when `conventions.braces_always` is true; member ordering is `{{conventions.member_ordering}}` ([[code-style]]).
- [ ] `sealed` by default; `async` methods end in `Async` and accept a `CancellationToken`.
- [ ] Time comes from `TimeProvider` (`{{stack.type_names.business_now}}`), never `DateTime.Now`.
- [ ] No drive-by refactors or formatting churn outside the PR's stated scope.
- [ ] No new comments unless the *why* is non-obvious.

## Related Files

- [[core-principles]] — the 12 Rules; Rule 7 and Rule 12 govern review conflicts and reporting.
- [[agentic-workflow]] — triage scoring for findings.
- [[conventions]], [[code-style]], [[layer-boundaries]] — the generic standards this checklist enforces.
- [[code-smells]], [[architecture]] — design-quality review.
- [[error-handling]], [[performance]], [[security-auth]], [[ef-core-mastery]], [[api-design]], [[testing]] — dimension deep-dives.
- [[roslyn-navigator]], [[roslyn-calibration]] — automated antipattern scan and its project false positives.
