---
title: "Invariant: Owner-Only Writes"
category: "invariants/owner-only-writes"
tags: [invariant, authorization, ownership, privacy, gdpr]
summary: "Only the owner may create, change or delete their data; shop profiles and product offers are public to read, while customer personal data and orders are visible only to that customer and the shop the order was placed with."
---

# Invariant: Owner-Only Writes

## Purpose

> **Rule:** Only the owner may create, change or delete their data; shop profiles and product offers are public to read, while customer personal data and orders are visible only to that customer and the shop the order was placed with.

{{project.name}} is a marketplace: many butcher shops and many customers share one database. If a write skips the ownership check, one shop can change another shop's prices or stock, or one customer can edit someone else's address or order. If a read skips the visibility check, customer names, addresses, phone numbers and order history leak, which is a personal-data breach under GDPR. Both are hard to detect after the fact and damage trust in the platform immediately.

## Core Concepts

| Term | Meaning | Where |
|---|---|---|
| **Owner** | The authenticated user an aggregate belongs to: a shop account for shop data, a customer account for customer data | Domain entities expose an owner id |
| **Public data** | Shop profile (name, address, opening hours, description) and product offers (products, prices, availability, photos) | Readable without authentication |
| **Private data** | Customer profile (name, email, phone, delivery addresses) and orders | Readable by the customer, and for orders also by the shop the order was placed with |
| **Current user** | The identity resolved from the request, never from the request body | Application layer abstraction over the auth context |

## How It Works

### The rule in full

1. **Writes.** Every create, update or delete command checks that the current user owns the target aggregate (or, for a create, sets the owner to the current user). The owner id is never taken from the request payload.
2. **Public reads.** Queries for shop profiles and product offers need no authentication and return only public fields.
3. **Private reads.** Queries for customer profiles return data only to that customer. Queries for orders return an order only to its customer and to the shop it was placed with.
4. **Shop access to customers.** A shop sees the customer data it needs to fulfil an order (name, delivery address, phone) only through that order, never through a customer list or search.
5. **Denied means not found.** A request for a private resource the user may not see returns the same result as a missing resource, so ids cannot be probed.

### Why

The product is a shared online sales platform for independent butcher shops. Shops compete with each other, so they must not be able to touch each other's offers, and customers hand over personal data that the platform must protect under GDPR.

### Where it applies

| Area | Applies | Note |
|---|---|---|
| Domain entities with an owner | yes | Ownership is part of the aggregate, not a UI concern |
| Application command handlers | yes | Ownership check before any state change |
| Application query handlers | yes | Visibility filter is part of the database query, not filtered in memory |
| API endpoints | yes | Authorization policies; anonymous only on public reads |
| UI | no | The UI may hide buttons, but the server is the only enforcement point |

### How it is enforced

| Mechanism | What it catches | Where |
|---|---|---|
| Handler unit tests | Each command and private query has a scenario for a non-owner caller | Unit test project |
| Integration tests | Endpoint returns not found for another user's private resource | Integration test project |
| Code review | Owner id read from payload, missing visibility filter | [[security-auth]], [[code-review]] |

Nothing enforces this automatically yet. An architecture test that requires every command handler to resolve the current user belongs on the roadmap.

### Common violations

| Symptom | Cause | Fix |
|---|---|---|
| A shop can edit another shop's product | Handler loads the product by id without comparing its owner to the current user | Load by id **and** owner id in one query |
| Owner can be spoofed | Owner id bound from the request body | Take it from the current user only |
| Customer list visible to shops | Query exposes customers directly | Expose customer fields only as part of an order projection |
| Private data filtered after loading | Query materialised, then filtered in memory | Put the filter in the LINQ query (client evaluation is forbidden anyway) |

## Examples

```csharp
// Correct: ownership is part of the query
var product = await products.FirstOrDefaultAsync(
    p => p.Id == command.ProductId && p.ShopId == currentUser.ShopId, ct);
if (product is null) { return Result.NotFound(); }
```

```csharp
// Wrong: loads any shop's product and trusts the caller
var product = await products.GetByIdAsync(command.ProductId, ct);
product.ChangePrice(command.NewPrice);
```

## Trade-offs and Decisions

A row-level security policy in PostgreSQL was considered as a second line of defence. It is postponed until the data model settles; until then the Application layer is the enforcement point. Only {{project.owners.architect}} may change this invariant, and a change updates `project.yaml`, this file and the enforcing tests in one PR.

## Related Files

- [[conventions]]
- [[gotchas]]
- [[security-auth]]
