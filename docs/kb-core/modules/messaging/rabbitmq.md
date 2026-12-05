---
title: "Messaging module — RabbitMQ"
category: "modules/messaging"
tags: [module, messaging, rabbitmq, amqp, quorum-queues, dead-letter, consumers]
summary: "Rules for projects with stack.messaging = rabbitmq: topology declared idempotently in code, topic exchange with per-event queues and a dead-letter exchange, a prefetch on every consumer, retry-once-then-dead-letter, deferral by republish, and a self-healing consumer loop."
---

# Messaging module — RabbitMQ

> **Project context.** Rules here are generic. Active stack modules (`project.yaml → stack`), project invariants and `overrides:` take precedence.

## Purpose

**Activation:** this module is active when `project.yaml → stack.messaging` is `rabbitmq`. Its *Hard rules* bind every publisher, consumer and topology change.

RabbitMQ carries asynchronous work between processes: inbound webhooks from a public intake to the internal API, background jobs that cross a network boundary, events between bounded parts of the system. This module holds the generic topology, consumer and recovery rules. The project's concrete exchanges, queues, routing keys, virtual hosts and broker hosting are overlay content (an architecture file plus an operations runbook).

In code blocks, `Acme` stands for `{{solution.root_namespace}}`. The domain (`Order`, `Customer`) is a neutral example.

## Hard rules

1. **Topology is declared in code, idempotently,** by one class per topology (an `IRabbitMqTopology` implementation) that is the single source of truth. Consumers call it on start-up; integration tests call it against a real broker. No manual pre-creation in the management UI.
2. **Declaration arguments never change in place.** Declaring an existing exchange or queue with different arguments raises `PRECONDITION_FAILED`. A change of type or arguments is a new name plus a migration (drain the old queue, then delete it).
3. **Default shape:** a durable **topic** exchange for routing, one durable queue per event type bound by its routing key, and a **fanout dead-letter exchange** (`x-dead-letter-exchange`) with one dead-letter queue for manual inspection. Routing keys are constants in one class, never string literals at call sites.
4. **Quorum queues** for anything that must survive a node loss.
5. **Every consumer sets a prefetch** (`basic.qos`, `global: false`; quorum queues reject a global prefetch). Without it a quorum queue hands the consumer a credit of 2000 messages.
6. **Delivery policy:** a handler failure or timeout is retried **once**, then the message goes to the dead-letter queue. A malformed or null body is dead-lettered at once. Ack only after the handler finished.
7. **Throttling is deferral, not failure.** A handler that hits a rate limit or an open circuit breaker throws a dedicated deferral exception; the consumer republishes the message unchanged to the tail of its own queue (fresh delivery count), acks the original and pauses. If the republish fails, requeue the original. Deferral never dead-letters.
8. **A handler has a timeout.** A call that outlives it counts as a failed attempt; its token is cancelled so one hung call cannot hold the channel.
9. **Consumers heal themselves.** On a broker `basic.cancel`, a channel shutdown or a connection drop, the consumer logs a warning, disposes the old channel and connection, waits and subscribes again. When the client library's automatic recovery is off, this loop is the only recovery path, so it must exist.
10. **A stall watchdog** reconnects when no handler is running, nothing was delivered for a window, and a handled queue holds ready messages.
11. **Handlers are idempotent.** Redelivery after a crash, a timeout or a deferral is normal; the second delivery must not double-write.
12. **Handlers stay vendor-neutral at the Application boundary.** The message handler abstraction lives in Application; the transport (consumer, publisher, options) lives in an Infrastructure queues project; vendor-specific handlers live in the vendor's integration project ([[external-integrations]]).
13. **Environments are isolated by virtual host** (or separate brokers); a test publisher can never reach a production consumer.
14. **Publishing happens after the database commit** (or through an outbox) when the message describes a state change; never publish an event for a transaction that may still roll back.

## Shapes

### Topology

```csharp
internal sealed class OrderEventsTopology(IOptions<RabbitMqOptions> options) : IRabbitMqTopology
{
    public async Task DeclareAsync(IChannel channel, CancellationToken ct)
    {
        var exchange = options.Value.ExchangeName;
        var dlx = exchange + options.Value.DeadLetterSuffix;              // e.g. ".dlx"

        await channel.ExchangeDeclareAsync(exchange, ExchangeType.Topic, durable: true, autoDelete: false, cancellationToken: ct);
        await channel.ExchangeDeclareAsync(dlx, ExchangeType.Fanout, durable: true, autoDelete: false, cancellationToken: ct);
        await channel.QueueDeclareAsync(dlx, durable: true, exclusive: false, autoDelete: false, cancellationToken: ct);
        await channel.QueueBindAsync(dlx, dlx, routingKey: "#", cancellationToken: ct);

        foreach (var key in OrderRoutingKeys.All)                         // "order.updated", "order.deleted", ...
        {
            await channel.QueueDeclareAsync(key, durable: true, exclusive: false, autoDelete: false,
                arguments: new Dictionary<string, object?>
                {
                    ["x-queue-type"] = "quorum",
                    ["x-dead-letter-exchange"] = dlx,
                }, cancellationToken: ct);
            await channel.QueueBindAsync(key, exchange, key, cancellationToken: ct);
        }
    }
}
```

### Consumer settings

| Setting (`RabbitMq:` section) | Typical default | Effect |
|---|---|---|
| `PrefetchCount` | 10 | `basic.qos` per consumer |
| `HandlerTimeoutSeconds` | 300 (0 = off) | Longer calls are a failed attempt |
| `StallWindowSeconds` | 300 (0 = off) | Watchdog window before a forced reconnect |
| `ExchangeName`, `DeadLetterSuffix` | per project | Names of the topic exchange and its DLX |

### Per-delivery decision

```
deliver ─► handler OK ─────────────────────────► ack
        ├► handler throws DeferredException ──► republish to own queue tail, ack, pause (1 s .. 5 min)
        ├► handler fails / times out, 1st try ─► nack requeue (retry once)
        ├► handler fails / times out, 2nd try ─► nack no-requeue ─► DLX ─► dead-letter queue
        └► body malformed / null ──────────────► nack no-requeue ─► DLX
```

Deliveries on one channel are handled one at a time, so a pause or a pacing wait slows the whole consumer by design.

### Public intake pattern

When the internal API is not reachable from the internet (VPN, private network), a separate minimal intake API in the DMZ receives webhooks, validates their signature (HMAC), publishes each event to the broker and returns. It has no database, no user auth and no vendor credentials. The internal API consumes from the same broker and runs all business logic.

```
Vendor ──HTTPS──► Acme.Api.Public (DMZ) ──AMQP──► RabbitMQ ──AMQP──► Acme.Api (internal)
                  validate signature, publish                        handlers, DB writes
```

The intake and the internal API must agree on the shared secret and the virtual host per environment; that coordination is an operations runbook in the overlay.

## Gotchas

| Symptom | Cause | Rule |
|---|---|---|
| A queue holds thousands of ready messages, 0 unacked, one active consumer, deliver rate 0, and the app logs nothing | A quorum queue gave a consumer without `basic.qos` a credit of 2000; processed one by one they outlived the broker's consumer timeout (30 minutes by default), were returned, and the credit was never refilled | Set a prefetch on every consumer and run the self-healing loop (hard rules 5 and 9) |
| A queue fills and nothing consumes it | The consumer subscribes only to queues that have a registered handler; the publisher publishes to a queue without one | Register a handler, or stop publishing to that routing key; alert on queue depth |
| Start-up fails with `PRECONDITION_FAILED` | A declaration changed the arguments of an existing queue or exchange | New name plus a drain-and-delete migration |
| A burst of rate-limit responses dead-letters valid messages | The throttled handler failed like any error and was retried into the DLQ; a circuit breaker counted the 429s and opened for everything | Exclude 429 from retry and breaker counts; defer instead (hard rule 7) |
| Duplicate rows after a broker restart | A non-idempotent handler saw a redelivery | Make handlers idempotent (natural key or processed-message table) |
| Dead-lettered messages go unnoticed for weeks | No alert on the dead-letter queue depth | Add a depth alert; document the manual replay procedure |
| A consumer silently stops after a broker node failover | Automatic recovery is off and the reconnect loop is missing or swallowed an exception | Keep the reconnect loop and log every cancel and reconnect |

## Glossary

| Term | Meaning |
|---|---|
| **Exchange** | Routing entity; **topic** routes by routing-key pattern, **fanout** to every bound queue. |
| **Routing key** | The string a message is published with; matched against bindings. |
| **Quorum queue** | Replicated, durable queue type (Raft); no global prefetch, delivery-count tracking. |
| **DLX / DLQ** | Dead-letter exchange and queue for messages that exhausted retries. |
| **Prefetch (`basic.qos`)** | How many unacked messages the broker hands one consumer. |
| **Deferral** | Republishing a throttled message to the queue tail instead of failing it. |
| **Virtual host** | An isolated namespace on one broker; one per environment. |
| **Topology** | The set of exchanges, queues and bindings, declared in code. |

## Review checklist

- [ ] Topology change made in the topology class, with no in-place argument change.
- [ ] Routing keys from the constants class.
- [ ] Consumer sets a prefetch; handler timeout configured.
- [ ] Retry-once-then-DLQ; malformed bodies dead-lettered at once.
- [ ] Throttling handled by deferral; rate-limit responses excluded from breaker counts.
- [ ] Handler idempotent; publishes only after commit (or via outbox).
- [ ] Every published routing key has a registered handler, or the gap is documented.
- [ ] Integration test declares the topology against a real broker.
- [ ] Overlay architecture and runbook updated for new queues or settings.

## Trade-offs and Decisions

- **Why declare topology in code?** Every environment converges to the same shape on start-up, and a review sees the topology change next to the code that relies on it.
- **Why retry only once?** Most handler failures are deterministic; repeated retries only delay the dead letter and block the channel.
- **Why own the reconnect loop?** The library's automatic recovery does not cover a broker-side consumer cancel or a stalled consumer, which are the failures that actually happen on quorum clusters.

## Related Files

- [[external-integrations]] — vendor adapters that publish and consume.
- [[background-jobs]] — in-process jobs, leader leases and scale-out.
- [[signalr]] — pushing results to users after a message is handled.
- [[testcontainers]] — a real broker in integration tests.
