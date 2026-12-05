---
title: "Code Smells Catalog"
category: "code-review"
tags: [code-review, code-smells, refactoring, naming, simple-design]
summary: "Kent Beck's four rules of simple design, YAGNI/KISS, the five smell families with C# handler examples, and intention-revealing naming rules, for design-quality review of a PR."
---

# Code Smells Catalog

> **Project context.** Rules here are generic. Active stack modules (`project.yaml → stack`), project invariants and `overrides:` take precedence.

## Purpose

Load this file when reviewing a PR for design quality, naming or refactoring candidates. It complements the PR checklist in [[code-review]], the generic rules in [[conventions]] and formatting/naming in [[code-style]].
Adapted from Kent Beck / Martin Fowler refactoring principles; all examples are C# in a CQRS handler style. The result type in the examples is written `Result<T>`; in this project it is `{{stack.type_names.result_type}}`.

## Core Concepts

### Simple Design — The 4 Rules (in priority order)

**1. Passes Tests.** Code that does not have tests for its critical paths is incomplete. A test must fail when business logic breaks — not when an implementation detail changes ([[core-principles]] Rule 9). If you cannot write a failing test for a requirement, the requirement is unclear.

**2. Reveals Intent.** The code must tell the reader *what* it does and *why*, not just *how*. Names, structure, and type choices carry the meaning. Comments are a fallback when the code cannot speak for itself — and that is a smell on its own.

**3. No Duplication (DRY).** Every piece of business knowledge lives in one place. The corollary: duplicated *structure* without duplicated *knowledge* is acceptable. Copy-paste across two handlers that have different invariants is fine; copy-paste of the same validation rule is not.

**4. Fewest Elements.** Once rules 1–3 are satisfied, remove anything that does not serve them. No extra classes, interfaces, parameters, or layers. An abstraction with a single implementation is a liability, not an asset.

### YAGNI / KISS

**YAGNI** ("You Aren't Gonna Need It"): do not add code for requirements that do not exist yet. Every speculative feature or abstraction added "just in case" costs maintenance now and creates wrong-direction coupling later. This maps directly to [[core-principles]] **Rule 2 — Simplicity First**: minimum code that solves the problem; no speculative features; no abstractions for single-use code.

**KISS** ("Keep It Simple, Stupid"): prefer the direct solution over the clever one. A handler that reads a record, checks a condition, and writes a result is good. A handler that delegates to a pipeline of strategies, decorators, and event chains is suspicious unless the variation genuinely exists today.

**Incremental Design** maps to [[core-principles]] **Rule 3 — Surgical Changes**: add the abstraction when the second use case arrives and the shape of the variation is clear, not before. Touch only what the current task requires.

## How It Works

### Smell Categories

#### 1. Bloaters — Code That Has Grown Too Large

##### Long Method
A method longer than ~20 lines usually does more than one thing. A handler typically follows validate → fetch → compute → persist. If any of those steps exceeds 5–8 lines, extract a private method with a name that states its purpose.

```csharp
// Smell — handler doing too much inline
public async Task<Result<OrderDto>> HandleAsync(GetOrderQuery query, CancellationToken ct)
{
    if (query.OrderId == Guid.Empty) return Result<OrderDto>.Failure(...);
    var order = await _repo.SingleOrDefaultAsync(..., ct).ConfigureAwait(false);
    if (order is null) return Result<OrderDto>.Failure(...);
    // ... 30 more lines of mapping, filtering, business logic
}

// Better — delegate to focused private methods
public async Task<Result<OrderDto>> HandleAsync(GetOrderQuery query, CancellationToken ct)
{
    var validationError = Validate(query);
    if (validationError is not null) return Result<OrderDto>.Failure(validationError);
    var order = await FetchOrderAsync(query.OrderId, ct).ConfigureAwait(false);
    return order is null
        ? Result<OrderDto>.Failure(Errors.OrderNotFound)
        : Result<OrderDto>.Success(order.ToDto());
}
```

(Braces are omitted here for brevity; the project's brace rule from [[code-style]] still applies.)

##### Large Class
A class with more than one reason to change. A handler that also builds queries, formats DTOs, and sends notifications has too many responsibilities. The handler's job is: receive → dispatch → return. Extract the rest.

##### Primitive Obsession
Using raw primitives where a domain concept should exist. A `Guid` passed around as an order identifier is fine; a `string` carrying a type code that is compared in 12 places is not — make it a typed constant, an enum or a value object.

```csharp
// Smell
if (workOrder.TypeCode == "REP") { }

// Better — use domain constants
if (workOrder.TypeCode == WorkOrderTypeCodes.Repair) { }
```

##### Long Parameter List
More than 3–4 parameters signals that related data belongs in a record or value object. In CQRS this is naturally solved: queries and commands are parameter objects already. If a private method inside a handler grows a long parameter list, introduce a local record.

##### Data Clumps
The same group of parameters appears together repeatedly (e.g., `string street, string city, string zip`). Extract them into a value object (`Address`). The test: if removing one from the group makes the others meaningless, they belong together.

#### 2. OO Abusers — Misuse of Object-Oriented Features

##### Switch Statements / Type-Code Chains
A `switch` on a status or type code that is duplicated across multiple handlers or services is a change preventer in disguise. When a new status is added, every switch must be updated.

```csharp
// Smell — type-code switch duplicated across handlers
decimal rate = workOrder.TypeCode switch
{
    "PAINT" => 1.2m,
    "MECH"  => 1.0m,
    "BODY"  => 1.5m,
    _       => throw new InvalidOperationException()
};

// Better — push the knowledge into the domain
decimal rate = workOrder.GetLaborRate();
```

Caveat: a single, isolated switch in one place is acceptable. Flag it only when the same switch appears in multiple locations or when it is the primary branching logic for an entire feature.

##### Temporary Field
An instance field that is only populated during certain code paths. In handlers (which should be stateless), this is always wrong — use local variables or method parameters instead.

##### Alternative Classes with Different Interfaces
Two classes doing the same thing with different method names. This often appears when a second developer adds a similar query handler without noticing the first. Search for existing handlers before adding a new one; with [[roslyn-navigator]] enabled, use `find_symbol` / `find_references`.

#### 3. Change Preventers — Makes One Change Require Many

##### Divergent Change
A single class must be modified for unrelated reasons. If `OrderService` changes whenever a customer rule changes *and* whenever a product rule changes *and* whenever a billing rule changes, it owns too many concerns. Split by domain concept.

##### Shotgun Surgery
One logical change forces edits across many unrelated files. A common cause: business logic leaked into mappers, endpoints, and UI layers simultaneously. Keep business logic in the handler or the domain; mappers translate shape only ([[mapping]]).

#### 4. Dispensables — Things That Add No Value

##### Duplicate Code
The most expensive smell. Two handlers with nearly identical fetch-and-validate logic should share a private query or a repository extension. The rule: if you copy a block and make a tiny change, the original block is wrong too — extract before copying.

##### Dead Code
Unused methods, parameters, private fields, unreachable branches. Run a dead-code scan before declaring a refactoring done (with [[roslyn-navigator]]: `find_dead_code`; reflection-registered types are common false positives, see the project's `roslyn-calibration.md`). Dead code is not neutral; it confuses readers and is never tested.

##### Speculative Generality
Abstractions, hooks, or generic type parameters added for a use case that does not exist. Concretely: an `IPricingStrategy` interface with a single implementation `DefaultPricingStrategy` is speculative until a second strategy arrives. Until then, the interface adds indirection with no benefit. (See YAGNI above.)

##### Comments as Smell
A comment that explains *what* the code does (not *why*) means the code is not revealing its intent. Refactor the code until the comment is unnecessary, then delete it. Exception: non-obvious *why* (legal, external constraint, a known quirk) — that comment earns its place.

```csharp
// Smell — comment compensates for poor naming
// loop through lines and find total
var total = lines.Sum(l => l.Amount);

// Better — no comment needed
var orderTotal = lines.Sum(l => l.LineTotal);
```

#### 5. Couplers — Excessive Coupling Between Classes

##### Feature Envy
A method that uses data from another class more than its own. A handler method that reaches deep into an entity's internals to compute a value should ask: does this logic belong on the entity?

```csharp
// Smell — handler computing what the entity should know
var canShip = order.Status == OrderStatus.Confirmed
    && order.Lines.Any(l => l.IsInStock)
    && order.ShippingAddressId.HasValue;

// Better — entity expresses its own rule
var canShip = order.CanBeShipped();
```

##### Inappropriate Intimacy
Two classes know too much about each other's internals. In practice: a mapper that accesses private backing fields, or a handler that bypasses the repository to query `{{stack.type_names.db_context}}` directly. The layer boundary is the fix — use the repository ([[layer-boundaries]], [[persistence]]).

##### Message Chains
`a.GetB().GetC().GetD()` — each link creates a dependency on structure. In queries, prefer projections that flatten the data; in domain logic, add a method to the root object that provides the needed value.

##### Middle Man
A class that does nothing but delegate to another. If `OrderApplicationService` simply forwards every call to `IRepository<Order>` without adding any logic, it is a middle man — remove it and use the repository directly in the handler.

## Examples

### Intention-Revealing Naming

| Slot | Rule | Example |
|---|---|---|
| **Variables** | Name the concept, not the type. `orderId` not `id`; `orderTotal` not `total`. | `var openWorkOrders = workOrders.Where(w => w.IsOpen);` |
| **Methods / handlers** | Verb + subject + optional qualifier. Start with the domain action. | `CalculateOrderTotal`, `FetchOpenWorkOrdersAsync`, `HandleAsync` |
| **Booleans** | `is`, `has`, `can`, `should` prefix. Avoid negation in the name. | `isEligible`, `hasOpenLines`, `canBeShipped` — not `notBlocked` |
| **Classes** | Noun or noun-phrase reflecting the domain role. Handlers: `{Verb}{Subject}QueryHandler` / `CommandHandler`. | `ApproveOrderCommandHandler`, `GetCustomerListQueryHandler` |
| **Constants / type codes** | Named constant in a static class or an enum; never inline magic strings. | `WorkOrderTypeCodes.Repair` not `"REP"` |
| **Parameters** | Match the domain term, not the infrastructure term. `CancellationToken ct` is the one conventional abbreviation allowed. | `Guid orderId`, `ProductId productId` — not `Guid id`, `ProductId x` |

**The self-documenting test:** read the method signature aloud. If you need the body to understand what it does, the name is wrong.

## Related Files

- [[code-review]] — the PR checklist this catalog supports
- [[architecture]] — SOLID and Clean Architecture pitfalls
- [[core-principles]] — Rules 2, 3 and 9 referenced above
- [[conventions]], [[code-style]], [[domain-conventions]]
- [[mapping]], [[layer-boundaries]], [[persistence]]
- [[roslyn-navigator]] — symbol search and dead-code scans
