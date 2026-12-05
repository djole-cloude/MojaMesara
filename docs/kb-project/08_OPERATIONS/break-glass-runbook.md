---
title: "Break-Glass Runbook"
category: "operations/incident"
tags: [operations, incident, break-glass, emergency-access, triage, runbook]
summary: "TEMPLATE: what anyone in the company does when production is in trouble and the platform owner is unreachable — where the emergency credentials are, how to get access, symptom-by-symptom triage, what never to do, and how to hand back. Contains no secrets."
---

# Break-Glass Runbook

> Delete this banner. Written for **everyone except** the person who runs the platform day to day. It links to the detailed operations docs instead of repeating them and contains **no passwords**, only where they are. Base shape: core `_templates/runbook.md`.

## Purpose

<!-- FILL: Who runs the platform day to day (role), and when this runbook applies: "production is down or degraded AND the platform owner has not answered within N minutes (phone, then e-mail, then chat)". Add: "For anything that can wait until tomorrow, wait." -->

## Core Concepts

### Where access is

<!-- FILL: Every credential the runbook needs, by location only. Who the break-glass holders are, by role. -->

| Item | Where it is | Who can open it |
|---|---|---|
| Hosting console login | password manager, entry "..." | break-glass holders |
| Server or cluster access key | | |
| DNS registrar, git host organisation owner | | |

### Terms

| Term | Meaning |
|---|---|
| **Break glass** | Using the emergency credentials. Every use is reported afterwards and followed by rotation. |
| **Read-only first** | Look before you change. Most incidents are diagnosed with read-only commands alone. |

<!-- FILL: Add terms specific to the platform (e.g. "GitOps: a hand edit is reverted unless it also lands in git"). -->

### Never, under any circumstances

- delete a volume, a database, a namespace or a server;
- run `DROP`, `TRUNCATE`, or `DELETE` without `WHERE` on a production database;
- restore over production;
- open firewall ports or change DNS;
- paste any secret into chat, a ticket, a commit or a screenshot.

<!-- FILL: Add project-specific items (systems on the same infrastructure that must not be touched). -->

## How It Works

### 1. Get access

<!-- FILL: Numbered steps, with the commands, from "open the password-manager entry" to "I can run read-only commands". Hosts by role, not by person. -->

### 2. First five minutes of every incident

<!-- FILL: The read-only commands that show the state of everything (hosts, app processes, database, queues, certificates). Write down the time and output: it goes into the incident note. -->

```bash
# TEMPLATE
```

### 3. Triage by symptom

| Symptom | Check (read-only) | Safe fix | Details |
|---|---|---|---|
| API returns 5xx | | restart the app, not the database | [[deployment]] |
| Site unreachable, certificate error | | | |
| Database errors, app cannot connect | | | |
| Disk full | | stop the writer; never delete database files by hand | |
| Data loss, restore needed | | **never restore over production**: restore elsewhere, compare, decide with the owner | |
| Background work or messages stuck | | restart the consumer, not the broker | |
| Alerts flooding | | silence for a few hours; fix the cause later | |

### 4. When to stop and escalate

Stop and wait for the owner (or the hosting provider's support) when the fix needs an action from the "Never" list, when several servers are down at once, or when a restore over live data looks necessary. A slow, safe recovery beats a fast destructive one.

### 5. After the incident

1. Write a short incident note (what happened, timeline, what was changed, what is still open) where the team tracks incidents. **No secrets in it.**
2. Every hand change must also land in git, or the next deploy undoes it.
3. Tell the owner which credentials were used; they are rotated after every break-glass session.

## Trade-offs and Decisions

| Decision | Reason |
|---|---|
| Credentials live in the password manager, not in the repo or a shared drive | One leaked credential is full control of production |
| The runbook allows restarts, never deletions | Restarts are reversible; deletions are not |
| Every break-glass use is followed by rotation | The credentials were exposed to more people than usual |
| Triage links to the detailed docs instead of copying them | One source of truth per procedure |

## Related Files

- [[deployment]]
- [[configuration]]
- [[runbook]]
