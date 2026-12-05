---
title: "Background Jobs — Run Once Across Instances"
category: "architecture/background-jobs"
tags: [architecture, background-services, hosted-services, scale-out, leader-election, concurrency, atomic-claims]
summary: "How hosted services behave when the API runs on several instances: a job gate with one leader lease per singleton job, the lease lifecycle and failure modes, which services stay per instance, and atomic conditional-UPDATE claims that keep database-backed queues exactly-once."
---

# Background Jobs — Run Once Across Instances

## Purpose

An API host often runs sweeps and pollers as hosted services. With one process each runs once. With two or more instances, every instance runs every hosted service, yet a sweep that sends orders, e-mails or calls a rate-limited vendor must still run on **one** instance. This file is the generic pattern: the job gate with per-job leader leases, and atomic row claims. The project's inventory of hosted services, with the decision for each, lives in the overlay `background-jobs.md`, which extends this file.

`Acme` in code blocks stands for `{{solution.root_namespace}}`.

## Core Concepts

| Concept | Meaning |
|---|---|
| **`IBackgroundJobGate`** | Application port. `CanRunAsync(jobName, ct)`: may this instance run the job now? Never throws, except for cancellation. |
| **Single-instance gate** | Always `true`, no I/O. Registered when the host runs as one instance, so that mode behaves exactly as before. |
| **Leader lease** | Scale-out gate backed by a shared store (for example Redis or Valkey). Key `{prefix}:leader:{jobName}` = owning instance id, short TTL. **One lease per job.** |
| **Job name** | A service's `public const string JobName`, stable and kebab-case (`order-dispatch-sweep`). Reuse it as the service's log category. A service with several independent work units uses one lease per unit (`mailbox-ingestion:{server}`). |
| **Atomic claim** | `{{stack.type_names.repository}}.UpdateWhereAsync(where, set, ct)`: one `UPDATE … WHERE Id = @id AND Status = 'Pending'`. Rows affected `1` = claimed; `0` = someone else has it. See [[persistence]]. |

## How It Works

### The gate in a sweep

Each gated service asks once per tick, after its own kill switch and before any work:

```csharp
while (await timer.WaitForNextTickAsync(stoppingToken).ConfigureAwait(false))
{
    if (!optionsMonitor.CurrentValue.SweepEnabled)   // the service's own kill switch, if any
    {
        continue;
    }

    if (!await jobGate.CanRunAsync(JobName, stoppingToken).ConfigureAwait(false))
    {
        continue;                                    // another instance holds the lease
    }

    // dispatch the command, unchanged
}
```

Interval, logging and error handling stay in the service. Register the gate before every job service, so the host starts it first and stops it last.

### Lease lifecycle (scale-out)

| Step | Store operation | When |
|---|---|---|
| Contend | `SET key instanceId NX PX <ttl>`; on an ambiguous reply, fall back to the renew script (our own SET may have landed with its reply lost) | First `CanRunAsync` for the job, then every renew tick while not holding it |
| Hold | Compare-and-pexpire script: reset the TTL only while the value is still our id | Every renew interval, from one hosted renew loop |
| Answer | None: the holder answers from memory while the lease is locally valid | Every tick |
| Release | Compare-and-delete script | Host shutdown |

Reference timings: TTL 30 s, renew every 10 s.

| Event | Effect |
|---|---|
| Leader stops gracefully (rolling deploy) | Leases deleted; a survivor takes each job on its next renew tick (≤ renew interval). |
| Leader crashes | Keys expire after ≤ TTL; survivors take over within TTL + renew interval, without waiting for the job's own interval. |
| Store unavailable | The holder keeps its claim only until *last confirmation start + TTL* (nobody else can hold it meanwhile), then **the job pauses** on every instance. One warning per job per outage; resumes on the first successful renew. |
| A tick is still running when the lease is lost | Not interrupted. Atomic claims make a short overlap harmless for queue-based jobs. |

### Gated vs per instance

| Service kind | Decision | Why |
|---|---|---|
| Sweep with external side effects (sends e-mail, orders, vendor pushes) | Gated | Must not happen twice |
| Poller of an external system | Gated | One poller per external account; avoids rate limits and duplicates |
| Queue worker over a database table | Gated **and** atomic claim | The claim makes a lease handover overlap safe |
| Idempotent global cleanup | Gated | N runs would be correct but N times the work |
| Startup hydration each instance needs (loading a token it serves calls with) | Per instance for hydration; the refresh itself gated | Each instance needs the value; only one may rotate it |
| Message-broker consumer | Per instance | The broker gives each message to one competing consumer |
| Connection holders (pub/sub subscriber, outbound tunnel, heartbeat) | Per instance | Each instance must hold its own |
| The gate's own renew loop | Per instance | It is the mechanism |

**Enforce the table with an architecture test**: every hosted service in the host and Infrastructure projects either takes `IBackgroundJobGate` or is listed as per-instance with its reason. A new service then cannot silently run N times.

### Atomic claims (database-backed queues)

| Claim shape | Lost race |
|---|---|
| `Pending → Processing`, set started-at, increment the attempt count | Try the next pending row (bounded number of attempts) |
| Claim every due row `Pending → Claimed` before processing any | Row skipped |
| Per item, inside **its own transaction**: claim, do the work, set the final status, commit | The competitor's UPDATE waits on the row lock, then matches 0 rows; a crash rolls the claim back so the item stays pending |

A conditional `UPDATE` is atomic on every relational provider, so the same code works on each database in `{{stack.databases}}` without a schema change. Test it against each provider with an integration test (see [[testcontainers]]).

**Never** claim by reading the row, checking its status in memory and then saving: two instances read `Pending` at the same time and both proceed.

## Examples

A new periodic job:

1. `public const string JobName = "invoice-reminder-sweep";`
2. Inject `IBackgroundJobGate jobGate`; add the gate check at the top of each tick.
3. If it processes rows, claim them with `UpdateWhereAsync` on the expected status.
4. Add it to the overlay inventory with its decision.

A per-instance service: add it to the architecture test's per-instance list with the reason, and to the overlay inventory.

## Trade-offs and Decisions

- **Per-job leases, not one global leader.** Jobs spread across instances, one stuck job's lease does not hold every other job, and the store answers "where does job X run?" with one read. Cost: one tiny store call per job per renew interval.
- **Gate check per tick, not a wrapper that starts and stops the service.** `BackgroundService` is not restartable by contract, some services must hydrate on every instance, and multi-unit services need one lease per unit inside their loop. One guarded line keeps cadence, logging and kill switches untouched.
- **Store down means pause, not run.** Running every job on every instance during an outage would duplicate e-mails and orders; pausing only delays them. Atomic claims are the second line of defence either way.
- **TTL and renew interval.** Short enough that a crashed instance's jobs move in under a minute, long enough to ride out two missed renewals (GC pause, store failover).
- **Known gap to document per project.** Work that is read-then-write without a row claim relies on the lease alone; a lease lost mid-tick can overlap one tick. Name such jobs in the overlay.

## Related Files

- [[caching]] — the other multi-instance pattern.
- [[persistence]] — `UpdateWhereAsync`.
- [[testcontainers]]
- [[clean-architecture]]
