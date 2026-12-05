---
title: "Glossary"
category: "glossary"
tags: [glossary, terms, definitions, domain]
summary: "One-line definitions of MojaMesara's domain terms and the Serbian words that appear in the UI, answering 'what does X mean in this product?'."
---

# Glossary

## Purpose

Definitions for terms that appear repeatedly in code, issues and conversations. Optimised for "what does X mean in {{project.name}}?", not for general software vocabulary. Stack terms (the CQRS library's types, the HTTP-client library, the result type) are defined in the `## Glossary` section of their module; general .NET concepts are not defined at all.

## Core Concepts

### Domain terms

| Term | Meaning |
|---|---|
| **Basket** | `BasketState` in the UI: the customer's not yet sent products, one basket per shop, kept in browser memory; becomes one order |
| **Customer** | A user with the self-service role `Customer`; orders from shops. No customer aggregate exists; a shop sees only the email, through an order |
| **Daily opening hours** | `DailyOpeningHours`: a shop's opening and closing wall-clock time on one weekday, or closed. Child of `Shop` |
| **Availability** | `Product.IsAvailable`: whether the shop has the product right now. An unavailable product stays listed, shown as "Trenutno nema" |
| **Category** | `ProductCategory`: the kind of meat (Beef, Pork, Chicken, Lamb, CuredMeat, Other); "Junetina" … "Ostalo" in the UI |
| **My products** | The signed-in shop owner's own products, addressed as `/v1/shops/mine/products`; products of another shop answer NotFound |
| **My shop** | The signed-in shop owner's own shop, addressed as `/v1/shops/mine`; never by id on the write path |
| **Normalized city** | `Shop.NormalizedCity`: the trimmed, upper-cased city used by the city filter |
| **Order** | Aggregate root `Order`: one customer's order with one shop, picked up in the shop (see [[orders]]) |
| **Order line** | `OrderLine`: one product on an order with name, unit and unit price copied at order time, quantity and rounded line total |
| **Order status** | `OrderStatus`: Placed, Ready, PickedUp, Cancelled; "Primljena", "Spremna", "Preuzeta", "Otkazana" in the UI |
| **Owner** | The authenticated user an aggregate belongs to; for a shop, `Shop.OwnerUserId`; for a product, the owner of its shop (see [[owner-only-writes]]) |
| **Price** | `Product.Price`: Serbian dinars (RSD) per unit, greater than zero, at most two decimals, never rounded silently |
| **Pickup slot** | `Order.PickupAt`: the UTC instant the customer comes to the shop; at least 2 hours ahead, within the next 7 Belgrade days and that day's opening hours |
| **Product** | Aggregate root `Product`: one item a shop sells, belonging to exactly one shop (see [[product-catalog]]) |
| **Shop** | Aggregate root `Shop`: one butcher shop's public profile. One per shop-owner account in v1 |
| **Shop owner** | A user with the self-service role `ShopOwner`; may create and change exactly one shop |
| **Shop profile** | The public data of a shop: name, address, phone, description, opening hours (see [[shop-profile]]) |
| **Unit** | `ProductUnit`: what a price is for (Kilogram, Piece, HundredGrams); "kg", "komad", "100 g" in the UI |

### UI vocabulary (Serbian, Latin script)

The UI speaks Serbian; code, comments and the knowledge base stay English.

| UI word | Meaning |
|---|---|
| **Mesara / Mesare** | Butcher shop / shops (the shop list page) |
| **Moja mesara** | My shop (the owner's page) |
| **Radno vreme** | Opening hours |
| **Zatvoreno** | Closed (a day without hours) |
| **Grad** | City |
| **Sačuvaj** | Save |
| **Ponuda** | The shop's products (section on the shop page) |
| **Moji proizvodi** | My products (the owner's product page; the header link reads "Ponuda") |
| **Korpa** | Basket (header link with the line count) |
| **Dodaj u korpu** | Add to basket (button on a product card) |
| **Poruči** | Place the order |
| **Moje porudžbine** | My orders (the customer's page) |
| **Porudžbine** | Orders (the shop owner's page) |
| **Preuzimanje** | Pickup |
| **Primljena, Spremna, Preuzeta, Otkazana** | Placed, ready, picked up, cancelled (the order statuses) |
| **Trenutno nema** | Currently unavailable (badge on an unavailable product) |
| **Na stanju** | In stock (the availability switch) |
| **Junetina, Svinjetina, Piletina, Jagnjetina, Suhomesnato, Ostalo** | Beef, pork, chicken, lamb, cured meat, other (the categories) |

## Related Files

- [[what-is]]
- [[domain-conventions]]
- [[shop-profile]]
- [[product-catalog]]
- [[orders]]
