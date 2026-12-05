---
title: "Mapping module — hand-written mappers"
category: "modules/mapping"
tags: [module, mapping, dto, extension-methods, no-automapper]
summary: "Rules for projects with stack.mapping = hand-written: MapToDto/MapToEntity extension methods in the mappers folder, usable inside repository projections, mapping only in Application handlers and projections, and IEntityMapper adapters only for generic handlers or substitution."
---

# Mapping module — hand-written mappers

> **Project context.** Rules here are generic. Active stack modules (`project.yaml → stack`), project invariants and `overrides:` take precedence.

## Purpose

**Activation:** this module is active when `project.yaml → stack.mapping` is `hand-written`. Its *Hard rules* bind every conversion between entities and DTOs.

Entities and DTOs are mapped by hand with extension methods. The cost is a few repetitive lines; the benefit is compile-time safety, no reflection, no surprise mappings and mapping bugs caught in review. Why DTOs and entities are separate at all is core: [[mapping]].

In code blocks, `Acme` stands for `{{solution.root_namespace}}`. The domain (`Customer`, `Order`) is a neutral example.

## Hard rules

1. **No mapping library** (AutoMapper, Mapster, …) unless the architect changes `stack.mapping`. Anything in `{{stack.forbidden_packages}}` stays out.
2. **Mappers are static extension classes** in `{{solution.paths.mappers}}`, one per aggregate or DTO family: `{Name}Mapper.cs`.
3. **The canonical methods are `entity.MapToDto()` and `dto.MapToEntity()`.** Add named overloads for partial mapping (`MapToSummaryDto()`), never optional "mode" flags.
4. **Mapping happens only** inside Application handlers and inside repository projections (`o => o.MapToDto()`).
5. **Mapping never happens** in API route handlers, Razor components or code-behind, DTOs themselves, or domain entities.
6. **Mappers used in projections stay translatable:** plain member assignments and simple expressions only, no method calls EF cannot translate, no loops, no I/O. A mapper that needs more is used after materialisation, never inside a query.
7. **DTOs are anemic:** no behaviour and no validation that belongs on the entity.
8. **Adapters are additive.** An `IEntityMapper<TDto, TEntity>` adapter only delegates to the extension methods, which remain the source of truth. Do not replace existing extension calls with adapter calls.
9. **Every new property is mapped in both directions in the same change,** or the omission is deliberate and commented (`// Id is assigned by the database`).

## Shapes

### Extension mapper

```csharp
// {{solution.paths.mappers}}CustomerMapper.cs
internal static class CustomerMapper
{
    internal static CustomerDto MapToDto(this Customer entity) =>
        new()
        {
            CustomerId = entity.CustomerId,
            Name       = entity.Name,
            Email      = entity.Email,
            SiteId     = entity.SiteId,
        };

    internal static Customer MapToEntity(this CustomerDto dto) =>
        new()
        {
            CustomerId = dto.CustomerId,
            Name       = dto.Name,
            Email      = dto.Email,
            SiteId     = dto.SiteId,
        };
}
```

### In a projection and a save

```csharp
var dto = await customerRepository.SingleOrDefaultAsync(
    c => c.CustomerId == query.CustomerId,
    c => c.MapToDto(),                       // translated to a SQL SELECT of these columns
    cancellationToken).ConfigureAwait(false);

var saved = customerRepository.Save(command.Customer.MapToEntity());
await unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
return ValueResult<CustomerDto>.Success(saved.MapToDto());
```

### Adapter for generic handlers or substitution

```csharp
public interface IEntityMapper<TDto, TEntity>
    where TDto : class
    where TEntity : class
{
    TEntity ToEntity(TDto dto);
    TDto ToDto(TEntity entity);
}

public sealed class CustomerMapperAdapter : IEntityMapper<CustomerDto, Customer>
{
    public Customer ToEntity(CustomerDto dto) => dto.MapToEntity();
    public CustomerDto ToDto(Customer entity) => entity.MapToDto();
}

// A direction that is not supported says so
public Site ToEntity(SiteDto dto) => throw new NotSupportedException("Site cannot be built from its DTO.");
```

Register adapters as singletons in one place (a `.Mappers.cs` partial of the service registration, next to `{{solution.paths.handler_registration}}`).

| Situation | Use |
|---|---|
| A single-purpose handler maps its own types | Extension method only |
| A generic handler (`GetAllQueryHandler<TDto, TEntity>`, `SaveCommandHandler<TDto, TEntity>`) | Adapter, registered |
| A test needs to substitute the mapper | Adapter |

## Gotchas

| Symptom | Cause | Rule |
|---|---|---|
| `could not be translated` from a query that uses a mapper | The mapper calls a method EF cannot translate, or builds a collection | Keep projection mappers to member assignments; map the rest after materialisation |
| A new field is always empty in the UI | The property was added to the entity and DTO but not to one of the mappers | Map both directions in the same change; a round-trip unit test catches it |
| An update wipes a column | `MapToEntity()` created a fresh entity without a property the DTO does not carry, and the save marked every column modified | Map onto the tracked entity (`dto.ApplyTo(entity)`) when the DTO is partial |
| The same conversion exists in three places | Mapping drifted into a route handler or component | Move it into the mapper; review rule 5 |
| An adapter returns something different from the extension method | Logic was added to the adapter | Adapters only delegate |

## Glossary

| Term | Meaning |
|---|---|
| **DTO** | Data-transfer object shared with the API and UI; anemic. |
| **Mapper** | Static extension class with `MapToDto` / `MapToEntity`. |
| **Projection mapping** | A mapper used inside a LINQ `Select` so only needed columns are read. |
| **`IEntityMapper<TDto, TEntity>`** | Injectable adapter wrapping the extension methods. |

## Review checklist

- [ ] No mapping library added.
- [ ] Mapper in the mappers folder; `MapToDto` / `MapToEntity` naming.
- [ ] No mapping in endpoints, components, DTOs or entities.
- [ ] Projection mappers translatable.
- [ ] New properties mapped both ways or the omission commented.
- [ ] Adapters only delegate and are registered once.

## Trade-offs and Decisions

- **Extension methods over constructors:** a constructor cannot be translated inside `IQueryable`, so it would force materialisation.
- **Hand-written over a library:** a missing mapping is a compile error or a visible line in review, not a runtime surprise.

## Related Files

- [[mapping]] — why entities and DTOs are separate.
- [[foreach-conduit]] — the handlers that map.
- [[efcore]] — projections and translation rules.
- [[layer-boundaries]] — where mapping may live.
