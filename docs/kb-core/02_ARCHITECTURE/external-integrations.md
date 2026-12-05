---
title: "External Integrations"
category: "architecture/integrations"
tags: [architecture, integrations, vendors, ports-and-adapters, domain-events, resilience]
summary: "Each third-party system gets its own Infrastructure.External.* project plus one Shared plumbing project; Application talks to them only through interfaces it declares itself, with a vendor-neutral abstraction where a vendor may be swapped, and side effects run after the local commit."
---

# External Integrations

## Purpose

Most products integrate with third-party systems: accounting, payment, e-invoicing, validation services, partner exchanges. To keep handlers testable and the Application layer free of vendor concerns, each external system sits behind an Application-layer interface and is implemented in its own project. The project's vendor list, with a one-liner per vendor and links to per-vendor docs, lives in the overlay `external-integrations.md`, which extends this file.

`Acme` in code blocks stands for `{{solution.root_namespace}}`.

## Core Concepts

- **One project per third party:** `Acme.Infrastructure.External.{Vendor}`. It holds the vendor SDK or typed HTTP client, DTOs of the vendor's wire format, auth and token handling, and the adapter that implements the Application interface.
- **One Shared project:** `Acme.Infrastructure.External.Shared` for cross-vendor plumbing only (a cached-token service base class, resilience registration helpers). No vendor-specific code.
- **Interfaces live in Application.** The Application layer declares what it needs (`IPaymentGateway`, `IVatNumberValidator`). The vendor project implements it. Application never references a vendor project.
- **Two interface styles:**

| Style | When | Shape |
|---|---|---|
| Per-vendor interface | The vendor is a stable single choice | `IVatNumberValidator` implemented by one vendor project |
| Vendor-neutral abstraction | The vendor may be swapped, or two may coexist (per tenant, per region) | `Application/Abstractions/{Capability}/`: neutral contracts (`IErpCustomerSync`, `IErpOrderSync`) and neutral snapshots; each vendor project implements them |

- A vendor adapter may implement **both** a vendor-specific interface (for vendor-only callers such as inbound webhook handlers) and the neutral one, registered against the same scoped instance.
- Handlers depend on the interface, never on the vendor project, the raw HTTP client or the SDK.

## How It Works

### Side effects after the local commit

A write that must reach an external system is **event-driven**, not an inline call in the command handler:

1. The handler saves locally. The aggregate raises a domain event that asks for the sync (`order.RequestErpSync()`).
2. The unit of work commits, then dispatches the event.
3. An event handler in Application resolves the interface and pushes.
4. On failure, the event handler surfaces the problem to the operator (a realtime notification, a visible status, a retry queue). It does **not** roll back the local save and does not turn the original request into a 4xx.

```csharp
// Acme.Application/Orders/EventHandlers/OrderErpSyncEventHandler.cs
internal sealed class OrderErpSyncEventHandler(
    IErpOrderSync erpOrderSync,
    IOperatorNotifier notifier,
    ILogger<OrderErpSyncEventHandler> logger)
    : IDomainEventHandler<OrderErpSyncRequestedEvent>
{
    public async Task HandleAsync(OrderErpSyncRequestedEvent domainEvent, CancellationToken ct = default)
    {
        var result = await erpOrderSync.PushAsync(domainEvent.OrderId, ct).ConfigureAwait(false);

        if (result.IsSuccess)
        {
            return;
        }

        logger.LogWarning("ERP sync failed for order {OrderId}: {Error}", domainEvent.OrderId, result.Error);
        await notifier.NotifySyncFailedAsync(domainEvent.RequestedBy, domainEvent.OrderId, ct).ConfigureAwait(false);
    }
}
```

The domain-event handler interface name comes from the project's domain conventions; the result type is `{{stack.type_names.result_type}}`.

### Resilience

- Register vendor HTTP clients through `IHttpClientFactory` (never `new HttpClient()`; `conventions.forbidden_patterns` usually enforces it) with a standard resilience handler: bounded retries on transient failures, a timeout, a circuit breaker.
- **Exclude 429 (Too Many Requests) from retry and from the circuit breaker.** Retrying a throttle makes it worse, and counting it opens the breaker, which then fails every call to that vendor. Honour `Retry-After` and defer the work instead (re-queue the message, reschedule the job).
- Inbound handlers fed by a message broker defer on throttling or an open breaker rather than dead-lettering.
- Tokens: obtain per instance and cache until shortly before expiry, unless the vendor rotates refresh tokens, in which case store the token centrally and refresh under a lock (see [[caching]]).

### Feature switches

A vendor push behind a configuration switch must log clearly when the switch is off. A missing switch that silently means "off" makes a sync stop after a deploy with no error anywhere. Check the switches in the deployment checklist.

### Inbound traffic

Webhooks and callbacks from vendors arrive at a dedicated endpoint (often a separately exposed host), are validated (signature, allowlist), and are handed to the internal system through a queue rather than processed inline. The topology is a project concern documented in the overlay; the broker rules are in the module for `{{stack.messaging}}`.

## Examples

| Need | Do |
|---|---|
| Validate a VAT number on save | `IVatNumberValidator` in Application, implemented in `Acme.Infrastructure.External.VatService`; handler calls the interface |
| Push orders to accounting, provider may change | `Application/Abstractions/Erp/IErpOrderSync`; one adapter per accounting vendor; DI binds the active one |
| Add a second accounting vendor | New vendor project implementing the same neutral interfaces; register under its concrete type until a provider switch binds it |
| Call the vendor from a handler "just this once" | Rejected: add or extend the interface |

## Trade-offs and Decisions

- **One project per vendor.** Vendor SDKs bring their own packages, versions and quirks. Isolation keeps the Application package graph small and stops one vendor upgrade from rippling.
- **Interfaces in Application, not in the vendor project.** The interface is part of the Application contract; the implementation is a detail.
- **Neutral abstraction only where it pays.** It is worth it where a second vendor is plausible. For stable single-vendor choices the extra indirection is not justified; a per-vendor interface is enough and can be lifted to a neutral one later.
- **Event-driven side effects.** The local save's success is decoupled from vendor availability, and failure reporting is consistent for every command that requests a sync.

## Related Files

- [[layer-boundaries]]
- [[clean-architecture]]
- [[caching]]
- [[background-jobs]]
- [[domain-conventions]]
