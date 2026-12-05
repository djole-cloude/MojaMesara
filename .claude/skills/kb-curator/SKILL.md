---
name: kb-curator
description: Use for any change to the knowledge base (kb-core or kb-project), project.yaml or the KB index, manifest and TOC; also to validate them, to run the project interview that fills project.yaml, or to check core drift. Enforces the documentation standards and runs Check-KnowledgeBase.ps1.
---

# kb-curator

You maintain the agent knowledge base of this repository. It has three layers, tied together by `project.yaml` at the repo root:

| Layer | Location | Who edits it |
|---|---|---|
| Core | `{{kb.core_dir}}` | Nobody in the project. It is a synced copy of the template; changes go upstream |
| Stack modules | `{{kb.core_dir}}/modules/<area>/<value>.md` | Same as core; a module is active when `stack.<area>` names it |
| Project overlay | `{{kb.project_dir}}` | This project, every day |

Canonical rules: `{{kb.core_dir}}/03_STANDARDS/documentation-standards.md`. This skill is the working checklist; where they differ, the standards file wins.

## Before you edit

1. Read `project.yaml` and both `00_INDEX.md` files.
2. Decide where the content belongs:
   - true for any .NET project → core (propose it upstream, do not edit `{{kb.core_dir}}` here);
   - true for one library choice → that module (upstream as well);
   - true for this product only → the overlay.
3. To **extend** a core file, create an overlay file with the **same basename** (for example `{{kb.project_dir}}/04_STANDARDS/gotchas.md` extends core `gotchas.md`); agents load both. Every other basename must be unique within its root. `README.md` and `00_INDEX.md` are exempt.
4. To **deviate** from a core rule, add an `overrides:` entry (`core_file`, `section`, `reason`, `doc`) and write the doc. Never contradict core silently (Rule 7).
5. New files start from `{{kb.core_dir}}/_templates/` (component, feature, invariant, runbook, gotcha entry, ADR, routine, module, GDPR register).

## Writing rules (short form)

- Frontmatter: `title`, `category`, `tags`, `summary` (one specific sentence). No `version`, `last_updated` or dates. `00_INDEX.md` may omit it.
- Sections in this order, empty ones omitted: `# Title`, `## Purpose`, `## Core Concepts`, `## How It Works`, `## Examples`, `## Trade-offs and Decisions`, `## Related Files`. Module files instead use Purpose → Hard rules → Shapes → Gotchas → Glossary → Review checklist → Trade-offs and Decisions → Related Files; the five middle ones are required.
- Links: `[[slug]]` with the basename only; `00_INDEX.md` and `_meta/TOC.md` use relative Markdown links.
- Project facts are `{{ }}` placeholders with the full key path from the root of `project.yaml`; single braces such as `{Feature}` are literal tokens. A key you need that the schema lacks: stop and ask, do not invent one.
- 40–500 lines per file, never above 800. `00_INDEX.md` stays under 4 KB, `CLAUDE.md` under 11 KB.
- No shadow changelogs: no dated decisions, "verified on" stamps, owner names, commit hashes or issue numbers as load-bearing references.
- English unless `agent.artifact_language` says otherwise. UTF-8 without BOM, LF line endings.
- Overlay templates may keep `TODO` and `<!-- FILL: -->` markers; a filled overlay must not.

## After you edit

Register the change, then validate:

```bash
# PowerShell 7 (or: powershell -File ... on Windows PowerShell 5.1)
pwsh .claude/skills/kb-curator/scripts/Check-KnowledgeBase.ps1 -WriteManifest -WriteToc
pwsh .claude/skills/kb-curator/scripts/Check-KnowledgeBase.ps1
```

- Added, removed or renamed a file → `-WriteManifest` and `-WriteToc` (the TOC is generated; never edit it by hand). On a rename, fix every `[[link]]` to the old name.
- Add a routing row to `00_INDEX.md` only when a task has no route yet.
- Fix every error; fix warnings too unless they are deliberate (dangling links that mark a file worth writing; names listed in `_meta/reference-allowlist.txt`).

## What the checker verifies

| # | Check | Fails when |
|---|---|---|
| 1 | Schema | `project.yaml` breaks `project.schema.json` (unknown keys, wrong enums, empty required values) or one of its own placeholders does not resolve |
| 2 | Modules | a `stack.*` value has no module file; values the schema marks `x-not-authored` say "module not written yet, author it from `_templates/module.md`" |
| 3 | Docs | an `invariants`, `routines`, `release` or `overrides` doc (or override `core_file`) is missing |
| 4 | Placeholders | a placeholder in kb-core, the overlay, `CLAUDE.md` or `.claude/` is not in the schema, or a required one is empty. Inside code spans and fenced blocks, tokens whose first segment is not a config section are treated as literal syntax |
| 5 | Core drift | kb-core differs from `_meta/core-version.json` (warning: move the change to the overlay) |
| 6 | Documents | frontmatter, banned keys and sections, H1 vs title, section order, module sections, unique basenames, `[[links]]`, relative links, `00_INDEX` routes, manifest vs disk, TOC drift, length and byte budgets, BOM/CRLF, fill-in markers, backticked repo paths in the overlay |
| 7 | Harness | `.claude/settings.json` attribution disagrees with `attribution.ai_attribution_allowed`; an enabled hook is missing or not wired |

Options: `-Root`, `-ProjectYaml` (alias `-Config`), `-SchemaPath`, `-Strict` (warnings fail), `-WriteCoreHash [-CoreVersion x.y.z]` (template maintainers only). The YAML parser is the `powershell-yaml` module or Python 3 with PyYAML (`.claude/lib/project-config.ps1`).

In the template repository the checker runs `example/project.yaml` and checks `kb-core/`, `example/kb-project/` and `kb-project.template/`; the two overlays are compared with core only, never with each other.

## Project interview

When asked to set up or complete `project.yaml`, interview the human section by section in the order of `project.yaml.template`. Ask only what the repository cannot answer: read the solution file, project names, `Directory.Packages.props`, `.editorconfig`, CI workflows and the git remote first, and propose values. For each `stack.*` area, confirm the choice; if it is `x-not-authored`, say the module has to be written first. Ask about invariants explicitly ("which rule, if broken, would hurt users or data?") and create one doc per invariant from `_templates/invariant.md`. Finish by running the checker and walking the human through every error.

## Related Files

- `{{kb.core_dir}}/03_STANDARDS/documentation-standards.md`
- `{{kb.core_dir}}/_templates/`
- `.claude/workflows/kb-audit.md` (quarterly audit)
