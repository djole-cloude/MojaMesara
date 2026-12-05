---
title: "Documentation Standards"
category: "standards/docs"
tags: [standards, docs, frontmatter, kb, placeholders, overlay, manifest]
summary: "The shape of every knowledge-base file in both roots (kb-core and kb-project): the two-root model and same-basename extension rule, {{ }} placeholders, required frontmatter, standard sections, link style, length budget, and the per-root index, manifest and TOC."
---

# Documentation Standards

## Purpose

Keep the knowledge base coherent, scannable and machine-readable so an agent loads two or three files instead of a dozen, and so the template core can be re-synced into a project without merge work. These rules apply to both KB roots.

## Core Concepts

### Two roots

| Root | Path | Holds | Edited |
|---|---|---|---|
| **kb-core** | `{{kb.core_dir}}` | The method (principles, processes, review), generic .NET architecture and standards, stack modules (`modules/<area>/<choice>.md`), blank templates (`_templates/`) | **Never in a project.** It is a synced copy of the template. Improve it upstream, then re-sync. The checker warns when its hash drifts. |
| **kb-project** | `{{kb.project_dir}}` | Everything about this product: overview, project-specific architecture, features, invariants, examples, glossary, operations, routines, reports | Every day, by humans and agents |

**Precedence:** project overlay > active module > core. A deliberate deviation from a core rule is also recorded in `project.yaml → overrides:` (`core_file`, `section`, `reason`, `doc`), so the conflict is explicit (core Rule 7: surface conflicts, don't average them).

### Same basename = extension

A kb-project file with the **same basename** as a kb-core file (for example `gotchas.md`, `caching.md`, `persistence.md`) **extends** it. An agent that loads the core file also loads the overlay file, and the overlay wins where they differ. Folder and numbering do not matter (core `03_STANDARDS/gotchas.md` is extended by project `04_STANDARDS/gotchas.md`).

- Use an extension for project inventories (cache list, hosted-service list, vendor list), project traps, and project-specific detail of a generic rule.
- An extension file states at the top which core file it extends: `Extends [[gotchas]] (core).`
- **Every other basename must be unique** across kb-core, all modules and kb-project. Two unrelated files with the same name would be loaded together by mistake. The checker reports collisions.
- **Exception: `README.md`.** A `README.md` is a folder readme (`04_PROCESSES/routines/README.md`, `03_FEATURES/README.md`). It is exempt from the extension rule and from uniqueness, and is always linked by relative path (`[routines](routines/README.md)`), never as `[[README]]`.
- Do not copy core content into an extension. Add, narrow or override; link back for the rest.

### Placeholders

Core and module files never hardcode a project fact. They use `{{key.path}}`, the full path from the root of `project.yaml`:

| Form | Meaning | Example |
|---|---|---|
| `{{key.path}}` | Resolved by the reader from `project.yaml` | `{{solution.projects.api}}`, `{{stack.type_names.db_context}}` |
| `{Token}` (single braces) | A literal name or route token, never a config key | `{Feature}`, `{Verb}`, `{Subject}`, `{Area}`, `{id}` |

- Only keys defined in `project.schema.json` may be used. Need a new key? Add it to `project.yaml.template` and the schema first, in the template repo.
- No logic, loops or conditionals inside placeholders. A passage that applies to only some stacks belongs in that stack's module, not in an `if`.
- A reader who meets a key that is missing or empty in `project.yaml` says so and asks; it never guesses (Rule 12: fail loud).
- kb-project files may use placeholders too, but usually state the fact directly, since the overlay belongs to one project.
- In core code blocks, namespaces use the literal `Acme` (`Acme.Application`), and each file says once that `Acme` stands for `{{solution.root_namespace}}`. Examples use a neutral domain (`Order`, `Customer`, `Product`, `WorkOrder`).

## How It Works

### Required frontmatter

Every `.md` file in either root, except `00_INDEX.md` and the generated `_meta/TOC.md`, starts with:

```yaml
---
title: "Clear Title"
category: "path-like/category"
tags: [tag1, tag2, tag3]
summary: "One specific sentence describing what this file answers."
---
```

- `summary` is what the manifest and the TOC show; the manifest copy must equal it word for word.
- **No `version`, `date` or `last_updated` keys.** History lives in git.

### Standard sections

Use this order; omit a section that would be empty. Do not pad.

```
# Title
## Purpose
## Core Concepts
## How It Works   (or "Detailed Implementation")
## Examples
## Trade-offs and Decisions
## Related Files
```

- The H1 matches the frontmatter `title` (a shared prefix is fine). Two files never share an H1.
- **Module files** use their own fixed sections after Purpose: `## Hard rules`, `## Shapes`, `## Gotchas`, `## Glossary`, `## Review checklist` (template: `_templates/module.md`).
- **No `## Change Log` section.** `git log -- <file>` is the history.

### No shadow changelogs in prose

These rot silently and are not allowed in body text:

- "verified <date>" stamps, dated decisions ("decided on …", "as of …"): state the durable rule; git blame carries the when.
- Owner names on debt items: track debt in the backlog. Role names (`{{project.owners.architect}}`) are fine.
- Commit hashes and issue numbers as load-bearing references: quote the rule itself.
- Precise counts the tree can change ("412 tests"), unless the file has a `## Regenerating this file` section with the commands that refresh them, or the number is a bound (`~`, `<=`, `>=`).
- Narrating the doc's own history ("the old doc said …"): state current truth only.

### Linking

- Internal links are `[[slug]]`, where `slug` is the basename without `.md`, across both roots. Never path-prefixed (`[[02_ARCHITECTURE/persistence]]`).
- Optional alias: `[[slug|display text]]`. In-page anchors use plain Markdown (`[§Section](#section)`).
- A dangling link is acceptable: it marks something worth writing. In core, a link to an overlay file that a project may not have yet (`[[solution-structure]]`) is expected.
- Files outside the KB roots use relative Markdown links.
- **Exception:** `00_INDEX.md` and `_meta/TOC.md` use relative Markdown links (`[persistence](02_ARCHITECTURE/persistence.md)`) so a reader or tool can open them directly.
- Don't link to line numbers in source files; link the file and cite the symbol.

### Length budget

- **40–500 lines** per file; the checker warns above 800. Split well before that. A focused 60-line file beats a padded 300-line one.
- Prefer tables, code blocks and headings to prose paragraphs.

### Index, manifest and TOC — one set per root

Each root has its own:

| File | Role |
|---|---|
| `00_INDEX.md` | Short task router (≤ 4 KB): a how-to and routing tables with relative links. The core index ends by telling the reader to load `{{kb.project_dir}}/00_INDEX.md`. Project rows add to core rows, or replace them for the same task. |
| `_meta/file-manifest.json` | The register: one `{path, title, summary}` object per file in that root. |
| `_meta/TOC.md` | **Generated** from the manifest; never hand-edited. |
| `_meta/reference-allowlist.txt` | kb-project only: deliberate mentions of names that do not exist in the code (planned tests, files in other repos), one token per line, `*` wildcard. |
| `_meta/core-version.json` | kb-core only: the hash the checker compares to detect local edits. |

- Adding a file: add its manifest object, regenerate the TOC, add a routing row only if it opens a new task.
- Removing a file: remove the manifest object and any routing row, regenerate the TOC.
- Renaming: update the manifest, any routing row and every `[[link]]` to it in both roots, then regenerate the TOC.

### Out-of-KB corpora

Point-in-time material (analyses, guides, backlog, audits) lives outside the KB roots. It is referenced with relative links, has no frontmatter, is not in a manifest and is not validated. When it disagrees with the KB, the KB wins.

### Fill-in markers

`TODO` and `<!-- FILL: … -->` markers are allowed **only** in the overlay skeleton (`kb-project.template/`), where they tell an adopting project what to write. They never appear in kb-core, in modules, or in a project's live `{{kb.project_dir}}`: an unfilled section there is either written or removed. The checker flags them.

### Code blocks

- Always give a language hint (`csharp`, `bash`, `yaml`, `mermaid`).
- Show **shape**, not literal repository content, unless you are quoting a verified file (overlay `06_EXAMPLES/` does that).

## Examples

An overlay extension, `{{kb.project_dir}}/02_ARCHITECTURE/caching.md`:

```markdown
---
title: "Caching — Inventory"
category: "architecture/caching"
tags: [caching, inventory]
summary: "Every per-process cache in the API with its key, expiry, invalidation path and cross-instance decision."
---

# Caching — Inventory

Extends [[caching]] (core). The pattern lives there; this file lists the caches.

## Core Concepts
| Cache | Key | Expiry | Invalidated by | Cross-instance |
|---|---|---|---|---|
```

A core sentence with placeholders: "Route handlers live in `{{solution.paths.route_handlers}}`." resolves to the project's path with `{Feature}`, `{Verb}` and `{Subject}` left literal.

## Trade-offs and Decisions

- **Runtime placeholders, no generator.** The agent resolves `{{ }}` while reading, so editing `project.yaml` takes effect in the next session and the core stays byte-identical across projects (which makes drift detectable).
- **Basename extension instead of includes.** Agents already route by basename; one convention covers both roots without a build step. The price is the uniqueness rule for every other name.
- **Anti-patterns:** skipping frontmatter for a small file; adding a changelog or dates; prose where a table fits; opinions without a Trade-offs section; editing kb-core inside a project.

## Related Files

- [[gotchas]] — an example of a core file projects extend.
- `_templates/component.md`, `_templates/module.md` — blank templates.
- The `kb-curator` skill and its `Check-KnowledgeBase.ps1` — validates frontmatter, links, manifest and TOC drift, placeholders against the schema, basename collisions, core drift and the length budget.
