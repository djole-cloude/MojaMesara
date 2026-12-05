---
title: "Orders"
category: "features/orders"
tags: [feature, order, basket, checkout, pickup, business-time, ownership, money]
summary: "A customer orders ahead from one shop and picks up in the shop: a client-side basket per shop becomes one order, lines copy name, unit and price from the database, the pickup slot is checked against the shop's Belgrade opening hours, and an order is visible only to its customer and its shop."
---

# Orders

## Purpose

The third marketplace feature of {{project.name}} (see [[what-is]]), built on [[shop-profile]] and [[product-catalog]]. A customer puts products of a shop in a basket, picks a pickup slot within the next seven days and the shop's opening hours, and sends the order; the shop prepares it and marks it ready and picked up. Payment happens in the shop; there is no delivery and no online payment.

## Core Concepts

| Concept | Reality in code |
|---|---|
| **Order** (aggregate root) | `Order` in `{{solution.projects.domain}}/Aggregates/Orders/`; typed id `OrderId` (Guid v7); created only by `Order.Place` |
| **Order line** | `OrderLine`, owned collection in table `OrderLines`, key (`OrderId`, `LineNumber`); copies `ProductName`, `Unit`, `UnitPrice` at order time and keeps `ProductId` as a plain column |
| **Customer** | `Order.CustomerUserId`, the Identity user id from `ICurrentUser`; never from the request |
| **Shop name** | `Order.ShopName`, copied at order time so the customer's list needs no join |
| **Status** | `OrderStatus` Placed, Ready, PickedUp, Cancelled; twice (Domain and `{{solution.projects.contracts}}/Orders/`) with the same numbers, names on the wire |
| **Pickup slot** | `Order.PickupAt`, a UTC instant; rule in `PickupSlotRule` |
| **Business zone** | `BusinessTimeZone` in Domain `Common/` (server) and `OrderText.Belgrade` in the UI: `TimeZoneInfo` "Europe/Belgrade" |
| **Customer email for the shop** | `IShopOrderCustomerReader` (Application port) and `ShopOrderCustomerReader` in `{{solution.projects.infrastructure_persistence}}/Queries/Orders/`: order joined to its customer's account, filtered by order and shop |
| **Basket** | `BasketState` in `{{solution.projects.ui}}/Features/Orders/`: scoped service, one `ShopBasket` per shop, browser memory only |
| **What the caller may do next** | `OrderDto.CanCancel` and `ShopOrderDto.NextStatuses`, filled by the server from `Order.CustomerMayCancel` and `Order.NextStatusesForShop`; the UI never decides |

Negative facts: there is no order repository class, no `MapToEntity()` for orders, no customer profile (the email is the only customer data), no delivery, no payment, no order editing after placing, no paging on either list, no concurrency token, no notification to the shop or the customer, and no foreign key from order lines to products.

## How It Works

### Where the code lives

| Layer | Location |
|---|---|
| Domain | `{{solution.projects.domain}}/Aggregates/Orders/` (`Order`, `OrderLine`, `OrderLineDraft`, `OrderId`, `OrderStatus`, `PickupSlotRule`), `Common/BusinessTimeZone.cs` |
| Application | `{{solution.projects.application}}/Orders/Commands/` and `Orders/Queries/`, mapper `Mappers/OrderMapper.cs`, port `Abstractions/IShopOrderCustomerReader.cs`; shop lookup reuses `Products/OwnerShopLookup` |
| Handler registration | `ServiceCollectionExtensions.Orders.cs` under `{{solution.projects.application}}/Extensions/` |
| Persistence | `Configurations/OrderConfiguration.cs`, `Queries/Orders/ShopOrderCustomerReader.cs`; migration `AddOrders` |
| API | `Endpoints/Orders/OrdersEndpoints.cs` and seven route handlers in `Endpoints/Orders/Handlers/` |
| HTTP client | `IOrdersApiClient` under `ApiClients/Orders/`; every order type is in `ApiJsonContext` |
| UI | `{{solution.projects.ui}}/Features/Orders/` (pages `Basket`, `Checkout`, `MyOrders`, `MyOrderDetail`, `ShopOrders`, `ShopOrderDetail`; components `QuantityStepper`, `OrderSummary`; `BasketState`, `PickupPlanner`, `OrderText`, `CheckoutForm`); basket controls in `ShopProducts`; header links in `MainLayout` |
| Tests | Unit `Domain/Orders/` and `Orders/`; integration `Orders/` and `EndpointProtectionTests`; Blazor `Features/Orders/`, `ApiClients/OrdersApiClientWireTests`, additions in `MainLayoutTests` |

### Routes and pages

| Verb | Route | Access | Purpose |
|---|---|---|---|
| POST | `/v1/orders/mine` | Customer | Place an order with one shop (body `PlaceOrderRequest`: shop id, product ids and quantities, UTC pickup, note) |
| GET | `/v1/orders/mine` | Customer | The caller's orders, newest pickup first |
| GET | `/v1/orders/mine/{orderId:guid}` | Customer | One of the caller's orders |
| POST | `/v1/orders/mine/{orderId:guid}/cancel` | Customer | Cancel while Placed; 409 afterwards |
| GET | `/v1/shops/mine/orders?status=` | ShopOwner | The orders of the caller's shop, newest pickup first, optional status by name |
| GET | `/v1/shops/mine/orders/{orderId:guid}` | ShopOwner | One order of the caller's shop with the customer's email |
| PUT | `/v1/shops/mine/orders/{orderId:guid}/status` | ShopOwner | Move to the next status (body `ChangeOrderStatusRequest`); 409 for a step the flow does not allow |

| Page route | Page | Purpose |
|---|---|---|
| `basket` | `Basket` | Customer: one card per shop basket, continue to that shop's checkout or empty it |
| `checkout/{ShopId:guid}` | `Checkout` | Customer: lines with steppers, total, pickup day and time selects, note, "Poruči" |
| `my-orders` | `MyOrders` | Customer: list with status badges |
| `my-orders/{OrderId:guid}` | `MyOrderDetail` | Customer: summary, cancel while Placed; `?placed=true` is the success page after checkout |
| `my-shop/orders` | `ShopOrders` | ShopOwner: status filter chips, list; 404 shows "Prvo otvori svoju mesaru" |
| `my-shop/orders/{OrderId:guid}` | `ShopOrderDetail` | ShopOwner: lines, customer email (mailto), note, one button per allowed next status |

Header: "Moje porudžbine" and "Korpa" with a line-count badge for customers; "Porudžbine" for shop owners. The owner's products link reads "Ponuda" and nav links use tighter padding between 56rem and 64rem, so the owner header stays on one line from the menu breakpoint (40px to spare at 896px, measured with Windows system fonts).

### Main flows

1. **Basket.** `ShopProducts` shows a basket bar to customers from the start (empty text, then count, estimated total and "Poruči"), so adding the first product moves no card, and a `QuantityStepper` and "Dodaj u korpu" on available products; an anonymous visitor gets a link to `account/login?returnUrl=shops/{id}`; a shop owner sees nothing. `BasketState.Put` stores product, name, unit and the shown price per shop and raises `Changed` for the badge.
2. **Checkout.** `Checkout` loads the shop, builds the choices with `PickupPlanner.Days` (next seven Belgrade days, 30-minute slots from opening up to closing, at least two hours ahead, the spring daylight-saving gap skipped) and sends `PlaceOrderRequest` with the chosen slot as a UTC instant. On success the shop's basket empties and `my-orders/{id}?placed=true` opens.
3. **Place.** `PlaceOrderCommand` checks the Customer role, loads the shop with `ShopMapper.ToDtoProjection` (name and hours), reads the shop's products with `productIds.Contains(p.Id) && p.ShopId == shopId` in one query (`= ANY (...)` in SQL), rejects a missing, foreign or unavailable product, then `Order.Place` validates lines, totals, note and the slot, and one commit saves order and lines.
4. **Customer reads and cancel.** Every query and the cancel filter by order id **and** `CustomerUserId` in SQL; the cancel reads tracked and calls `CancelByCustomer`.
5. **Shop reads and status.** Each handler resolves the caller's shop with `FindShopIdOfOwnerAsync`, filters by order id **and** shop id, and asks `IShopOrderCustomerReader` for the email with the same order and shop; `ChangeShopOrderStatusCommand` calls `ChangeStatusByShop`.

### Business rules that bite

- **Visibility** ([[owner-only-writes]]). A customer sees only their own orders, a shop only orders placed with it; anything else is NotFound, the same as a missing order. The customer's email reaches a shop only through `ShopOrderCustomerReader`, whose query starts from an order of that shop. Covered by the `…AnotherCustomersOrder…` and `…ForeignShopsOrder…` handler tests and `OrderEndpointsTests.ForeignCustomerCannotSeeOrCancelAnotherCustomersOrder` / `ForeignShopCannotSeeOrChangeAnotherShopsOrder`.
- **Roles.** Customer routes require the Customer role, shop routes the ShopOwner role (403 otherwise); `PlaceOrderCommand` checks the role again because only customers may order.
- **Status flow.** Placed → Ready → PickedUp; Cancelled from Placed by the customer and from Placed or Ready by the shop. Handlers check `CustomerMayCancel` / `ShopMayChangeTo` first and answer **Conflict (409)**; the aggregate throws `InvalidOperationException` if called anyway.
- **Quantities.** Kilograms from 0.1 in 0.1 steps; pieces and 100 g portions whole numbers from 1; at most 100 per line (`OrderLine.IsValidQuantity`). The UI stepper offers only valid values; the server decides.
- **Prices are copied.** Name, unit and unit price come from the database at order time and never change afterwards; the basket's prices are an estimate only. A product deleted later keeps its order lines, because lines have no foreign key to products.
- **Money and rounding.** `UnitPrice`, `LineTotal` and `Total` are RSD `numeric(10,2)`; `Quantity` is `numeric(5,1)`. A line total is `UnitPrice × Quantity` rounded **half away from zero** to two decimals (`OrderLine.TotalOf`). Only a kilogram quantity with a decimal can produce a third decimal (1290.55 × 1.5 = 1935.825 → 1935.83); whole quantities and the order total (a sum of two-decimal values) are never rounded. `Order.MaxTotal` (10,000,000 RSD) keeps every total and line total inside the column; at most 50 lines per order.
- **Pickup slot** ([[business-time]]). At least two hours after now (measured on instants, so a daylight-saving switch neither adds nor removes an hour), on one of the next seven Belgrade calendar days (today counts), and from opening time up to but not including closing time of that Belgrade weekday. Converting a UTC instant to Belgrade is never ambiguous; the UI converts the Belgrade choice back to UTC with the zone's offset for that local time. Covered by `PickupSlotRuleTests` around 2026-03-29 and 2026-10-25 and by `PickupPlannerTests`.
- **Duplicated slot constants.** The two-hour lead time, seven days and the 30-minute step live in `PickupSlotRule` (authority) and again in `PickupPlanner` (UI guidance only). Change both together; a mismatch shows as a readable 400, not a wrong order.
- **Messages.** Rule failures a customer can trigger (slot, quantity, unavailable product) are Serbian, because the checkout shows them as they come.
- **Instants.** `CreatedAt`, `ChangedAt` and `PickupAt` are UTC from `TimeProvider`; the aggregate rejects a non-UTC "now" and stores any incoming pickup offset as UTC.

## Examples

- Command that reads products of one shop by id list and copies them onto the aggregate: `PlaceOrderCommand.cs` and `PlaceOrderCommandHandlerTests`.
- Repository stubs that evaluate the captured filter against own and foreign orders: `OrderHandlerFixture`.
- Query class for a join the generic repository cannot express, with its translation test: `ShopOrderCustomerReader.cs` and `OrderQueryTranslationTests.CustomerEmailIsReadOnlyThroughAnOrderOfTheShop`.
- Explicitly bound selects for date and time choices: `Checkout.razor.cs`.

## Trade-offs and Decisions

- **One order per shop, one POST per order.** A basket with products from several shops is several baskets; the customer checks out each shop separately. No multi-shop transaction is needed.
- **Server-side Belgrade check.** The business-time invariant puts zone conversion in the UI, but the pickup rule is a business rule the server must enforce, so `PickupSlotRule` converts the UTC instant to the Belgrade day on the server (rule 5 of [[business-time]] allows deriving the Belgrade day when needed). This is a deliberate reading of the invariant, not a change to it.
- **Seven-day horizon on the server too**, not only in the picker: the UI holds no business rules, and a hand-made request must not book a month ahead.
- **Closing time excluded**: a slot must start before the shop closes.
- **Snapshot of the shop name** instead of a join: the customer list stays a single-table query; a renamed shop shows its old name on old orders, like a receipt.
- **Customer email through a query class**, not through `ICurrentUser` or a copied column: the email stays in the identity store, and the only way to it starts from an order of the caller's shop.
- **Conflict for an illegal step**, NotFound for anything foreign: ownership hides existence, the flow does not need to.
- **Client-side basket** in a scoped service: no server state for an unsent basket; it is lost on reload and emptied when the signed-in user changes.
- **Selects and steppers instead of date, time and number inputs**: no culture-dependent parsing and none of the browser behaviour behind the time-input gotcha.
- **Unpaged lists**: few orders per customer and per shop for now; add paging with `PagedResult<T>` when a shop's list grows.

### Known gaps

- No concurrency token: a customer cancelling while the shop marks the order ready is last-writer-wins; both steps are legal from Placed.
- No notification: the shop sees new orders only by opening the list.

### Not verified

- `_UNVERIFIED_`: the pages on a phone. The flow was clicked through in a desktop Chrome against a throwaway database (basket, checkout with slot selection, success page, shop status change, header width from 896px to 1280px and 360px layout through borderless iframes), not on a real phone, another browser or macOS fonts, which are wider.
- `_UNVERIFIED_`: time-zone data in a trimmed or invariant-globalization WebAssembly publish. "Europe/Belgrade" resolved in the Development build; a publish setting that drops time-zone data would make `OrderText.Belgrade` throw at first use.
- `_UNVERIFIED_`: an autumn daylight-saving slot in the UI. During the repeated hour the UI picks the standard (later) offset; no shop open at 02:00–03:00 has been tried.

## Related Files

- [[shop-profile]]
- [[product-catalog]]
- [[owner-only-writes]]
- [[business-time]]
- [[authentication]]
- [[persistence]]
- [[style-guide]]
- [[gotchas]]
- [[terms]]
