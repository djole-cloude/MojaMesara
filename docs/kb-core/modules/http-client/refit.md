---
title: "HTTP client module — Refit"
category: "modules/http-client"
tags: [module, http-client, refit, api-client, ui, contract]
summary: "Rules for projects with stack.http_client = refit: every API endpoint the UI consumes is mirrored by a Refit interface method whose attribute matches the server route exactly, updated in the same change, registered through IHttpClientFactory, and its ApiException handled in the caller."
---

# HTTP client module — Refit

> **Project context.** Rules here are generic. Active stack modules (`project.yaml → stack`), project invariants and `overrides:` take precedence.

## Purpose

**Activation:** this module is active when `project.yaml → stack.http_client` is `refit`. Its *Hard rules* bind every change to an API endpoint that a client consumes and every change to `{{solution.projects.infrastructure_http_clients}}`.

Refit turns an annotated C# interface into an HTTP client at build time. In this architecture the Refit interfaces are the **only** way the UI (and integration tests that act like the UI) reach the API, so each interface is a hand-written mirror of the server's routes. When the mirror drifts, nothing fails at compile time; the UI gets a 404 or a silently empty value at runtime.

In code blocks, `Acme` stands for `{{solution.root_namespace}}`. The domain (`Order`, `Customer`) is a neutral example.

## Hard rules

1. **Refit mirror requirement.** Every endpoint the UI consumes has a matching method on a Refit interface in `{{solution.paths.api_clients}}`, named `I{Name}ApiClient`.
2. **Same change.** Adding, renaming or changing an endpoint (route, verb, parameters, body or return type) updates its Refit method in the same change. A PR that touches `{{solution.paths.endpoints}}` or `{{solution.paths.route_handlers}}` without the mirror is incomplete.
3. **The attribute mirrors the route exactly:** verb (`[Get]`, `[Post]`, `[Put]`, `[Delete]`), the full path including the version prefix and the group prefix, segment case, singular versus plural, and trailing structure. The route prefix follows the server's route group, not the interface name.
4. **Parameters mirror the server binding:** route parameters by the same name as the `{placeholder}`, query parameters by the same name as the server parameter, the body as the one unattributed complex parameter (or `[Body]`). The return type is the server's DTO.
5. **`CancellationToken cancellationToken = default` is the last parameter** of every method.
6. **DTOs come from the shared DTO project.** Never define a response shape inside the HTTP-client project or the API project.
7. **Clients are registered through `IHttpClientFactory`** (`AddRefitClient<T>()`), with the base address from configuration and the shared handlers (auth, credentials, resilience). Never `new HttpClient()` and never `RestService.For<T>(new HttpClient(...))` in app code.
8. **Callers handle `ApiException`.** A UI save path catches `Refit.ApiException`, extracts the Problem Details message and shows it; it never lets the exception escape to the error boundary.
9. **The UI depends on the interface,** never on the API project.

## Shapes

### Interface mirroring a route group

Server side (see [[minimal-apis]]): group `/v1/order`, routes `GET /{orderId:int}`, `POST /`, `DELETE /{orderId:int}`, `POST /search`.

```csharp
// {{solution.paths.api_clients}} with {Area} = Orders: IOrdersApiClient.cs
public interface IOrdersApiClient
{
    /// <summary>Retrieves an order by its identifier.</summary>
    [Get("/v1/order/{orderId}")]
    Task<OrderDto> GetOrderByIdAsync(
        int orderId,
        CancellationToken cancellationToken = default);

    [Post("/v1/order")]
    Task<OrderDto> SaveOrderAsync(
        OrderDto order,
        CancellationToken cancellationToken = default);

    [Delete("/v1/order/{orderId}")]
    Task DeleteOrderAsync(
        int orderId,
        bool softDelete = true,                         // query parameter, same name as the server's
        CancellationToken cancellationToken = default);

    [Post("/v1/order/search")]
    Task<PagedResult<OrderDto>> SearchOrdersAsync(
        PageRequest request,                            // body
        CancellationToken cancellationToken = default);
}
```

### Registration

```csharp
services.AddRefitClient<IOrdersApiClient>(refitSettings)
        .ConfigureHttpClient(c => c.BaseAddress = new Uri(apiOptions.BaseUrl))
        .AddHttpMessageHandler<AuthHeaderHandler>();     // or the cookie credentials handler for WASM
```

Use one `RefitSettings` with the same JSON options as the server (camelCase, string enums), so both sides serialise identically.

### Caller error handling (Blazor)

```csharp
try
{
    await OrdersApiClient.SaveOrderAsync(_order);
}
catch (ValidationApiException ex)                      // 400 with a Problem Details body
{
    ShowError(ex.Content?.Title ?? ex.Message);
}
catch (ApiException ex)
{
    ShowError(ExtractErrorMessage(ex));                // shared helper reading ex.Content
}
```

### Integration tests through the client

Integration and API tests drive the server through the same Refit interfaces (`RestService.For<IOrdersApiClient>(factory.CreateClient())` inside the test host is fine). A meta test that asserts every `I…ApiClient` interface is named in at least one API test guards the transport contract.

## Gotchas

| Symptom | Cause | Rule |
|---|---|---|
| 404 from a call that "looks right" | Singular versus plural, a missing version or group prefix, or different segment case between the attribute and the server route | Copy the full route from the Endpoints file; the group prefix wins over the interface name |
| A query parameter is always the default on the server | The Refit parameter name differs from the server parameter name | Use identical names, or `[AliasAs("...")]` |
| A complex object meant for the query string goes into the body (or the reverse) | Refit sends an unattributed complex parameter as the body | Mark query objects with `[Query]`; use `[Body]` when in doubt |
| `TypeError: Failed to fetch` only for large inputs | A variable-length id list in a URL path segment exceeded the server's segment limit | Send lists in a POST body |
| Cookie-authenticated calls return 401 from WASM cross-origin | The browser fetch was sent without credentials | Add a handler that sets `credentials: include` (`SetBrowserRequestCredentials`) for every client |
| An enum arrives as a number, or a property as `null` | Client and server JSON options differ | Share one serializer configuration |
| The UI keeps working against a removed endpoint in tests | The test substitutes the Refit interface, so the drift is invisible | Keep at least one API-level test per interface |

## Glossary

| Term | Meaning |
|---|---|
| **Refit** | A library that generates an HTTP client from an interface annotated with `[Get]`, `[Post]`, … |
| **API client interface** | `I{Name}ApiClient` in `{{solution.paths.api_clients}}`; the client-side mirror of a route group. |
| **Refit mirror** | The rule that each consumed endpoint has an identical client method. |
| **`ApiException`** | Thrown by Refit for a non-success status; `ValidationApiException` carries Problem Details. |
| **`RefitSettings`** | Serializer and URL options shared by all clients. |

## Review checklist

- [ ] Every new or changed endpoint has its client method in the same diff.
- [ ] Verb, full path, segment case and parameter names match the server.
- [ ] `CancellationToken cancellationToken = default` last.
- [ ] Return type is the server's DTO from the shared DTO project.
- [ ] Registration through `AddRefitClient`; no direct `HttpClient`.
- [ ] Callers catch `ApiException` and show the message.
- [ ] API-level test covers the interface.

## Trade-offs and Decisions

- **Why hand-written mirrors instead of generated clients?** The interfaces stay readable and reviewable, and the UI depends on a small, stable surface. The cost is drift, which the same-change rule and the API-level tests contain.
- **Why only through Refit?** One place for auth handlers, serialisation and resilience; the UI never knows the transport details.

## Related Files

- [[minimal-apis]] — the server routes these interfaces mirror.
- [[blazor-wasm]] — the main consumer.
- [[external-integrations]] — outbound clients to third parties (a different concern).
- [[serialization]] — JSON wire-format rules.
