# kb-project — Table of Contents

Generated from `_meta/file-manifest.json`; do not edit by hand. Regenerate with
`pwsh .claude/skills/kb-curator/scripts/Check-KnowledgeBase.ps1 -WriteToc`. Task routing: [00_INDEX](../00_INDEX.md).

## 01 Overview

- [Solution Structure](../01_OVERVIEW/solution-structure.md) — Authoritative project tree of src/MojaMesara.slnx: what each of the thirteen projects is for, the root build files, the feature-folder mirroring rule, and the commands that regenerate this file when it drifts.
- [System Architecture](../01_OVERVIEW/system-architecture.md) — TEMPLATE: one specific sentence on how the project's deployable units, data stores and external systems fit together, and which architecture style it follows.
- [Tech Stack](../01_OVERVIEW/tech-stack.md) — TEMPLATE: the runtime, libraries and tools the project runs on beyond the stack modules, the ones it deliberately does not use, and why.
- [What is MojaMesara](../01_OVERVIEW/what-is.md) — MojaMesara is an online marketplace where butcher shops publish their fresh meat and processed meat products and customers order from them; its central concepts are Shop, Product, Customer and Order.

## 02 Architecture

- [Project Architecture Docs — How They Are Organised](../02_ARCHITECTURE/README.md) — What goes in the overlay 02_ARCHITECTURE folder: one file per project-specific subsystem (auth specifics, messaging topology, integrations inventory, caching and job inventory, personal data, ADRs), never a copy of the core patterns.
- [Authentication and Roles](../02_ARCHITECTURE/authentication.md) — How MojaMesara signs users in: ASP.NET Core Identity stores in PostgreSQL, an httpOnly SameSite=Strict session cookie issued by the API, which also serves the WebAssembly client from the same origin, two self-service roles, and protected-by-default endpoints.
- [Persistence — Project Surface](../02_ARCHITECTURE/persistence.md) — The real repository and unit-of-work surface of MojaMesara (where the generic interfaces live, how their signatures differ from the core reference table, how Save decides insert versus update) and the known gaps.

## 03 Features

- [Feature Docs — How They Are Organised](../03_FEATURES/README.md) — What goes in 03_FEATURES: one map per feature area with its code locations and the business rules that bite, the house style every feature doc follows, and the list of areas not documented yet.
- [Product Catalog](../03_FEATURES/product-catalog.md) — A shop owner keeps the products of their own shop (name, category, price in RSD per unit, availability) and anyone can browse a shop's products; owner routes resolve the shop from the current user and find a product by its id and that shop together, so another shop's product is always NotFound.
- [Shop Profile](../03_FEATURES/shop-profile.md) — A shop owner creates and edits the one public profile of their butcher shop (name, address, phone, description, weekly opening hours) and anyone can list and read profiles; the owner always comes from the current user, never from a route or body value.

## 04 Standards

- [Gotchas — Project](../04_STANDARDS/gotchas.md) — MojaMesara-specific traps that cost real time, grouped by area, each with symptom, cause and rule; extends the core gotchas file.
- [UI Style Guide](../04_STANDARDS/style-guide.md) — MojaMesara's visual and UX rules: Serbian Latin UI copy, design tokens and components in app.css, page patterns, illustrations as hand-made SVG, and the accessibility and responsiveness checks every screen passes.

## 05 Invariants

- [Invariants — How They Work](../05_INVARIANTS/README.md) — What a project invariant is, how it is registered in project.yaml with id, rule, doc and scope, when an agent opens its doc, and the index of this project's invariants.
- [Invariant: Business Time](../05_INVARIANTS/business-time.md) — Every stored date and time is a UTC instant taken from TimeProvider; the UI converts it to Europe/Belgrade for display and converts user input back to UTC.
- [Invariant: Owner-Only Writes](../05_INVARIANTS/owner-only-writes.md) — Only the owner may create, change or delete their data; shop profiles and product offers are public to read, while customer personal data and orders are visible only to that customer and the shop the order was placed with.

## 06 Examples

- [Code Examples — Worked from Real Files](../06_EXAMPLES/code-examples.md) — TEMPLATE: end-to-end worked examples copied from real files in this repository — query handler, command handler, endpoint, route handler, HTTP client, UI page and unit tests — each ending with its source path.

## 07 Glossary

- [Glossary](../07_GLOSSARY/terms.md) — One-line definitions of MojaMesara's domain terms and the Serbian words that appear in the UI, answering 'what does X mean in this product?'.

## 08 Operations

- [Break-Glass Runbook](../08_OPERATIONS/break-glass-runbook.md) — TEMPLATE: what anyone in the company does when production is in trouble and the platform owner is unreachable — where the emergency credentials are, how to get access, symptom-by-symptom triage, what never to do, and how to hand back. Contains no secrets.
- [Build and Run](../08_OPERATIONS/build-and-run.md) — The commands to restore, build, run and test MojaMesara locally, the local ports, what each step needs (PostgreSQL for the API's data paths, a container runtime for database tests), and the gate to pass before calling a change done.
- [Configuration](../08_OPERATIONS/configuration.md) — TEMPLATE: where each host's configuration lives, the settings that change behaviour (with defaults and environment-variable names), and where secrets come from — never the secrets themselves.
- [Deployment](../08_OPERATIONS/deployment.md) — TEMPLATE: how a release reaches each environment — CI workflows, artifacts, the deploy steps, database migrations, smoke test and rollback — matching project.yaml git.environments and release.

## 09 Routines

- [A000001 (A1) — CI watchman](../09_ROUTINES/A000001.md) — Operating contract of A000001 (A1), the mechanical-tier routine that checks the GitHub Actions workflow CI on dev and main for red runs since its last check and hands them to A2; it writes nothing on GitHub. Load only when A000001 (short A1) is called.
- [A000002 (A2) — CI triage](../09_ROUTINES/A000002.md) — Operating contract of A000002 (A2), the mid-tier routine that analyses a red CI run, classifies every failure, files one issue and, when every failure is a test out of date or a mechanical break, opens a narrow fix PR to dev that a human merges. Load only when A000002 (short A2) is called.
- [A000003 (A3) — KB audit](../09_ROUTINES/A000003.md) — Operating contract of A000003 (A3), the mid-tier routine that runs the kb-audit workflow against origin/dev, checks the knowledge base, project.yaml and .claude/ against the code, and commits one report to agents/reports with a standing PR; it changes no code or KB file. Load only when A000003 (short A3) is called.
- [Project Routines](../09_ROUTINES/README.md) — The index of MojaMesara's routines: CI watchman (A1), CI triage (A2) and KB audit (A3), run on demand from a session for now, watching the GitHub Actions workflow CI; how they are called and what they may write.

## 09 Tools

- [Roslyn Navigator Calibration](../09_TOOLS/roslyn-calibration.md) — TODO: one sentence, e.g. Confirmed false positives and intentional carve-outs in {{project.name}} to exclude when evaluating Roslyn Navigator detect_antipatterns results.

## 10 Reports

- [Roadmap](../10_REPORTS/roadmap.md) — TEMPLATE: the single driver of priorities — dated milestones broken into goals with owner, target, a checkable 'done when' and evidence sources, plus open decisions and the index of detailed plans.

## Root

- [CLAUDE.md — Project Tail](../CLAUDE.tail.md) — Project-only additions to the generic CLAUDE.md for MojaMesara: agents may squash-merge a green pull request into dev, never into main.
