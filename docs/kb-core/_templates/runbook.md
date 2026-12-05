---
title: "TEMPLATE — Runbook: Situation Name"
category: "operations/TEMPLATE"
tags: [operations, runbook, TEMPLATE]
summary: "One specific sentence: which situation this runbook handles, who runs it, and what it never does."
---

# TEMPLATE — Runbook: Situation Name

> Delete this banner. A runbook is a procedure someone follows under pressure: a deployment, a rollback, a restore, an incident, a go-live. Write it for the least experienced person who may have to run it. It lives in `{{kb.project_dir}}/08_OPERATIONS/`. **It never contains a secret** — only where the secret is and who can open it. Link to detailed docs instead of copying them: one source of truth per procedure.

## Purpose

<!-- FILL: When to use this runbook (the trigger: "production is down and the platform owner has not answered in 30 minutes", "release day", "restore requested"). When NOT to use it ("anything that can wait until tomorrow, waits"). Who is expected to run it. -->

## Core Concepts

### Access

<!-- FILL: Every credential, console or tool the procedure needs: where it is, who can open it. Never the value itself. -->

| Item | Where it is | Who can open it |
|---|---|---|
| TEMPLATE | password manager entry "..." | roles, never personal names |

### Terms

<!-- FILL: Terms a stressed reader needs explained: "read-only first", "GitOps reverts hand edits", "the release tag", etc. -->

| Term | Meaning |
|---|---|
| | |

### Never, under any circumstances

<!-- FILL: The irreversible actions this runbook forbids. Typical: delete a volume, database, namespace or server; run DROP / TRUNCATE / DELETE without WHERE on production; restore over production; change DNS or firewall rules; paste a secret into chat, a ticket, a commit or a screenshot. -->

- TEMPLATE

## How It Works

### 1. Preconditions

<!-- FILL: What must be true before step 2: access works, the right version is identified, a backup exists, users are informed, the change window is open. A checklist. -->

- [ ] TEMPLATE

### 2. Steps

<!-- FILL: Numbered steps. Each step: the action, the exact command (or UI path), the expected result, and what to do if the result differs. Time-box steps that may hang. Commands from project.yaml (`commands.*`, `pr_gate.*`) are quoted, not paraphrased. -->

1. TEMPLATE — action. Expected: ...

### 3. Triage by symptom

<!-- FILL: For incident runbooks. One row per symptom: what to check (read-only), the safe fix, and the detailed doc. Safe fixes are reversible: restart, re-sync, retry, roll back. -->

| Symptom | Check | Safe fix | Details |
|---|---|---|---|
| | | | |

### 4. Verify

<!-- FILL: How to prove it worked: smoke test URLs from `git.environments`, a health endpoint, a log line, a count compared before and after. "Looks fine" is not verification. -->

### 5. Roll back

<!-- FILL: The exact way back, including which backup or tag to use and how long it takes. If there is no rollback, say so in bold and say what replaces it. -->

### 6. When to stop and escalate

<!-- FILL: The conditions that end the attempt: the next step is on the "Never" list, two failures in a row, data loss is possible. Who to escalate to ({{project.owners.release_owner}}, {{project.owners.architect}}) and how. A slow, safe recovery beats a fast destructive one. -->

### 7. Afterwards

<!-- FILL: The incident or release note (where, what it contains, no secrets), hand changes that must also land in git, credentials that must be rotated, and the KB update if the runbook was wrong. -->

## Examples

<!-- FILL: The two or three commands people reach for most, with comments. -->

```bash
# TEMPLATE
```

## Trade-offs and Decisions

<!-- FILL: Why the procedure has this shape. -->

| Decision | Reason |
|---|---|
| The runbook allows restarts, never deletions | Restarts are reversible; deleting data or infrastructure is not |
| Credentials live in the password manager, not in the repo | One leaked credential is full control of production |
| Triage links to detailed docs instead of copying them | One source of truth per procedure |

## Related Files

- [[component]]
- [[release-process]]
