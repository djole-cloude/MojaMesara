---
title: "Microservices & Distributed Systems"
category: "code-review"
tags: [code-review, microservices, distributed-systems, messaging, background-reading]
summary: "Background reading on distributed-systems fallacies, service communication, data ownership, sagas, resilience and observability, and how to decide whether the project's architecture calls for any of it."
---

# Microservices & Distributed Systems

> **Project context.** Rules here are generic. Active stack modules (`project.yaml → stack`), project invariants and `overrides:` take precedence.

## Purpose

General theory and future reference, not a guide for day-to-day work on a single-deployment system. Check `{{solution.architecture}}` before applying anything here. For a monolith (`clean-ddd`, `layered`, `vertical-slice` or `modular-monolith` deployed as one unit with one database), the cross-service patterns — sagas, choreography, per-service databases and queues, sharding per service, service mesh — do not apply: there is no network boundary between modules to coordinate across, one transaction already gives consistency, and adding them only buys distributed-systems failure modes. In-process CQRS dispatch follows the `{{stack.cqrs}}` module (e.g. [[foreach-conduit]]), not a message bus. Resilience guidance (retry, circuit breaker, timeout, idempotency) applies to any architecture, wired at the HTTP-client and integration seams ([[external-integrations]]), never inside application handlers. Business failures return `{{stack.type_names.result_type}}` ([[error-handling]]). When the architecture does span services, the messaging module (`{{stack.messaging}}`, e.g. [[rabbitmq]]) defines the broker conventions.

## How It Works

### Distributed Systems Fallacies (Peter Deutsch)
1. The network is reliable -> Handle failures, retries, circuit breakers
2. Latency is zero -> Minimize cross-service calls, use caching
3. Bandwidth is infinite -> Use DTOs, pagination, compression
4. The network is secure -> mTLS, zero trust, JWT validation at every service
5. Topology doesn't change -> Service discovery, health checks
6. There is one administrator -> Observability, distributed tracing
7. Transport cost is zero -> Consider serialization format (protobuf vs JSON)
8. The network is homogeneous -> Use standard protocols (HTTP/2, gRPC)

### Communication Patterns

#### Synchronous
- **REST/HTTP**: Broad compatibility, human-readable, OpenAPI contracts
- **gRPC**: Binary (protobuf), streaming, code generation, ~10x faster than JSON
- **When**: Query that needs immediate response, simple request-reply

#### Asynchronous
- **Message Queue** (RabbitMQ, Azure SB): Point-to-point or pub-sub
- **Event Streaming** (Kafka): Log-based, replay capability, high throughput
- **When**: Commands that don't need immediate response, event notification, decoupling

#### Choosing Pattern
```
Need immediate response?
  YES -> Sync (gRPC between services, REST for external)
  NO  -> Is ordering important?
    YES -> Event stream (Kafka) or ordered queue
    NO  -> Message queue (RabbitMQ/Azure SB)
```

### Saga Pattern (Distributed Transactions)

#### Choreography (Event-Driven)
```
OrderService --OrderCreated--> PaymentService --PaymentCompleted--> InventoryService
                                                                        |
                              <--InventoryFailed-- (compensation) <-----+
PaymentService <--RefundIssued--
OrderService <--OrderCancelled--
```
- Each service reacts to events and publishes next event
- Simple for 2-3 steps. Gets complex with more steps.
- Hard to see overall flow.

#### Orchestration (Central Coordinator)
```csharp
public class CreateOrderSaga : ISaga
{
    public async Task Execute(CreateOrderCommand cmd)
    {
        var orderId = await _orderService.CreateOrder(cmd);

        var paymentResult = await _paymentService.Charge(orderId, cmd.Total);
        if (!paymentResult.IsSuccess)
        {
            await _orderService.CancelOrder(orderId); // Compensate
            return Result.Failure(paymentResult.Error);
        }

        var inventoryResult = await _inventoryService.Reserve(orderId, cmd.Items);
        if (!inventoryResult.IsSuccess)
        {
            await _paymentService.Refund(orderId);     // Compensate
            await _orderService.CancelOrder(orderId);  // Compensate
            return Result.Failure(inventoryResult.Error);
        }

        await _orderService.ConfirmOrder(orderId);
        return Result.Success(orderId);
    }
}
```
- Centralized flow control, easy to understand
- Orchestrator is a single point of failure (make it resilient)
- Use with MassTransit `MassTransitStateMachine` or Wolverine saga support

### Outbox Pattern (Reliable Messaging)
```
Problem: Service updates DB then publishes event. If publish fails -> inconsistency.

Solution:
1. Write business data + event to SAME database transaction (outbox table)
2. Background worker reads outbox table and publishes to message broker
3. Mark outbox entry as published

CREATE TABLE Outbox (
    Id BIGINT IDENTITY PRIMARY KEY,
    EventType NVARCHAR(256),
    Payload NVARCHAR(MAX),
    CreatedAt DATETIME2,
    PublishedAt DATETIME2 NULL
);
```
- MassTransit has built-in EF Core outbox support
- Wolverine has built-in outbox with durable messaging

### API Gateway Patterns
- **BFF (Backend for Frontend)**: One gateway per client type (web, mobile, admin)
- **YARP** (.NET reverse proxy): High-performance, configurable in C#
- **Rate limiting**: `Microsoft.AspNetCore.RateLimiting` (fixed window, sliding window, token bucket)
- **API Composition**: Gateway aggregates multiple service calls into single response

### Service Discovery & Health
```csharp
// Health checks
builder.Services.AddHealthChecks()
    .AddNpgSql(connStr)
    .AddRabbitMQ(rabbitConnStr)
    .AddRedis(redisConnStr)
    .AddCheck<CustomHealthCheck>("custom");

app.MapHealthChecks("/health/live", new() { Predicate = _ => false }); // Liveness
app.MapHealthChecks("/health/ready");  // Readiness (includes dependencies)
```

### Resilience with Polly v8
```csharp
// Define resilience pipeline
builder.Services.AddHttpClient<ICatalogClient>()
    .AddResilienceHandler("catalog", pipeline =>
    {
        pipeline.AddRetry(new RetryStrategyOptions<HttpResponseMessage>
        {
            MaxRetryAttempts = 3,
            BackoffType = DelayBackoffType.Exponential,
            ShouldHandle = new PredicateBuilder<HttpResponseMessage>()
                .Handle<HttpRequestException>()
                .HandleResult(r => r.StatusCode >= HttpStatusCode.InternalServerError)
        });
        pipeline.AddCircuitBreaker(new CircuitBreakerStrategyOptions<HttpResponseMessage>
        {
            BreakDuration = TimeSpan.FromSeconds(30),
            SamplingDuration = TimeSpan.FromSeconds(60),
            FailureRatio = 0.5,
            MinimumThroughput = 10
        });
        pipeline.AddTimeout(TimeSpan.FromSeconds(5));
    });
```

### Observability Stack
```
Distributed Tracing:  OpenTelemetry -> Jaeger/Zipkin/Azure Monitor
Metrics:              OpenTelemetry -> Prometheus -> Grafana
Logging:              Serilog -> Seq/ELK/Loki
Health:               /health endpoints -> Kubernetes probes
```

#### Correlation & Tracing
```csharp
// ASP.NET Core automatically propagates trace context (W3C TraceContext)
builder.Services.AddOpenTelemetry()
    .WithTracing(tracing => tracing
        .AddAspNetCoreInstrumentation()
        .AddHttpClientInstrumentation()
        .AddEntityFrameworkCoreInstrumentation()
        .AddSource("MyService")  // Custom ActivitySource
        .AddOtlpExporter());

// Custom spans
private static readonly ActivitySource _source = new("MyService");

public async Task<Order> ProcessOrder(OrderRequest req)
{
    using var activity = _source.StartActivity("ProcessOrder");
    activity?.SetTag("order.customerId", req.CustomerId);
    // ... work ...
}
```

### Containerization
```dockerfile
# Multi-stage build (minimal image)
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY *.sln .
COPY src/**/*.csproj ./
RUN for f in *.csproj; do mkdir -p "src/$(basename $f .csproj)" && mv "$f" "src/$(basename $f .csproj)/"; done
RUN dotnet restore

COPY . .
RUN dotnet publish src/WebApi -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:9.0-alpine AS runtime
WORKDIR /app
COPY --from=build /app .
USER app
EXPOSE 8080
ENTRYPOINT ["dotnet", "WebApi.dll"]
```
- Use `.dockerignore` to exclude bin/obj/node_modules
- Alpine images for smallest size
- Non-root user (`USER app`) for security
- Layer ordering: restore before copy source (cache NuGet packages)

## Related Files

- [[cloud-patterns]], [[cloud-patterns-catalog]] — pattern implementations and catalog.
- [[architecture]] — architectural style and when to split.
- [[layer-boundaries]] — the in-process boundaries that replace service boundaries in a monolith.
- [[rabbitmq]] — broker conventions when the messaging module is active.
