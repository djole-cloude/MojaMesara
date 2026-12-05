---
title: "TEMPLATE — Personal Data and GDPR Register"
category: "architecture/privacy"
tags: [gdpr, privacy, personal-data, security, retention, compliance, audit, art-32]
summary: "Template for the project's GDPR / Art. 32 register: personal-data inventory, recipient map, existing controls, the ranked gap register (G-nn), the prioritised mitigation plan (M-nn, P0–P4), and the decisions and legal questions that block it."
---

# TEMPLATE — Personal Data and GDPR Register

> Delete this banner. Copy this file to `{{kb.project_dir}}/02_ARCHITECTURE/personal-data-gdpr.md` when {{project.name}} processes personal data of EU residents. It is an **engineering assessment, not legal advice**: mark every point that needs counsel or the DPO with ⚖ and list it under Open questions. When the mitigation section outgrows about 200 lines, move it to a sibling file `personal-data-mitigation-plan.md` and keep the summary table here. IDs are stable: `G-nn` for gaps and `M-nn` for mitigations are cited in PRs and issues, so a closed item keeps its ID and is marked closed, never renumbered.

## Purpose

<!-- FILL: One paragraph: which personal data the product processes (customers, end users, employees, special categories), why this register exists, and which tasks must load it: anything touching person records, files, authentication, logging, exports, external integrations, or anything that stores or sends personal data. State the date and scope of the last audit in words (not as frontmatter). -->

## Core Concepts

<!-- FILL: Adapt each row to the project. Keep the terms; they are referenced by the gap and mitigation sections. -->

| Concept | Meaning in this project |
|---|---|
| Controller / processor | Who decides purposes and means (controller) and who processes on their behalf (processor, Art. 28). ⚖ when the split is a working assumption. |
| Data subjects | The groups whose data is held: customers, end users, contacts at partner companies, **employees**. |
| Special-category and high-risk data | Art. 9 data (health, biometrics) and data with high misuse risk (national identifiers, identity-document reads, signatures, location trails). Name the fields. |
| Sensitivity tiers | E.g. *always-sensitive* (visible only with a dedicated permission) and *contact details* (masked once the restriction clock runs out). |
| Restriction clock | The event plus grace period after which normal users no longer see a record's personal data. Access restriction, not deletion: storage obligations remain. |
| Anonymisation | How erasure is implemented: row deletion or overwrite-in-place tombstones, and why. |
| Finding IDs | `G-nn` for gaps, `M-nn` for mitigations. Stable, cited in PRs and issues. |
| Benchmarks | The standards findings are measured against; see the regulatory baseline below. |

### Regulatory and best-practice baseline

<!-- FILL: Keep the EU-wide rows that apply, delete the rest, and add member-state law (national identifier rules, employee-monitoring rules, local marketing rules) and sector rules. "Mitigations" lists the M-nn rows that answer each source. -->

| Source | What it requires of us | Mitigations |
|---|---|---|
| **GDPR** Art. 5, 25, 32 | Minimisation, storage limitation, privacy by design and default, security appropriate to the risk (state of the art) | all |
| GDPR Art. 28, 30 · Commission SCCs 2021/915 | Processor contracts (DPA), records of processing | |
| GDPR Art. 33, 34 · EDPB Guidelines 9/2022 | Breach handling: processor notifies the controller without undue delay; controller notifies within 72 hours; breach register | |
| GDPR Art. 35 · WP248 · national DPIA list | DPIA for monitoring, special categories, new technology | |
| GDPR Art. 44–46 · SCCs 2021/914 · EDPB Rec. 01/2020 | Safeguards and a transfer impact assessment for any non-EU access | |
| GDPR Art. 12–22 | Access, portability, erasure, restriction, objection within one month | |
| ePrivacy and national marketing law | Prior consent for e-mail and SMS marketing; opt-out in every message | |
| EU AI Act Art. 4, 50 | AI literacy for staff; tell people when they interact with an AI system | |
| EU Data Act | Customers of a data-processing service can export and switch ⚖ scope | |
| NIS2 (national transposition) | Risk management and incident reporting if the organisation is in scope ⚖ | |
| OWASP ASVS (level 2) | Access control, authentication, session, cryptography and logging requirements | |
| NIST SP 800-63B | Salted slow password hashing; length over complexity; breached-password check; no forced periodic change | |
| ISO/IEC 27001 + 27701 | Logging, access review, environment separation, test data, key management | |

## How It Works

### Maturity scorecard

Scale: 0 absent · 1 ad hoc · 2 partial · 3 defined · 4 managed · 5 optimised. Target: **≥ 3 in every domain**.

<!-- FILL: One score per domain with a one-line reason that cites gap IDs. Re-score after each priority tier closes. -->

| Domain | Score | Reason |
|---|:-:|---|
| Access control to personal data | | |
| Authentication and credentials | | |
| Encryption and key management | | |
| Minimisation and special categories | | |
| Retention and erasure | | |
| Data-subject rights | | |
| Transparency and consent | | |
| Processors and transfers | | |
| Logging and read-audit | | |
| Environments and test data | | |
| Governance (DPIA, DPA, breach procedure) | | |

### Personal-data inventory

<!-- FILL: One row per store: table, blob container, log stream, message queue, cache, backup, export folder. Include copies (audit tables, merge logs, raw integration payloads): they outlive erasure unless handled. -->

| Store | Data | Subjects | Shared with another system | Retention today |
|---|---|---|:-:|---|
| | | | | |

### Recipient and processor map (Art. 30 raw material)

<!-- FILL: Every party that receives personal data: hosting, e-mail and SMS providers, integrations, AI services, support tools. Location matters for transfers. -->

| Recipient | Data sent | Purpose | Location | DPA in place |
|---|---|---|---|:-:|
| | | | | |

### Controls that exist (keep them)

<!-- FILL: A compact list of controls already in place, so that nobody removes one by accident: hosting region, secret management, token lifetimes, cookie flags, default-deny authorization, PII masking in logs, log retention, sensitive-data logging off outside Development, no tracking. -->

### Logging rule

<!-- FILL: The project's concrete logging rule. A safe default: never log raw names, e-mail addresses, phone numbers, national or tax identifiers, vehicle or device identifiers, message subjects, or request/response bodies at Information or above. Mask with the project's masking helper, or log an id, a length or a count. Exception logs name the route template, not the concrete path. Body dumps go to Trace only. Domain validation messages never echo the rejected input. Name the helper class and the test that guards it. -->

### Gap register

Severity: **C** Critical · **H** High · **M** Medium · **L** Low. A gap is raised one level when it is (a) exploitable by any logged-in user today, (b) reachable from the internet, or (c) itself a legal non-compliance with a running deadline.

<!-- FILL: One row per gap. "Ref" cites the article or control (e.g. "Art. 32 · ASVS V8.3.1"). "Where" names types, endpoints or folders so an agent can find them. Mark closed gaps "Closed by M-nn" instead of deleting the row. -->

| ID | Sev | Finding | Ref | Where | Status |
|---|:-:|---|---|---|---|
| G-01 | | | Art. 32 | | Open |
| G-02 | | | | | Open |

### Mitigation plan

#### How priorities are set

Risk = **likelihood × severity for the data subject** (EDPB/ENISA breach-severity method), raised one level under the same three conditions as the gap severity.

| Priority | Window | Meaning |
|---|---|---|
| **P0** | ≤ 7 days, hotfix to `{{git.production_branch}}` | Active exposure or a running legal clock |
| **P1** | ≤ 30 days | Access-control foundation: everything else builds on it |
| **P2** | ≤ 90 days | Restriction, governance, storage and encryption |
| **P3** | ≤ 6 months | Retention, data-subject rights, consent |
| **P4** | Continuous | Guardrails that keep the gaps closed |

#### Design rules every mitigation follows

<!-- FILL: Adapt to the stack; keep the intent of each rule. -->

1. **Enforce at the API seam.** Endpoint filters and a permission catalogue decide access; UI guards are cosmetic. See [[authorization-layers]].
2. **Sensitive data never leaves through a general DTO.** Purpose-built read models; masking happens inside the database projection, never by post-processing in memory.
3. **CI enforces, not memory.** Every rule gets an architecture test in `{{solution.projects.tests_architecture}}` (ratchet plus baseline file where legacy debt exists).
4. **Compatible by construction.** Additive, nullable schema changes; overwrite-in-place tombstones where other systems share the data; no manual scripts on shared databases: backfills run in code (on read, on login, or as a gated job).
5. **House patterns everywhere.** Handlers, results and tests follow the active modules; at least {{conventions.min_scenarios_per_handler}} scenarios per handler.
6. **Background work** runs as a gated hosted service ([[background-jobs]]); time comes from `{{stack.type_names.business_now}}`.
7. **Secure by default, configurable per tenant.** Periods and toggles live in settings with safe defaults.
8. **Fail loud.** A refused access is a 403 or 404 with a log line, never an empty screen.

#### Mitigation entries

<!-- FILL: Group entries under P0 … P4 headings. Each entry uses this shape. -->

##### M-01 · Short imperative title — closes G-01

- **Problem:** what is exposed or missing, in one sentence.
- **Solution:** the concrete change, as bullets: types removed or added, filters, tests.
- **Guard:** the architecture or integration test that keeps it closed.
- **Done when:** a checkable condition (test green, staging call shows no field X, count Y is zero).
- **Effort:** S / M / L.

#### Summary and dependencies

| ID | Closes | Priority | Effort | Depends on | Status |
|---|---|---|---|---|---|
| M-01 | G-01 | P0 | S | — | Open |

## Examples

| Gap | Typical mitigation |
|---|---|
| List or search endpoint returns secrets or national identifiers to every user | Lean list DTO; delete secret fields from read models; architecture test that fails on response properties named `Password`, `Token`, `Secret`, `ApiKey` |
| File download by id has no owner or tenant check | Object-level authorization in the handler; ids alone are never authority |
| Passwords stored or compared in plaintext | Slow salted hash (PBKDF2, Argon2) with lazy migration on next login, then purge |
| No retention or erasure | Retention schedule per data category; anonymisation job behind a background-job gate; audit row per run |
| Real customer data in the repository or test databases | Purge from history; synthetic or anonymised test data; pre-commit check |

## Trade-offs and Decisions

<!-- FILL: Business decisions next to their assessment, so the gap between "decided" and "compliant" is visible. -->

| Topic | Business decision | Assessment |
|---|---|---|
| Retention period | | Set per data category, never one blanket period ⚖ |
| Restriction after the business relationship ends | | Access restriction, not storage limitation |
| Full-data access | | A permission granted through a role, not a hard-coded role check |

<!-- FILL: Explain the structural choices, e.g. why restriction instead of column encryption, why tombstoning instead of deletion. -->

### Decisions needed to unblock

| Who | Decision | Blocks |
|---|---|---|
| {{project.owners.release_owner}} | Hotfix scope and timing for P0 | P0 |
| Counsel / DPO ⚖ | | |

### Open questions for counsel / DPO (⚖)

1. TEMPLATE — legal basis for a specific identifier or data category.
2. TEMPLATE — retention period for a specific category.
3. TEMPLATE — controller / processor allocation per integration.

### Audit limits

<!-- FILL: What was and was not inspected (static code review only, no runtime calls, no production data, systems out of scope). Recommend a dynamic per-role test against a staging environment after P0. -->

## Related Files

- [[authorization-layers]]
- [[security-auth]]
- [[background-jobs]]
- [[external-integrations]]
