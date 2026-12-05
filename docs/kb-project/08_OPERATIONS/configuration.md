---
title: "Configuration"
category: "operations/configuration"
tags: [operations, configuration, appsettings, environment]
summary: "TEMPLATE: where each host's configuration lives, the settings that change behaviour (with defaults and environment-variable names), and where secrets come from — never the secrets themselves."
---

# Configuration

> Delete this banner. **No secret values, connection strings with passwords, or keys in this file.** Write where a secret comes from (user secrets, environment variable, vault, CI secret) and who manages it. One section per host or subsystem.

## Purpose

The configuration touch-points a developer or agent needs to know: which file, which key, what it does, what the default is, and which environments override it.

## Core Concepts

### Sources and precedence

<!-- FILL: The configuration sources in load order (appsettings.json → appsettings.{Environment}.json → user secrets → environment variables → vault), and which environments exist (match `git.environments`). -->

| Source | Used in | Holds |
|---|---|---|
| `appsettings.json` | all | non-secret defaults |
| | | |

### Secrets

<!-- FILL: One row per secret: the key, where it comes from per environment, who rotates it. -->

| Key | Local | Test | Production | Rotated by |
|---|---|---|---|---|
| | | | | |

## How It Works

### API

<!-- FILL: The file path ({{solution.projects.api}}/appsettings*.json) and the keys that change behaviour, one bullet each: `Section:Key` (env `Section__Key`) — values, default per environment, what it does, link to the doc that explains it. -->

### UI

<!-- FILL: The UI host's configuration file and keys (e.g. the API base URL). Remember a WebAssembly UI's configuration is public: nothing secret may live there. -->

### Database

<!-- FILL: Connection-string names, provider switches, migration settings, safety checks that are configurable. -->

### Messaging, cache, external systems

<!-- FILL: One subsection per subsystem that has settings: broker, cache, each external integration. Only the keys and their meaning. -->

### Logging and observability

<!-- FILL: Log levels per environment, sinks, retention, the personal-data logging rule (link the GDPR register if one exists). -->

### Scale-out

<!-- FILL: Settings that change when more than one instance runs (distributed cache, leader election or job gate, shared file storage, data-protection keys). Delete if the project runs a single instance. -->

## Examples

<!-- FILL: A minimal local appsettings.Development.json with placeholders instead of secrets. -->

```json
{
}
```

## Trade-offs and Decisions

<!-- FILL: Configuration decisions with reasons (e.g. "feature toggles live in the database, not in appsettings, so they change without a deploy"). -->

## Related Files

- [[build-and-run]]
- [[deployment]]
- [[caching]]
- [[background-jobs]]
