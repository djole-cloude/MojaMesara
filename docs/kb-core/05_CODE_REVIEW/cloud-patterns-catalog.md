---
title: "Cloud Design Patterns - Complete Catalog"
category: "code-review"
tags: [code-review, cloud, patterns, catalog, background-reading]
summary: "Quick-reference catalog of 40+ cloud design patterns (Microsoft Azure Architecture Center plus industry patterns), each with problem, solution, C# use and when to apply it."
---

# Cloud Design Patterns - Complete Catalog

> **Project context.** Rules here are generic. Active stack modules (`project.yaml → stack`), project invariants and `overrides:` take precedence.

## Purpose

Background reading and vocabulary: one entry per pattern, sourced from the Microsoft Azure Architecture Center plus common industry patterns. Use it to name a pattern in a design discussion or review, then go to [[cloud-patterns]] for implementations. Check `{{solution.architecture}}` before applying anything here. For a monolith (`clean-ddd`, `layered`, `vertical-slice` or `modular-monolith` deployed as one unit with one database), the cross-service patterns — sagas, choreography, per-service databases and queues, sharding per service, service mesh — do not apply: there is no network boundary between modules to coordinate across, one transaction already gives consistency, and adding them only buys distributed-systems failure modes. In-process CQRS dispatch follows the `{{stack.cqrs}}` module (e.g. [[foreach-conduit]]), not a message bus. Resilience guidance (retry, circuit breaker, timeout, idempotency) applies to any architecture, wired at the HTTP-client and integration seams ([[external-integrations]]), never inside application handlers. Business failures return `{{stack.type_names.result_type}}` ([[error-handling]]).

## How It Works

### Quick Reference: All 40+ Cloud Patterns

#### Communication & Messaging Patterns

##### Ambassador
**Problem**: Services need common network features (monitoring, routing, security).
**Solution**: Create helper proxy that sends network requests on behalf of the service.
```
[Service] -> [Ambassador Sidecar] -> [External Service]
```
**C# Use**: Envoy sidecar, Dapr, YARP custom middleware.
**When**: Cross-cutting network concerns (TLS termination, retry, logging) shared across services.

##### Anti-Corruption Layer
**Problem**: Modern system must integrate with legacy system without being "infected" by its design.
**Solution**: Facade/adapter layer that translates between modern and legacy domain models.
```csharp
// Modern domain speaks its own language
public class ModernOrderService(ILegacyAdapter adapter)
{
    public async Task<Order> Import(LegacyOrderId id, CancellationToken ct)
    {
        var legacyData = await adapter.FetchOrder(id, ct);
        return OrderMapper.FromLegacy(legacyData);  // Translation here
    }
}
```
**When**: Migrating from monolith, integrating third-party systems, merging after acquisition.

##### Asynchronous Request-Reply
**Problem**: Client needs a response but back-end processing takes time.
**Solution**: Return 202 Accepted with status URL. Client polls for result.
```csharp
// POST /api/reports -> 202 Accepted + Location: /api/reports/status/abc123
// GET /api/reports/status/abc123 -> { "status": "processing", "progress": 45 }
// GET /api/reports/status/abc123 -> { "status": "completed", "resultUrl": "/api/reports/abc123" }
```
**When**: Report generation, video processing, data imports, any long-running operation.

##### Backends for Frontends (BFF)
**Problem**: Mobile, web, and admin clients need different data shapes and auth flows.
**Solution**: Separate backend per frontend type.
```
Mobile App -> Mobile BFF (lean DTOs, token auth) -> Microservices
Web SPA    -> Web BFF (rich DTOs, cookie auth)   -> Microservices
Admin      -> Admin BFF (full DTOs, MFA)         -> Microservices
```
**C# Use**: YARP reverse proxy, separate ASP.NET projects, or separate endpoint groups.

##### Claim Check
**Problem**: Large payloads overwhelm message bus (message size limits).
**Solution**: Store payload in blob storage, send only reference (claim check) via message bus.
```csharp
// Producer
var blobUrl = await blobStorage.UploadAsync(largePayload, ct);
await serviceBus.SendAsync(new ClaimCheckMessage(blobUrl, metadata), ct);

// Consumer
var message = await serviceBus.ReceiveAsync(ct);
var payload = await blobStorage.DownloadAsync(message.BlobUrl, ct);
```
**When**: Messages > 256KB, file processing pipelines, media uploads.

##### Choreography
**Problem**: Central orchestrator creates coupling and single point of failure.
**Solution**: Each service reacts to events independently, publishes its own events.
```
OrderService --OrderPlaced--> PaymentService --PaymentCompleted--> ShippingService
                                              └--PaymentFailed---> OrderService (compensate)
```
**When**: Simple workflows (2-4 steps), high autonomy needed between teams.
**Avoid when**: Complex flows where you need to see the big picture (use orchestration/saga).

##### Competing Consumers
**Problem**: Single consumer can't keep up with message volume.
**Solution**: Multiple consumer instances read from same queue.
```
Queue: [msg1, msg2, msg3, msg4, msg5]
Consumer A picks msg1, Consumer B picks msg2, Consumer C picks msg3...
```
**C# Use**: Azure Functions with Queue trigger, MassTransit consumers, BackgroundService.
**Critical**: Consumers MUST be idempotent (at-least-once delivery).

##### Gateway Aggregation
**Problem**: Client makes multiple API calls to render one page.
**Solution**: Gateway combines multiple service calls into single response.
```csharp
// Instead of client calling 3 services:
app.MapGet("/api/dashboard", async (IOrderApi orders, ICustomerApi customers, IStatsApi stats) =>
{
    var (orderData, customerData, statsData) = await (
        orders.GetRecentAsync(),
        customers.GetCurrentAsync(),
        stats.GetDailyAsync()
    );
    return new DashboardResponse(orderData, customerData, statsData);
});
```

##### Gateway Offloading
**Problem**: Cross-cutting concerns (TLS, auth, rate limiting) duplicated across services.
**Solution**: Offload to API gateway.
```
YARP/APIM handles: TLS termination, JWT validation, rate limiting, request logging
Services handle: Business logic only
```

##### Gateway Routing
**Problem**: Client needs single endpoint but services are distributed.
**Solution**: Gateway routes by path prefix to different services.
```
/api/orders/*    -> Order Service
/api/customers/* -> Customer Service
/api/inventory/* -> Inventory Service
```
**C# Use**: YARP, Azure API Management, nginx.

##### Messaging Bridge
**Problem**: Two systems use incompatible messaging technologies.
**Solution**: Intermediary translates between messaging systems.
**When**: Merging systems (one uses RabbitMQ, other uses Azure Service Bus).

##### Pipes and Filters
**Problem**: Complex processing task with multiple stages.
**Solution**: Break into pipeline of independent, reusable filter stages.
```
Input -> [Validate] -> [Enrich] -> [Transform] -> [Persist] -> Output
```
**C# Use**: ASP.NET Core middleware pipeline, mediator/CQRS pipeline behaviours (where the CQRS module supports them), Channel<T> pipelines.

##### Priority Queue
**Problem**: Not all messages are equal - some need faster processing.
**Solution**: Route high-priority messages to separate queue with dedicated consumers.
```
Premium Orders -> High Priority Queue -> 5 consumers (fast processing)
Regular Orders -> Standard Queue      -> 2 consumers (normal processing)
```

##### Publisher/Subscriber
**Problem**: Producer needs to notify multiple consumers without coupling to them.
**Solution**: Event bus with topic-based routing. Publishers don't know subscribers.
```
OrderPlaced event -> Topic "orders"
                     ├-> Subscription: Inventory Service
                     ├-> Subscription: Email Service
                     └-> Subscription: Analytics Service
```
**C# Use**: MassTransit, Azure Service Bus Topics, Kafka.

##### Queue-Based Load Leveling
**Problem**: Spiky traffic overwhelms downstream service.
**Solution**: Buffer requests in queue, process at steady rate.
```
Spike: 10,000 req/s -> Queue (buffer) -> Service processes at 1,000/s
```
**When**: Flash sales, batch imports, any traffic spikes.

##### Sequential Convoy
**Problem**: Process related messages in order without blocking unrelated messages.
**Solution**: Group related messages by session/key, process each group sequentially.
**C# Use**: Azure Service Bus sessions.

#### Data Management Patterns

##### Cache-Aside
**Problem**: Repeated reads to slow data store.
**Solution**: Check cache first; on miss, load from store and populate cache.
```csharp
public async Task<Order?> GetOrderAsync(Guid id, CancellationToken ct)
{
    var cacheKey = $"order:{id}";
    var cached = await _cache.GetAsync<Order>(cacheKey, ct);
    if (cached is not null) return cached;

    var order = await _repository.GetByIdAsync(id, ct);
    if (order is not null)
        await _cache.SetAsync(cacheKey, order, TimeSpan.FromMinutes(5), ct);
    return order;
}
```
**Invalidation strategies**: TTL, event-driven (invalidate on write), write-through.

##### CQRS (Command Query Responsibility Segregation)
**Problem**: Read and write models have different optimization needs.
**Solution**: Separate command (write) and query (read) paths.
**Levels**: Same DB different models -> separate read replicas -> full event sourcing.
See [architecture.md](architecture.md) for deep CQRS coverage.

##### Event Sourcing
**Problem**: Need complete audit trail and ability to reconstruct state at any point.
**Solution**: Store events, not state. Replay events to build current state.
**When**: Financial systems, audit-heavy domains, undo/redo, temporal queries.
See [architecture.md](architecture.md) for implementation details.

##### Index Table
**Problem**: Queries filter on fields not covered by primary key.
**Solution**: Create secondary index tables or materialized views.
**C# Use**: EF Core indexes, separate denormalized tables, Azure Table Storage secondary indexes.

##### Materialized View
**Problem**: Source data format doesn't match query needs.
**Solution**: Pre-compute and store query-optimized views.
```sql
-- Materialized view for dashboard
CREATE VIEW OrderDashboard AS
SELECT CustomerId, COUNT(*) as OrderCount, SUM(Total) as TotalSpent
FROM Orders GROUP BY CustomerId;
```
**C# Use**: EF Core projections, SQL views, Redis cached aggregates, Elasticsearch indexes.

##### Sharding
**Problem**: Single database can't handle the load.
**Solution**: Partition data horizontally across multiple database instances.
```
Shard key: CustomerId
Customers A-M -> Shard 1 (West US)
Customers N-Z -> Shard 2 (East US)
```
**Strategies**: Range-based, hash-based, geography-based, tenant-based.

#### Reliability & Resilience Patterns

##### Bulkhead
**Problem**: Failure in one component cascades to bring down everything.
**Solution**: Isolate components into pools with separate resource limits.
```csharp
// Each downstream service gets its own concurrency limiter
services.AddHttpClient<IPaymentApi>()
    .AddResilienceHandler("payment", b => b.AddConcurrencyLimiter(20, 50));
services.AddHttpClient<IInventoryApi>()
    .AddResilienceHandler("inventory", b => b.AddConcurrencyLimiter(10, 30));
// Payment slowdown doesn't consume Inventory's threads
```

##### Circuit Breaker
**Problem**: Failing service wastes resources on doomed requests.
**Solution**: After threshold of failures, stop calling (fail fast). Periodically test recovery.
**States**: Closed (normal) -> Open (failing fast) -> Half-Open (testing).
See [[cloud-patterns]] for the Polly implementation.

##### Compensating Transaction
**Problem**: Multi-step distributed operation fails partway through.
**Solution**: Execute compensating actions to undo completed steps.
```
Step 1: Create Order      -> Compensate: Cancel Order
Step 2: Charge Payment     -> Compensate: Refund Payment
Step 3: Reserve Inventory  -> Compensate: Release Inventory
If Step 3 fails: Run Compensate 2 then Compensate 1
```
**Implementation**: Saga pattern (orchestrated or choreographed).

##### Health Endpoint Monitoring
**Problem**: Need to know if service and its dependencies are healthy.
**Solution**: Expose /health endpoints checked by load balancers and monitoring.
```csharp
builder.Services.AddHealthChecks()
    .AddNpgSql(connStr, tags: ["ready"])
    .AddRedis(redisConnStr, tags: ["ready"])
    .AddCheck("self", () => HealthCheckResult.Healthy(), tags: ["live"]);
```
**Liveness** (/health/live): Is the process running? **Readiness** (/health/ready): Can it serve traffic?

##### Leader Election
**Problem**: Multiple instances need to coordinate, but only one should lead.
**Solution**: Elect one instance as leader using distributed lock.
**C# Use**: Redis `SETNX`, Azure Blob lease, Kubernetes leader election, SQL advisory lock.
**When**: Scheduled tasks that should run on exactly one instance.

##### Rate Limiting
**Problem**: Overconsumption of resources by aggressive clients.
**Solution**: Limit request rate per client/IP/API key.
```csharp
builder.Services.AddRateLimiter(options =>
{
    options.AddTokenBucketLimiter("api", o =>
    {
        o.TokenLimit = 100;
        o.ReplenishmentPeriod = TimeSpan.FromSeconds(10);
        o.TokensPerPeriod = 20;
    });
});
```
**Algorithms**: Fixed window, sliding window, token bucket, concurrency limiter.

##### Retry
**Problem**: Transient failures (network blips, temporary overload).
**Solution**: Retry with exponential backoff + jitter.
```csharp
builder.AddRetry(new RetryStrategyOptions
{
    MaxRetryAttempts = 3,
    BackoffType = DelayBackoffType.Exponential,
    UseJitter = true,
    Delay = TimeSpan.FromMilliseconds(500)
});
```
**Critical**: Only retry transient failures. Don't retry 400 Bad Request!

##### Saga
**Problem**: Distributed transaction across microservices.
**Solution**: Sequence of local transactions with compensating actions.
See [microservices.md](microservices.md) for orchestration vs choreography.

##### Scheduler Agent Supervisor
**Problem**: Distributed tasks need coordination, monitoring, and recovery.
**Solution**: Scheduler plans, agents execute, supervisor monitors and recovers.
**When**: Complex workflows with retries, timeouts, and failure recovery.

##### Throttling
**Problem**: Protect service from overload.
**Solution**: Reject or degrade requests when load exceeds capacity.
```
Normal load:  Full service (all features)
High load:    Degraded mode (disable non-critical features)
Extreme load: Reject new requests (503 Service Unavailable + Retry-After)
```

#### Deployment & Operations Patterns

##### Compute Resource Consolidation
**Problem**: Many small services waste resources when deployed separately.
**Solution**: Consolidate multiple lightweight tasks into single compute unit.
**When**: Multiple functions/workers that don't need separate scaling.

##### Deployment Stamps
**Problem**: Need to deploy identical copies for scale, isolation, or geography.
**Solution**: Each "stamp" is a self-contained stack (compute + data + networking).
```
Stamp 1 (US West):  [App + DB + Cache + Queue]
Stamp 2 (US East):  [App + DB + Cache + Queue]
Stamp 3 (EU West):  [App + DB + Cache + Queue]
Traffic Manager routes users to nearest stamp.
```
**When**: Multi-region, multi-tenant isolation, compliance requirements.

##### External Configuration Store
**Problem**: Configuration scattered across deployment artifacts.
**Solution**: Centralize in external store (Azure App Configuration, Consul, etcd).
```csharp
builder.Configuration.AddAzureAppConfiguration(options =>
{
    options.Connect(connStr)
        .Select("MyApp:*")
        .ConfigureRefresh(refresh => refresh
            .Register("MyApp:Settings:Sentinel", refreshAll: true));
});
```

##### Geode
**Problem**: Users worldwide experience high latency.
**Solution**: Deploy service instances in multiple geographies, each handling local traffic.
**Difference from Deployment Stamps**: Geodes share a data layer; stamps are fully independent.

##### Sidecar
**Problem**: Service needs peripheral functionality (logging, config, networking).
**Solution**: Deploy as separate container alongside main service.
```yaml
# Kubernetes pod with sidecar
spec:
  containers:
  - name: order-api
    image: order-api:latest
  - name: dapr-sidecar         # Sidecar handles service mesh concerns
    image: daprd:latest
```
**C# Use**: Dapr sidecar, Envoy proxy, log collectors, cert managers.

##### Static Content Hosting
**Problem**: Web app serves static files (JS, CSS, images) from application servers.
**Solution**: Host static content in blob storage + CDN.
```
Static files -> Azure Blob Storage -> Azure CDN -> Users (cached at edge)
API calls    -> App Service        -> Users
```

##### Strangler Fig
**Problem**: Monolith too risky to rewrite. Need incremental migration.
**Solution**: Gradually route traffic from legacy to new services.
See [cloud-patterns.md](cloud-patterns.md) for phased approach.

#### Security Patterns

##### Federated Identity
**Problem**: Users have accounts across multiple systems.
**Solution**: Delegate authentication to external identity provider (OIDC/SAML).
**C# Use**: `AddAuthentication().AddOpenIdConnect()`, Keycloak, Azure AD, Auth0.

##### Quarantine
**Problem**: External assets (files, messages, packages) might be malicious.
**Solution**: Isolate external inputs in quarantine zone, validate before consumption.
```
Upload -> Quarantine Blob -> Antivirus Scan -> Validated Blob -> Application
```

##### Valet Key
**Problem**: Clients need direct access to storage without routing through API.
**Solution**: Generate temporary, scoped access token (SAS token in Azure, presigned URL in AWS).
```csharp
var sasUri = blobClient.GenerateSasUri(
    BlobSasPermissions.Write,
    DateTimeOffset.UtcNow.AddMinutes(10));  // Short-lived, write-only
return Ok(new { uploadUrl = sasUri });
```
**When**: Large file uploads, CDN-signed URLs, direct client-to-storage access.

---

### AI Agent Orchestration Patterns (2025+)

#### Overview
Multi-agent AI orchestration extends cloud patterns for **autonomous, reasoning components**.
Traditional patterns assume deterministic components. AI agents are nondeterministic, have
reasoning capabilities, and require specialized coordination.

#### Complexity Levels (Start Simple!)
```
Level 1: Direct model call (prompt engineering, no agents)
Level 2: Single agent + tools (MCP, function calling)
Level 3: Multi-agent orchestration (patterns below)

Rule: Use the LOWEST level that works. Multi-agent adds latency, cost, failure modes.
```

#### Sequential Orchestration (Pipeline)
```
Input -> [Agent 1: Draft] -> [Agent 2: Review] -> [Agent 3: Polish] -> Output
```
- Each agent processes previous agent's output
- Deterministic order, clear dependencies
- Like Pipes & Filters but with AI agents
- **Risk**: Error in early stage propagates through entire pipeline

#### Concurrent Orchestration (Fan-Out/Fan-In)
```
                    ┌-> [Agent A: Technical Analysis]  ->┐
Input -> Initiator -├-> [Agent B: Financial Analysis]  ->├-> Aggregator -> Output
                    ├-> [Agent C: Sentiment Analysis]  ->┤
                    └-> [Agent D: Risk Analysis]       ->┘
```
- All agents work in parallel on same input
- Results aggregated (voting, weighted merge, LLM synthesis)
- **Risk**: Contradictory results need conflict resolution strategy

#### Group Chat Orchestration (Roundtable)
```
Chat Manager
    │
    ├─ Agent A (contributes to shared thread)
    ├─ Agent B (responds to A's points)
    ├─ Agent C (challenges B's reasoning)
    └─ Human (optional observer/participant)

Accumulating conversation → Consensus / Decision
```
- Agents debate in shared conversation thread
- Chat manager controls turn order
- **Maker-Checker Loop**: One agent creates, another evaluates, iterate until approved
- **Risk**: Conversation loops, hard to control with > 3 agents

#### Handoff Orchestration (Routing/Triage)
```
User -> [Triage Agent] -> determines expertise needed -> [Specialist Agent]
         ↑                                                      │
         └──── handoff back if specialist hits its limit ───────┘
```
- Dynamic delegation based on task content
- One agent active at a time, full control transfer
- **Risk**: Infinite handoff loops, unpredictable routing

#### Magentic Orchestration (Adaptive Planning)
```
Manager Agent (builds task ledger dynamically)
    │
    ├─ Consults [Diagnostics Agent] -> updates plan
    ├─ Consults [Infrastructure Agent] -> updates plan
    ├─ Delegates tasks from ledger to specialist agents
    ├─ Monitors progress, backtracks if needed
    └─ Goal achieved? → Result
```
- Open-ended problems with no predetermined solution path
- Manager builds and refines plan (task ledger) as it learns
- Agents have tools that affect external systems
- **Risk**: Slow to converge, stalls on ambiguous goals

#### AI Pattern Selection Guide
| Pattern | Coordination | Routing | Best For |
|---------|-------------|---------|----------|
| Sequential | Linear pipeline | Deterministic | Step-by-step refinement |
| Concurrent | Parallel | Fixed or dynamic | Multiple perspectives, speed |
| Group Chat | Conversational | Manager-controlled | Consensus, brainstorming |
| Handoff | Dynamic delegation | Agent-decided | Triage, routing to specialist |
| Magentic | Adaptive planning | Manager-driven | Open-ended, complex problems |

#### Implementation in .NET
- **Microsoft Agent Framework**: Built-in support for all 5 patterns
- **Semantic Kernel**: Agent orchestration (migrating to Agent Framework)
- **Foundry Agent Service**: Managed, no-code (simpler but less control)

#### AI Agent Anti-Patterns
- **Unnecessary complexity**: Using multi-agent when single agent + tools suffices
- **Agent without specialization**: Agent that adds no unique capability
- **Shared mutable state**: Concurrent agents modifying same data without coordination
- **Missing circuit breakers**: No protection against failing agents
- **Unbounded context growth**: Each agent adds tokens, context explodes
- **No human escalation path**: System with no way to hand off to humans when stuck

---

### Pattern Selection by Concern

#### "My service is failing"
Retry -> Circuit Breaker -> Bulkhead -> Throttling -> Queue-Based Load Leveling

#### "I need to handle data at scale"
Cache-Aside -> CQRS -> Materialized View -> Sharding -> Event Sourcing

#### "Services need to communicate"
Publisher/Subscriber -> Competing Consumers -> Claim Check -> Choreography -> Saga

#### "I need to deploy globally"
Deployment Stamps -> Geode -> Static Content Hosting -> Gateway Routing

#### "I need to secure external inputs"
Quarantine -> Valet Key -> Federated Identity -> Anti-Corruption Layer

#### "I need AI agents to collaborate"
Direct call -> Single agent + tools -> Sequential -> Concurrent -> Handoff -> Magentic
```
Always start from the LEFT. Move RIGHT only when simpler option fails.
```

## Related Files

- [[cloud-patterns]] — implementations of the most-used patterns.
- [[microservices]] — distributed-systems theory.
- [[architecture]] — the project's architectural style.
