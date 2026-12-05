---
title: "Deployment"
category: "operations/deployment"
tags: [operations, deployment, release, rollback, ci]
summary: "TEMPLATE: how a release reaches each environment — CI workflows, artifacts, the deploy steps, database migrations, smoke test and rollback — matching project.yaml git.environments and release."
---

# Deployment

> Delete this banner. This is the `release.doc` that core [[release-process]] points to. Core owns the branching, PR gate and release *process* (driven by `git.*`, `release.*`, `pr_gate.*`); this file owns the *mechanics* for this project: which pipelines, which artifacts, which servers or clusters, which steps by hand. Structure it as a runbook (core `_templates/runbook.md`). No secrets.

## Purpose

<!-- FILL: One paragraph: the environments (from `git.environments`), which deploy automatically and which by hand, the release cadence ({{release.cadence}}, {{release.release_day}}), and who may deploy to production ({{project.owners.release_owner}}). -->

## Core Concepts

### Environments

<!-- FILL: Keep consistent with `git.environments` in project.yaml. -->

| Environment | Branch | Auto-deploy | URLs | Hosting | Database |
|---|---|---|---|---|---|
| test | `{{git.integration_branch}}` | | | | |
| production | `{{git.production_branch}}` | | | | |

### Pipelines

<!-- FILL: One row per CI workflow involved in getting code to an environment: trigger, what it builds, what it deploys, where it reports. -->

| Workflow | Trigger | Does |
|---|---|---|
| | | |

### Artifacts

<!-- FILL: What is built and deployed: images, zips, packages; how they are versioned ({{release.versioning}}) and tagged. -->

## How It Works

### Normal release

<!-- FILL: Numbered steps from "release candidate on {{git.integration_branch}}" to "running in production", each with its exact command or UI path and expected result. Include the freeze ({{release.freeze}}) and the approval. -->

1. TEMPLATE

### Database migrations

<!-- FILL: When and how migrations run (migrator job, startup, by hand), how to check they ran, and the rule for destructive migrations. -->

### Smoke test

<!-- FILL: What to check after each deploy: URLs, health endpoints, one read and one write path, logs. -->

### Hotfix

The flow is `release.hotfix_flow`: {{release.hotfix_flow}}

<!-- FILL: The project-specific mechanics of that flow (which workflow, which tag). -->

### Rollback

<!-- FILL: Exact steps back to the previous version, including what happens to migrations that already ran. If a rollback is impossible after a certain step, say so in bold. -->

## Examples

<!-- FILL: The commands people reach for most during a deploy. -->

```bash
# TEMPLATE
```

## Trade-offs and Decisions

<!-- FILL: Why deployment works this way (e.g. "production is manual because the customer's change board approves each release"). -->

## Related Files

- [[release-process]]
- [[build-and-run]]
- [[configuration]]
- [[break-glass-runbook]]
