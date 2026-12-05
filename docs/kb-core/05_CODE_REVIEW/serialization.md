---
title: "Serialization"
category: "code-review"
tags: [code-review, serialization, system-text-json, wire-compatibility, source-generators]
summary: "System.Text.Json source-generator pattern, wire-compatibility rules and serialization pitfalls for API, HTTP-client and message payloads."
---

# Serialization

> **Project context.** Rules here are generic. Active stack modules (`project.yaml → stack`), project invariants and `overrides:` take precedence.

## Purpose

Review guide for anything that turns objects into bytes and back: API request/response bodies, typed HTTP-client payloads and message-bus payloads. The default wire format is JSON via `System.Text.Json` (STJ). Client wiring lives in the active HTTP-client module ([[refit]] when `{{stack.http_client}}` is `refit`); message payload rules in [[rabbitmq]] when `{{stack.messaging}}` is set.

In code blocks, `Acme` stands for `{{solution.root_namespace}}`.

## How It Works

### Format Decision

| Use case | Format | Why |
|---|---|---|
| REST endpoints (`{{solution.projects.api}}`) | `System.Text.Json` with source gen | Standard, AOT-compatible, fast |
| Typed HTTP clients (`{{solution.projects.infrastructure_http_clients}}`) | `System.Text.Json` with source gen | Consistent with API layer |
| Message-bus payloads (when `{{stack.messaging}}` is set) | `System.Text.Json` | Simple, human-readable for debugging |
| Configuration / local storage | JSON | Human-readable |

**Formats to avoid:**

| Format | Reason |
|---|---|
| `BinaryFormatter` | Security vulnerability; deprecated; never use |
| Newtonsoft.Json (in a new STJ codebase) | Two serializers with different defaults drift apart; don't add it unless an override says so |
| `$type` embedded polymorphism | Type name coupling — breaks on class rename |
| `TypeNameHandling.All` | Security risk + rename fragility |

---

### System.Text.Json Source Generators (Required Pattern)

Use source generators for AOT compatibility, trim safety, and runtime performance. Reflection-based STJ is the fallback only when a type cannot be declared upfront.

#### Define a JsonSerializerContext

```csharp
// Acme.Api or Acme.Infrastructure.HttpClients
[JsonSerializable(typeof(CustomerDto))]
[JsonSerializable(typeof(List<CustomerDto>))]
[JsonSerializable(typeof(OrderDetailDto))]
[JsonSerializable(typeof(ProblemDetails))]
[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
public partial class AcmeJsonContext : JsonSerializerContext { }
```

#### Wire up in Minimal API

```csharp
// Acme.Api/Program.cs
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.TypeInfoResolverChain.Insert(0, AcmeJsonContext.Default);
});
```

#### Use in Refit clients

```csharp
// Acme.Infrastructure.HttpClients — configure RefitSettings (see [[refit]])
var settings = new RefitSettings
{
    ContentSerializer = new SystemTextJsonContentSerializer(
        new JsonSerializerOptions
        {
            TypeInfoResolverChain = { AcmeJsonContext.Default }
        })
};
```

#### Direct serialization (when needed)

```csharp
// ✅ Source-gen path
var json = JsonSerializer.Serialize(dto, AcmeJsonContext.Default.CustomerDto);
var dto = JsonSerializer.Deserialize(json, AcmeJsonContext.Default.CustomerDto);

// ❌ Reflection path — avoid
var json = JsonSerializer.Serialize(dto);  // uses reflection, not AOT-safe
```

---

### Wire Compatibility Rules

These rules apply whenever a JSON format crosses a process boundary (API responses consumed by UI, message-bus payloads, HTTP-client contracts).

#### 1. Unknown fields must be ignored (Tolerant Reader)

```csharp
// Configure globally in JsonSerializerOptions
var options = new JsonSerializerOptions
{
    UnmappedMemberHandling = JsonUnmappedMemberHandling.Skip   // .NET 8+
};
```

Reason: when the API adds a new field, clients already deployed (a cached WASM bundle, a mobile app) must not fail to deserialize.

#### 2. Deploy deserializer before serializer

When introducing a new field to an API response:
1. **Deploy API** with the new field (old clients ignore it — Tolerant Reader above).
2. **Deploy the client(s)** that read the new field.

Never deploy the reverse: a client that requires a field that the API doesn't yet emit.

#### 3. Never embed type names in wire format

```csharp
// ❌ BAD: class rename breaks all deserialization of stored/in-flight JSON
{
    "$type": "Acme.Models.CustomerDto, Acme.Models",
    "customerId": 42
}

// ✅ GOOD: explicit discriminator field (if polymorphism is needed)
[JsonDerivedType(typeof(CompanyCustomerDto), "company")]
[JsonDerivedType(typeof(PrivateCustomerDto), "private")]
public abstract record CustomerDto(int CustomerId, string Name);
```

#### 4. Adding vs removing fields

| Change | Safe? | Notes |
|---|---|---|
| Add optional field (nullable or with default) | ✅ Yes | Old deserializers skip unknown fields |
| Add required field | ⚠️ No | Old deserializers produce null/default — validate on receipt |
| Remove a field | ⚠️ Phased | Remove serializer first, remove deserializer after all consumers updated |
| Rename a field | ❌ No | Breaking — use `[JsonPropertyName("old_name")]` alias or version the endpoint |

---

### Polymorphism (.NET 7+)

For DTOs that need a type discriminator (e.g., different payment types returned from a single endpoint):

```csharp
[JsonDerivedType(typeof(CardPaymentDto), "card")]
[JsonDerivedType(typeof(BankTransferPaymentDto), "bank-transfer")]
public abstract record PaymentDto(int PaymentId, string Description);

public sealed record CardPaymentDto(int PaymentId, string Description, string CardLast4)
    : PaymentDto(PaymentId, Description);

public sealed record BankTransferPaymentDto(int PaymentId, string Description, string Iban)
    : PaymentDto(PaymentId, Description);
// Serializes as: { "$type": "card", "paymentId": 1, ... }
```

Always use the string discriminator form (not type index) — readable, stable across refactors.

---

### Common Pitfalls

| Pitfall | Fix |
|---|---|
| `record` with `init`-only properties — STJ can't deserialize without parameterless constructor | Add `[JsonConstructor]` on the primary constructor |
| Private setters not deserialized | Add `[JsonInclude]` or use `init` instead |
| Date/time values lose or misstate their offset | Use `DateTimeOffset` (STJ writes ISO 8601 with offset); be explicit about local vs UTC per the project's time invariant |
| Enum serialized as integer | `[JsonConverter(typeof(JsonStringEnumConverter))]` on the enum or globally |
| `decimal` precision lost | Serialize as string for money fields: `[JsonConverter(typeof(DecimalAsStringConverter))]` |

## Related Files

- [[api-design]] — request/response shapes and versioning
- [[source-generators]] — how the STJ generator fits with other generators
- [[performance]] — allocation and throughput concerns
- [[security-auth]] — why type-name handling is a deserialization risk
- [[external-integrations]] — vendor payloads and tolerant readers
- [[refit]], [[rabbitmq]] — stack-specific serializer wiring
