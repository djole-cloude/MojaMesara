---
title: "Mapping — Extension Methods and Mapper Adapters"
category: "architecture/mapping"
tags: [architecture, mapping, dto, extension-methods, adapters]
summary: "How DTOs and entities are mapped: hand-written extension methods (entity.MapToDto(), dto.MapToEntity()) by default, an injectable mapper-adapter interface only where generic handlers or substitutes need it, and where mapping may and may not happen."
---

# Mapping — Extension Methods and Mapper Adapters

## Purpose

DTOs and entities are mapped by hand. The cost is a few lines of repetitive code; the benefit is compile-time safety, no reflection, no surprise mappings and mapping bugs that surface in code review instead of in production. This file applies when `{{stack.mapping}}` is `hand-written`; the module [[hand-written]] adds the stack-specific shapes. Another mapping choice brings its own module, but the "where mapping may happen" rules below still apply.

`Acme` in code blocks stands for `{{solution.root_namespace}}`.

## Core Concepts

- **DTOs live in the shared contracts project** (see the overlay `solution-structure.md` for its name and folders). They are **anemic**: no behaviour, no validation attributes that belong on the entity.
- **Mappers live in `{{solution.paths.mappers}}`**, one static class per aggregate or DTO family: `{Name}Mapper.cs`.
- **Two canonical methods:** `entity.MapToDto()` and `dto.MapToEntity()`. Add overloads for partial mapping where needed (`MapToSummaryDto()`, `ApplyTo(entity)`).
- **Mappers are `internal static`** to the Application project. The client tier never maps entities, because it never sees them.

## How It Works

```csharp
// File: Acme.Application/Mappers/CustomerMapper.cs
internal static class CustomerMapper
{
    internal static CustomerDto MapToDto(this Customer entity) =>
        new()
        {
            CustomerId = entity.CustomerId,
            Name       = entity.Name,
            Email      = entity.Email,
            CountryCode = entity.CountryCode,
        };

    internal static Customer MapToEntity(this CustomerDto dto) =>
        Customer.Rehydrate(b => b
            .WithId(dto.CustomerId)
            .WithName(dto.Name)
            .WithEmail(dto.Email)
            .WithCountryCode(dto.CountryCode));
}
```

When the domain uses factories and a rehydration seam (see [[domain-conventions]]), `MapToEntity` restores state through that seam. It never creates a *new* aggregate; creation goes through the aggregate's factory in the handler.

### Where mapping may happen

| Allowed | Forbidden |
|---|---|
| Inside Application handlers | Inside API route handlers |
| Inline in a repository projection (`o => o.MapToDto()`), when the mapper body is translatable | Inside UI components or page code-behind |
| Inside mapper adapters (below) | Inside DTOs (they are anemic) |
| | Inside domain entities |

**Projection rule.** A mapper used inside a repository projection must be an expression the ORM can translate: only member access, constructors and object initializers over mapped columns. A mapper that calls a method, formats a string or reads a service turns the projection into client evaluation, which `{{conventions.ef_client_evaluation}}` governs ([[persistence]]). Write a separate projection-safe mapper if needed.

## Examples

Projection straight out of a read:

```csharp
var dto = await customerRepository.SingleOrDefaultAsync(
    c => c.CustomerId == query.CustomerId,
    c => c.MapToDto(),
    ct).ConfigureAwait(false);
```

Round trip in a save command:

```csharp
var saved = customerRepository.Save(command.Dto.MapToEntity());
await unitOfWork.SaveChangesAsync(ct).ConfigureAwait(false);
return ValueResult<CustomerDto>.Success(saved.MapToDto());
```

The result type in the last line is the project's `{{stack.type_names.result_type}}`; the active CQRS module shows its exact factory methods.

## Adapter Pattern — injectable mapper interface

### Interface

```csharp
// Acme.Application/IEntityMapper.cs
public interface IEntityMapper<TDto, TEntity>
    where TDto    : class
    where TEntity : class
{
    TEntity ToEntity(TDto dto);
    TDto    ToDto(TEntity entity);
}
```

### Purpose

The interface exists **only** to make a mapper injectable. Generic handlers (`GetAllQueryHandler<TDto, TEntity>`, `SaveCommandHandler<TDto, TEntity>`) receive an `IEntityMapper<TDto, TEntity>` so one handler body serves every registered entity type, and a test can substitute the mapper.

### Shape of a concrete adapter

Every adapter wraps the extension methods and nothing else:

```csharp
// Acme.Application/Mappers/Adapters/CustomerMapperAdapter.cs
public sealed class CustomerMapperAdapter : IEntityMapper<CustomerDto, Customer>
{
    public Customer    ToEntity(CustomerDto dto) => dto.MapToEntity();
    public CustomerDto ToDto(Customer entity)    => entity.MapToDto();
}
```

If a direction is not supported (an entity that cannot be rebuilt from its DTO), throw `NotSupportedException` with a clear message:

```csharp
public Product ToEntity(ProductDto dto) =>
    throw new NotSupportedException("Product cannot be rebuilt from its DTO; use the catalogue import.");
```

### Registration

Adapters are stateless and registered as singletons, explicitly, in one place: a mappers partial of the Application service-collection extensions (the same pattern as `{{solution.paths.handler_registration}}`):

```csharp
services.AddSingleton<IEntityMapper<CustomerDto, Customer>, CustomerMapperAdapter>();
services.AddSingleton<IEntityMapper<ProductDto,  Product>,  ProductMapperAdapter>();
// one line per entity
```

### When to add an adapter

| Situation | Use |
|---|---|
| A single-use handler maps one entity | Extension method only, no adapter |
| A generic handler (`GetAllQueryHandler<TDto, TEntity>`, `SaveCommandHandler<TDto, TEntity>`) | Adapter required, registered explicitly |
| A unit test must substitute the mapper | Adapter required |

**Do not replace existing extension-method calls with adapter calls.** Adapters are an additive wrapper. The extension methods remain the single source of truth for mapping logic.

## Trade-offs and Decisions

- **No mapping library by default.** Mapping bugs surface at compile time and in review, not at runtime. A project that adopts one sets `stack.mapping` and loads its module.
- **Extension methods, not constructors.** An extension method can be used inside an `IQueryable` projection (`c => c.MapToDto()`); a constructor taking the entity would force materialisation first.
- **Adapters are opt-in.** Wrapping every mapper "for consistency" adds a DI registration and an indirection per entity with no benefit outside generic handlers and tests.

## Related Files

- [[persistence]]
- [[layer-boundaries]]
- [[domain-conventions]]
- [[hand-written]]
- [[conventions]]
