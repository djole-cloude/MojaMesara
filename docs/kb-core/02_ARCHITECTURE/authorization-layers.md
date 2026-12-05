---
title: "Authorization Layers"
category: "architecture/authorization"
tags: [architecture, authorization, authentication, roles, policies, security, data-filters]
summary: "The independent enforcement layers every request passes (authentication fallback, API route policy, data-scope filter, handler checks, UI route guard), which layer is authoritative for what, how policies combine, and the session rules that keep authentication from logging users out by mistake."
---

# Authorization Layers

## Purpose

Access control in a layered .NET application is enforced by **several independent mechanisms** that do not consult each other. A change to one does not change the others, which is the single largest source of "the UI shows it but the API answers 403" bugs, and of the opposite: data reachable by a route the UI hides. This file names the generic layers, states which one is authoritative for what, and records the session rules that apply to any cookie- or token-based scheme. The project's roles, policy names, token claims and identity provider details live in the overlay (`authorization-layers.md` and an authentication doc), which extends this file.

`Acme` in code blocks stands for `{{solution.root_namespace}}`.

## Core Concepts

| Concept | Generic meaning |
|---|---|
| Role | A named capability a user holds. Usually additive; a **confining** role (one that restricts a user to a fixed surface whatever else they hold) needs its own deny-by-default gate. |
| Policy | A named rule at the API (`RequireRole(...)` or a requirement handler) applied to an endpoint or group. |
| Data scope | The subset of data a user may touch: tenant, site, organisation, ownership. Enforced by filters and handlers, not by roles. |
| Permission catalogue | A fine-grained permission model (role → permissions). Authoritative **only** if it is wired to enforcement; otherwise it is documentation. |
| Claims staleness | Claims in a token change only when the token is re-issued. |

## How It Works

### The layers, in request order

```
User action in the client tier
  └─▶ [UI] route guard / AuthorizeView ............ UX only: hides doors, never protects data
        └─▶ typed HTTP client ─▶ API
              └─▶ [0] authentication + fallback policy ... no valid identity → 401
                    └─▶ [1] route policy ................. role not admitted → 403
                          └─▶ [2] confinement filter ..... confining role outside its allowlist → 403
                                └─▶ [3] data-scope filter  resource outside caller's scope → 403/404
                                      └─▶ [4] handler checks  parameter-dependent rules → failure result
```

| Layer | Mechanism | Authoritative for | Failure mode when forgotten |
|---|---|---|---|
| 0 | Fallback policy `RequireAuthenticatedUser` | Every endpoint needs an identity unless it opts out (`AllowAnonymous`) | An endpoint is public by accident |
| 1 | `.RequireAuthorization(policy)` on a route group | Which **roles** may call a route | The route is open to every authenticated user |
| 2 | Deny-by-default endpoint filter for a confining role | What the confined role may call | The confined user reaches everything their other policies allow |
| 3 | Data-scope endpoint filters (tenant, site, owner) | Which **records** a caller may touch | Cross-tenant data leak through a valid route |
| 4 | Handler checks (`CanActFor…`, ownership, state) | Rules that depend on parameters or data | A user edits someone else's record through an allowed route |
| UI | Route guard, menu gating, `AuthorizeView` | What a user **sees** | A page renders, then every call 403s (annoying, not a leak) |

> The UI layer is not access control. Removing a UI gate exposes a page, not data. Layers 0–4 are the boundary; the API assumes every request is hostile.

### Policies combine: a child can never widen its group

Calling `.RequireAuthorization(B)` on a route whose group already carries policy `A` **ANDs** them: the caller must satisfy both. Adding a wider policy to one route therefore makes it stricter. To admit an extra role to one route inside a gated group, map that route on a **second group** over the same prefix carrying the wider policy:

```csharp
RouteGroupBuilder Group(string policy) => app.MapGroup("/orders")
    .RequireAuthorization(policy)
    .WithTags("Orders");

var routes              = Group(AuthPolicies.RequireSales);
var routesForWarehouse  = Group(AuthPolicies.RequireSalesOrWarehouse);

routes.MapPost("/{orderId:int}/discount", ApplyOrderDiscountRouteHandler.HandleAsync);
routesForWarehouse.MapGet("/{orderId:int}/pick-list", GetOrderPickListRouteHandler.HandleAsync);
```

Every policy built from `RequireRole(...)` is a whitelist. Applying one to a route that had none removes access from every role not listed; check who used the route before.

### Confining roles need a deny-by-default filter

A role that must be **restricted** (floor staff, kiosk, external partner) cannot be expressed with whitelisting policies, because its surface spans routes owned by other roles. Use one endpoint filter registered on the versioned root group: if the caller holds the confining role and the path prefix is not on its allowlist (with optional GET-only entries), answer 403. Prefix matching must respect **segment boundaries** (`/floor` must not match `/floor-planning`). The UI keeps a matching list of allowed pages; **both lists change together**. Test the registration, not only the filter class: a test that instantiates the filter passes even when its registration is commented out.

### Data scope

- Resolve the caller's scope (tenant, sites, owner id) from the token or a per-request service, and check it in a filter for every route that takes a scoped resource id, and in the handler for ids in the body.
- **An unresolvable scope is a 403, never a default tenant.** Falling back to "tenant 1" leaks data.
- Scope a lookup by the record or the caller's active selection, and accept it only when the caller's allowed set contains it. A claim minted at login (a "primary" site) does not change when the user switches context in the UI.
- Every scoped route has at least one **foreign-scope negative test** (see [[testing-strategy]]).

### Handler checks

Rules a policy cannot express ("an administrator, or the owner of this record") belong in the handler and return a failure result. Compare against role constants, never string literals:

```csharp
if (!user.IsInRole(AuthRoles.Administrator) && dto.OwnerId != callerId)
{
    return ValueResult<TaskDto>.Failure(Error.Forbidden);
}
```

### Session rules (any cookie or token scheme)

| Rule | Why |
|---|---|
| Endpoints are protected by default; anonymity is the explicit exception | One forgotten attribute must not publish an endpoint |
| Tokens travel as httpOnly, `Secure`, `SameSite` cookies when the client is a browser SPA, with an explicit CORS allowlist | Script cannot read or exfiltrate them |
| Clear a cookie with exactly the attributes that issued it | Otherwise logout leaves the old cookie alive (changing the cookie domain on a live fleet does this) |
| Silent refresh is **single-flight** per user; every caller goes through one service | Two concurrent refreshes present the same rotated token and trip reuse detection |
| Branch on the refresh **outcome**: refreshed / rejected / unavailable | Only a rejection signs the user out; a server that cannot be reached (deploy, restart) keeps the session behind a reconnecting state |
| Never fire authenticated calls from anonymous pages or startup code that also runs on the login page | 401 → refresh fails → navigate to login → the shell fires the call again: an infinite login loop |
| The client that issues and clears cookies (login, refresh, logout) does not carry the 401-refresh handler | It would loop on the very endpoints that mint the cookies |
| Expect claims to be stale until the next token rotation | A role change shows up within the access-token lifetime, not instantly |
| Read the user id from the claim type the token actually carries, through one helper | A wrong claim type silently resolves to id 0 |

Do not modify token issuance, cookie options, the client handler chain or role mapping without an explicit instruction; changes there are security changes and need review by `{{project.owners.architect}}`.

## Examples

Adding a route a confined role must reach takes **two** edits: admit the role in the route policy (a second group if the route's group is narrower), and add the path prefix to the confinement filter's allowlist. Then add the page to the UI allowlist if it has one.

## Trade-offs and Decisions

- **Role-based routes, data filters for scope.** Roles are coarse and readable in one file; scope varies per record and needs filters. Mixing them into one mechanism hides both.
- **Named policy per role combination.** Because policies AND, each "these roles on this route" case needs its own named policy. Accept the combinatorial names while the set is small; a growing set is the signal to move to requirement handlers with route metadata.
- **A permission catalogue is not enforcement until it is wired.** If the project has one that only backs a management screen, say so in the overlay so nobody relies on it.
- **UI gating is intentionally cosmetic.** Duplicating authorization logic in the client would drift; the UI optimises for not showing doors a user cannot open.
- **One authentication scheme.** Adding cookie sessions, API keys or per-endpoint custom auth next to the existing scheme is a design decision; escalate.

## Related Files

- [[layer-boundaries]]
- [[clean-architecture]]
- [[testing-strategy]]
- [[gotchas]]
