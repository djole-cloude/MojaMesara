---
title: "Error Handling Philosophy & Patterns"
category: "code-review"
tags: [code-review, error-handling, result-pattern, exceptions, logging, problem-details]
summary: "The two-path error model (expected failures returned as {{stack.type_names.result_type}}, unexpected errors thrown to a global exception handler) plus validation placement, structured logging, ConfigureAwait and cleanup rules for review."
---

# Error Handling Philosophy & Patterns

> **Project context.** Rules here are generic. Active stack modules (`project.yaml → stack`), project invariants and `overrides:` take precedence.

## Purpose

Use this file when reviewing how code signals and handles failure. It defines which failures are *returned* and which are *thrown*, where validation lives, how unexpected errors reach the client, and how they are logged.
The concrete result type (`{{stack.type_names.result_type}}`), its API and its HTTP mapping belong to the active CQRS module ([[foreach-conduit]] for `{{stack.cqrs}}`) and API module ([[minimal-apis]] for `{{stack.api}}`).

In code blocks, `Acme` stands for `{{solution.root_namespace}}`.

## Core Concepts

### Two-Path Error Model

Errors travel on two distinct paths:

| Path | Mechanism | When to use |
|------|-----------|-------------|
| **Expected / business failures** | A failed `{{stack.type_names.result_type}}` returned from the handler | Entity not found, business rule violated, validation failed, external service returned a known bad state |
| **Unexpected / programmer errors** | Let the exception propagate; a global exception handler catches it | Null where impossible, broken invariant, infra failure (DB down, network timeout) |

Two rules follow, and both are review blockers:

- **Never throw an exception to signal a business result.** Exceptions are expensive, invisible in signatures and easy to forget to catch. A caller cannot see from a method signature that `OrderNotFoundException` might fly out.
- **Never swallow an unexpected exception** by converting it into a failed result when it represents a genuine programmer error. That hides bugs behind a polite 4xx.

### Result type — the expected-failure path

A result type carries either a value or an error descriptor (a code plus a message). The shape is roughly:

```csharp
// Shape only. The real API is defined by the active CQRS module.
Result<T>.Success(value)
Result<T>.Failure(new Error(code, message))

Result.Success()                          // non-generic, for void commands
Result.Failure(new Error(code, message))

result.IsSuccess
result.Value    // only valid when IsSuccess == true
result.Error    // only set when IsSuccess == false
```

The exact type name, factory methods, how "not found" is represented and how the result maps to HTTP status codes are module rules: see [[foreach-conduit]] (result type and handler shapes) and [[minimal-apis]] (route handler and HTTP mapping). Review against the module, not against this sketch.

## How It Works

### Handler pattern — validation and infra-exception wrapping

When a business pre-condition fails, return a failure. When an infra call can throw (an external HTTP service, a mail gateway), wrap it in a `try/catch` that converts to a failure **only if** the exception is recoverable and expected for that call. Let genuinely unexpected exceptions propagate.

```csharp
// Acme.Application/WorkOrders/Commands/NotifyCustomerCommand.cs
public sealed partial class NotifyCustomerCommandHandler(
    ISmsService smsService,
    IReadOnlyRepository<WorkOrder> workOrderRepository,
    IReadOnlyRepository<Customer> customerRepository,
    ILogger<NotifyCustomerCommandHandler> logger)
{
    public async ValueTask<Result> Handle(NotifyCustomerCommand command, CancellationToken cancellationToken = default)
    {
        // Pre-condition check → return Failure, never throw
        var workOrder = await workOrderRepository.SingleOrDefaultAsync(
            w => w.WorkOrderId == command.WorkOrderId,
            cancellationToken: cancellationToken).ConfigureAwait(false);

        if (workOrder is null)
        {
            return Result.Failure(new Error(nameof(Errors.WorkOrderNotFound), "Work order not found."));
        }

        var customer = await customerRepository.SingleOrDefaultAsync(
            c => c.CustomerId == workOrder.CustomerId,
            cancellationToken: cancellationToken).ConfigureAwait(false);

        if (customer?.Mobile is null)
        {
            return Result.Failure(new Error(nameof(Errors.CustomerHasNoMobile), "Customer has no mobile number."));
        }

        // Infra call that can throw: catch, log, convert to Failure
        try
        {
            var sent = await smsService.SendSmsAsync(customer.Mobile, command.Content, cancellationToken)
                .ConfigureAwait(false);

            if (!sent.IsSuccess)
            {
                return Result.Failure(new Error(nameof(Errors.ErrorSendingSms), sent.Error!.Message));
            }
        }
        catch (HttpRequestException ex)
        {
            LogSmsFailed(logger, command.WorkOrderId, ex);
            return Result.Failure(new Error(nameof(Errors.ErrorSendingSms), ex.Message));
        }

        return Result.Success();
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Failed to send SMS for work order {WorkOrderId}")]
    private static partial void LogSmsFailed(ILogger logger, int workOrderId, Exception ex);
}
```

Review points:
- The `catch` names the exception type the call is known to throw. A bare `catch (Exception)` that converts to a failure needs a justification in the PR (for example a vendor SDK that throws anything).
- The exception is logged **before** being converted; a failure result without a log line loses the stack trace forever.

### The API boundary

Every route handler dispatches to the Application layer and maps the result to HTTP with one shared extension. Hand-rolled status-code logic in individual endpoints is a review blocker: it drifts, and the same error starts returning 400 in one place and 422 in another. The extension name and its status table live in [[minimal-apis]].

### Validation

Where validation lives is a stack decision. Two common shapes:

| Shape | Description | Watch for |
|---|---|---|
| **Inside the handler** | Check pre-conditions against the request, the database or the domain; return a failure on the first broken rule, or accumulate and return a combined failure | Duplicated rules across handlers; extract a shared validator method when the *same* rule repeats |
| **Pipeline behavior** | A validation step (FluentValidation or similar) runs before the handler via the mediator pipeline | Only possible when the CQRS library has a pipeline; validators must not hit the database for cheap shape checks |

The active CQRS module states which shape this project uses. Do not introduce the other one in a PR.

```csharp
// Inline validation before any mutation
if (string.IsNullOrWhiteSpace(command.Content))
{
    return Result.Failure(new Error(nameof(Errors.MessageEmpty), "Message content is required."));
}
```

Structural input validation (required fields, lengths, formats) may also happen at the API edge; business rules never do.

### Unexpected errors — the exception path

Exceptions are for conditions the application cannot reason about at design time: programmer bugs, invariant violations, infra outages. They must not be caught silently.

#### When to throw (not return a failure)

```csharp
// Programmer contract — null was guaranteed by the caller
ArgumentNullException.ThrowIfNull(entity);

// Unreachable branch — defensive guard
throw new InvalidOperationException($"Unhandled status: {status}");
```

Domain entities may also throw on invariant violations that a correct caller can never trigger (see [[domain-conventions]]). If a *user* can trigger it, it is a business failure and belongs on the result path.

#### Global exception handler

Unhandled exceptions bubble up to one `IExceptionHandler` in the API project, which logs them and returns RFC 9457 `ProblemDetails` without leaking stack traces:

```csharp
// Acme.Api/Middleware/GlobalExceptionHandler.cs
public sealed partial class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        LogUnhandledException(logger, exception, httpContext.Request.Method, httpContext.Request.Path);

        var (statusCode, title) = exception switch
        {
            ArgumentException            => (400, "Bad Request"),
            UnauthorizedAccessException  => (403, "Forbidden"),
            InvalidOperationException    => (409, "Conflict"),
            OperationCanceledException   => (499, "Client Closed Request"),
            _                            => (500, "Internal Server Error")
        };

        httpContext.Response.StatusCode = statusCode;

        await httpContext.Response.WriteAsJsonAsync(new ProblemDetails
        {
            Status   = statusCode,
            Title    = title,
            Instance = $"{httpContext.Request.Method} {httpContext.Request.Path}"
        }, cancellationToken).ConfigureAwait(false);

        return true;
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Unhandled exception for {Method} {Path}")]
    private static partial void LogUnhandledException(
        ILogger logger, Exception exception, string method, PathString path);
}
```

Register it with `builder.Services.AddExceptionHandler<GlobalExceptionHandler>()` and `app.UseExceptionHandler()`.

When business errors travel as results, custom exception types such as `EntityNotFoundException` or `BusinessRuleViolationException` are a smell: they reintroduce the exception path for expected failures. The exception handler only needs to classify genuinely unexpected types.

### Retries and transient faults

Transient-fault handling (retry, circuit breaker, timeout) belongs at the infrastructure seam — the HTTP client pipeline (`AddStandardResilienceHandler`, Polly) or the database provider's execution strategy — never as hand-written loops inside Application handlers. Retrying a non-idempotent call needs an idempotency key. See [[cloud-patterns]] and [[external-integrations]].

### Logging best practices

Use compile-time source-generated log methods (`[LoggerMessage]`) for high-frequency paths. Use structured properties, not string interpolation, so log sinks can index and filter them.

```csharp
// DO: source-generated, structured properties
[LoggerMessage(Level = LogLevel.Error, Message = "Failed to send SMS for work order {WorkOrderId}")]
private static partial void LogSmsFailed(ILogger logger, int workOrderId, Exception ex);

// DON'T: string interpolation defeats structured logging
logger.LogError($"Failed to send SMS for work order {command.WorkOrderId}");
```

Log levels:
- **Trace / Debug** — developer diagnostics, method entry/exit
- **Information** — observable business events (order created, SMS sent)
- **Warning** — degraded but recoverable (a secondary notification failed after the primary succeeded)
- **Error** — single-request failure (an external call threw)
- **Critical** — system-wide failures (DB unreachable, out of memory)

Never log personal data or secrets in the message template; see [[security-auth]].

### `ConfigureAwait(false)`

Library-style code (`{{solution.projects.application}}`, infrastructure projects) uses `.ConfigureAwait(false)` on every `await` when the project's `.editorconfig` enforces it (CA2007). ASP.NET Core has no synchronization context, so route handlers in `{{solution.projects.api}}` do not need it; UI code (Blazor) must **not** use it where it touches component state.

```csharp
var workOrder = await workOrderRepository.SingleOrDefaultAsync(...).ConfigureAwait(false);
```

### `try`/`finally` semantics

Use `try`/`finally` (or, better, `using` declarations) for deterministic cleanup regardless of the error path:

```csharp
await using var stream = File.OpenRead(path); // preferred

// When explicit scoping is needed:
try
{
    // work
}
finally
{
    resource.Dispose(); // always runs, even if a failure is returned above
}
```

`try`/`finally` is about cleanup, not about swallowing errors. A `catch { }` that neither rethrows nor converts to a logged failure is always a finding.

## Trade-offs and Decisions

- **Results over exceptions for business outcomes** cost some ceremony (every caller checks `IsSuccess`) but make failure visible in the signature and cheap at runtime.
- **One HTTP mapping extension** trades flexibility per endpoint for consistency across the API. An endpoint that genuinely needs a different status adds an error kind to the mapping, not a local `if`.
- **Catching infra exceptions inside a handler** is allowed only for calls whose failure is part of the business flow (the user must be told "SMS not sent"). Otherwise let it propagate to the global handler.

## Related Files

- [[foreach-conduit]] — result type API, handler shapes, validation placement (when `{{stack.cqrs}}` is `foreach-conduit`)
- [[minimal-apis]] — route handler shape and result-to-HTTP mapping
- [[code-review]] — the review checklist this file supports
- [[api-design]] — status codes and ProblemDetails at the REST level
- [[domain-conventions]] — invariants and guard clauses in entities
- [[external-integrations]], [[cloud-patterns]] — resilience at the seams
- [[security-auth]] — what never goes into a log
- [[conventions]], [[layer-boundaries]]
