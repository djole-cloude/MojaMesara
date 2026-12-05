---
title: "Conventions"
category: "standards/conventions"
tags: [standards, conventions, cqrs, repository, mapping, smart-enums, datetime, errors]
summary: "The operational checklist every change follows before any code is written: request/handler shape, repositories and unit of work, smart enums, constants, errors as results, external integrations, domain entity rules, business-local versus UTC time, and write-boundary validation."
---

# Conventions

## Purpose

The short operational checklist that overrides generic .NET defaults in a project built on this template. **Read it before writing any code.** The reasoning behind each item lives in the architecture pages linked from it; this file only states what to do.

Project-specific additions or deviations live in the overlay file with the same basename (`{{kb.project_dir}}/04_STANDARDS/conventions.md`) and, for deliberate deviations, in `project.yaml → overrides:`.

In code blocks, `Acme` stands for `{{solution.root_namespace}}`.

## Core Concepts

### Requests and handlers (CQRS)

- Reads are queries, writes are commands. Each is a small immutable record plus exactly one handler.
- One file holds the request record **and** its handler.
- The concrete interfaces, global usings, dispatchers and handler signature belong to the active CQRS module: see the module for `{{stack.cqrs}}` (for example [[foreach-conduit]]).
- Handler registration follows `{{conventions.handler_registration}}`. With `explicit`, every new handler is registered by hand in `{{solution.paths.handler_registration}}`; a missing registration fails only at runtime.
- **Folder layout:** a feature lives in `{{solution.paths.application_features}}` and normally splits its files into `Commands/` and `Queries/`. A small feature folder (about three files or fewer) may stay flat. Do not churn a small folder just to add the split.

### Repositories and unit of work

- Inject `{{stack.type_names.repository}}` for writes and `{{stack.type_names.read_repository}}` for reads. Both interfaces live in `{{solution.projects.application}}`.
- Method list and null contracts: [[persistence]] is canonical.
- Commit with `{{stack.type_names.unit_of_work}}.SaveChangesAsync(ct)`. Batch several writes into one commit when correctness allows.
- Always pass the `CancellationToken`. Application code uses `.ConfigureAwait(false)`.
- **Never** reference the ORM namespace (for EF Core, `Microsoft.EntityFrameworkCore`) inside `{{solution.projects.api}}`, nor inside `{{solution.projects.application}}` while `{{conventions.persistence_access}}` is `repository-only` (the default). See [[layer-boundaries]].
- Queries run on the database server. The rule is `{{conventions.ef_client_evaluation}}`; details in [[persistence]] and the ORM module ([[efcore]]).

### Smart enums and type codes

- Use the static members of a smart-enum type (`OrderStatus.Submitted.Value`, or `nameof(OrderStatus.Submitted)` where the column stores the member name).
- Never compare against a raw string literal for a coded value.
- New coded values live in the domain project (`{{solution.projects.domain}}`), in a dedicated folder such as `TypeCodes/` or `Enums/`.
- Parse user input with `TryParse`; trust only database values through a separate `FromTrustedData`-style method.

### Mapping

- DTO ↔ entity mapping follows `{{stack.mapping}}`; the default is hand-written extension methods in `{{solution.paths.mappers}}` (`entity.MapToDto()`, `dto.MapToEntity()`).
- No mapping inside route handlers, UI components, DTOs or domain entities.
- A new mapping gets its own `{Name}Mapper.cs` next to the existing ones. See [[mapping]] and [[hand-written]].

### Constants

- Cross-cutting strings (address-type codes, header names, claim names) live in one shared constants class. Reuse it; do not redefine a value inline.

### Errors

- Handlers return `{{stack.type_names.result_type}}`: a success with a value or a failure with an error. The API maps the result to an HTTP status in one place (see the module for `{{stack.api}}`).
- Throw only for programmer errors (a broken invariant, an `ArgumentNullException`), never for a business-rule violation or an expected "not found".
- Domain methods may throw `InvalidOperationException` / `ArgumentException` on an invariant violation; the handler catches these and returns a failure. See [[domain-conventions]].

### External integrations

- Each third-party system has its own infrastructure project. The Application layer talks to it through an interface declared in Application.
- Never call HTTP, a typed client or a vendor SDK directly from a handler.
- External side effects happen after the local commit. See [[external-integrations]].

### Domain entity rules

- Entities are persistence-ignorant: no ORM attributes. Configuration lives in the persistence project (`{{solution.projects.infrastructure_persistence}}`).
- Audit stamps (creation and last-change time) on aggregate roots and their children are set by the root inside its factory or behaviour method, from the `now` the handler passes in. Handlers stamp them directly only on the sanctioned anemic categories (reference data, configuration, audit rows). Nothing stamps them globally unless the overlay says so.
- Aggregate shapes, the write path and the ratchets: [[domain-conventions]].

### Date and time

Two kinds of `DateTime` exist, and every member belongs to exactly one:

| Kind of value | Rule | Server-side source | UI rendering |
|---|---|---|---|
| **Business time** — the default for stored business dates (creation, last change, appointments, due dates) | The clock the business works in. Whether that is UTC or a local wall clock is a **project invariant** (see `project.yaml → invariants`) | `{{stack.type_names.business_now}}` (and `{{stack.type_names.business_today}}` when set) | As the invariant prescribes |
| **UTC instants** — members whose name ends in `Utc`, plus security and token state | True instant | `timeProvider.GetUtcNow().UtcDateTime` or `DateTimeOffset` | Convert explicitly to the viewer's zone |

- Inject `TimeProvider`. **Never** call `DateTime.Now`, `DateTime.Today` or `DateTime.UtcNow` in server code: hosts and containers often run in UTC, so the host's day is not the business day, and the call cannot be faked in tests.
- A method that needs both kinds uses two locals (`now` for business time, `nowUtc` for the instant); a comparison follows the member being compared.
- Tests use `FakeTimeProvider` (`Microsoft.Extensions.TimeProvider.Testing`). Never substitute `TimeProvider` with a mocking library: its `LocalTimeZone` comes back null and zone-aware extensions throw.
- When the database distinguishes zone-less and zone-aware column types, the schema mirrors the split: business columns zone-less, `*Utc` columns zone-aware.

### Validation of standardized codes at the write boundary

- When a value follows an external standard (ISO 3166-1 alpha-2 country code, IBAN, BIC, VAT number), model it as a strict value object with `TryCreate`.
- Enforce the canon **at the write boundary only**: new input in a command handler is validated and canonicalised (for example upper-cased). A value **equal to the one already stored** passes untouched, so a legacy row can still be re-saved.
- Reading stored data never throws. A read-side normaliser may classify a stored value (valid, reformatted, unrecognised) for reports; cleaning legacy data is a separate, reviewed change.
- Each such standard gets a row in [[standards-compliance]].

### Authentication and authorization

- Do not change auth wiring (token issuance, cookie options, the client handler chain, claim mapping) without explicit instruction. Layered enforcement: [[authorization-layers]].

### UI

- When `{{stack.ui}}` is set, its module defines component and page rules ([[blazor-wasm]]); the component library module (`{{stack.ui_components}}`, for example [[telerik-blazor]]) adds its own.

## Examples

```csharp
// A command handler following the checklist. Acme stands for {{solution.root_namespace}}.
public sealed record SubmitOrderCommand(int OrderId) : ICommand<OrderDto>;

public sealed class SubmitOrderCommandHandler(
    IRepository<Order> orderRepository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : ICommandHandler<SubmitOrderCommand, OrderDto>
{
    public async ValueTask<ValueResult<OrderDto>> Handle(SubmitOrderCommand command, CancellationToken ct = default)
    {
        var order = await orderRepository.GetAsync(command.OrderId, ct).ConfigureAwait(false);
        if (order is null)
        {
            return ValueResult<OrderDto>.Failure(Error.NotFound($"Order '{command.OrderId}' was not found."));
        }

        try
        {
            order.Submit(timeProvider.GetUtcNow().UtcDateTime);   // use the project's business-now call
        }
        catch (InvalidOperationException ex)
        {
            return ValueResult<OrderDto>.Failure(Error.Validation(ex.Message));
        }

        await unitOfWork.SaveChangesAsync(ct).ConfigureAwait(false);
        return ValueResult<OrderDto>.Success(order.MapToDto());
    }
}
```

The interface names (`ICommand<T>`, `ICommandHandler<,>`, `ValueResult<T>`) are the shape of the active CQRS module; substitute the module's own names.

## Trade-offs and Decisions

- **One checklist, many architecture pages.** This file stays short because it is loaded on almost every task; the rationale lives in [[persistence]], [[mapping]], [[external-integrations]], [[layer-boundaries]] and [[domain-conventions]].
- **Time is injected, never read.** The cost is one constructor parameter; the benefit is deterministic tests and no "off by one hour" bugs when the host zone differs from the business zone.
- **Write-boundary validation, not schema constraints.** Legacy data that predates a standard stays readable and re-savable; only new input is held to the canon.

## Related Files

- [[code-style]]
- [[domain-conventions]]
- [[layer-boundaries]]
- [[persistence]]
- [[mapping]]
- [[external-integrations]]
- [[unit-tests]]
- [[standards-compliance]]
- [[gotchas]]
