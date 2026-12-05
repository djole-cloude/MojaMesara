---
title: "Realtime module — SignalR"
category: "modules/realtime"
tags: [module, realtime, signalr, hub, presence, notifications, websocket]
summary: "Rules for projects with stack.realtime = signalr: one authorized hub with named groups, Application-side notifier abstractions with no-op defaults, best-effort post-commit pushes, an IDOR guard on every group join, a shared client connection, and the scale-out backplane."
---

# Realtime module — SignalR

> **Project context.** Rules here are generic. Active stack modules (`project.yaml → stack`), project invariants and `overrides:` take precedence.

## Purpose

**Activation:** this module is active when `project.yaml → stack.realtime` is `signalr`. Its *Hard rules* bind the hub, every notifier and every client subscription.

SignalR pushes "something changed" to connected users: another user edited the record you have open, a chat message arrived, a background job failed, a reminder is due. It is an **accelerator**, never the source of truth: every pushed fact is also reachable over REST. The project's concrete hub messages, groups and client handlers are overlay content (a table of message, sender, client handler, end-to-end status).

In code blocks, `Acme` stands for `{{solution.root_namespace}}`. The domain (`Order`, `WorkOrder`) is a neutral example.

## Hard rules

1. **One hub per application** (for example `/hubs/app`), `[Authorize]`, carrying every live surface. Message names namespace the concerns. A second hub needs an architect decision.
2. **Groups are named by a single helper** (`AppHub.OrderGroup(id)`, `UserGroup(id)`), never by string concatenation at call sites. Renaming the domain does not rename a group unless both sides change together.
3. **Every group join is authorized server-side (IDOR guard).** `JoinOrder(orderId)` loads the record's scope and checks it against the caller's claims; an empty scope claim means no access, never "all".
4. **The Application layer publishes through notifier interfaces** (`IRealtimeOrderNotifier`) defined in `{{solution.projects.application}}`, with a **no-op default** registered by persistence or Application. The SignalR implementation lives in the API project and is registered so it wins over the default (registered first with `TryAdd` defaults, or replacing them explicitly).
5. **Pushes are best-effort and post-commit.** A notifier is called after the save succeeded; a hub failure is logged and swallowed and never fails or rolls back the save.
6. **Every server message has a client handler.** Adding a notifier without the client subscription ships a server-only channel nobody sees. Update the overlay's message table in the same change.
7. **One shared client connection** per user session: a scoped client service with `WithAutomaticReconnect`, an idempotent `EnsureStartedAsync` (semaphore-gated), and pages that join and leave groups but never dispose the shared connection.
8. **Realtime never breaks a page.** Client start-up failures are logged and swallowed; the page works without live updates.
9. **The client filters its own echoes** (originator id in the payload) before showing "changed by someone else".
10. **Authentication rides the same mechanism as REST.** For a cookie-authenticated WASM client cross-origin, the hub connection's HTTP handler must send credentials, or negotiate returns 401.
11. **Scale-out** uses a backplane (Redis) and sticky sessions at the load balancer; presence or connection state shared across instances is tracked per instance and expires with the instance heartbeat.

## Shapes

### Notifier abstraction and implementation

```csharp
// Application: the abstraction plus a no-op default
public interface IRealtimeOrderNotifier
{
    Task NotifyOrderChangedAsync(int orderId, int changedByUserId, CancellationToken ct);
}

internal sealed class NoOpOrderNotifier : IRealtimeOrderNotifier
{
    public Task NotifyOrderChangedAsync(int orderId, int changedByUserId, CancellationToken ct) => Task.CompletedTask;
}

// API: the SignalR implementation
internal sealed partial class SignalROrderNotifier(
    IHubContext<AppHub> hub,
    ILogger<SignalROrderNotifier> logger) : IRealtimeOrderNotifier
{
    public async Task NotifyOrderChangedAsync(int orderId, int changedByUserId, CancellationToken ct)
    {
        try
        {
            await hub.Clients.Group(AppHub.OrderGroup(orderId))
                .SendAsync("OrderChanged", new OrderChangedMessage(orderId, changedByUserId), ct);
        }
        catch (Exception ex)
        {
            LogPushFailed(logger, orderId, ex);           // best-effort: never fail the caller
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Realtime push failed for order {OrderId}")]
    private static partial void LogPushFailed(ILogger logger, int orderId, Exception ex);
}
```

### Hub with an IDOR-guarded join

```csharp
[Authorize]
public sealed class AppHub(IOrderScopeLookup scopeLookup) : Hub
{
    public static string OrderGroup(int orderId) => $"order-{orderId}";
    public static string UserGroup(int userId) => $"user-{userId}";

    public override async Task OnConnectedAsync()
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, UserGroup(Context.User!.GetUserId()));
        await base.OnConnectedAsync();
    }

    public async Task JoinOrder(int orderId)
    {
        var siteId = await scopeLookup.GetSiteIdAsync(orderId, Context.ConnectionAborted);
        if (siteId is null || !Context.User!.GetAllowedSiteIds().Contains(siteId.Value))
        {
            throw new HubException("Not allowed.");
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, OrderGroup(orderId));
    }
}
```

### Client connection (Blazor)

```csharp
_connection = new HubConnectionBuilder()
    .WithUrl(new Uri(apiBase, "hubs/app"), o =>
        o.HttpMessageHandlerFactory = inner => new CredentialsHandler(inner))   // cookie cross-origin
    .WithAutomaticReconnect()
    .Build();

_connection.On<OrderChangedMessage>("OrderChanged", m =>
{
    if (m.ChangedByUserId != _currentUserId) { OrderChanged?.Invoke(m.OrderId); }
});
```

Subscriptions live in scoped UI state services, not in pages, so a page can come and go without losing a channel. Re-claim missed state (reminders, unread counts) on `Reconnected`.

### Adding a realtime surface

1. Define `IRealtime{X}Notifier` in Application with a no-op default.
2. Implement `SignalR{X}Notifier` in the API; register it in the realtime registration so it wins.
3. Call the notifier after the commit in the handler.
4. Subscribe on the client in a scoped state service and render the result.
5. Add the row to the overlay's message table, with "end-to-end" checked.

## Gotchas

| Symptom | Cause | Rule |
|---|---|---|
| Negotiate returns 401 from WASM; chat, badges and presence silently dead | Cross-origin negotiate without credentials, so the auth cookie is dropped | Wrap the connection's handler so requests send `credentials: include` |
| A server-side cancel of a client-result invocation looks like a transport failure | It surfaces as `HubException("Invocation canceled by the server.")`, not `OperationCanceledException` | Map the `HubException` explicitly |
| A relay or server-to-client call right after `StartAsync` is lost | `StartAsync` returns before the hub registered the connection (groups, connection map) | Wait for an explicit registration signal before relaying |
| A notifier exists, nothing shows in the UI | No client subscription for that message name | Rule 6; keep the overlay message table current |
| The real notifier never runs | The no-op default was registered after (or instead of) the SignalR implementation | Register defaults with `TryAdd`, the real implementation first, or replace explicitly |
| Users on one instance do not see pushes from another | No backplane in a multi-instance deployment | Configure the Redis backplane and sticky sessions |
| Presence shows users online after an instance crash | Connection state was tracked without instance expiry | Track `{instanceId}:{connectionId}` and drop entries when the instance heartbeat expires; only one leader sweeps |
| A save fails because a push failed | The notifier propagated the exception | Best-effort: catch, log, continue |

## Glossary

| Term | Meaning |
|---|---|
| **Hub** | The server endpoint clients connect to; methods callable by clients. |
| **Group** | A named set of connections addressed together (`order-{id}`, `user-{id}`). |
| **Notifier** | Application-side abstraction a handler calls to push a change. |
| **Backplane** | The message bus (Redis) that fans hub messages out across instances. |
| **Sticky session** | Load-balancer affinity so negotiate and the WebSocket hit the same instance. |
| **Presence** | Online / away / do-not-disturb state derived from connections and activity. |
| **Client result** | A server-to-client invocation that awaits a return value. |

## Review checklist

- [ ] New message has both a server sender and a client handler; overlay table updated.
- [ ] Notifier called after commit; failures swallowed and logged.
- [ ] Group names through the helper; every join authorized against claims.
- [ ] Application references only the notifier interface; no-op default present.
- [ ] Client uses the shared connection; no page disposes it.
- [ ] Own echoes filtered on the client.
- [ ] Scale-out: backplane and sticky sessions considered for multi-instance deployments.

## Trade-offs and Decisions

- **One hub, many concerns:** one connection per user beats one per feature (connection count, auth, reconnect handling).
- **Best-effort by design:** a hub outage can never fail a save. The price is silent degradation, which the end-to-end message table and review checklist exist to catch.
- **Notifier abstraction:** Application stays free of SignalR and testable with substitutes.

## Related Files

- [[background-jobs]] — leader leases for sweeps (presence, reminders) in scale-out.
- [[caching]] — Redis and multi-instance invalidation.
- [[authorization-layers]] — the claims the IDOR guard checks.
- [[blazor-wasm]] — the client side.
- [[rabbitmq]] — asynchronous work whose outcome is pushed here.
