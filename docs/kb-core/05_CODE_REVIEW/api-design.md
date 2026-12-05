---
title: "API Design Mastery"
category: "code-review"
tags: [code-review, api, rest, http, openapi, problem-details]
summary: "Stack-neutral REST design rules for review: URL shape, status codes, Problem Details, pagination, versioning, OpenAPI metadata, security, idempotency and serialization defaults."
---

# API Design Mastery

> **Project context.** Rules here are generic. Active stack modules (`project.yaml → stack`), project invariants and `overrides:` take precedence.

## Purpose

Review guide for HTTP APIs exposed by `{{solution.projects.api}}`. This file holds the REST rules that hold for any .NET API. The endpoint shape (file layout, handler signature, registration) comes from the active API module ([[minimal-apis]] when `{{stack.api}}` is `minimal-apis`); dispatch and result-to-HTTP mapping come from the CQRS module ([[foreach-conduit]] when `{{stack.cqrs}}` is `foreach-conduit`); the client mirror comes from the HTTP-client module ([[refit]]).

In code blocks, `Acme` stands for `{{solution.root_namespace}}`.

## Core Concepts

- **The endpoint is a thin adapter.** It binds input, hands it to the Application layer and translates the outcome to HTTP. Business rules, mapping and validation live in Application handlers ([[layer-boundaries]]).
- **One API style per solution.** Mixing controllers and Minimal APIs (or two routing conventions) doubles the review surface. The active API module names the style; anything else is a finding.
- **The HTTP contract is public.** Routes, status codes and body shapes are consumed by clients you may not redeploy at the same time. Change them additively or version them.
- **One result-to-HTTP mapping.** Status codes are derived from the handler's result (`{{stack.type_names.result_type}}`) by one shared extension, not hand-built per endpoint. The CQRS module defines it.

## How It Works

### URL Design

```
GET    /v1/orders                # List (with pagination)
GET    /v1/order/{id}            # Get single
POST   /v1/order                 # Create
PUT    /v1/order/{id}            # Full update (or the project's own update-route convention)
DELETE /v1/order/{id}            # Delete

# Sub-resources
GET    /v1/order/{id}/attachments
POST   /v1/order/{id}/attachments

# Actions (when CRUD doesn't fit)
POST   /v1/work-order/{id}/cancel
POST   /v1/work-order/{id}/start
```

- Route paths use kebab-case for multi-word segments, lowercase otherwise. Match the existing `/v1/{feature}/...` style of the codebase.
- Singular vs plural collection names, and whether updates use `PUT`, `PATCH` or a `POST …/update` action, are project conventions. Projects may fix their own update-route convention; the active API module or the overlay records it. Review against that, not against taste.
- Actions are verbs on a resource (`/cancel`, `/approve`), always `POST`, never `GET` (a `GET` must not change state).
- No sensitive data (tokens, personal data) in paths or query strings: they end up in logs and browser history.

### HTTP Status Codes (Use Correctly)

```
200 OK            - Successful GET/PUT/PATCH
201 Created       - Successful POST (+ Location header, when applicable)
204 No Content    - Successful DELETE / command with no body
400 Bad Request   - Validation/input error (return problem details)
401 Unauthorized  - Not authenticated
403 Forbidden     - Authenticated but not authorized
404 Not Found     - Resource doesn't exist
409 Conflict      - Duplicate, concurrency conflict
422 Unprocessable - Semantic validation error
429 Too Many      - Rate limited (+ Retry-After header)
500 Server Error  - Unhandled exception (never leak details)
```

The shared result-to-HTTP extension does the mapping from error kind to status. Do not construct `Results.Xxx(...)` / `TypedResults.Xxx(...)` directly in an endpoint unless it is an input guard or an infrastructural error the handler cannot anticipate (e.g. a `DbUpdateException` from a foreign-key violation). See [[error-handling]].

### Problem Details (RFC 9457)

```csharp
// Registered once in Program.cs — never per endpoint
builder.Services.AddProblemDetails(options =>
{
    options.CustomizeProblemDetails = ctx =>
    {
        ctx.ProblemDetails.Extensions["traceId"] = ctx.HttpContext.TraceIdentifier;
    };
});
```

Every failure body is Problem Details-shaped. The result-to-HTTP extension and the global exception handler both produce it; an endpoint that returns a bare string or an ad-hoc error object is a finding. Never put stack traces or exception messages in a production 500 body.

### Pagination

- One paging request shape and one paged response shape for the whole API (request: page/size, sort, filter; response: items + total count). Do not invent per-feature paging shapes.
- Page size has a server-side maximum. An unbounded list endpoint is a finding ([[performance]]).
- Paging, filtering and sorting happen in the database, not after materialisation ([[ef-core-mastery]]).
- Prefer keyset (cursor) pagination for large or append-heavy tables; offset paging is acceptable for UI grids with bounded data.

### Endpoint Shape and Handler Rules

The canonical file layout, handler signature, registration and attribute set live in the active API module ([[minimal-apis]]). Whatever the module, review every endpoint against these stack-neutral rules:

1. **Thin:** bind parameters → dispatch to the Application layer → map the result. Allowed extras: early input guards and infrastructural catch blocks.
2. **Dependencies by method parameter** (Minimal APIs) or constructor (controllers), never resolved from the service provider by hand.
3. **Bind explicitly** from route, query, body or form. No DTO transformation in the endpoint.
4. **Always accept and forward `CancellationToken`.**
5. **No business logic, no mapping, no validation** in the endpoint.
6. **No per-endpoint middleware or filters** without an explicit instruction. Cross-cutting concerns (auth, logging, correlation, size limits) live in the pipeline.
7. **File uploads**: size limits, content-type checks, and antiforgery handling as the framework requires (e.g. `.DisableAntiforgery()` on the route registration for token-authenticated APIs); stream large files instead of buffering them into memory.

### Validation

Validation has exactly one home. The active CQRS module defines where (for [[foreach-conduit]]: inside the Application handler, returned as a failure result, not via endpoint filters or pipeline behaviours). Review rules that hold everywhere:

- Input validation and business-rule validation both return a failure result mapped to 400/422 — never an exception.
- No validation duplicated in endpoint, handler and domain; the domain guards its own invariants, the handler validates input.
- The error message names the field and the rule, never internal identifiers.

### Client Mirror

When the UI or another service consumes the API through a typed client, every consumed endpoint has a client method whose route matches the server route exactly (path case, segments, trailing structure), and the client is updated **in the same change** as the endpoint. The active HTTP-client module defines the shape and location ([[refit]]: interfaces under `{{solution.paths.api_clients}}`). A UI project references the client interfaces, never the API project.

### API Versioning

```csharp
// Route-based versioning
var v1 = app.MapGroup("/api/v{version:apiVersion}").HasApiVersion(1.0);
var v2 = app.MapGroup("/api/v{version:apiVersion}").HasApiVersion(2.0);

v1.MapGet("/orders", GetOrdersV1RouteHandler.HandleAsync);
v2.MapGet("/orders", GetOrdersV2RouteHandler.HandleAsync);
```

- Keep the codebase's existing scheme (a fixed `/v1/` prefix is common). Introduce `/v2/` only for breaking changes; never silently change an existing route.
- Additive changes (new optional field, new endpoint) need no new version — see [[serialization]] for wire-compatibility rules.
- Deprecate before removing: announce, keep both versions through at least one release, then remove.

### OpenAPI

```csharp
// Program.cs — wired once
builder.Services.AddOpenApi();

// Per endpoint: enough metadata that the generated document is accurate
[Produces<OrderDto>]
[ProducesResponseType(StatusCodes.Status200OK)]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[EndpointSummary("Retrieves a specific order by its identifier.")]
[Tags("Orders")]
```

Every endpoint declares its response type(s), possible status codes, a summary and a tag matching its feature area. The active API module says whether the attribute or the fluent form (`.Produces<T>()`) is the convention; pick one and stay consistent.

### API Security Checklist

- [ ] Authentication on all non-public endpoints (`RequireAuthorization()` on the route group or route)
- [ ] Authorization (role/policy-based) per endpoint where applicable ([[authorization-layers]])
- [ ] Rate limiting (per user/IP/API key) on public and expensive endpoints
- [ ] Input validation in the one place the CQRS module defines (not scattered)
- [ ] Request size limits configured in the pipeline, not per endpoint
- [ ] CORS configured for known origins only
- [ ] HTTPS only (HSTS headers)
- [ ] No sensitive data in URLs (use headers/body)
- [ ] Audit logging for sensitive operations
- [ ] Resource-level checks: the caller may access *this* order, not just orders in general (IDOR)

### Idempotency

- `GET`, `PUT` and `DELETE` must be idempotent.
- `POST` endpoints that create resources guard against duplicate submission in the Application layer (check existence before insert, or accept a client-supplied idempotency key) and return a conflict failure, which maps to `409 Conflict`.
- Retries from clients (Polly, browser resubmits) must not double-apply side effects such as sending email or charging money.

### Content Negotiation and Serialization

```csharp
// Configured once in Program.cs — never per endpoint
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
    options.SerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
});
```

Request/response DTOs live in one shared contracts location (a models project or the Application layer, per [[clean-architecture]] and the overlay [[solution-structure]]). Do not define response shapes inside the API project or the HTTP-client project. Source-generated contexts and wire rules: [[serialization]].

## Examples

A review comment that applies the rules above:

```
Endpoints/Orders/Handlers/CancelOrderRouteHandler.cs:
- Builds `Results.NotFound()` by hand after inspecting the result → use the shared result-to-HTTP
  extension so the body is Problem Details and the status mapping stays in one place.
- Route `GET /v1/order/{id}/cancel` changes state → must be `POST`.
- Typed client method still points at the old route → update it in this PR.
```

## Trade-offs and Decisions

| Decision | Why | Cost |
|---|---|---|
| One shared result-to-HTTP mapping | Status codes stay consistent; endpoints stay one-liners | Unusual cases need an explicit, reviewed exception |
| Validation in one layer | No drift between three copies of a rule | Errors surface after dispatch, not at binding time |
| Route-prefix versioning | Visible, cacheable, trivial for clients | URLs change on breaking versions |
| Client mirror updated in the same change | Client and server never drift | Every API PR touches two projects |

## Related Files

- [[minimal-apis]] — endpoint file layout, route-handler shape, registration rules
- [[foreach-conduit]] — dispatchers and the result-to-HTTP mapping
- [[refit]] — typed client mirror
- [[error-handling]] — failure result vs exception, global exception handler
- [[serialization]] — STJ configuration and wire compatibility
- [[security-auth]], [[authorization-layers]] — authentication and layered authorization
- [[layer-boundaries]], [[clean-architecture]] — what may reference what
- [[code-review]] — the main review checklist
