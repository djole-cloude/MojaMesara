---
title: "Product Catalog"
category: "features/product-catalog"
tags: [feature, product, catalog, price, availability, ownership, public-read]
summary: "A shop owner keeps the products of their own shop (name, category, price in RSD per unit, availability) and anyone can browse a shop's products; owner routes resolve the shop from the current user and find a product by its id and that shop together, so another shop's product is always NotFound."
---

# Product Catalog

## Purpose

The second marketplace feature of {{project.name}} (see [[what-is]]), built on [[shop-profile]]. A shop owner adds the meat and meat products their shop sells, sets prices and marks what is out of stock; customers and anonymous visitors see a shop's products on its public page, filtered by kind of meat. Orders will later refer to products, which is why a product belongs to exactly one shop and never moves.

## Core Concepts

| Concept | Reality in code |
|---|---|
| **Product** (aggregate root) | `Product` in `{{solution.projects.domain}}/Aggregates/Products/`; typed id `ProductId` (Guid v7 from the business now); `ShopId` set once in `Product.Create` |
| **Category** | `ProductCategory` (Beef, Pork, Chicken, Lamb, CuredMeat, Other), once in Domain and once in `{{solution.projects.contracts}}/Products/` with the **same numbers**; stored as `integer` |
| **Unit** | `ProductUnit` (Kilogram, Piece, HundredGrams), same two-enum pattern |
| **Price** | `Product.Price`, `decimal` in RSD per unit; column `numeric(10,2)`; rules in `Product.ValidPrice` |
| **Availability** | `Product.IsAvailable`; changed by `ChangeDetails` or `SetAvailability`. An unavailable product stays in every list |
| **Owner's shop** | `OwnerShopLookup.FindShopIdOfOwnerAsync` in `{{solution.projects.application}}/Products/`: the shop id of the current user, or null |
| **Public product** | `ProductDto` (carries `ShopId`, no owner data) |
| **Owner's view** | `MyProductDto`, whose `Details` is a `SaveProductRequest`: the exact body the create and update routes take |
| **Wire format of the enums** | Names (`"Beef"`, `"HundredGrams"`) in JSON and in the query string, through `[JsonConverter(typeof(JsonStringEnumConverter<T>))]` on the contract enums |

Negative facts: there is no `ProductRepository` class, no `MapToEntity()` for products, no shop id in any owner route or body, no paging on either list, no product photo, no soft delete and no stock quantity (availability is a flag).

## How It Works

### Where the code lives

| Layer | Location |
|---|---|
| Domain | `{{solution.projects.domain}}/Aggregates/Products/` (`Product`, `ProductId`, `ProductCategory`, `ProductUnit`) |
| Application | `{{solution.projects.application}}/Products/Queries/` and `Products/Commands/`, `Products/OwnerShopLookup.cs`, mapper `Mappers/ProductMapper.cs` |
| Handler registration | `ServiceCollectionExtensions.Products.cs` under `{{solution.projects.application}}/Extensions/` |
| Persistence | `Configurations/ProductConfiguration.cs`; migration `AddProducts` in `MojaMesara.DbMigrator/Migrations/` |
| API | `Endpoints/Products/ProductsEndpoints.cs` and seven route handlers in `Endpoints/Products/Handlers/` |
| HTTP client | `IProductsApiClient` under `ApiClients/Products/`; every product type is in `ApiJsonContext` |
| UI | `{{solution.projects.ui}}/Features/Products/` (component `ShopProducts` on the shop page, page `MyProducts`, helpers `ProductText` and `PriceInput`); images `wwwroot/images/cat-*.svg` |
| Tests | Unit `Domain/Products/` and `Products/`; integration `Products/` and `EndpointProtectionTests`; Blazor `Features/Products/`, `ApiClients/ProductsApiClientWireTests`, additions in `ShopDetailsPageTests`, `MyShopPageTests`, `MainLayoutTests` |

### Routes and pages

| Verb | Route | Access | Purpose |
|---|---|---|---|
| GET | `/v1/shops/{shopId:guid}/products?category=` | anonymous | A shop's products, available first then by name; optional category by name; 404 for an unknown shop, 400 for an unknown category |
| GET | `/v1/products/{productId:guid}` | anonymous | One product, 404 when missing |
| GET | `/v1/shops/mine/products` | ShopOwner | The owner's products by name, unavailable included; 404 until the shop exists |
| POST | `/v1/shops/mine/products` | ShopOwner | Add a product to the owner's shop |
| PUT | `/v1/shops/mine/products/{productId:guid}` | ShopOwner | Replace a product's details |
| DELETE | `/v1/shops/mine/products/{productId:guid}` | ShopOwner | Delete a product for good; 204 |
| PUT | `/v1/shops/mine/products/{productId:guid}/availability` | ShopOwner | Set the availability flag (body `SetProductAvailabilityRequest`) |

| Page route | Page | Purpose |
|---|---|---|
| `shops/{ShopId:guid}` | `ShopDetails` with `ShopProducts` | Section "Ponuda": category chips, one card per product, unavailable cards dimmed with "Trenutno nema", empty state |
| `my-shop/products` | `MyProducts` | `[Authorize(Roles = ShopOwner)]`; list with availability switch, inline add and edit form, delete confirmed inside the row; a 404 shows "Prvo otvori svoju mesaru" with a link to `my-shop` |

Links: header "Moji proizvodi" for shop owners (`MainLayout`), and a card on `MyShop` once the shop exists.

### Main flows

1. **Add.** `MyProducts` opens an empty `SaveProductRequest` → `CreateMyProductCommand` resolves the owner's shop (NotFound without one), builds the product with `Product.Create`, saves and commits once → returns `MyProductDto`, which the page inserts into its list.
2. **Edit or switch availability.** The page edits a copy (`item.Details with { }`) → `UpdateMyProductCommand` or `SetMyProductAvailabilityCommand` loads the product **tracked by id and the owner's shop** in one query, calls `ChangeDetails` or `SetAvailability`, commits once.
3. **Delete.** Same lookup as an update, then `DeleteRange([product])` and one commit.
4. **Browse.** `ShopProducts` calls `ListShopProductsQuery` once without a category; the chips filter the loaded list in the browser and show only categories the shop has. `GetProductByIdQuery` serves a single product.

### Business rules that bite

- **Owner only, through the owner's shop** ([[owner-only-writes]]). Every owner handler starts with `FindShopIdOfOwnerAsync(currentUser.UserId)` and filters products with `Id == productId && ShopId == ownShopId`. Covered by `Handle…ForeignShopsProductIsNotFound…` in each command's tests and `ProductEndpointsTests.ForeignOwnerCannotChangeToggleOrDeleteAnotherShopsProduct`.
- **Never delete by key.** `IRepository<T>.DeleteAsync(key)` would delete any shop's product; the delete loads the owned product first (`DeleteMyProductCommandHandlerTests.HandleNeverDeletesByKeyAlone`).
- **No shop, no products.** A shop owner without a shop gets 404 on every `/mine/products` route; the UI turns that 404 into "create your shop first". The role check lives on the route group only: a Customer has no shop and is stopped by the 403 before any handler runs.
- **Price.** Greater than zero, at most `Product.MaxPrice` (1,000,000 RSD) and **no value beyond two decimals**: `1.290` is accepted as 1.29, `1.295` is rejected, never rounded. The cap keeps every valid price inside `numeric(10,2)`, so an oversized value is a 400 and not a database overflow.
- **Two enums, same numbers.** Domain cannot reference Contracts, so each enum exists twice; `ProductMapper` maps them with a cast, which EF translates to a plain column read. A new member must be added to both with the same number, and to `ProductText` for its Serbian name and image. Undefined numbers (`?category=99`, a body with `category: 0`) are rejected by the query handler and the aggregate.
- **Public lists include unavailable products.** They are shown dimmed rather than hidden, so a customer sees the shop's full range.
- **Instants.** `CreatedAt` and `ChangedAt` are UTC from `TimeProvider` ([[business-time]]); setting the availability it already has does not change `ChangedAt`.
- **Projections are expressions** (`ProductMapper.ToDtoProjection`, `ToMyProductProjection`), guarded by `ProductQueryTranslationTests`, which also covers the shop-of-owner lookup.

### Prices in the UI

- Display: `ProductText.PricePerUnit` gives "1.290,00 RSD / kg" with a hand-built `NumberFormatInfo` (group `.`, decimal `,`), independent of the browser culture.
- Input: a plain text field bound explicitly (`value=` plus `@onchange`, the pattern of the time-input gotcha) and parsed by `PriceInput.TryParse`. A lone `,` or `.` is the decimal separator; thousands groups are accepted only next to a decimal separator of the other kind ("1.290,50", "1,290.50"). "1.290" is therefore three decimals and rejected with a message rather than guessed as 1290. `PriceInputTests` lists every accepted and rejected form.

## Examples

- Owner command with shop lookup, tracked read by id and shop, one commit: `UpdateMyProductCommand.cs` and `UpdateMyProductCommandHandlerTests` (shared setup in `OwnerProductCommandFixture`).
- Public list with optional filter and a two-key sort under test: `ListShopProductsQuery.cs` and `ListShopProductsQueryHandlerTests`.
- Page with inline form, per-row busy state and in-page confirmation: `MyProducts.razor.cs` and `MyProductsPageTests`.

## Trade-offs and Decisions

- **Owner routes under `/v1/shops/mine/products`**, mirroring `/v1/shops/mine`: the shop is determined by the caller, so no route carries a shop id to check.
- **Public list unpaged.** A butcher shop's range is small (dozens of rows); paging would add UI without a real need. Revisit if a shop passes a few hundred products.
- **Unknown shop is 404 on the list**, not an empty list, so a wrong link is visible as such; it costs one indexed existence query.
- **Category filter in the browser.** The API filter exists for other clients and links; the shop page loads once and filters locally, which also lets it hide chips for categories the shop does not offer.
- **Hard delete.** Order lines copy name, unit and price and keep the product id as a plain column without a foreign key ([[orders]]), so deleting an ordered product is still allowed and its orders keep their lines. The foreign key from products to shops is `Restrict`.
- **Enums as names on the wire** (unlike `DayOfWeek` in the shop contracts, which travels as a number): readable, and the query string `?category=Beef` and the JSON body use the same spelling.
- **Inline form panel instead of a dialog:** no focus trap or overlay to build without a component library, and it works the same at 360px.

### Not verified

- `_UNVERIFIED_`: the pages work in a real browser. They are covered by bUnit tests only; nobody has clicked through `MyProducts` or the shop page's product section in the running app (price field on a phone keyboard with `inputmode="decimal"`, the availability switch, the narrow-screen layout).
- `_UNVERIFIED_`: the two new illustrations (`cat-lamb.svg`, `cat-other.svg`) look right next to the existing ones; only their existence is tested.

## Related Files

- [[shop-profile]]
- [[owner-only-writes]]
- [[business-time]]
- [[persistence]]
- [[style-guide]]
- [[solution-structure]]
- [[terms]]
- [[orders]]
