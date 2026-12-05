---
paths:
  - "**/Migrations/**"
  - "**/*DbMigrator*/**"
---

# Database migrations

Loaded when you touch a migration. Hard rules in short; the canonical text is the ORM module `{{kb.core_dir}}/modules/orm/{{stack.orm}}.md` (section *Hard rules*, migrations) and `{{kb.core_dir}}/02_ARCHITECTURE/persistence.md`. Where this file and the KB differ, the KB wins.

- Migrations live in `{{solution.paths.migrations}}` and run from the dedicated migrator, never from API start-up.
- Every change is backward-compatible with the running release: add a column nullable, backfill, then constrain; rename in two releases (add, copy, drop later). The old and the new code must both work against the migrated schema.
- Never hand-edit a generated migration except for custom SQL in `Up()` / `Down()`; never edit a migration that has already been applied anywhere shared. Add a new one instead.
- Queries stay provider-neutral across `{{stack.databases}}`; provider-specific SQL lives only in clearly marked migration code.
- When `project.in_production_since` is set, data in production is real: every migration needs a tested `Down()` or a written rollback note in the PR, and destructive steps (drop, truncate, type narrowing) need explicit human approval.
- Check the project invariants whose `scope` matches the persistence or migrator project before you start.
