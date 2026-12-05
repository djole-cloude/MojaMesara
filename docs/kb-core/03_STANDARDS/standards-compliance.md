---
title: "Standards Compliance Register"
category: "standards/compliance"
tags: [standards, compliance, iso, gdpr, isms, sast, iban, vat, country-codes]
summary: "The shape of the project's register of external standards (codes, banking, tax, security, privacy, e-invoicing): the status vocabulary, what each row must name, how to add or promote a row, and generic guidance for running static application security testing."
---

# Standards Compliance Register

## Purpose

One place that answers "which external standards does `{{project.name}}` follow, where, and how strictly". The register only names the code symbols, workflows and documents and states each status honestly; the detail lives in the linked files.

This core file defines the register's shape. The register itself, with the project's rows, lives in the overlay file with the same basename (`{{kb.project_dir}}/04_STANDARDS/standards-compliance.md`).

## Core Concepts

### Status vocabulary

| Status | Meaning |
|---|---|
| enforced | Code or CI rejects non-conforming input or changes |
| partial | Enforced on part of the surface (for example new input only); legacy data may not conform |
| planned | Decided or expected; no implementation yet |
| aligned-not-certified | Documents and practices follow the standard; no external certificate is sought |

### What a row names

| Column | Content |
|---|---|
| Standard | The standard and its identifier (ISO 3166-1 alpha-2, ISO 13616, Regulation 2016/679, …) |
| Where it applies | The value object, validator, workflow or document that implements it, by symbol or path |
| Status | One value from the vocabulary above, plus a short qualifier ("new input only") |
| Canonical link | The KB file that holds the rule, or the official text |

## How It Works

### Example rows (illustrative — replace with the project's own)

| Standard | Where it applies | Status | Canonical link |
|---|---|---|---|
| ISO 3166-1 alpha-2 country codes | `CountryCode` value object in the domain; validated on new input when saving a customer or an order address. Legacy values stay readable | partial (new input only) | [[conventions]] §Validation of standardized codes |
| ISO 13616 IBAN, ISO 9362 BIC | `Iban`, `Bic` value objects; validated on customer save | partial (new or changed values only) | [[conventions]] |
| EU VAT numbers | `VatNumber` value object; format check on save | enforced | [[conventions]] |
| Static application security testing (ISO/IEC 27001 Annex A 8.25–8.29, CWE) | A SAST workflow in CI | enforced for high-severity findings | §Static analysis below |
| ISO/IEC 27001 family (ISMS) | Management documents outside the KB | aligned-not-certified | The ISMS document set |
| GDPR (Regulation 2016/679) | Personal-data register, processor map, mitigations | partial | The overlay's GDPR register (from `_templates/gdpr-register.md`) |
| EN 16931 e-invoicing | No structured invoice generation yet | planned | The official standard |

### Adding or changing a row

1. Implement the standard first (value object, validator, CI step), or record it as `planned`.
2. Add the row with the symbol or path that implements it. A row without a "where" is not a row.
3. Put the rule itself in the file that owns it ([[conventions]], an architecture page, a module) and link to it; do not repeat the rule in the register.
4. **Move a row to `enforced` only when a test or CI check backs it.** The register lists the state the code has today, not the target.

### Write-boundary validation

For code standards (country codes, IBAN, VAT), enforce on new or changed input only; a value equal to the stored one passes untouched, and reading never throws. Rejecting legacy values on re-save would break read-then-save round trips. A data clean-up is a separate, reviewed change with its own read-only report first. Rule: [[conventions]] §Validation of standardized codes.

### Static analysis (SAST)

Generic guidance for wiring a SAST tool (Semgrep, CodeQL or similar) into CI:

| Aspect | Guidance |
|---|---|
| Triggers | PRs to `{{git.integration_branch}}` and `{{git.production_branch}}`, plus a nightly run on the integration branch. A docs-only PR may be skipped, but then the nightly is what catches a secret pasted into a doc |
| Rules | Language rules for C# and any JavaScript, a secrets ruleset, an OWASP Top 10 ruleset; pin the tool version |
| Gate | Fail on the highest severity only; report the rest. Decide explicitly whether the check is required for merge |
| Exclusions | Tests, migrations, vendored or minified assets, docs, in an ignore file kept in the repo |
| Results | Summarise findings per severity in the run summary and keep the full SARIF as a build artifact |
| Suppression | An inline suppression comment with the rule id and a reason on the flagged line; prefer fixing the code |

Making a path-filtered workflow a required check blocks every PR it filters out (the check stays pending forever). Remove the path filter before making it required.

Container image scanning, dependency scanning and licence checks are separate rows when the project runs them.

### ISMS and privacy documents

Management documents (ISMS policies, risk registers, GDPR records of processing) usually live outside the KB, owned by a named role. Operational procedures that agents follow stay in the KB. Where the two conflict, the conflict is an open decision for the owner, not something an agent resolves.

## Trade-offs and Decisions

- **Honest status over aspirational status.** A register that claims `enforced` without a test misleads auditors and agents alike.
- **New-input enforcement for code standards.** Legacy data stays usable; the canon tightens without a big-bang migration.
- **The register links, it does not explain.** One rule, one home; the register is an index into the KB.

## Related Files

- [[conventions]]
- [[documentation-standards]]
- [[authorization-layers]]
- [[gdpr-register]]
