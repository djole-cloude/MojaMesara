---
title: "Code Style"
category: "standards/style"
tags: [standards, style, formatting, naming, async, member-ordering]
summary: "Formatting, naming, member ordering, language features, async and comment rules for C#, plus the forbidden constructs and how much of it the build actually enforces."
---

# Code Style

## Purpose

How C# looks in a project built on this template. `{{solution.paths.editorconfig}}` is the authority for anything it expresses; this page adds the rules an editorconfig cannot, and says honestly which rules the build enforces.

Typical enforcement (confirm against `{{solution.paths.build_props}}`):

- The recommended **CA** analyzer set with `TreatWarningsAsErrors=true` makes CA violations fail a plain `dotnet build`.
- IDE-prefixed style rules (braces, `var`, naming, formatting) fail the build only when `EnforceCodeStyleInBuild` is set; otherwise they surface in the IDE and through `{{commands.format_file}}`.
- Member ordering is governed by `{{conventions.member_ordering}}` (`enforced`, `advisory` or `off`).

Treat everything here as mandatory anyway. The build catching you is the exception, not the rule.

In code blocks, `Acme` stands for `{{solution.root_namespace}}`.

## Core Concepts

### Formatting

- 4-space indentation, no tabs.
- Allman braces: the opening brace on its own line.
- One statement per line.
- **Braces on every control-flow body**, even a single statement, when `{{conventions.braces_always}}` is true. No `if (cond) DoX();`.
- File-scoped namespaces (`namespace Acme.Ordering;`), never nested brace namespaces.
- Final newline and BOM: follow the editorconfig (`insert_final_newline`, `charset`). Do not change a file's encoding as a side effect of an edit.

### Naming

| Kind | Convention | Example |
|---|---|---|
| Public types and members | PascalCase | `GetOrderByIdQuery` |
| Private instance fields | `_camelCase` | `_orderRepository` |
| Private static readonly fields | PascalCase | `DefaultPageSize` |
| Const fields | PascalCase | `MaxRetryCount` |
| Parameters and locals | camelCase | `orderId` |
| Type parameters | `T` + PascalCase | `TEntity` |
| Async methods | `…Async` suffix | `HandleAsync` |
| Interfaces | `I` + PascalCase | `IOrdersApiClient` |
| Records used as messages | `Query` / `Command` suffix | `SubmitOrderCommand` |

File names match the primary type exactly: one type per file, except a request record together with its handler.

### Member ordering

Declare members top to bottom in this group order (the StyleCop `SA1201` / `SA1202` order):

1. **Fields**: `const` first, then `static readonly` / `static`, then instance. All private fields go at the very top of the type, including collection backing fields (they are not kept next to the property they back).
2. **Constructors** (instance, then static).
3. **Finalizers** (rare).
4. **Events**.
5. **Properties and indexers**.
6. **Methods**, instance and static. A static factory such as `Create` or `Rehydrate` is a method and lives here.
7. **Nested types**.

Within each group, order by accessibility: `public` → `internal` → `protected internal` → `protected` → `private`.

An ORM surrogate primary key (`public int OrderId { get; set; }`) is the first property; the other properties keep their `private set`.

> **When `{{conventions.member_ordering}}` is `advisory`:** no analyzer checks declaration order. Use this order in new types, and **do not reorder an existing file just because you touched it** — a reorder-only diff hides the real change. When it is `enforced`, an analyzer (for example StyleCop) fails the build and the rule is absolute.

### Language features

- `var` when the type is obvious from the right-hand side; an explicit type otherwise.
- Nullable reference types enabled solution-wide. Treat nullable warnings as errors: annotate or guard.
- `sealed` on every class not designed for inheritance.
- Primary constructors for handlers and DI-composed services: `public sealed class SubmitOrderCommandHandler(IRepository<Order> orders) : ...`.
- `record` / `record struct` only for immutable data (queries, commands, DTOs, value objects). Entities are classes.
- Pattern matching over `is` + cast; `is { } x` over `!= null` when binding.
- Collection expressions (`[a, b, c]`) where the target type is clear.
- Language version follows `{{solution.lang_version}}`; do not use a feature newer than it.

### Async

- Every public Application or API method that does I/O is `async` and takes `CancellationToken ct = default`.
- Application and library code uses `.ConfigureAwait(false)`. UI and API host code does not need it.
- Never `.Result`, `.Wait()` or `.GetAwaiter().GetResult()` on an unfinished task. Never `async void` except for event handlers.
- Pass the token through every call that accepts one.

### Comments

- Default: no comment. Names and structure carry the meaning.
- Write a comment only when the **why** is not obvious: a hidden database constraint, an ordering invariant, a workaround for an external bug. Reference the constraint, not the ticket.
- XML docs on public client-interface and API-contract methods are welcome; they feed the OpenAPI document.

## How It Works

1. The editorconfig and analyzers catch what they can at build or format time.
2. The pre-commit hook scans staged `.cs` files against `{{conventions.forbidden_patterns}}` within `{{conventions.forbidden_patterns_scope}}`, when `{{harness.hooks.pre_commit_antipattern}}` is on.
3. The post-edit hook formats each edited file with `{{commands.format_file}}` when `{{harness.hooks.post_edit_format}}` is on.
4. Review catches the rest, against this page.

## Examples

```csharp
// Acme stands for {{solution.root_namespace}}.
namespace Acme.Application.Orders.Queries;

public sealed record GetOrderByIdQuery(int OrderId) : IQuery<OrderDto>;

public sealed class GetOrderByIdQueryHandler(IReadOnlyRepository<Order> orders)
    : IQueryHandler<GetOrderByIdQuery, OrderDto>
{
    private const int MaxLines = 500;

    public async ValueTask<ValueResult<OrderDto>> Handle(GetOrderByIdQuery query, CancellationToken ct = default)
    {
        var dto = await orders
            .SingleOrDefaultAsync(o => o.OrderId == query.OrderId, o => o.MapToDto(), ct)
            .ConfigureAwait(false);

        if (dto is null)
        {
            return ValueResult<OrderDto>.Failure(Error.NotFound($"Order '{query.OrderId}' was not found."));
        }

        return ValueResult<OrderDto>.Success(dto);
    }
}
```

## Forbidden

- ❌ `dynamic`.
- ❌ `Task.Run` to "speed up" synchronous code on a request path.
- ❌ Service locator: `IServiceProvider.GetService` in business code. Constructor injection only.
- ❌ Catching `Exception` without a rethrow or fail-loud logging.
- ❌ Magic strings for coded values: use the smart-enum member.
- ❌ `#region` / `#endregion`. Group members by the ordering rule; a type big enough to "need" regions is big enough to split.
- ❌ `new HttpClient()`: use `IHttpClientFactory` or a typed client.
- ❌ `DateTime.Now` / `DateTime.UtcNow`: inject `TimeProvider` (see [[conventions]]).

## Trade-offs and Decisions

- **Advisory ordering by default.** A missing analyzer makes ordering a convention; forcing reorders on touch would bury real changes in noise. Projects that want it enforced flip `{{conventions.member_ordering}}` and add the analyzer.
- **Braces always.** A brace-less body invites the classic "second line looks guarded but is not" bug; the cost is two lines.
- **`sealed` by default.** It documents intent, enables devirtualisation, and turns accidental inheritance into a compile error.

## Related Files

- [[conventions]]
- [[domain-conventions]]
- [[unit-tests]]
- [[gotchas]]
