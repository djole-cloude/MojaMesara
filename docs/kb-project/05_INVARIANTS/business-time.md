---
title: "Invariant: Business Time"
category: "invariants/business-time"
tags: [invariant, time, utc, timezone, timeprovider]
summary: "Every stored date and time is a UTC instant taken from TimeProvider; the UI converts it to Europe/Belgrade for display and converts user input back to UTC."
---

# Invariant: Business Time

## Purpose

> **Rule:** Every stored date and time is a UTC instant taken from TimeProvider; the UI converts it to Europe/Belgrade for display and converts user input back to UTC.

Order times, delivery slots and opening hours decide what a shop prepares and when a customer is served. Mixing local and UTC values shifts them by one or two hours depending on daylight saving time: an order placed at 23:30 lands on the wrong day, a delivery slot shows an hour off, and reports by day disagree. The core conventions leave the choice between UTC and a local wall clock to each project; for {{project.name}} it is UTC.

## Core Concepts

| Term | Meaning | Where |
|---|---|---|
| **UTC instant** | A point in time stored as `DateTimeOffset` with offset zero | Domain properties, `timestamptz` columns in PostgreSQL |
| **Business now** | The current instant: `{{stack.type_names.business_now}}` | Injected `TimeProvider` in Application and Infrastructure |
| **Display zone** | `Europe/Belgrade` (CET/CEST) | UI only, when formatting and parsing |
| **Wall-clock value** | A time without a date or zone, such as an opening hour "08:00" | `TimeOnly`, interpreted in the display zone |

## How It Works

### The rule in full

1. Every stored instant (created, changed, ordered, delivered) is a UTC `DateTimeOffset` from the injected `TimeProvider`. Never `DateTime.Now`, `DateTime.UtcNow` or `DateTimeOffset.Now`.
2. PostgreSQL columns for instants are `timestamptz`; Npgsql writes UTC only, which enforces the rule at the database edge.
3. Recurring wall-clock values (opening hours, a delivery window "10:00–12:00") are `TimeOnly` and mean Belgrade time. They are not instants and are not converted on storage.
4. The API exchanges instants as ISO 8601 with offset. The UI converts to `Europe/Belgrade` for display and converts user input back to UTC before sending.
5. "Today" for a shop or a customer is the Belgrade calendar day, derived from the UTC instant when needed; it is never the server's local day.

### Why

Servers and containers run in UTC, customers and shops live in Belgrade time with daylight saving changes twice a year. Storing UTC keeps ordering, comparison and arithmetic exact; converting only at the UI keeps the zone logic in one place.

### Where it applies

| Area | Applies | Note |
|---|---|---|
| Domain and Application | yes | Instants as `DateTimeOffset`, time from `TimeProvider` |
| Persistence | yes | `timestamptz` for instants, `time` for wall-clock values |
| API contracts | yes | ISO 8601 with offset |
| UI | yes | The only place that converts to and from `Europe/Belgrade` |
| Tests | yes | `FakeTimeProvider`, never the system clock |

### How it is enforced

| Mechanism | What it catches | Where |
|---|---|---|
| Pre-commit pattern | `DateTime.Now` / `DateTime.UtcNow` in staged code | `conventions.forbidden_patterns` |
| Npgsql | Writing a non-UTC `DateTime` to `timestamptz` throws | PostgreSQL provider |
| Unit tests with `FakeTimeProvider` | Handlers that read the real clock | Unit test project |
| Code review | `DateTimeOffset.Now`, local conversions outside the UI | [[code-review]] |

### Common violations

| Symptom | Cause | Fix |
|---|---|---|
| Order shows one or two hours off | Value stored as local time or converted twice | Store UTC; convert once, in the UI |
| Test passes or fails depending on the time of day | Code reads the system clock | Inject `TimeProvider`; use `FakeTimeProvider` in tests |
| "Cannot write DateTime with Kind=Local to PostgreSQL type timestamptz" | A local `DateTime` reached the database | Use `DateTimeOffset` from `TimeProvider` |

## Examples

```csharp
// Correct
var orderedAt = timeProvider.GetUtcNow();
```

```csharp
// Wrong: host-dependent, untestable, and rejected by the pre-commit hook
var orderedAt = DateTime.Now;
```

## Trade-offs and Decisions

Storing Belgrade local time was rejected: the daylight saving switch makes one hour ambiguous and one hour missing every year. Only {{project.owners.architect}} may change this invariant, and a change updates `project.yaml`, this file and the enforcing tests in one PR.

## Related Files

- [[conventions]]
- [[gotchas]]
- [[owner-only-writes]]
