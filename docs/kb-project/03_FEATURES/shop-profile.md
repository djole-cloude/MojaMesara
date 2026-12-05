---
title: "Shop Profile"
category: "features/shop-profile"
tags: [feature, shop, profile, opening-hours, ownership, public-read]
summary: "A shop owner creates and edits the one public profile of their butcher shop (name, address, phone, description, weekly opening hours) and anyone can list and read profiles; the owner always comes from the current user, never from a route or body value."
---

# Shop Profile

## Purpose

The first marketplace feature of {{project.name}} (see [[what-is]]). A user registered with the ShopOwner role creates the profile of their butcher shop and keeps it up to date; customers and anonymous visitors browse the shop list, filter it by city and open a shop's details. Product offers ([[product-catalog]]) and, later, orders hang off the shop, so the `Shop` aggregate and its owner link are the anchor for those features.

## Core Concepts

| Concept | Reality in code |
|---|---|
| **Shop** (aggregate root) | `Shop` in `{{solution.projects.domain}}/Aggregates/Shops/`; typed id `ShopId` (Guid v7 built from the business now) |
| **Owner** | `Shop.OwnerUserId`, the Identity user id; set once in `Shop.Create` from `ICurrentUser.UserId` |
| **Address** | `Address` value object (complex type: `Street`, `City`, `PostalCode` columns on `Shops`), created only through `Address.Create` |
| **City search key** | `Shop.NormalizedCity`, kept in step with the address by the root; `Address.NormalizeCity` (trim + upper-case) is used for both storage and filter input |
| **Opening hours** | `DailyOpeningHours`, owned collection in table `ShopOpeningHours`, key (`ShopId`, `Day`); always seven rows, a closed day has no times |
| **Public profile** | `ShopDto` and list row `ShopSummaryDto` in `{{solution.projects.contracts}}/Shops/`; neither carries the owner id |
| **Owner's view** | `MyShopDto`, whose `Profile` is a `SaveShopRequest`: the exact body the update route takes |
| **Paging** | `PageRequest` / `PagedResult<T>` in `{{solution.projects.contracts}}/Common/`, the single paging shape |

Negative facts: there is no shop id in any write route, no `DeleteShop` use case, no `ShopRepository` class (data access is the generic repository, see [[persistence]]) and no `MapToEntity()` for shops.

## How It Works

### Where the code lives

| Layer | Location |
|---|---|
| Domain | `{{solution.projects.domain}}/Aggregates/Shops/` (`Shop`, `ShopId`, `Address`, `DailyOpeningHours`), base class `Common/AggregateRoot` |
| Application | `{{solution.projects.application}}/Shops/Queries/` and `Shops/Commands/`, mapper `Mappers/ShopMapper.cs` |
| Handler registration | `ServiceCollectionExtensions.Shops.cs` under `{{solution.projects.application}}/Extensions/` |
| Persistence | `Configurations/ShopConfiguration.cs`; migration `AddShops` in `MojaMesara.DbMigrator/Migrations/` |
| API | `Endpoints/Shops/ShopsEndpoints.cs` and five route handlers in `Endpoints/Shops/Handlers/` |
| HTTP client | `IShopsApiClient` under `ApiClients/Shops/`; all shop DTOs are in `ApiJsonContext` |
| UI | `{{solution.projects.ui}}/Features/Shops/` (pages `ShopList`, `ShopDetails`, `MyShop`; component `OpeningHoursEditor`; Serbian text in `ShopText`); header links in `Layout/MainLayout.razor` |
| Tests | Unit `Domain/Shops/` and `Shops/`; integration `Shops/` and `Persistence/RepositoryTests`; Blazor `Features/Shops/`, `Layout/MainLayoutTests`, `ApiClients/ShopsApiClientWireTests` |

### Routes and pages

| Verb | Route | Access | Purpose |
|---|---|---|---|
| GET | `/v1/shops?city=&page=&pageSize=` | anonymous | Paged list sorted by name; optional case-insensitive exact city match; page size 1–100 |
| GET | `/v1/shops/{shopId:guid}` | anonymous | Public profile, 404 when missing |
| GET | `/v1/shops/mine` | ShopOwner | Owner's view, 404 until a shop exists |
| POST | `/v1/shops/mine` | ShopOwner | Create the owner's shop; 409 for a second one |
| PUT | `/v1/shops/mine` | ShopOwner | Replace the owner's profile; 404 without a shop |

| Page route | Page | Purpose |
|---|---|---|
| `shops` | `ShopList` | List with city filter and paging; city and page live in the query string |
| `shops/{ShopId:guid}` | `ShopDetails` | Public profile with the weekly hours, Monday first |
| `my-shop` | `MyShop` | `[Authorize(Roles = ShopOwner)]`; create form on a 404, edit form otherwise |

### Main flows

1. **Create.** `MyShop` gets a 404 from `GetMyShopAsync` and shows a form with seven closed days → `CreateMyShopCommand` checks the current user and role, rejects a second shop (`AnyAsync` on the owner), builds the shop with `Shop.Create` and commits once → returns `MyShopDto`.
2. **Edit.** `GetMyShopQuery` projects the owner's shop into `MyShopDto` → the form binds to `Profile` → `UpdateMyShopCommand` loads the shop tracked by owner, calls `ChangeProfile`, commits once.
3. **Browse.** `ListShopsQuery` normalises the city, pages through `GetPagedArrayAsync` with `ShopMapper.ToSummaryProjection`; `GetShopByIdQuery` projects with `ToDtoProjection`.

### Business rules that bite

- **Owner only from the current user** ([[owner-only-writes]]). The owner routes carry no id, and both commands find or stamp the shop through `ICurrentUser.UserId`. Another owner's shop cannot even be addressed: a ShopOwner without a shop gets 404 on `PUT /mine`. Covered by `UpdateMyShopCommandHandlerTests.HandleForeignOwnerCannotReachAnotherOwnersShop` and `ShopEndpointsTests.ForeignOwnerCannotChangeAnotherOwnersShop`.
- **One shop per ShopOwner account (v1).** The handler checks first and answers 409; the unique index on `Shops.OwnerUserId` is the backstop. Two concurrent creates for the same owner reach the index and surface as a 500, because Application cannot catch the ORM's exception.
- **Role at two layers.** The route group requires the ShopOwner role (a Customer gets 403 from the cookie events); `CreateMyShopCommand` checks it again and returns Unauthorized, since ForEach.Conduit has no Forbidden error.
- **Hours.** Seven rows always exist, created by `Shop.Create` and changed in place by `ChangeProfile`, never replaced (an owned row replaced under the same key is an EF tracking trap). An open day needs both times and must open before it closes; overnight hours are not supported. Times are Belgrade wall-clock `TimeOnly` ([[business-time]]).
- **Instants.** `CreatedAt` and `ChangedAt` are UTC `DateTimeOffset` from `TimeProvider.GetUtcNow()`; the root rejects a non-zero offset. The UI does not display them yet, so no zone conversion exists in the UI.
- **Projections are expressions.** `ShopMapper` exposes `Expression<Func<Shop, …>>` properties for repository reads; an extension method in a projection would load the whole entity silently. `ShopQueryTranslationTests` asserts the generated SQL without a database.

## Examples

- Command with ownership, conflict check, factory and one commit: `CreateMyShopCommand.cs` and `CreateMyShopCommandHandlerTests`.
- Tracked read for write by owner: `UpdateMyShopCommand.cs`.
- Paged public list with a captured filter and sort under test: `ListShopsQuery.cs` and `ListShopsQueryHandlerTests`.
- Page that treats a 404 as "create" before the generic error path: `MyShop.razor.cs`.

## Trade-offs and Decisions

- **`/mine` instead of `/{shopId}` for writes.** With one shop per owner the shop is fully determined by the current user, so there is nothing to probe and no id to check against the owner.
- **GET with query parameters for the list**, not a POST body: the list is public, cacheable and linkable; the paging contract is still the shared `PageRequest` / `PagedResult<T>`.
- **City filter is an exact, case-insensitive match** on a stored search key, which keeps the comparison a plain indexed equality without provider-specific functions. Partial matches ("Beo" for Beograd) are not supported.
- **`MyShopDto.Profile` is a `SaveShopRequest`** so the form needs no mapping in the UI (UI module hard rule); the mapping lives in `ShopMapper.ToMyShopProjection`.
- **UI text is Serbian (Latin script)**; API Problem Details messages stay English for now and are shown as they come.
- **CSS-only responsiveness.** The project has no viewport service yet, so pages use a grid that collapses to one column and no compact-tier branching; visual styling is left to the design system.

### Not verified

- `_UNVERIFIED_`: two concurrent creates for the same owner end in a 500 from the unique index. Inferred from the design; no test races two requests.
- `_UNVERIFIED_`: replacing an owned opening-hours row with a new instance under the same key fails in EF tracking. The code avoids the pattern (rows are changed in place) instead of reproducing the failure.
- `_UNVERIFIED_`: the pages work in a real browser. They are covered by bUnit tests only; nobody has clicked through the running app (WebAssembly time inputs, the narrow-screen layout, the header links after sign-in).

## Related Files

- [[owner-only-writes]]
- [[business-time]]
- [[authentication]]
- [[persistence]]
- [[solution-structure]]
- [[feature-implementation]]
- [[terms]]
