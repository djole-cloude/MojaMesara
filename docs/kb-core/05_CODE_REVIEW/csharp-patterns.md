---
title: "C# Patterns, Idioms & Advanced Techniques"
category: "code-review"
tags: [code-review, csharp, idioms, solid, anti-patterns]
summary: "Modern C# idioms, SOLID in practice, generic and functional patterns, and the C# anti-patterns reviewers flag most often (business exceptions, DateTime.Now, dropped CancellationTokens)."
---

# C# Patterns, Idioms & Advanced Techniques

> **Project context.** Rules here are generic. Active stack modules (`project.yaml → stack`), project invariants and `overrides:` take precedence.

## Purpose

Background reading and review reference for idiomatic modern C#. Where an example names a library pattern (mediator pipeline behaviours, mapping libraries, a specific result type), the active stack module wins: CQRS shape from the `{{stack.cqrs}}` module (e.g. [[foreach-conduit]]), mapping from `{{stack.mapping}}` (e.g. [[hand-written]]), tests from `{{stack.tests}}`. Code samples use a neutral `Result<T>`; read it as the project's result type `{{stack.type_names.result_type}}`.

## How It Works

### Modern C# Idioms (.NET 8/9+)
- Prefer `record` for DTOs, commands, queries, and **heap-allocated** value objects
- Prefer `readonly record struct` for **small, stack-allocated** value objects (2–4 fields, no null semantics needed)
- `required` keyword for mandatory init properties
- Primary constructors for DI (`class Service(IRepo repo)`)
- `file`-scoped types for internal helpers
- Collection expressions `[1, 2, 3]` with spread `[..existing, 4]`
- Pattern matching everywhere: switch expressions, list patterns, property patterns
- `IAsyncEnumerable<T>` for streaming
- `System.Text.Json` source generators for AOT
- `global using` in single `GlobalUsings.cs`
- `sealed` by default (performance + intent clarity)
- `static` lambdas to prevent accidental closure capture

#### `record` vs `readonly record struct` for Value Objects

```csharp
// record — reference type, heap-allocated, good for complex/nullable domain concepts
public record CustomerId(int Value);          // used as a parameter/entity property
public record GetCustomerByIdQuery(int CustomerId, int? SiteId) : IQuery<CustomerDto>;

// readonly record struct — value type, stack-allocated, zero GC pressure
// Best for: small primitive wrappers (1–3 fields), frequently created/discarded in tight loops
public readonly record struct Money(decimal Amount, string Currency);
public readonly record struct DateRange(DateOnly Start, DateOnly End);

// Rule of thumb:
//   Has reference-type fields, can be null, or > 4 fields → use record
//   All value-type fields, can't be null, ≤ 4 fields, performance-sensitive → use readonly record struct
```

Default convention: queries, commands, and domain identifiers use `record`. Performance-critical, small, immutable value wrappers (e.g., `Money`, `DateRange`) can use `readonly record struct`.

---

### SOLID - Beyond the Basics

#### Single Responsibility (Real-World Application)
```csharp
// VIOLATION: Handler does validation + business logic + persistence + notification
public class CreateOrderHandler
{
    public async Task Handle(CreateOrderCommand cmd)
    {
        // Validate... 30 lines
        // Create order... 20 lines
        // Save to DB... 10 lines
        // Send email... 15 lines
    }
}

// FIXED: Separate concerns via pipeline + domain + events
// Validation -> pipeline behaviour or inside the handler (the CQRS module decides)
// Business logic -> Domain entity methods
// Persistence -> Repository (called from handler)
// Notification -> Domain event handler (reacts to OrderCreatedEvent)
```

#### Open/Closed with Decorators
```csharp
// Add behavior without modifying existing code
services.AddScoped<IOrderRepository, OrderRepository>();
services.Decorate<IOrderRepository, CachingOrderRepository>();
services.Decorate<IOrderRepository, LoggingOrderRepository>();
// Execution order: Logging -> Caching -> OrderRepository
// Requires Scrutor NuGet package for .Decorate<>()
```

### Advanced Generic Patterns

#### Generic Constraints Mastery
```csharp
// Self-referencing generic (Curiously Recurring Template Pattern)
public abstract class Entity<TSelf> where TSelf : Entity<TSelf>
{
    public static bool operator ==(Entity<TSelf>? left, Entity<TSelf>? right) => Equals(left, right);
}

// Multiple constraints
public class Repository<T> where T : class, IAggregateRoot, new() { }

// Generic math (C# 11+)
public T Sum<T>(IEnumerable<T> values) where T : INumber<T>
    => values.Aggregate(T.Zero, (acc, val) => acc + val);

// Static abstract interface members (trait pattern)
public interface IFactory<TSelf> where TSelf : IFactory<TSelf>
{
    static abstract TSelf Create(string input);
    static abstract TSelf Default { get; }
}

public readonly record struct Email : IFactory<Email>
{
    public string Value { get; }
    public static Email Create(string input) => new(Validate(input));
    public static Email Default => new("unknown@example.com");
}
```

#### Type-Safe Builder Pattern
```csharp
public class QueryBuilder<T> where T : class
{
    private readonly List<Expression<Func<T, bool>>> _filters = [];
    private Expression<Func<T, object>>? _orderBy;
    private int? _take;

    public QueryBuilder<T> Where(Expression<Func<T, bool>> filter)
    {
        _filters.Add(filter);
        return this;
    }

    public QueryBuilder<T> OrderBy(Expression<Func<T, object>> keySelector)
    {
        _orderBy = keySelector;
        return this;
    }

    public QueryBuilder<T> Take(int count)
    {
        _take = count;
        return this;
    }

    public IQueryable<T> Apply(IQueryable<T> source)
    {
        foreach (var filter in _filters)
            source = source.Where(filter);
        if (_orderBy is not null)
            source = source.OrderBy(_orderBy);
        if (_take.HasValue)
            source = source.Take(_take.Value);
        return source;
    }
}
```

### Dependency Injection - Advanced

#### Keyed Services (.NET 8)
```csharp
builder.Services.AddKeyedSingleton<INotifier, EmailNotifier>("email");
builder.Services.AddKeyedSingleton<INotifier, SmsNotifier>("sms");

// Inject
public class OrderService([FromKeyedServices("email")] INotifier notifier) { }
```

#### Conditional Registration
```csharp
builder.Services.AddSingleton<ICache>(sp =>
    builder.Environment.IsDevelopment()
        ? new InMemoryCache()
        : new RedisCache(sp.GetRequiredService<IOptions<RedisOptions>>()));
```

#### Decorator Pattern with Scrutor
```csharp
builder.Services.AddScoped<IOrderRepository, OrderRepository>();
builder.Services.Decorate<IOrderRepository, CachingOrderRepository>();
// CachingOrderRepository receives IOrderRepository (the original) in constructor
```

#### Lifetime Gotchas
```
Singleton -> can inject: Singleton
Scoped    -> can inject: Singleton, Scoped
Transient -> can inject: Singleton, Scoped, Transient

NEVER: Singleton depending on Scoped (captive dependency - scope leak!)
builder.Services.AddSingleton<IService, MyService>();  // if MyService needs IDbContext (scoped) -> BUG

FIX: Inject IServiceScopeFactory and create scope manually in singleton
```

### Functional Patterns in C#

#### Railway-Oriented Programming
```csharp
public static class ResultExtensions
{
    public static async Task<Result<TOut>> Bind<TIn, TOut>(
        this Task<Result<TIn>> resultTask,
        Func<TIn, Task<Result<TOut>>> func)
    {
        var result = await resultTask;
        return result.IsSuccess ? await func(result.Value) : Result<TOut>.Failure(result.Error);
    }

    public static async Task<Result<TOut>> Map<TIn, TOut>(
        this Task<Result<TIn>> resultTask,
        Func<TIn, TOut> func)
    {
        var result = await resultTask;
        return result.IsSuccess ? Result<TOut>.Success(func(result.Value)) : Result<TOut>.Failure(result.Error);
    }
}

// Usage: clean pipeline
var result = await ValidateOrder(cmd)
    .Bind(order => CheckInventory(order))
    .Bind(order => ProcessPayment(order))
    .Map(order => new OrderDto(order.Id, order.Status));
```

#### Discriminated Union Emulation (Before C# Gets Real Ones)
```csharp
// Using OneOf library or manual implementation
public abstract record PaymentResult
{
    public record Success(string TransactionId) : PaymentResult;
    public record Declined(string Reason) : PaymentResult;
    public record Error(Exception Exception) : PaymentResult;

    public T Match<T>(
        Func<Success, T> onSuccess,
        Func<Declined, T> onDeclined,
        Func<Error, T> onError) => this switch
    {
        Success s => onSuccess(s),
        Declined d => onDeclined(d),
        Error e => onError(e),
        _ => throw new InvalidOperationException()
    };
}
```

### Anti-Patterns Deep Dive

#### Service Locator (Why It's Evil)
```csharp
// BAD: Hidden dependency, untestable, runtime failure
public class OrderService
{
    public void Process()
    {
        var repo = ServiceLocator.Get<IOrderRepository>();  // Hidden!
    }
}

// GOOD: Explicit dependency
public class OrderService(IOrderRepository repo) { }
```

#### Primitive Obsession (Cost of Ignoring)
```csharp
// BAD: Everything is string/Guid - easy to mix up parameters
Task CreateOrder(Guid customerId, Guid productId, string email, string phone);
CreateOrder(productId, customerId, phone, email); // Compiles! Silent bug.

// GOOD: Strongly-typed value objects
Task CreateOrder(CustomerId customerId, ProductId productId, Email email, Phone phone);
// Compiler catches argument order mistakes
```

#### Anemic Domain Model (The Silent Killer)
```csharp
// BAD: Entity is just a data bag, logic in services
public class Order { public OrderStatus Status { get; set; } }
public class OrderService
{
    public void Cancel(Order order) { order.Status = OrderStatus.Cancelled; }
}

// GOOD: Entity encapsulates behavior and protects invariants
public class Order
{
    public OrderStatus Status { get; private set; }
    public void Cancel()
    {
        if (Status == OrderStatus.Shipped)
            throw new DomainException("Cannot cancel shipped order");
        Status = OrderStatus.Cancelled;
        AddDomainEvent(new OrderCancelledEvent(Id));
    }
}
```

#### Business Failures via Exceptions — Return a Result Instead
**Trigger:** Handler throws for an expected business case (entity not found, validation failed, rule violated).

Exceptions are for programmer errors and infrastructure failures only. Expected failures travel as a failed `{{stack.type_names.result_type}}` returned from the handler, and the API layer maps the result to an HTTP status in one place. The exact factory methods and the HTTP mapping helper are defined by the CQRS module (e.g. [[foreach-conduit]]); the philosophy is in [[error-handling]].

```csharp
// BAD: throws for an expected "not found" — forces try/catch at call sites,
// bypasses the result-to-HTTP mapping, leaks to global exception handler
public async ValueTask<Result<WorkOrderDto>> Handle(GetWorkOrderQuery query, CancellationToken ct)
{
    var workOrder = await _repo.SingleOrDefaultAsync(w => w.WorkOrderId == query.WorkOrderId, ct)
        .ConfigureAwait(false);
    if (workOrder is null)
    {
        throw new NotFoundException($"Work order {query.WorkOrderId} not found"); // WRONG
    }
    return Result<WorkOrderDto>.Success(workOrder.ToDto());
}

// GOOD: returns Failure — the result-to-HTTP mapping turns it into 404 without exception overhead
public async ValueTask<Result<WorkOrderDto>> Handle(GetWorkOrderQuery query, CancellationToken ct)
{
    var dto = await _repo.SingleOrDefaultAsync(
        w => w.WorkOrderId == query.WorkOrderId,
        w => w.ToDto(),
        ct).ConfigureAwait(false);

    if (dto is null)
    {
        return Result<WorkOrderDto>.Failure(
            new Error(nameof(Errors.WorkOrderNotFound), "Work order not found."));
    }

    return Result<WorkOrderDto>.Success(dto);
}
```

#### DateTime.Now / DateTime.UtcNow — Inject TimeProvider
**Trigger:** Handler or service calls `DateTime.Now` or `DateTime.UtcNow` directly.

`DateTime.Now` is timezone-inconsistent; `DateTime.UtcNow` is timezone-correct but both are untestable — you can't control or advance time in unit tests. Inject `TimeProvider` (BCL abstraction, GA since .NET 8) and use `Microsoft.Extensions.TimeProvider.Testing.FakeTimeProvider` in tests. When the project defines a business clock, business logic calls `{{stack.type_names.business_now}}` rather than `GetUtcNow()` directly; a project time-zone rule, if any, is an invariant in `project.yaml`.

```csharp
// BAD: untestable — tests can't control "now"
public sealed class SaveOrderNoteCommandHandler(...)
{
    public async ValueTask<Result> Handle(SaveOrderNoteCommand command, CancellationToken ct)
    {
        entity.CreatedAt = DateTime.UtcNow;  // can't be faked in tests
        ...
    }
}

// GOOD: inject TimeProvider
public sealed class SaveOrderNoteCommandHandler(
    ...,
    TimeProvider clock) : ICommandHandler<SaveOrderNoteCommand>
{
    public async ValueTask<Result> Handle(SaveOrderNoteCommand command, CancellationToken ct)
    {
        entity.CreatedAt = clock.GetUtcNow().UtcDateTime;
        ...
    }
}

// In tests (using Microsoft.Extensions.TimeProvider.Testing):
var fakeTime = new FakeTimeProvider(new DateTimeOffset(2026, 1, 15, 9, 0, 0, TimeSpan.Zero));
var handler = new SaveOrderNoteCommandHandler(..., fakeTime);
```

#### Missing CancellationToken Propagation
**Trigger:** Async method accepts `CancellationToken ct` but doesn't pass it to inner awaitable calls.

A token that isn't forwarded is useless — the DB query, HTTP call, or repo method continues even after the client disconnects or the request is cancelled. Every `await` in the call chain must receive `ct`.

```csharp
// BAD: ct accepted but not forwarded — DB query ignores cancellation
public async ValueTask<Result<CustomerDto>> Handle(
    GetCustomerByIdQuery query, CancellationToken ct = default)
{
    var dto = await _repo.SingleOrDefaultAsync(
        c => c.CustomerId == query.CustomerId,
        c => c.ToDto());          // ct missing — always runs to completion
    ...
}

// GOOD: ct forwarded through the entire chain
public async ValueTask<Result<CustomerDto>> Handle(
    GetCustomerByIdQuery query, CancellationToken ct = default)
{
    var dto = await _repo.SingleOrDefaultAsync(
        c => c.CustomerId == query.CustomerId,
        c => c.ToDto(),
        ct).ConfigureAwait(false);   // ct forwarded; also .ConfigureAwait(false) in the Application layer
    ...
}
```

### Pattern Matching Advanced Usage
```csharp
// Recursive pattern matching
var discount = customer switch
{
    { Tier: CustomerTier.Gold, OrderCount: > 100 } => 0.20m,
    { Tier: CustomerTier.Gold } => 0.15m,
    { Tier: CustomerTier.Silver, OrderCount: > 50 } => 0.10m,
    { TotalSpent: > 10000m } => 0.05m,
    _ => 0m
};

// List patterns (C# 11+)
var result = numbers switch
{
    [] => "empty",
    [var single] => $"single: {single}",
    [var first, .., var last] => $"first: {first}, last: {last}",
};

// Combining with when clauses
var action = (request, user) switch
{
    ({ Method: "DELETE" }, { IsAdmin: true }) => Allow,
    ({ Method: "DELETE" }, _) => Deny("Only admins can delete"),
    ({ Resource: var r }, _) when r.IsPublic => Allow,
    _ => RequireAuth
};
```

### Immutability Patterns
```csharp
// Immutable collections for public APIs
public class Order
{
    private readonly List<OrderItem> _items = [];
    public IReadOnlyList<OrderItem> Items => _items;

    public void AddItem(OrderItem item)
    {
        // Validate, then mutate internal state
        _items.Add(item);
    }
}

// Record with expressions for immutable updates
var updated = original with { Status = OrderStatus.Confirmed };

// Frozen collections for long-lived read-only data
var lookup = data.ToFrozenDictionary(x => x.Key, x => x.Value);
```

## Related Files

- [[code-review]] — the review checklist these patterns back up.
- [[code-smells]] — smell catalog and refactorings.
- [[error-handling]] — result vs exception philosophy.
- [[domain-conventions]] — entity, value object and aggregate rules.
- [[code-style]] — formatting, naming and member ordering.
- [[performance]] — allocation-aware patterns in depth.
- [[foreach-conduit]], [[hand-written]] — CQRS and mapping module shapes when active.
