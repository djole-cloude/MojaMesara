---
title: "Cloud Patterns - Architecture at Scale"
category: "code-review"
tags: [code-review, cloud, resilience, messaging, observability, background-reading]
summary: "Background reading on cloud design principles, compute, data, messaging, resilience, observability and migration patterns, with guidance on which ones apply to the project's chosen architecture."
---

# Cloud Patterns - Architecture at Scale

> **Project context.** Rules here are generic. Active stack modules (`project.yaml → stack`), project invariants and `overrides:` take precedence.

## Purpose

Background reading for design discussions and for reviewing infrastructure-facing code. Check `{{solution.architecture}}` before applying anything here. For a monolith (`clean-ddd`, `layered`, `vertical-slice` or `modular-monolith` deployed as one unit with one database), the cross-service patterns — sagas, choreography, per-service databases and queues, sharding per service, service mesh — do not apply: there is no network boundary between modules to coordinate across, one transaction already gives consistency, and adding them only buys distributed-systems failure modes. In-process CQRS dispatch follows the `{{stack.cqrs}}` module (e.g. [[foreach-conduit]]), not a message bus. Resilience guidance (retry, circuit breaker, timeout, idempotency) applies to any architecture, wired at the HTTP-client and integration seams ([[external-integrations]]), never inside application handlers. Business failures return `{{stack.type_names.result_type}}` ([[error-handling]]).

## How It Works

### Fundamental Cloud Design Principles
1. **Design for failure** - Everything fails. Assume it. Handle it.
2. **Cattle, not pets** - Instances are disposable. Never SSH to fix a server.
3. **Elasticity** - Scale out (more instances), not up (bigger machine).
4. **Loose coupling** - Services communicate via contracts, not shared state.
5. **Observability over debugging** - You can't attach a debugger to production cloud.
6. **Cost is an architecture concern** - Every design decision has a $/month consequence.

---

### Compute Patterns

#### Serverless (Azure Functions / AWS Lambda)
```csharp
// Azure Function - HTTP Trigger
// `dispatcher` stands for the in-process dispatcher of the active CQRS module.
public class OrderFunction(ICommandDispatcher dispatcher)
{
    [Function("CreateOrder")]
    public async Task<IActionResult> Run(
        [HttpTrigger(AuthorizationLevel.Function, "post")] HttpRequest req,
        CancellationToken ct)
    {
        var command = await req.ReadFromJsonAsync<CreateOrderCommand>(ct);
        var result = await dispatcher.DispatchAsync(command!, ct);
        return result.Match<IActionResult>(
            id => new CreatedResult($"/api/orders/{id}", id),
            error => new BadRequestObjectResult(error));
    }
}

// Azure Function - Queue Trigger (async processing)
[Function("ProcessOrder")]
public async Task Run(
    [QueueTrigger("order-processing")] OrderMessage message,
    CancellationToken ct)
{
    await _handler.Handle(message, ct);
}

// Azure Function - Timer Trigger (scheduled)
[Function("CleanupExpired")]
public async Task Run(
    [TimerTrigger("0 0 * * * *")] TimerInfo timer, // Every hour
    CancellationToken ct)
{
    await _cleanupService.RemoveExpiredOrders(ct);
}
```

**When Serverless**:
- Event-driven, sporadic workloads (< 1M req/month often cheaper)
- Scheduled jobs, webhooks, queue processors
- Rapid prototyping, MVPs

**When NOT Serverless**:
- Cold start latency matters (< 100ms required)
- Long-running processes (> 10min)
- Steady high-throughput (containers cheaper)
- Complex stateful workflows (use Durable Functions or containers)

#### Container Orchestration (Kubernetes / Azure Container Apps)
```
ACA (Azure Container Apps):
  - Serverless containers. No K8s management.
  - Built-in Dapr integration, KEDA scaling.
  - Best for: Microservices teams that don't want to manage K8s.

AKS (Azure Kubernetes Service):
  - Full Kubernetes. Maximum control.
  - Best for: Large teams, complex networking, multi-cloud.

ECS/Fargate (AWS):
  - AWS-native container orchestration.
  - Fargate = serverless containers (no EC2 management).

App Service:
  - PaaS for web apps. Simplest deployment.
  - Best for: Small teams, monoliths, moderate scale.
```

#### Scaling Patterns
```
Horizontal Pod Autoscaler (K8s) / KEDA:
  - Scale on CPU, memory, queue depth, custom metrics
  - KEDA: Scale to zero (cost savings for low-traffic services)

// KEDA ScaledObject for Azure Queue
apiVersion: keda.sh/v1alpha1
kind: ScaledObject
metadata:
  name: order-processor
spec:
  scaleTargetRef:
    name: order-processor
  minReplicaCount: 0        # Scale to zero!
  maxReplicaCount: 20
  triggers:
  - type: azure-queue
    metadata:
      queueName: orders
      queueLength: "10"     # 1 pod per 10 messages
```

---

### Data Patterns

#### Database Selection Matrix
| Pattern | Technology | When |
|---------|-----------|------|
| Relational CRUD | Azure SQL / RDS PostgreSQL | Structured data, ACID transactions |
| Document store | CosmosDB / DynamoDB | Flexible schema, global distribution |
| Event store | EventStoreDB / Marten on PG | Event sourcing, audit trails |
| Cache | Redis (Azure Cache / ElastiCache) | Hot data, session state, rate limiting |
| Search | Elasticsearch / Azure AI Search | Full-text search, facets, analytics |
| Time series | TimescaleDB / InfluxDB | Metrics, IoT, monitoring data |
| Graph | Neo4j / CosmosDB Gremlin | Relationships, social graphs, recommendations |
| Blob/File | Azure Blob / S3 | Images, documents, backups, large objects |
| Queue/Stream | Azure SB / SQS / Kafka | Async messaging, event streaming |

#### CQRS with Separate Read/Write Stores
```
Write Side:                          Read Side:
┌─────────────┐                     ┌─────────────────┐
│ Command API  │                     │   Query API      │
│ (EF Core)    │──events──>         │   (Dapper/Raw)   │
│ PostgreSQL   │          │         │   Redis / Elastic │
│ Normalized   │          │         │   Denormalized    │
└─────────────┘          ▼         └─────────────────┘
                    Event Bus
                 (Azure SB / Kafka)
                        │
                        ▼
                 Projection Worker
              (builds read models)
```

```csharp
// Projection that builds read model from events
public class OrderSummaryProjection : IEventHandler<OrderCreated>, IEventHandler<OrderShipped>
{
    private readonly IRedisDatabase _redis;

    public async Task Handle(OrderCreated @event, CancellationToken ct)
    {
        var summary = new OrderSummary
        {
            Id = @event.OrderId,
            CustomerName = @event.CustomerName,
            Status = "Created",
            Total = @event.Total,
            CreatedAt = @event.OccurredAt
        };
        await _redis.SetAsync($"order:{@event.OrderId}", summary);
    }

    public async Task Handle(OrderShipped @event, CancellationToken ct)
    {
        var summary = await _redis.GetAsync<OrderSummary>($"order:{@event.OrderId}");
        summary.Status = "Shipped";
        summary.ShippedAt = @event.OccurredAt;
        await _redis.SetAsync($"order:{@event.OrderId}", summary);
    }
}
```

#### Multi-Region Data Strategies
```
Active-Passive:
  Primary region handles writes + reads.
  Secondary region = hot standby for DR.
  RPO: minutes. RTO: minutes. Cost: moderate.

Active-Active:
  Both regions handle reads + writes.
  Conflict resolution needed (last-write-wins, merge, CRDT).
  RPO: ~0. RTO: ~0. Cost: high. Complexity: very high.

Read Replicas:
  Primary handles writes.
  Replicas in other regions handle reads.
  Good for read-heavy, global audience.

CosmosDB Multi-Region:
  Built-in multi-master. Automatic conflict resolution.
  5 consistency levels: Strong -> Bounded Staleness -> Session -> Consistent Prefix -> Eventual
  Session consistency = sweet spot for most apps (read-your-own-writes).
```

---

### Messaging & Integration Patterns

#### Message Broker Selection
| Need | Choice | Why |
|------|--------|-----|
| Enterprise messaging | Azure Service Bus | Dead-letter, sessions, transactions, scheduling |
| High-throughput streaming | Apache Kafka / Event Hubs | Log-based, replay, partitioned, millions/sec |
| Simple queuing | Azure Queue / SQS | Cheap, simple, good for job queues |
| Pub-sub fanout | Azure SB Topics / SNS+SQS | Multiple subscribers per event |
| Low-latency | RabbitMQ | On-prem friendly, flexible routing |

#### Competing Consumers
```
Queue: [Msg1, Msg2, Msg3, Msg4, Msg5]
        │      │      │      │      │
    Consumer1  C2    C1     C3    C2

- Multiple instances read from same queue
- Each message processed by exactly one consumer
- Natural load balancing + scaling
- Pair with KEDA: more messages = more consumers
```

#### Transactional Outbox (Cloud Implementation)
```csharp
// Write business data + outbox in single DB transaction
public class CreateOrderHandler(AppDbContext db, ILogger<CreateOrderHandler> logger)
{
    public async Task<Guid> Handle(CreateOrderCommand cmd, CancellationToken ct)
    {
        var order = Order.Create(cmd.CustomerId, cmd.Items);

        // Same transaction: write entity + outbox message
        db.Orders.Add(order);
        db.OutboxMessages.Add(new OutboxMessage
        {
            Id = Guid.NewGuid(),
            Type = nameof(OrderCreatedEvent),
            Payload = JsonSerializer.Serialize(new OrderCreatedEvent(order.Id, order.Total)),
            CreatedAt = DateTime.UtcNow
        });

        await db.SaveChangesAsync(ct);  // Atomic!
        return order.Id;
    }
}

// Background worker publishes outbox messages to Service Bus
public class OutboxProcessor(AppDbContext db, ServiceBusSender sender) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            var messages = await db.OutboxMessages
                .Where(m => m.PublishedAt == null)
                .OrderBy(m => m.CreatedAt)
                .Take(100)
                .ToListAsync(ct);

            foreach (var msg in messages)
            {
                await sender.SendMessageAsync(new ServiceBusMessage(msg.Payload)
                {
                    Subject = msg.Type,
                    MessageId = msg.Id.ToString()  // Idempotency
                }, ct);
                msg.PublishedAt = DateTime.UtcNow;
            }

            await db.SaveChangesAsync(ct);
            await Task.Delay(TimeSpan.FromSeconds(1), ct);
        }
    }
}
```

#### Idempotent Message Processing
```csharp
// Every consumer MUST be idempotent (messages can be delivered more than once)
public class OrderShippedHandler(AppDbContext db)
{
    public async Task Handle(OrderShippedMessage message, CancellationToken ct)
    {
        // Check if already processed
        if (await db.ProcessedMessages.AnyAsync(m => m.Id == message.MessageId, ct))
            return;  // Already handled, skip

        // Process
        var order = await db.Orders.FindAsync(message.OrderId, ct);
        order!.MarkAsShipped(message.TrackingNumber);

        // Record as processed
        db.ProcessedMessages.Add(new ProcessedMessage { Id = message.MessageId });
        await db.SaveChangesAsync(ct);  // Atomic with business operation
    }
}
```

---

### Resilience Patterns (Cloud-Specific)

#### Circuit Breaker with Polly v8
```csharp
// When dependency is failing, stop calling it (fail fast)
var pipeline = new ResiliencePipelineBuilder<HttpResponseMessage>()
    .AddCircuitBreaker(new CircuitBreakerStrategyOptions<HttpResponseMessage>
    {
        FailureRatio = 0.5,              // Open after 50% failures
        SamplingDuration = TimeSpan.FromSeconds(30),
        MinimumThroughput = 10,          // Need 10 calls before evaluating
        BreakDuration = TimeSpan.FromSeconds(30),
        ShouldHandle = new PredicateBuilder<HttpResponseMessage>()
            .Handle<HttpRequestException>()
            .Handle<TimeoutRejectedException>()
            .HandleResult(r => (int)r.StatusCode >= 500)
    })
    .Build();

// States: Closed (normal) -> Open (failing fast) -> Half-Open (testing recovery)
```

#### Bulkhead Isolation
```csharp
// Prevent one slow dependency from consuming all threads
services.AddHttpClient<IPaymentClient>()
    .AddResilienceHandler("payment", builder =>
    {
        builder.AddConcurrencyLimiter(new ConcurrencyLimiterOptions
        {
            PermitLimit = 20,           // Max 20 concurrent calls
            QueueLimit = 50             // 50 more can wait in queue
        });
    });

// If payment service is slow, only 20 threads are blocked
// Other services (inventory, shipping) still have full thread pool
```

#### Retry with Exponential Backoff + Jitter
```csharp
builder.AddRetry(new RetryStrategyOptions<HttpResponseMessage>
{
    MaxRetryAttempts = 3,
    BackoffType = DelayBackoffType.Exponential,
    UseJitter = true,          // Prevents thundering herd
    Delay = TimeSpan.FromMilliseconds(500),
    // Retries at: ~500ms, ~1s, ~2s (with jitter)
    ShouldHandle = new PredicateBuilder<HttpResponseMessage>()
        .Handle<HttpRequestException>()
        .HandleResult(r => r.StatusCode == HttpStatusCode.TooManyRequests)
        .HandleResult(r => r.StatusCode >= HttpStatusCode.InternalServerError)
});
```

#### Graceful Degradation
```csharp
// When recommendation engine is down, return empty recommendations (not 500)
public class ProductRecommendationService(
    IRecommendationClient client,
    ILogger<ProductRecommendationService> logger)
{
    public async Task<IReadOnlyList<Product>> GetRecommendations(Guid userId, CancellationToken ct)
    {
        try
        {
            return await client.GetAsync(userId, ct);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Recommendation engine unavailable, returning empty");
            return [];  // Degraded but functional
        }
    }
}
```

---

### Cloud Security Patterns

#### Zero Trust Architecture
```
1. Never trust, always verify (even internal traffic)
2. mTLS between services (not just perimeter TLS)
3. Short-lived tokens (15min access tokens, rotate refresh tokens)
4. Least privilege (service identity has minimum permissions)
5. Microsegmentation (network policies restrict pod-to-pod traffic)
```

#### Managed Identity (Azure) / IAM Roles (AWS)
```csharp
// No secrets in config! Use managed identity.
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(connStr, npgsql =>
        npgsql.UseAzureADAuthentication(new DefaultAzureCredential())));

// Access Key Vault with managed identity
builder.Configuration.AddAzureKeyVault(
    new Uri("https://myvault.vault.azure.net/"),
    new DefaultAzureCredential());

// Access Blob Storage with managed identity
builder.Services.AddSingleton(new BlobServiceClient(
    new Uri("https://mystorage.blob.core.windows.net"),
    new DefaultAzureCredential()));
```

#### API Gateway Security Layers
```
Internet -> WAF (DDoS, bot protection, OWASP rules)
         -> API Gateway (rate limiting, API key validation, JWT validation)
         -> Service Mesh (mTLS, authorization policies)
         -> Service (business logic authorization)
```

---

### Cost Optimization Patterns

#### Right-Sizing
```
1. Start small, scale up based on metrics (not guesses)
2. Use autoscaling with proper min/max
3. Reserved instances for baseline load (60-70% savings)
4. Spot/preemptible for batch processing (80-90% savings)
5. Scale to zero for dev/test environments overnight
```

#### Caching Layers (Reduce Expensive Calls)
```
Request -> CDN (static assets, ~$0.01/GB)
        -> Output Cache (full response, in-memory)
        -> Distributed Cache / Redis (computed results, ~$0.01/1M ops)
        -> Database (source of truth, ~$0.25/DTU-hour)
```

#### Storage Tiering
```
Hot:    Frequently accessed (Azure Blob Hot / S3 Standard)
Cool:   Infrequent access, 30+ day retention (50% cheaper)
Cold:   Rare access, 90+ day retention (70% cheaper)
Archive: Compliance, years retention (95% cheaper, hours to retrieve)

// Lifecycle policy: auto-tier based on last access time
```

#### Observability-Driven Cost
```csharp
// Tag resources and monitor cost per feature/team
// Azure Cost Management + custom tags
// AWS Cost Explorer + resource tags

// Log expensive operations for cost correlation
logger.LogInformation("Blob upload: {Size}MB to {Tier} storage, container: {Container}",
    sizeInMb, tier, containerName);
```

---

### Cloud-Native Application Patterns

#### Sidecar Pattern (Dapr)
```csharp
// Dapr abstracts infrastructure concerns
// Your code talks to Dapr sidecar, Dapr talks to actual infrastructure

// Service invocation (HTTP -> Dapr -> target service)
var order = await daprClient.InvokeMethodAsync<Order>(
    HttpMethod.Get, "order-service", $"api/orders/{id}");

// Pub/sub (Dapr routes to configured broker)
await daprClient.PublishEventAsync("pubsub", "orders", new OrderCreated(order.Id));

// State management (Dapr routes to configured state store)
await daprClient.SaveStateAsync("statestore", $"order-{id}", order);

// Benefit: Switch from Redis to CosmosDB without code changes
```

#### Strangler Fig (Migrating Monolith to Cloud)
```
Phase 1: Deploy monolith as-is to cloud (lift & shift)
Phase 2: New features as separate services behind API gateway
Phase 3: Extract bounded contexts one by one
Phase 4: Retire monolith components as services replace them

API Gateway routes:
  /api/orders/*     -> new Order Service (microservice)
  /api/customers/*  -> new Customer Service (microservice)
  /api/*            -> legacy monolith (everything else, shrinking)
```

#### Health Modeling
```csharp
// Model health as a state machine, not just "healthy/unhealthy"
public enum ServiceHealth
{
    Healthy,        // All dependencies up, latency normal
    Degraded,       // Some features unavailable but core works
    Unhealthy       // Cannot serve requests
}

// Health check that returns degraded (not just pass/fail)
public class SmartHealthCheck : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context, CancellationToken ct)
    {
        var dbOk = await CheckDatabase(ct);
        var cacheOk = await CheckCache(ct);
        var searchOk = await CheckSearch(ct);

        if (!dbOk) return HealthCheckResult.Unhealthy("Database unavailable");
        if (!cacheOk || !searchOk)
            return HealthCheckResult.Degraded("Cache or search unavailable");
        return HealthCheckResult.Healthy();
    }
}
```

---

### Cloud Anti-Patterns

#### Distributed Monolith
```
Symptom: Microservices that must deploy together and fail together.
Cause:   Shared database, synchronous call chains, tight coupling.
Fix:     Async messaging, separate data stores, accept eventual consistency.
```

#### Chatty Services
```
Symptom: 50 HTTP calls to render one page.
Cause:   Too-granular service decomposition.
Fix:     BFF pattern, API composition, merge services that always change together.
```

#### Cloud-Ignorant Architecture
```
Symptom: On-prem architecture lifted to cloud without adaptation.
Cause:   File system writes (ephemeral containers!), in-memory state (pods die!),
         static IPs (dynamic infrastructure!), long-lived connections (LB rotation!).
Fix:     Blob storage, distributed cache, service discovery, connection pooling.
```

#### Log-and-Pray Observability
```
Symptom: "Check the logs" is the only debugging strategy.
Fix:     Structured logging + distributed tracing + metrics + health checks + alerts.
         Logs tell you WHAT happened. Traces tell you WHERE. Metrics tell you HOW OFTEN.
```

## Related Files

- [[cloud-patterns-catalog]] — the full pattern catalog with one-paragraph summaries.
- [[microservices]] — distributed-systems theory and when to split.
- [[architecture]] — the project's architectural style and its pitfalls.
- [[external-integrations]] — where resilience policies are wired.
- [[background-jobs]], [[caching]] — single-instance vs multi-instance concerns.
