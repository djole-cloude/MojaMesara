---
title: "Feature Docs — How They Are Organised"
category: "features/index"
tags: [features, index, overlay]
summary: "What goes in 03_FEATURES: one map per feature area with its code locations and the business rules that bite, the house style every feature doc follows, and the list of areas not documented yet."
---

# Feature Docs — How They Are Organised

## Purpose

Each `.md` file in `03_FEATURES/` is a **map, not a manual**. It tells the reader where the moving parts of a feature live and points at the non-obvious business rules. Implementation details belong in the code; conventions belong in the standards and the active modules; this folder is the orientation layer.

## Core Concepts

### The house style

Every feature doc is created from core `_templates/feature.md` and has this shape:

1. **Purpose** — one paragraph: what the feature is for.
2. **Core Concepts** — a *Concept → Reality in code* table: each domain concept mapped to its exact type, command or query names and paths.
3. **How It Works** — where the code lives (one row per layer), routes and pages, the main flows numbered with the types that carry them.
4. **Business rules that bite** — only rules not expressible from the code in 30 seconds. Include **negative facts** (types, folders or endpoints that do *not* exist) where they prevent a wrong inference. Name the invariants that apply.
5. **Trade-offs and Decisions** — why the shape is what it is; external dependencies.
6. **Not verified** — an explicit `_UNVERIFIED_` list of claims not yet confirmed against the code. Honest uncertainty beats confident rot (core Rule 12). For integration-heavy features, a wired / not-wired matrix per step.
7. **Related Files** — `[[slug]]` links; a dangling link marks a doc worth writing.

### What a feature doc does not contain

- Copies of handler, endpoint or client shapes: they are in the active modules and in [[code-examples]].
- Repeats of the layer-boundary rules: they are in [[layer-boundaries]].
- Code listings longer than about 30 lines: link to the file instead.
- Dates, sprint names or ticket numbers that only make sense today.

## How It Works

### Index of feature docs

| Doc | Feature | Areas in code |
|---|---|---|
| [[shop-profile]] | Shop profile: public list and details, the owner's create and edit | Application `Shops/`, UI `Features/Shops/` |
| [[product-catalog]] | Product catalog: a shop's public products, the owner's add, edit, delete and availability | Application `Products/`, UI `Features/Products/` (shown on the shop page too) |
| [[orders]] | Orders: basket per shop, checkout with a pickup slot, the customer's and the shop's order lists and status flow | Application `Orders/`, UI `Features/Orders/` (basket controls on the shop page too) |

### Not documented yet

Sign-in and registration are documented as a subsystem in [[authentication]], not as a feature. No other feature area exists in the code yet.

## Trade-offs and Decisions

- Feature docs are filled in incrementally. A stub with only the locations table is more useful than no doc: it lets agents narrow their search.
- Features are named after the business area, not after the API route or the UI page, so a doc survives a UI reorganisation.

## Related Files

- [[solution-structure]]
- [[feature-implementation]]
- [[terms]]
- [[orders]]
