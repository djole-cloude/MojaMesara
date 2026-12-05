---
title: "What is MojaMesara"
category: "overview/business-domain"
tags: [overview, business, domain, marketplace]
summary: "MojaMesara is an online marketplace where butcher shops publish their fresh meat and processed meat products and customers order from them; its central concepts are Shop, Product, Customer and Order."
---

# What is MojaMesara

## Purpose

{{project.name}}: {{project.summary}} Several independent butcher shops share one platform. Each shop keeps its own profile and product offer; customers browse every shop's offer and place orders with one shop at a time. There is no legacy system to stay compatible with.

The product is pre-production: `project.in_production_since` is not set, so schema and data changes do not yet reach real users. Users: {{project.users}}.

## Core Concepts

The domain model is still being designed. The table names the concepts the product is built around; exact type names follow once they exist in `{{solution.projects.domain}}`.

| Term | Meaning | Aggregate root |
|---|---|---|
| **Shop** | A butcher shop on the platform: name, address, opening hours, description. Owned by a shop account | yes |
| **Product** | An item a shop sells: fresh meat or a processed meat product, with price, unit and availability. Belongs to one shop | yes |
| **Customer** | A person who orders: name, contact details, delivery addresses. Owned by the customer account | yes |
| **Order** | A customer's purchase from one shop, with one or more order lines | yes |
| **Order line** | One product with quantity and price at the moment of ordering | no (part of Order) |

A Shop has many Products. A Customer places Orders; each Order is placed with exactly one Shop and holds one or more Order lines that refer to that Shop's Products.

## How It Works

```
Shop publishes products ─▶ Customer browses shops and products ─▶ Customer places an order with one shop
                                                                              │
                                                                              ▼
                                                     Shop sees the order and the customer data it needs
                                                                              │
                                                                              ▼
                                                                     Shop fulfils the order
```

Who may read and change which data is fixed by the invariant [[owner-only-writes]]: shops and products are public to read, customer data and orders are private to the customer and the shop the order was placed with, and only the owner changes anything.

### Users

- **Shop owner or staff**: maintains the shop profile and products, handles incoming orders. Mostly desktop or tablet.
- **Customer**: browses shops and products, places and follows orders. Mostly phone.
- **Anonymous visitor**: browses shops and products without an account.

### Scale and context

Pre-production; no load figures yet. Language and market: Serbia. The UI targets phone first, which makes the responsive rules of the UI module apply from the first screen.

## Trade-offs and Decisions

- **One marketplace, many shops.** All shops share one database; isolation between shops is an Application-layer rule ([[owner-only-writes]]), not a separate database per shop.
- **An order belongs to exactly one shop.** A basket with products from several shops becomes several orders. This keeps fulfilment and visibility per shop simple.
- **Customer personal data is private by design.** Shops reach customer details only through their own orders, which keeps the GDPR surface small.

## Related Files

- [[terms]]
- [[system-architecture]]
- [[solution-structure]]
- [[tech-stack]]
- [[owner-only-writes]]
- [[core-principles]]
