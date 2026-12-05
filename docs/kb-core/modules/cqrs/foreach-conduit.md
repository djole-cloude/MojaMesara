---
title: "CQRS module — ForEach.Conduit"
category: "modules/cqrs"
tags: [module, cqrs, conduit, value-result, handlers, dispatchers]
summary: "Rules for projects with stack.cqrs = foreach-conduit: one record plus handler per file, IQuery<T>/ICommand<T> dispatched through IQueryDispatcher/ICommandDispatcher, every expected failure returned as ValueResult<T>, and handler registration per conventions.handler_registration."
---

# CQRS module — ForEach.Conduit

> **Project context.** Rules here are generic. Active stack modules (`project.yaml → stack`), project invariants and `overrides:` take precedence.

## Purpose

**Activation:** this module is active when `project.yaml → stack.cqrs` is `foreach-conduit`. Its *Hard rules* then bind every change to `{{solution.projects.application}}` and to the code that dispatches into it.

ForEach.Conduit is a small CQRS library with value-result-first semantics: queries and commands are records, each has exactly one handler, the API reaches the handlers only through two dispatchers, and every handler returns a `ValueResult<T>` instead of throwing for expected failures. There are no behaviour pipelines. Cross-cutting concerns live in middleware or inside the handler.

CQRS is the **only** use-case pattern in the Application layer. Do not invent alternatives, do not add MediatR, do not skip the dispatcher.

In code blocks, `Acme` stands for `{{solution.root_namespace}}`. The domain (`Order`, `Customer`, `Product`) is a neutral example.

## Hard rules

1. **ForEach.Conduit only.** No MediatR, no hand-rolled "service per use case", no second dispatcher. Anything in `{{stack.forbidden_packages}}` stays out.
2. **One file per query or command.** The message record and its handler live in the same file. One handler per file. Location: `{{solution.paths.application_features}}`.
3. **Handlers are `sealed`** and usually `internal`: the API dispatches by message type, so nothing outside the Application project needs the handler class.
4. **Every handler returns `ValueTask<ValueResult<T>>`** (or `ValueTask<ValueResult>` for a command without a payload). The project's result type is `{{stack.type_names.result_type}}`.
5. **Expected failures are returned, never thrown.** Not found, broken business rule, invalid input, a known bad state of an external service: `ValueResult<T>.Failure(error)`. Programmer errors (a null that cannot happen, a broken invariant, an unreachable branch) throw and surface through the global exception handler.
6. **Validation lives inside the handler.** No FluentValidation pipeline, no `IPipelineBehavior`, no endpoint filters. Check pre-conditions before any write and return a failure on the first broken rule (or a combined failure when the feature needs it).
7. **Dispatch, never inject handlers.** Callers use `IQueryDispatcher.QueryAsync(...)` and `ICommandDispatcher.SendAsync(...)`. A caller that injects a handler class bypasses registration checks and cross-cutting behaviour.
8. **Register every handler** as `{{conventions.handler_registration}}` dictates (see *Shapes → Registration*). With `explicit`, the registration goes in `{{solution.paths.handler_registration}}` in the same change as the handler.
9. **Not found:** `Failure(Error.NotFound(...))` (404) is the default for any get-by-id where the caller asked for something that should exist. `Success(null)` (200, null body) is reserved for find or lookup queries where "no match" is a normal answer the caller probes for, and the message type says so (`IQuery<int?>`, `Find…Query`).
10. **Use the error factories:** `Error.Validation`, `Error.NotFound`, `Error.Conflict`. Use `new Error(nameof(Errors.X), "...")` only when the API contract requires clients to branch on that specific code; never pass a string literal as the code.
11. **`ConfigureAwait(false)` on every `await`** in the Application and Infrastructure projects.
12. **Global usings** for the Conduit namespaces live in `{{solution.paths.global_usings}}`; do not repeat them per file.
13. **Tests:** every handler gets at least `{{conventions.min_scenarios_per_handler}}` unit-test scenarios (the `{{stack.tests}}` module has the contract).

## Shapes

### Global usings

```csharp
// {{solution.paths.global_usings}}
global using ForEach.Conduit;
global using ForEach.Conduit.Commands;
global using ForEach.Conduit.Dispatching;
global using ForEach.Conduit.Queries;
global using Acme.Application;
```

### Query and handler (one file)

```csharp
// Acme.Application/Orders/Queries/GetOrderByIdQuery.cs
public sealed record GetOrderByIdQuery(int OrderId) : IQuery<OrderDto>;

internal sealed class GetOrderByIdQueryHandler(
    IReadOnlyRepository<Order> orderRepository) : IQueryHandler<GetOrderByIdQuery, OrderDto>
{
    public async ValueTask<ValueResult<OrderDto>> Handle(
        GetOrderByIdQuery query,
        CancellationToken cancellationToken = default)
    {
        var dto = await orderRepository.SingleOrDefaultAsync(
            o => o.OrderId == query.OrderId,
            o => o.MapToDto(),               // projection, translated to SQL
            cancellationToken).ConfigureAwait(false);

        return dto is null
            ? ValueResult<OrderDto>.Failure(Error.NotFound($"Order {query.OrderId} not found."))
            : ValueResult<OrderDto>.Success(dto);
    }
}
```

### Command with a payload

```csharp
public sealed record SaveCustomerCommand(CustomerDto Customer) : ICommand<CustomerDto>;

internal sealed class SaveCustomerCommandHandler(
    IRepository<Customer> customerRepository,
    IUnitOfWork unitOfWork) : ICommandHandler<SaveCustomerCommand, CustomerDto>
{
    public async ValueTask<ValueResult<CustomerDto>> Handle(
        SaveCustomerCommand command,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(command.Customer.Name))
        {
            return ValueResult<CustomerDto>.Failure(Error.Validation("Name is required."));
        }

        var saved = customerRepository.Save(command.Customer.MapToEntity());
        await unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return ValueResult<CustomerDto>.Success(saved.MapToDto());
    }
}
```

### Command without a payload, wrapping an infrastructure call

Catch an exception from an external call only when it is an expected, recoverable failure; log it with a source-generated method and convert it to a failure. Let anything else propagate.

```csharp
public sealed record SendOrderConfirmationCommand(int OrderId, string ToAddress) : ICommand;

internal sealed partial class SendOrderConfirmationCommandHandler(
    IMailService mailService,
    IReadOnlyRepository<Order> orderRepository,
    ILogger<SendOrderConfirmationCommandHandler> logger) : ICommandHandler<SendOrderConfirmationCommand>
{
    public async ValueTask<ValueResult> Handle(
        SendOrderConfirmationCommand command,
        CancellationToken cancellationToken = default)
    {
        var order = await orderRepository.SingleOrDefaultAsync(
            o => o.OrderId == command.OrderId,
            cancellationToken: cancellationToken).ConfigureAwait(false);

        if (order is null)
        {
            return ValueResult.Failure(Error.NotFound("Order not found."));
        }

        try
        {
            await mailService.SendAsync(command.ToAddress, order.Number, cancellationToken).ConfigureAwait(false);
        }
        catch (MailServiceUnavailableException ex)
        {
            LogSendFailed(logger, command.OrderId, ex);
            return ValueResult.Failure(new Error(nameof(Errors.MailNotSent), ex.Message));
        }

        return ValueResult.Success();
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Failed to send confirmation for order {OrderId}")]
    private static partial void LogSendFailed(ILogger logger, int orderId, Exception ex);
}
```

### `ValueResult<T>` surface

```csharp
ValueResult<T>.Success(value)
ValueResult<T>.Failure(error)          // error: Error.Validation / NotFound / Conflict / new Error(code, message)
ValueResult.Success()                  // non-generic, for ICommand without payload
ValueResult.Failure(error)

result.IsSuccess
result.Value                           // valid only when IsSuccess
result.Error                           // set only when !IsSuccess
```

| Factory | HTTP status via `ToHttpResult()` | Use when |
|---|---|---|
| `Error.Validation("...")` | 400 | The input breaks a business rule; the caller must change the request |
| `Error.NotFound("...")` | 404 | The entity with that id does not exist |
| `Error.Conflict("...")` | 409 | State conflict: duplicate, already cancelled, still referenced, concurrency |
| `new Error(nameof(Errors.X), "...")` | 400 | The client must branch on this named code |
| `Success(value)` | 200 | Normal result |
| `Success(null)` | 200, null body | Lookup where "no match" is a normal answer |

The API maps a result with `result.ToHttpResult()`; the shape of the endpoint is in the module for `{{stack.api}}`.

### Dispatch from the API

```csharp
internal static async Task<IResult> HandleAsync(
    int orderId,
    IQueryDispatcher dispatcher,
    CancellationToken cancellationToken)
{
    var result = await dispatcher.QueryAsync(new GetOrderByIdQuery(orderId), cancellationToken);
    return result.ToHttpResult();
}
```

### Registration

With `conventions.handler_registration: explicit`, `ServiceCollectionExtensions` is a **partial class** spread over one file per feature:

```csharp
// Acme.Application/Extensions/ServiceCollectionExtensions.cs — the root
public static partial class ServiceCollectionExtensions
{
    public static IServiceCollection AddApplicationLayer(this IServiceCollection services)
    {
        services.AddConduitHandlers();      // dispatchers and library plumbing
        services.AddOrdersHandlers();
        services.AddCustomersHandlers();
        // one Add{Feature}Handlers() per feature
        return services;
    }
}

// {{solution.paths.handler_registration}} with {Feature} = Orders
public static partial class ServiceCollectionExtensions
{
    private static IServiceCollection AddOrdersHandlers(this IServiceCollection services)
    {
        services.AddScoped<IQueryHandler<GetOrderByIdQuery, OrderDto>, GetOrderByIdQueryHandler>();
        services.AddScoped<ICommandHandler<SaveOrderCommand, OrderDto>, SaveOrderCommandHandler>();
        return services;
    }
}
```

Special-purpose partials (for example `.Services.cs` for injectable command services, `.Mappers.cs` for mapper adapters) follow the same naming. With `assembly-scan`, the scan call replaces the per-feature lists; the handler must still be a concrete, non-generic class in a scanned assembly, and nothing registers it a second time by hand.

### Secondary pattern: injectable command service

For an operation that coordinates several sub-dispatches, external calls and domain events in one transactional flow, or that is fundamentally a call into a vendor adapter, an `IXxxCommand` interface with `ExecuteAsync(...)` may be injected directly instead of dispatched:

```csharp
public interface IRecalculateOrderTotalsCommand
{
    Task<ValueResult> ExecuteAsync(int orderId, CancellationToken cancellationToken);
}

internal sealed partial class RecalculateOrderTotalsCommand(/* deps */) : IRecalculateOrderTotalsCommand
{
    public async Task<ValueResult> ExecuteAsync(int orderId, CancellationToken cancellationToken) { /* ... */ }
}
```

- The interface lives in Application. The implementation lives in Application, or in an Infrastructure vendor project when it wraps a vendor call (see [[external-integrations]]).
- It is registered in DI like any service and **must actually be consumed**. An interface plus implementation that nothing registers or injects is dead code, not a pattern example.
- It bypasses the dispatcher, so logging and exception handling are applied explicitly inside the implementation.
- **Default to `ICommandHandler<T>`.** Never use this pattern for plain CRUD or single-repository operations.

## Gotchas

| Symptom | Cause | Rule |
|---|---|---|
| A new query or command fails at runtime with "No handler registered" (a 400), never at compile time | With `explicit` registration nothing scans the assembly | Register the handler in `{{solution.paths.handler_registration}}` in the same change; an architecture or meta test that compares handlers with registrations catches it early |
| A get-by-id returns 200 with an empty body for a missing id | A legacy handler returns `Success(null!)` | Do not copy it; new get-by-id handlers return `Error.NotFound` |
| A test fails with a `NullReferenceException` instead of a readable assertion | It read `result.Value` before checking `result.IsSuccess` | Assert the outcome first |
| An exception from a handler turns into a 500 although it was a business case | The handler threw for an expected failure | Return `Failure`; exceptions are for programmer and infrastructure errors |
| A route handler branches on `result.IsSuccess` and builds its own HTTP result | Mapping logic leaked out of the handler | Move the decision into the handler; the endpoint only calls `result.ToHttpResult()` |
| Logging or error handling missing for one operation | It is an injectable command service, so the dispatcher's cross-cutting does not run | Add it explicitly inside the implementation |
| `catch { }` hides a real failure | A catch neither rethrows nor converts to a `Failure` | Every catch either rethrows or returns a `Failure` with a logged cause |

## Glossary

| Term | Meaning |
|---|---|
| **ForEach.Conduit** | The CQRS library: `IQuery<T>`, `ICommand<T>`, `ICommand`, `IQueryHandler<TQuery,T>`, `ICommandHandler<TCommand,T>`, `IQueryDispatcher`, `ICommandDispatcher`, `ValueResult<T>`, `Error`. |
| **Query** | A record implementing `IQuery<T>`; reads, never writes. |
| **Command** | A record implementing `ICommand<T>` or `ICommand`; changes state. |
| **Handler** | The one class that executes a query or command; `Handle(message, ct)` returns `ValueTask<ValueResult<T>>`. |
| **Dispatcher** | `IQueryDispatcher.QueryAsync` / `ICommandDispatcher.SendAsync`; resolves the registered handler by message type. |
| **`ValueResult<T>`** | The result envelope: `Success(value)` or `Failure(error)`; `IsSuccess`, `Value`, `Error`. |
| **`Error`** | Failure descriptor (code + message) built through `Error.Validation` / `NotFound` / `Conflict` or `new Error(nameof(Errors.X), ...)`. |
| **`ToHttpResult()`** | API-side extension that maps a `ValueResult` to an HTTP result (see the `{{stack.api}}` module). |
| **Injectable command service** | An `IXxxCommand` interface with `ExecuteAsync`, injected directly; the secondary pattern above. |

## Review checklist

- [ ] One file per message; record and handler together; handler `sealed`.
- [ ] Handler returns `ValueResult<T>` / `ValueResult`; no business exception thrown.
- [ ] Validation inside the handler, before any write; no pipeline behaviour added.
- [ ] Not-found handled with `Error.NotFound` unless the query is a lookup that documents `Success(null)`.
- [ ] Error factories used; a named code only with `nameof(Errors.X)`.
- [ ] Handler registered per `{{conventions.handler_registration}}` in the same change.
- [ ] Callers dispatch; no handler class injected anywhere.
- [ ] `ConfigureAwait(false)` on every await; `CancellationToken` passed down.
- [ ] Logging through `[LoggerMessage]` methods with structured properties.
- [ ] At least `{{conventions.min_scenarios_per_handler}}` unit tests.
- [ ] An injectable command service is justified (multi-step or vendor adapter), registered and consumed.

## Trade-offs and Decisions

- **Why `ValueResult<T>` and not exceptions for business errors?** Errors must be observable in tests and translatable to HTTP without filter middleware. The success and failure paths are both explicit in the handler signature.
- **Why one record plus handler per file?** It co-locates the message contract with its implementation: one read and you know everything.
- **Why explicit registration (when chosen)?** It keeps the composition visible and reviewable; the cost is a runtime failure for a forgotten line, which a meta test should close.
- **Why no pipelines?** Fewer moving parts and faster cold start; the price is that cross-cutting concerns live in middleware or the handler itself.

## Related Files

- [[error-handling]] — the two-path error model this module implements.
- [[minimal-apis]] — the endpoint side of `ToHttpResult()`.
- [[persistence]] and [[efcore]] — the repository seam handlers use.
- [[hand-written]] — the mappers handlers call.
- [[xunit-nsubstitute-awesomeassertions]] and [[unit-tests]] — the handler test contract.
- [[layer-boundaries]] — what the Application layer may reference.
