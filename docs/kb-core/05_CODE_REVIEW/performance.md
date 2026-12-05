---
title: "Performance - Deep Optimization Guide"
category: "code-review"
tags: [code-review, performance, memory, caching, ef-core, benchmarking]
summary: "Measurement-first .NET performance guide: allocation control, collections, strings, async, EF Core query tuning, in-process and hybrid caching, HTTP and red flags to catch in review."
---

# Performance - Deep Optimization Guide

> **Project context.** Rules here are generic. Active stack modules (`project.yaml → stack`), project invariants and `overrides:` take precedence.

## Purpose

Reference for reviewing performance-sensitive changes and for tuning a measured hot path. Code samples use a literal `Acme` namespace; read it as `{{solution.root_namespace}}`.

Persistence caveat: when [[persistence]] puts data access behind `{{stack.type_names.repository}}` / `{{stack.type_names.read_repository}}` / `{{stack.type_names.unit_of_work}}`, the EF Core advice below (tracking, projection, split queries, compiled queries, bulk operations) applies **inside the repository / query implementation** in `{{solution.projects.infrastructure_persistence}}`, or as a new dedicated read-repository method. Do not hand-write `DbContext` queries in handlers or endpoints to "optimise" them. ORM specifics live in the module for `{{stack.orm}}` (e.g. [[efcore]]) and in [[ef-core-mastery]].

## How It Works

### Measurement Tools
- **BenchmarkDotNet**: Micro-benchmarks with statistical analysis
- **dotnet-counters**: Real-time runtime metrics (GC, threadpool, exceptions)
- **dotnet-trace**: Collect ETW traces for analysis
- **dotnet-dump**: Capture and analyze memory dumps
- **dotnet-gcdump**: GC-specific heap analysis
- **MiniProfiler**: Web request profiling with SQL timing
- **PerfView**: Deep JIT, GC, allocation analysis (Microsoft tool)
- **JetBrains dotMemory/dotTrace**: Integrated with Rider

### Golden Rules
1. **Measure first**. Never optimize without a benchmark.
2. **Optimize the algorithm, not the code** (O(n) vs O(n^2) matters more than micro-opts).
3. **Hot paths only**. 80% of time is spent in 20% of code.
4. **Allocation is the enemy**. GC pressure dominates most .NET perf issues.

### Allocation-Free Patterns

#### Span<T> and Memory<T>
```csharp
// Parse without allocating substrings
ReadOnlySpan<char> input = "key=value".AsSpan();
int eq = input.IndexOf('=');
ReadOnlySpan<char> key = input[..eq];      // No allocation!
ReadOnlySpan<char> value = input[(eq+1)..]; // No allocation!

// Stack-allocated buffer
Span<byte> buffer = stackalloc byte[256];
int bytesRead = stream.Read(buffer);
ProcessData(buffer[..bytesRead]);

// String creation from span
string result = string.Create(key.Length + value.Length + 1, (key, value),
    static (span, state) =>
    {
        state.key.CopyTo(span);
        span[state.key.Length] = ':';
        state.value.CopyTo(span[(state.key.Length + 1)..]);
    });
```

#### ArrayPool and Object Pooling
```csharp
// Rent from shared pool (no allocation after warmup)
var buffer = ArrayPool<byte>.Shared.Rent(4096);
try
{
    var bytesRead = await stream.ReadAsync(buffer, ct);
    ProcessData(buffer.AsSpan(0, bytesRead));
}
finally
{
    ArrayPool<byte>.Shared.Return(buffer, clearArray: true);
}

// Object pooling for expensive objects
public class ExpensiveProcessor
{
    private static readonly ObjectPool<StringBuilder> _sbPool =
        new DefaultObjectPoolProvider().CreateStringBuilderPool(256, 4096);

    public string Process(IEnumerable<string> items)
    {
        var sb = _sbPool.Get();
        try
        {
            foreach (var item in items)
                sb.Append(item).Append(',');
            return sb.ToString();
        }
        finally { _sbPool.Return(sb); }
    }
}
```

#### Avoiding Closure Allocations
```csharp
// BAD: Lambda captures `threshold` -> closure object allocated per call
void Filter(List<int> items, int threshold)
{
    var result = items.Where(x => x > threshold);  // Closure allocation!
}

// GOOD: Pass state explicitly (no closure)
void Filter(List<int> items, int threshold)
{
    // Use a local function that doesn't capture
    // Or use a struct-based approach:
    foreach (var item in items)
    {
        if (item > threshold) yield return item;
    }
}

// GOOD: Static lambda when no captures needed
items.Where(static x => x > 0);  // Cached delegate, zero allocation
```

### Collection Performance

#### Choosing the Right Collection
| Need | Collection | Why |
|------|-----------|-----|
| Sequential access | `List<T>` | Contiguous memory, cache-friendly |
| Frequent inserts/removes | `LinkedList<T>` | O(1) insert at known position |
| Key lookup | `Dictionary<K,V>` | O(1) amortized lookup |
| Read-heavy lookup | `FrozenDictionary<K,V>` | Optimized hash, ~40% faster reads |
| Unique items | `HashSet<T>` | O(1) contains check |
| Sorted data | `SortedSet<T>` / `SortedDictionary<K,V>` | O(log n) operations |
| Thread-safe | `ConcurrentDictionary<K,V>` | Lock-free reads |
| Stack semantics | `Stack<T>` | O(1) push/pop |
| Queue semantics | `Queue<T>` | O(1) enqueue/dequeue |
| Fixed size, inline | `InlineArray` (C# 12) | Zero-allocation, stack |

#### Collection Capacity
```csharp
// Pre-allocate when size is known (avoids resize + copy)
var list = new List<OrderDto>(expectedCount);
var dict = new Dictionary<Guid, Order>(expectedCount);

// CollectionsMarshal for zero-copy List access
var span = CollectionsMarshal.AsSpan(list);
for (int i = 0; i < span.Length; i++)
    span[i].Process();  // Direct memory access, no bounds checks
```

### String Performance
```csharp
// Comparison (ordinal is fastest)
str1.Equals(str2, StringComparison.Ordinal)           // Exact match
str1.Equals(str2, StringComparison.OrdinalIgnoreCase)  // Case-insensitive

// Concatenation
// 1-4 strings: string.Concat (compiler optimizes + operator to this)
// Loop: StringBuilder
// Known format: string.Create or $"" interpolation (compiler-optimized in .NET 6+)
// Span-based: stackalloc + TryFormat

// Interpolated string handler (zero-alloc logging)
[InterpolatedStringHandler] // Custom handler can avoid allocation when log level disabled
logger.LogDebug($"Processing order {orderId} with {items.Count} items");

// SearchValues (.NET 8+) for optimized character searching
private static readonly SearchValues<char> _vowels = SearchValues.Create("aeiouAEIOU");
int index = span.IndexOfAny(_vowels);  // SIMD-accelerated
```

### Async Performance
```csharp
// ValueTask: Avoid allocation when result is often synchronous
public ValueTask<Order?> GetFromCacheAsync(Guid id)
{
    if (_cache.TryGetValue(id, out var order))
        return ValueTask.FromResult<Order?>(order);  // No Task allocation!
    return GetFromDatabaseAsync(id);  // Only allocate when needed
}

// Task.WhenAll for independent operations
var (orders, customers, products) = (
    await Task.WhenAll(
        GetOrdersAsync(ct),
        GetCustomersAsync(ct),
        GetProductsAsync(ct)));

// Channel for high-throughput pipelines (faster than BlockingCollection)
var channel = Channel.CreateBounded<WorkItem>(new BoundedChannelOptions(1000)
{
    SingleReader = true,
    SingleWriter = false,
    FullMode = BoundedChannelFullMode.Wait
});
```

### EF Core Performance
```csharp
// 1. Project - don't load full entities for reads
.Select(o => new OrderDto { Id = o.Id, Total = o.Total })

// 2. No tracking for read-only
.AsNoTracking()

// 3. Split queries for multiple includes
.Include(o => o.Items).Include(o => o.Customer).AsSplitQuery()

// 4. Compiled queries for hot paths
private static readonly Func<AppDb, Guid, CancellationToken, Task<Order?>>
    _getById = EF.CompileAsyncQuery((AppDb db, Guid id, CancellationToken ct) =>
        db.Orders.FirstOrDefault(o => o.Id == id));

// 5. Bulk operations (no entity loading)
await _context.Orders.Where(o => o.IsExpired).ExecuteDeleteAsync(ct);

// 6. Raw SQL for complex queries
await _context.Database.SqlQueryRaw<ReportRow>(sql).ToListAsync(ct);

// 7. Tag queries for log correlation
.TagWith("GetActiveOrders - OrderService")
```

### In-Process Caching (IMemoryCache)

Use `IMemoryCache` for expensive, frequently-read data that is the same for all users and doesn't need to survive app restarts. OutputCache (below) is for full HTTP responses; `IMemoryCache` is for service-level or repository-level data.

```csharp
// DI setup — already built into ASP.NET Core host; explicit call only needed for non-web hosts
builder.Services.AddMemoryCache();
```

#### Cache-aside pattern (preferred)

```csharp
// Acme.Infrastructure.Persistence/Queries/TypeCodes/TypeCodeQuery.cs
public sealed class TypeCodeQuery(AcmeDbContext context, IMemoryCache cache) : ITypeCodeQuery
{
    private static readonly TimeSpan Duration = TimeSpan.FromMinutes(30);

    public async Task<IReadOnlyList<TypeCode>> GetAllAsync(CancellationToken ct = default)
    {
        // GetOrCreateAsync: thread-safe single-evaluation under load
        return await cache.GetOrCreateAsync(
            "typecodes:all",
            async entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = Duration;
                return (IReadOnlyList<TypeCode>)await context.TypeCodes
                    .AsNoTracking()
                    .ToListAsync(ct);
            }) ?? [];
    }

    public void Invalidate() => cache.Remove("typecodes:all");
}
```

#### Key naming convention

Use `"<entity>:<scope>"` format — e.g. `"typecodes:all"`, `"site:42:settings"`, `"customer:99:roles"`. Never use just an int or GUID — collisions across entity types are silent.

#### When NOT to use IMemoryCache

| Situation | Reason | Alternative |
|---|---|---|
| User-specific data | Cache would return wrong user's data | No cache, or key per user ID |
| Multi-instance deployment | Each instance has its own cache; invalidation must reach every instance ([[caching]]) | `IDistributedCache` / `HybridCache` |
| Large objects (> 1 MB) | LOH pressure | Consider `IDistributedCache` |
| Full HTTP GET responses | Overkill for HTTP layer | Use `OutputCache` instead |

#### HybridCache (.NET 9+ — `Microsoft.Extensions.Caching.Hybrid`)

When deploying multiple instances, `HybridCache` provides L1 (in-process) + L2 (distributed) caching with stampede protection. It is the long-term replacement for the `IMemoryCache` + `IDistributedCache` combo:

```csharp
// DI
builder.Services.AddHybridCache();

// Usage (same cache-aside pattern, stampede-proof by default)
public async Task<IReadOnlyList<TypeCode>> GetAllAsync(CancellationToken ct = default)
{
    return await hybridCache.GetOrCreateAsync(
        "typecodes:all",
        async _ => (IReadOnlyList<TypeCode>)await LoadFromDbAsync(ct),
        new HybridCacheEntryOptions { Expiration = TimeSpan.FromMinutes(30) },
        cancellationToken: ct);
}
```

---

### HTTP Performance
```csharp
// Proper HttpClient usage (IHttpClientFactory)
builder.Services.AddHttpClient<ICatalogApi>(client =>
{
    client.BaseAddress = new Uri("https://catalog.internal");
    client.Timeout = TimeSpan.FromSeconds(5);
})
.AddStandardResilienceHandler();  // Polly retry + circuit breaker

// Response compression
builder.Services.AddResponseCompression(opts =>
{
    opts.EnableForHttps = true;
    opts.Providers.Add<BrotliCompressionProvider>();
    opts.Providers.Add<GzipCompressionProvider>();
});

// Output caching (.NET 7+)
builder.Services.AddOutputCache(options =>
{
    options.AddBasePolicy(b => b.Cache());
    options.AddPolicy("Orders", b => b
        .Expire(TimeSpan.FromMinutes(5))
        .Tag("orders"));
});

// Invalidate
app.MapPost("/api/orders", async (IOutputCacheStore store, ...) =>
{
    // ... create order ...
    await store.EvictByTagAsync("orders", ct);
});
```

### Benchmarking Template
```csharp
[MemoryDiagnoser]
[SimpleJob(RuntimeMoniker.Net90)]
public class MyBenchmarks
{
    private List<int> _data = null!;

    [GlobalSetup]
    public void Setup() => _data = Enumerable.Range(0, 10_000).ToList();

    [Benchmark(Baseline = true)]
    public int LinqSum() => _data.Sum();

    [Benchmark]
    public int ForLoopSum()
    {
        var sum = 0;
        foreach (var item in _data) sum += item;
        return sum;
    }

    [Benchmark]
    public int SpanSum()
    {
        var sum = 0;
        foreach (var item in CollectionsMarshal.AsSpan(_data)) sum += item;
        return sum;
    }
}
// Run: dotnet run -c Release --project Benchmarks
```

### Red Flags in Production Code
- `ToList()` called before `Where()` (loads everything, filters in memory)
- `string +` in loops (quadratic allocation)
- `Task.Run` wrapping async IO (wasting threadpool thread)
- `new HttpClient()` per request (socket exhaustion)
- Large objects (>85KB) created frequently (LOH fragmentation)
- `Regex` without `[GeneratedRegex]` or `RegexOptions.Compiled`
- `DateTime.Now` / `DateTime.UtcNow` instead of an injected `TimeProvider` (timezone issues, slower, untestable; use `{{stack.type_names.business_now}}`)
- Missing `ConfigureAwait(false)` in library code
- `.Result` / `.Wait()` on hot paths (thread starvation)

## Related Files

- [[code-review]] — performance items of the review checklist.
- [[ef-core-mastery]] — query translation, tracking and projection in depth.
- [[persistence]] — where data access code is allowed to live.
- [[caching]] — cache placement and multi-instance invalidation.
- [[csharp-patterns]] — allocation-aware idioms.
- [[external-integrations]] — HTTP client resilience at the integration seam.
