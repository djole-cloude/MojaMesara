---
title: "Caching — Per-Process Caches and Cross-Instance Invalidation"
category: "architecture/caching"
tags: [architecture, caching, imemorycache, scale-out, pub-sub, invalidation, http-caching]
summary: "How per-process caches stay correct when the API runs on several instances: an invalidation bus that evicts locally first and broadcasts best-effort, a mandatory expiry as the safety net, which caches may stay per instance, and the ETag pattern for browser caching of files."
---

# Caching — Per-Process Caches and Cross-Instance Invalidation

## Purpose

An API often keeps a few read-hot things in process memory: lookup tables, configuration loaded from the database, short-lived tokens. With one instance, a write simply evicts the entry. With two or more instances behind a load balancer, the other instances keep serving the old value. This file is the generic pattern for making evictions reach every instance. The project's own cache inventory (every cache, its key, expiry and invalidation path) lives in the overlay `caching.md`, which extends this file.

`Acme` in code blocks stands for `{{solution.root_namespace}}`.

## Core Concepts

| Type (reference names) | Layer | Role |
|---|---|---|
| `ICacheInvalidationBus` | Application (port) | `Publish(topic, key)`, plus a helper `EvictMemoryCacheEntry(key)`. Never throws, never blocks on the network. |
| `ICacheInvalidationHandler` | Application | One singleton per cache: a `Topic` and `Invalidate(key)`, the local eviction or reload. |
| `CacheInvalidationTopics` | Application | String constants. They are a **wire format**: never rename one. |
| `LocalCacheInvalidationBus` | Application | Runs the topic's handlers synchronously on the calling thread; a failing handler is logged, the others still run. It is the whole bus on a single instance and the local half of the distributed bus. |
| Distributed bus (for example Redis pub/sub) | API host / Infrastructure | Runs the local bus, then broadcasts `{origin, topic, key}` on one channel. Each instance holds a subscription and runs its local handlers; the publisher skips its own echo. |
| Registration | API host | Picks the bus by hosting mode (single instance vs scale-out) and registers the generic memory-cache eviction handler. |

## How It Works

1. A command commits, **then** calls `cacheInvalidation.EvictMemoryCacheEntry(key)` (or `Publish(topic, key)`). Evicting before the commit lets a concurrent read re-cache the old value.
2. Local handlers run at once on the calling thread. On a single instance that is the whole story, identical to a direct `IMemoryCache.Remove`.
3. Scale-out only: the bus sends the message in the background. Every other instance's subscriber runs its local handlers.
4. **Best-effort.** Pub/sub has no backlog. An instance that is disconnected at that moment misses the message, and a broker outage means local eviction only (log one warning per outage, not one per message). Therefore **every cache on the bus keeps its own expiry as the safety net**: the bus shortens staleness, the TTL bounds it.
5. The subscription is retried at startup until the broker answers; most clients re-subscribe on their own after a reconnect.

### Which caches need the bus

| Kind of cache | Cross-instance treatment |
|---|---|
| Data a user can change (lookups, settings, reference data) | **Bus** + expiry |
| Configuration loaded from the database at startup | **Bus** with a reload handler; document the safety net (next save or restart) if there is no TTL |
| Tokens each instance obtains for itself from an external system | Per instance on purpose; each instance gets and renews its own token |
| A token or secret that must be shared (a rotating refresh token) | **Not a cache.** Store it in the database, refresh under a distributed lock |
| Short-TTL derived values (minted tokens of a few minutes) | Per instance; staleness bounded by the short TTL |
| Reflection or metadata caches | Nothing; they hold no data a user can change |

### Adding a cache

1. Give it an expiry. The bus is not a delivery guarantee.
2. `IMemoryCache` entry: call `EvictMemoryCacheEntry(key)` after the commit. Nothing else to register.
3. Anything else: add a singleton `ICacheInvalidationHandler` with a new topic constant, register it next to the cache, publish with `Publish(topic, key)`.
4. Add the cache to the overlay inventory with its key, expiry, invalidation path and cross-instance decision.

### Browser caching of files

For file and image endpoints, let the browser cache and revalidate cheaply:

- Send `Cache-Control: private, no-cache` and an **ETag computed from metadata** (file id plus its last-change stamp, plus a size suffix for resized variants), read with a projection, never by hashing the bytes.
- Answer a matching `If-None-Match` with **304 before reading the bytes**. A picture the browser already holds then costs one small query: no storage read, no hash, no resize.
- Prefer `no-cache` (revalidate every view) over `max-age` when an operation (a rotate, a re-crop) can rewrite the bytes under the same id; that operation must change the last-change stamp so the ETag changes.
- **Presigned redirects** to object storage are an optional optimisation. If used: authorize first, still answer 304 first, redirect only for requests the browser makes for embedding (`Sec-Fetch-Mode: no-cors`) and only for content not stored in the database; cache the redirect for less than the URL lifetime with `Vary: Sec-Fetch-Mode` and **no ETag** (a revalidated redirect would point at an expired URL); never log the signed URL, it is a bearer credential until it expires.

## Examples

```csharp
// After the commit, never before.
await unitOfWork.SaveChangesAsync(ct).ConfigureAwait(false);
cacheInvalidation.EvictMemoryCacheEntry(ProductCacheKeys.ById(command.ProductId));
```

```csharp
// A non-IMemoryCache cache: one handler per topic.
internal sealed class PricingRulesReloadHandler(IPricingRulesCache cache) : ICacheInvalidationHandler
{
    public string Topic => CacheInvalidationTopics.PricingRules;

    public void Invalidate(string key) => cache.Reload();
}
```

## Trade-offs and Decisions

- **Share the eviction, not the data.** A distributed cache would add a network hop to every read of small, read-hot data, which costs more than the staleness it removes. Only evictions travel.
- **Local first, then broadcast.** The writing instance must read its own write immediately; it never waits for the broker.
- **Expiry is mandatory.** Without it, one missed broadcast leaves an instance stale until restart.
- **Sliding vs absolute expiry.** A sliding expiry on a hot key that missed a broadcast can stay stale as long as it keeps being read. Use absolute expiry when that matters; document the choice per cache in the overlay inventory.
- **Caches with no TTL** (configuration loaded once) are acceptable only when changes are rare and admin-driven and a re-save fixes a missed broadcast. Write that down; do not leave it implicit.

## Related Files

- [[background-jobs]] — the other multi-instance pattern; the bus subscriber is a per-instance service.
- [[persistence]]
- [[clean-architecture]]
