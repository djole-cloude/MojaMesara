---
title: "API module — Minimal APIs"
category: "modules/api"
tags: [module, api, minimal-api, endpoints, route-handlers, openapi]
summary: "Rules for projects with stack.api = minimal-apis: per-feature Endpoints file plus one static route handler per route, a handler body of bind, dispatch and result.ToHttpResult(), Map*Routes for private helpers, OpenAPI metadata, and the two blessed exceptions."
---

# API module — Minimal APIs

> **Project context.** Rules here are generic. Active stack modules (`project.yaml → stack`), project invariants and `overrides:` take precedence.

## Purpose

**Activation:** this module is active when `project.yaml → stack.api` is `minimal-apis`. Its *Hard rules* then bind every change to `{{solution.projects.api}}`.

The API project is a thin HTTP shell. Endpoints are grouped per feature, each route points at a static route handler, and a route handler only binds parameters, dispatches to the Application layer and maps the result. Business logic, mapping and validation belong to the Application handler (see the module for `{{stack.cqrs}}`). REST design in general (URLs, status codes, idempotency, security) is in [[api-design]].

In code blocks, `Acme` stands for `{{solution.root_namespace}}`. The domain (`Order`, `Customer`) is a neutral example.

## Hard rules

1. **Minimal APIs only.** No controllers, no `[ApiController]`, no `ControllerBase`, no MVC routing. A third-party component that genuinely needs controllers is the only exception, isolated and recorded in `overrides:`.
2. **Layout per feature:** `{{solution.paths.endpoints}}` holds one `Map{Feature}Endpoints` extension method; each route has its own handler at `{{solution.paths.route_handlers}}`.
3. **Route handler shape:** an `internal static` class with `internal static async Task<IResult> HandleAsync(...)`.
4. **Handler body = bind → dispatch → `return result.ToHttpResult();`.** Nothing else: no business logic, no mapping, no validation, no branching on the result, no hand-built `Results.Xxx(...)` / `TypedResults.Xxx(...)` for a dispatched outcome. An architecture test should fail on hand-rolled HTTP shapes.
5. **Dependencies come in as method parameters** (`IQueryDispatcher`, `ICommandDispatcher`, `HttpRequest`, …), never as fields or properties.
6. **Bind** from route (`int orderId`), query string (`int? customerId`), body (`[FromBody] OrderDto dto`) or form (`IFormFile file`). No DTO transformation in the handler.
7. **Always accept and forward `CancellationToken`.**
8. **OpenAPI metadata on every handler:** the generic `[ProducesResponseType<TDto>(StatusCodes.Status200OK)]` (plus the error statuses the endpoint can return) and `[EndpointSummary("…")]`. The OpenAPI tag is applied **once** on the route group with `.WithTags("…")`, not per handler.
9. **Private helpers in an Endpoints class are never named `Map*Endpoints`.** Endpoint registration invokes every static `Map*Endpoints` method by reflection, so a helper with that name is registered twice (`AmbiguousMatchException` at startup). Name helpers `Map*Routes`.
10. **Register a new group through the existing registration call** (`app.MapEndpoints()` or its local equivalent). Read the surrounding code; do not re-architect the wiring.
11. **File-upload routes** add `.DisableAntiforgery()` on the route registration, and a per-route request size limit when the global cap is too small.
12. **Routes:** lowercase, kebab-case for multi-word segments, under the existing version prefix. Introduce a new version only for a breaking change; never silently change an existing route.
13. **No per-endpoint middleware or filters** without explicit instruction. Cross-cutting concerns live in the API's middleware. Problem Details, JSON options and OpenAPI are registered once in `Program.cs`.
14. **When `stack.http_client` is `refit`**, every endpoint the UI consumes is mirrored by a Refit method in the same change (see [[refit]]).

### Blessed exceptions to rule 4

A route handler may call a service directly (no dispatcher) **only** in one of these two families. Everything else that reads or writes domain state or persistence goes through CQRS.

1. **Auth, cookie and `HttpContext` transport.** Login, token refresh, external login and callback, logout, current-user, cookie issuance. Cookies and `HttpContext` are transport state the Application layer does not have; the domain work (credential validation, token rotation) is still delegated to an auth service. The handler only marshals transport to service.
2. **Stateless integration passthrough.** Handlers that forward to an external lookup or an integration's own configuration (OAuth callback, webhook-subscription admin, a VAT-number validation, a connection-status probe) and touch **no domain state and no persistence**.

The boundary is "does it touch domain state or persistence?", not "does it call an external service?". An integration operation that writes domain state is a dispatched command. When in doubt, dispatch. The architecture test that enforces rule 4 encodes these two families as its allow-list; a handler injecting a repository, a `DbContext` or a domain service outside them fails the build.

## Shapes

### `{Feature}Endpoints.cs`

```csharp
// {{solution.paths.endpoints}} with {Feature} = Orders
using Acme.Api.Endpoints.Orders.Handlers;

namespace Acme.Api.Endpoints.Orders;

internal static class OrdersEndpoints
{
    private const string RouteGroup = "/order";

    internal static void MapOrdersEndpoints(this IEndpointRouteBuilder app)
    {
        var routes = app.MapGroup(RouteGroup).WithTags("Orders");

        routes.MapGet("/{orderId:int}", GetOrderByIdRouteHandler.HandleAsync);
        routes.MapPost("/", SaveOrderRouteHandler.HandleAsync);
        routes.MapDelete("/{orderId:int}", DeleteOrderRouteHandler.HandleAsync);

        MapAttachmentRoutes(routes);   // a helper: Map*Routes, never Map*Endpoints
    }

    private static void MapAttachmentRoutes(RouteGroupBuilder routes)
    {
        routes.MapPost("/attachment/upload", UploadOrderAttachmentRouteHandler.HandleAsync)
              .DisableAntiforgery()
              .WithMetadata(new RequestSizeLimitAttribute(12L * 1024 * 1024));
    }
}
```

### Query route handler

```csharp
// {{solution.paths.route_handlers}} with {Verb}{Subject} = GetOrderById
namespace Acme.Api.Endpoints.Orders.Handlers;

internal static class GetOrderByIdRouteHandler
{
    [ProducesResponseType<OrderDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [EndpointSummary("Retrieves an order by its identifier.")]
    internal static async Task<IResult> HandleAsync(
        int orderId,
        IQueryDispatcher dispatcher,
        CancellationToken cancellationToken)
    {
        var result = await dispatcher.QueryAsync(new GetOrderByIdQuery(orderId), cancellationToken);
        return result.ToHttpResult();
    }
}
```

### Command route handler

```csharp
internal static class DeleteOrderRouteHandler
{
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [EndpointSummary("Deletes an order. softDelete=true deactivates it instead.")]
    internal static async Task<IResult> HandleAsync(
        int orderId,
        ICommandDispatcher dispatcher,
        bool softDelete = true,
        CancellationToken cancellationToken = default)
    {
        var result = await dispatcher.SendAsync(new DeleteOrderCommand(orderId, softDelete), cancellationToken);
        return result.ToHttpResult();
    }
}
```

A "still referenced by other rows" case is a business outcome: the Application handler checks it and returns `Error.Conflict(...)`. Do not catch `DbUpdateException` in the route handler to build a 400; that is a hand-rolled HTTP shape.

### `ToHttpResult()` mapping

| Result | HTTP |
|---|---|
| `Success(value)` | 200 OK |
| `Success()` (no payload) | 204 No Content (or 200, per the project's extension) |
| `Success(null)` | 200 with null body (lookup queries only) |
| `Failure(Error.Validation)` / named code | 400 |
| `Failure(Error.NotFound)` | 404 |
| `Failure(Error.Conflict)` | 409 |
| Other failure kinds | 422 / 500 per the extension |
| Unhandled exception | Global exception handler → Problem Details, no stack trace |

If a feature needs a mapping the extension does not provide, surface it and extend the extension; do not invent an ad-hoc result in one handler.

### Global wiring (once, in `Program.cs`)

```csharp
builder.Services.AddProblemDetails(o =>
    o.CustomizeProblemDetails = ctx => ctx.ProblemDetails.Extensions["traceId"] = ctx.HttpContext.TraceIdentifier);
builder.Services.AddOpenApi();
builder.Services.ConfigureHttpJsonOptions(o =>
{
    o.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
    o.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

app.MapEndpoints();   // reflection over every static Map*Endpoints
```

### Paged lists

Use the project's single paging request and response shape for every paged list endpoint; never invent a per-endpoint paging contract. A paged list usually binds the page request from the body of a POST.

## Gotchas

| Symptom | Cause | Rule |
|---|---|---|
| `AmbiguousMatchException` or duplicate routes at startup | A private helper named `Map*Endpoints` is picked up by the reflection-based registration and mapped twice | Name helpers `Map*Routes` |
| The route-handler-shape architecture test fails | The handler branches on the result and returns `TypedResults.Ok(...)` / `BadRequest(...)` itself | Move the decision into the Application handler; the route handler only returns `result.ToHttpResult()` |
| The browser shows `TypeError: Failed to fetch`, nothing in the app log, only for large inputs | A variable-length id list sent as one URL path segment; IIS / HTTP.sys rejects a decoded segment over 260 characters with its own 400 before the app runs | Never put a variable-length list in a route segment; expose a scoped endpoint or send a POST body |
| OpenAPI shows an endpoint under the wrong tag, or twice | A per-handler `[Tags]` competes with the group's `.WithTags` | Tag once, on the group |
| An upload fails with 400 antiforgery or 413 | `.DisableAntiforgery()` or the per-route size limit is missing | Add both on the route registration |
| The UI calls a route that returns 404 after a rename | The server route changed but the client mirror did not | Update the client interface in the same change ([[refit]]) |
| A user id resolves to 0 | The code read a standard claim type the token does not carry | Use the project's claim helper for the current user; never read raw claim types in handlers |

## Glossary

| Term | Meaning |
|---|---|
| **Endpoints class** | `{Feature}Endpoints`: one static `Map{Feature}Endpoints(this IEndpointRouteBuilder)` that maps a route group. |
| **Route handler** | `{Verb}{Subject}RouteHandler`: a static class with one `HandleAsync`, the delegate a route points to. |
| **Route group** | `app.MapGroup(prefix)`; carries the shared prefix, tag, auth policy. |
| **`ToHttpResult()`** | Extension that turns a `{{stack.type_names.result_type}}` into an `IResult`. |
| **Blessed exception** | One of the two handler families allowed to skip the dispatcher (auth transport, stateless passthrough). |
| **Problem Details** | RFC 9457 error body, produced centrally. |

## Review checklist

- [ ] No controller or MVC type added.
- [ ] Endpoints file and handler file at the configured paths; handler `internal static`, `HandleAsync` returns `Task<IResult>`.
- [ ] Handler body is bind → dispatch → `result.ToHttpResult()`; no branching, mapping or validation.
- [ ] Dependencies are method parameters; `CancellationToken` accepted and forwarded.
- [ ] `[ProducesResponseType<T>]` and `[EndpointSummary]` present; tag on the group only.
- [ ] No private helper named `Map*Endpoints`.
- [ ] Upload routes: `.DisableAntiforgery()` and a size limit.
- [ ] Route is lowercase kebab-case under the version prefix; no existing route changed silently.
- [ ] A direct service call is one of the two blessed families, and touches no domain state.
- [ ] Client mirror updated in the same change when `stack.http_client` is set.
- [ ] Auth: the group or route carries the right authorization (see [[authorization-layers]]).

## Trade-offs and Decisions

- **Why one handler class per route?** Each route is a small, greppable unit with its own OpenAPI metadata; the Endpoints file stays a readable route table.
- **Why ban result branching in the handler?** One mapping (`ToHttpResult`) means one place to fix HTTP semantics, and the architecture test can enforce the shape mechanically.
- **Why generic `[ProducesResponseType<T>]` and the tag on the group?** It removes duplicated metadata per handler. Older code may still carry `[Produces<T>]` plus a per-handler `[Tags]`; match the newer shape in new code and do not churn old files.

## Related Files

- [[api-design]] — REST design, status codes, security checklist.
- [[foreach-conduit]] — the dispatchers and `ValueResult<T>`.
- [[refit]] — the client mirror requirement.
- [[error-handling]] — the global exception handler and the two-path model.
- [[authorization-layers]] — where authorization is enforced.
- [[layer-boundaries]] — what the API project may reference.
