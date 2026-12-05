---
title: "What is TEMPLATE"
category: "overview/business-domain"
tags: [overview, business, domain]
summary: "TEMPLATE: one specific sentence naming the product, the business it supports, and its two or three central domain concepts."
---

# What is TEMPLATE

<!-- FILL: Replace TEMPLATE with {{project.name}} in title, H1 and summary. This is the first overlay file an agent reads; write it first (adoption order: what-is → solution-structure → invariants → build-and-run → features). Aim for 50–120 lines. -->

## Purpose

<!-- FILL: One paragraph: what the product is, for which business, which work it supports end to end, and what it replaces (if `project.legacy_system` is set, name the legacy system and its relation: rewrite, migration target, shared database). Then one sentence on production status, consistent with `project.in_production_since` and `project.users`. -->

## Core Concepts

<!-- FILL: The ubiquitous language. One row per central domain concept: the canonical term (as it appears in `{{solution.projects.domain}}`), what it means to the business, and any former or legacy name that still appears in storage or old code. Mark which concepts are aggregate roots. Keep detailed definitions in 07_GLOSSARY/terms.md; this table is the top-level model only (5–12 rows). -->

| Term | Meaning | Former / legacy name |
|---|---|---|
| **TEMPLATE** | | — |

<!-- FILL: One sentence on the relations between the concepts: "A Customer has many Orders; an Order has one or more Lines; ...". -->

## How It Works

<!-- FILL: The main business flow as an ASCII diagram, from the first event to the last. Name the feature doc behind each step. Mention the external systems consulted along the way and link to the integrations doc rather than listing vendor details here. -->

```
Event ─▶ Step ─▶ Step
                  │
                  ▼
                Step ─▶ Done
```

### Users

<!-- FILL: One bullet per user group: what they do in the product and on which device (desktop, tablet, phone, kiosk). Roles, not personal names. -->

- **TEMPLATE group** — what they do.

### Scale and context

<!-- FILL: The numbers that shape design decisions: users, tenants or sites, records per year, peak load, business hours, time zone, languages. Keep it consistent with project.yaml. -->

## Trade-offs and Decisions

<!-- FILL: The shaping decisions an agent must respect, each with its reason. Typical: one bounded context or several; how much of the domain is CRUD versus rich behaviour; what is tenant- or site-scoped; which legacy behaviour is the spec-by-example; which terms must not be reintroduced. -->

- **TEMPLATE decision.** Reason.

## Related Files

- [[terms]]
- [[system-architecture]]
- [[solution-structure]]
- [[tech-stack]]
- [[core-principles]]
