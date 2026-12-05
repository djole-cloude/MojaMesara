---
title: "Authentication and Roles"
category: "architecture/authentication"
tags: [architecture, authentication, authorization, identity, cookie, roles]
summary: "How MojaMesara signs users in: ASP.NET Core Identity stores in PostgreSQL, an httpOnly SameSite=Strict session cookie issued by the API, which also serves the WebAssembly client from the same origin, two self-service roles, and protected-by-default endpoints."
---

# Authentication and Roles

## Purpose

The project specifics that core [[authorization-layers]] and [[security-auth]] leave open: which identity store, which session transport, which roles, and where each layer is enforced. Changing anything here is a security change: it needs an explicit instruction and review by {{project.owners.architect}}.

## Core Concepts

| Concept | In this project | Where |
|---|---|---|
| Identity store | ASP.NET Core Identity on `{{stack.type_names.db_context}}` (PostgreSQL), user type `ApplicationUser : IdentityUser<Guid>` | `{{solution.projects.infrastructure_persistence}}/Identity/` |
| Session | Cookie `MojaMesara.Auth`: httpOnly, `SameSite=Strict`, `Secure` outside Development, 14 days sliding | `{{solution.projects.api}}/Authentication/AuthenticationSetup.cs` |
| Roles | `ShopOwner`, `Customer` (self-service, chosen at registration); seeded with fixed ids in the first migration | `AuthRoles` in `{{solution.projects.contracts}}`, `RoleConfiguration` in Persistence |
| Current user | `ICurrentUser` port (user id, roles); implemented from the request principal | Application `Abstractions/`, Api `HttpContextCurrentUser` |
| User id claim | `ClaimTypes.NameIdentifier`, read only through `ClaimsPrincipal.GetUserId()` | Api `Authentication/` |
| Client state | `ApiAuthenticationStateProvider` asks `GET /v1/account/me`; script never sees the cookie | `{{solution.projects.ui}}/Authentication/` |

## How It Works

### Request path

```
Browser (WASM, same origin) ──cookie──▶ API
  [0] fallback policy RequireAuthenticatedUser ....... no session → 401 (never a redirect)
  [1] route policies ................................. per feature with RequireAuthorization (role ShopOwner on /v1/shops/mine, /v1/shops/mine/products and /v1/shops/mine/orders; role Customer on /v1/orders/mine) → 403
  [4] handler checks through ICurrentUser ............ ownership (invariant owner-only-writes)
UI: AuthorizeView / AuthorizeRouteView ............... cosmetic only
```

### Endpoints (`/v1/account`)

| Route | Access | What it does |
|---|---|---|
| `POST /register` | anonymous | Creates a user with one self-service role; any other role is rejected (400); an existing email is 409 |
| `POST /login` | anonymous | Validates credentials through `IAccountService`, then the API issues the cookie; wrong password and unknown email give the same 401 text; 5 failures lock the account for 15 minutes |
| `POST /logout` | signed in | Clears the cookie |
| `GET /me` | anonymous | Returns the signed-in user or an anonymous marker; never 401, so the client's startup call cannot start a login loop |

These handlers call the account service directly instead of dispatching a command: blessed exception 1 (auth transport) of the minimal-APIs module.

### Protected by default

Every endpoint needs a signed-in user unless it carries `AllowAnonymous`. `EndpointProtectionTests` in `{{solution.projects.tests_integration}}` holds the allowlist of anonymous routes; a new anonymous endpoint fails it until it is added on purpose. The public shop and product reads (`GET /v1/shops`, `GET /v1/shops/{shopId:guid}`, `GET /v1/shops/{shopId:guid}/products`, `GET /v1/products/{productId:guid}`) are on that list. No order route is anonymous: the customer's routes under `/v1/orders/mine` require the Customer role and the shop's routes under `/v1/shops/mine/orders` the ShopOwner role (see [[orders]]); `EndpointProtectionTests` checks every one for 401 without a session. A role-restricted route uses `RequireAuthorization(new AuthorizeAttribute { Roles = ... })` on the route, and the handler still checks the role through `ICurrentUser` where the rule is business-relevant (see [[shop-profile]]).

### Same-origin hosting

The API serves the WebAssembly client (`UseBlazorFrameworkFiles`, static files, `MapFallbackToFile("index.html")`). The cookie therefore stays `SameSite=Strict`, no CORS is configured, and the Refit clients use the page's own origin as base address. This needs a project reference from `{{solution.projects.api}}` to `{{solution.projects.ui_host}}`, which the core layer table does not list; it is recorded under `overrides:` in `project.yaml` and allowed by `ProjectReferenceTests`. The reference is for static hosting only: API code never uses a UI type.

## Trade-offs and Decisions

- **Identity in our own database** instead of an external provider: no extra service or cost, accounts stay with the product. External sign-in (Google, Facebook) can be added on top later.
- **Cookie, not bearer tokens.** A browser SPA keeps tokens out of script with an httpOnly cookie (core session rules). There is no refresh token: the cookie slides.
- **No security-stamp validation yet.** Sign-in validates the password through `UserManager` and issues the cookie directly, without `SignInManager`. A password change does not end other sessions until the cookie expires. Add stamp validation before password reset or account deletion ships.
- **No email confirmation yet.** Registration is immediate. Add confirmation before anything that sends mail to the address.
- **`Error.Forbidden` does not exist** in ForEach.Conduit 1.0.0; ownership failures return `Error.NotFound` (which also hides whether the record exists, as [[owner-only-writes]] requires).

## Related Files

- [[authorization-layers]]
- [[security-auth]]
- [[owner-only-writes]]
- [[shop-profile]]
- [[product-catalog]]
- [[orders]]
- [[solution-structure]]
- [[build-and-run]]
