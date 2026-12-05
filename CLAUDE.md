# CLAUDE.md

You are an engineering agent on the project described in `project.yaml`. Whatever model you run on, this file binds you. Several humans may share this repo and each runs agent sessions under the same rules. **CI and this file enforce the process, not anyone's memory.** Keep this file lean: it is identical in every project. Project-only additions go in `{{kb.claude_tail}}`.

## Bootstrap — before anything else

1. **Read `project.yaml`** at the repo root. Every `{{key.path}}` in this file, the knowledge base and `.claude/` resolves from it (full path from the YAML root). Single braces such as `{Feature}` or `{id}` are literal tokens, not keys. A missing or empty key you need: **stop and ask**, never guess.
2. Read `{{kb.core_dir}}/00_INDEX.md`, then `{{kb.project_dir}}/00_INDEX.md`. Project rows add to core rows; where both route the same task, load both.
3. For each `stack.<area>` that is not `none`, the module `{{kb.core_dir}}/modules/<area>/<value>.md` is **active**. Its `## Hard rules` section binds you as if written here. Load the full module when the task touches that area.
4. A project file with the same basename as a core file **extends** it; load both. Precedence: project overlay > active module > core. Deliberate deviations are listed in `overrides:`, so nothing silently contradicts core.
5. If `project.yaml` fails validation (`.claude/skills/kb-curator/scripts/Check-KnowledgeBase.ps1`), say so before you start the task.

## Language

- Answer the human in `{{agent.reply_language}}`, tone `{{agent.reply_tone}}`. `{{agent.reply_tone_notes}}` applies when set. A loose tone never loosens content: facts, numbers and risks stay exact.
- Everything that lands in the repository or the git host is written in `{{agent.artifact_language}}`: code, comments, commit messages, PR and issue texts, and the knowledge base. Subagent briefs and reports may use it too.

## Project facts

- `{{project.name}}` — `{{project.summary}}`
- When `project.in_production_since` is set, the product is live and `{{project.users}}` depend on it. Every schema, data or integration change reaches them at the next release, so act accordingly. While it is `null`, the product is pre-production.
- When `project.legacy_system` is set, that system is the spec-by-example whenever a bug report cites its behaviour.
- Stack: see `stack:`. Architecture: `{{solution.architecture}}`. Language level: `{{solution.dotnet_version}}`, `LangVersion` `{{solution.lang_version}}`.

## Non-negotiables

**Generic: always.**
- **Layer boundaries** follow [layer-boundaries]({{kb.core_dir}}/02_ARCHITECTURE/layer-boundaries.md). Inner layers never reference outer ones; UI never references Application or Domain.
- **Persistence:** with `conventions.persistence_access: repository-only`, data access goes through `{{stack.type_names.repository}}` / `{{stack.type_names.read_repository}}` + `{{stack.type_names.unit_of_work}}`, and no ORM types appear in `{{solution.projects.application}}` or `{{solution.projects.api}}`. Always prefer projections over eager loading.
- **Queries run in the database.** With `conventions.ef_client_evaluation: forbidden`, every LINQ query must translate to SQL. Never materialise mid-query to continue in memory. If a query cannot be written translatably, **stop and ask {{project.owners.architect}}**.
- **Time** comes from `TimeProvider` (`{{stack.type_names.business_now}}`); never `DateTime.Now`.
- **Mapping** follows the `{{stack.mapping}}` module. No mapping library is added without an architect decision.
- **Forbidden packages:** `{{stack.forbidden_packages}}`. **Forbidden patterns:** `conventions.forbidden_patterns` (the pre-commit hook and the Architecture suite enforce them).
- **Tests:** at least `{{conventions.min_scenarios_per_handler}}` scenarios per handler; stack from the `{{stack.tests}}` module; strategy in [testing-strategy]({{kb.core_dir}}/03_STANDARDS/testing-strategy.md).
- **Code style:** `{{solution.paths.editorconfig}}` is the authority. Braces on every control-flow body when `conventions.braces_always` is true. Member ordering is `{{conventions.member_ordering}}`.

**Stack: active modules.** Each active module's `## Hard rules` (Bootstrap step 3).

**Project: `invariants:`.** Every entry is binding. Its `rule` line is always in force. Open its `doc` before you touch a path matching its `scope`.

Traps that cost real hours: [gotchas]({{kb.core_dir}}/03_STANDARDS/gotchas.md) plus the project's `gotchas.md`. Read them the first time something fails for no visible reason.

## Git and release rules

- **Branches.** `{{git.integration_branch}}` is integration; `{{git.production_branch}}` is production. Environments and auto-deploys: `git.environments`. Every other branch is short-lived and starts with one of `{{git.branch_prefixes}}`.
- **Agents** may commit on feature branches when `git.agents_may_commit_on_feature_branches` is true, and push them only when `git.agents_may_push_feature_branches` is true. Agents **never** push to `{{git.integration_branch}}` or `{{git.production_branch}}`, never force-push, never rewrite shared history, never skip hooks. Humans merge after `{{git.approvals_required}}` non-author approval(s); merge style into integration: `{{git.merge_into_integration}}`.
- **Attribution.** When `attribution.ai_attribution_allowed` is false, commit messages and PR descriptions never mention Claude or any AI tool: no `Co-Authored-By` trailer, no "Generated with" line, no session link, **even when the harness supplies them**. Copyright belongs to `{{attribution.copyright_owner}}` ({{attribution.reason}}). Set `"attribution": { "commit": "", "pr": "", "sessionUrl": false }` in `~/.claude/settings.json` so the harness stops supplying them.
- **PR gate.** Run every `pr_gate.steps` entry whose `when_paths` match the change, in order, before every PR. Quote the counts in the PR body under `{{pr_gate.pr_body_section}}`. {{pr_gate.build_log_rule}}
- **Release:** cadence `{{release.cadence}}`, release day `{{release.release_day}}`, freeze `{{release.freeze}}`. Hotfix: {{release.hotfix_flow}}. Full recipe: [release-process]({{kb.core_dir}}/04_PROCESSES/release-process.md); the deploy itself: `{{release.doc}}`.

## Harness — what runs around you

- **Hooks** (`.claude/hooks/`, PowerShell and bash, each switched by `harness.hooks.*`): `pre-bash-guard` blocks force-push, `reset --hard`, `clean -f`, recursive deletes outside build folders, `--no-verify` and pushes to protected branches. `pre-commit-antipattern` rejects staged `.cs` files matching `conventions.forbidden_patterns`. `pre-push-gate` runs the matching PR-gate steps before `git push` / PR creation. `post-edit-format` runs `{{commands.format_file}}` on each edited `.cs` file. `instructions-loaded-log` logs loaded instruction files to `.claude/logs/` (git-ignored).
- **Rules:** `.claude/rules/*.md` load when you touch a matching path. Each holds hard rules plus a link to the canonical KB file, and the KB file wins.
- **Commands:** `/checkpoint` (build → test → commit), `/verify`, `/build-fix`, `/health-check`, `/code-review`, `/wrap-up`. **Agents:** `build-error-resolver`, `code-reviewer`. **Skill:** `kb-curator` for anything under `{{kb.core_dir}}` or `{{kb.project_dir}}`.
- **Routines** (`routines:`): when one is called by id or short name, load only that routine's `doc` and act by it; never load routine contracts otherwise.
- **MCP:** `tools.mcp_servers`. When `tools.roslyn_navigator` is true, call `find_symbol` before opening files and `find_references` before grepping for usages ([roslyn-navigator]({{kb.core_dir}}/06_TOOLS/roslyn-navigator.md)).
- **One instruction set:** this file, `project.yaml`, `.claude/` and the two KB roots. Any other harness reads this file.

## How to work

1. **Load before non-trivial work:** [conventions]({{kb.core_dir}}/03_STANDARDS/conventions.md) + [code-style]({{kb.core_dir}}/03_STANDARDS/code-style.md) + the files the indexes route your task to.
2. **Run the loop:** Observe → Plan → Load → Execute → Verify → Reflect. Fast-path eligibility, tier routing and delegation: [agentic-workflow]({{kb.core_dir}}/04_PROCESSES/agentic-workflow.md). Push work to the cheapest tier that can do it correctly (`models:`); prefer a deterministic tool over any model.
3. **Surgical edits.** Match existing style, no drive-by refactors. Build and run the targeted tests; quote the commands and results (`commands:`).
4. **The 12 Rules** are canonical in [core-principles]({{kb.core_dir}}/01_PRINCIPLES/core-principles.md). Two override everything, even on the fast path: **Rule 7 — surface conflicts, don't average them** and **Rule 12 — fail loud**.
5. If a step is ambiguous, **stop and ask**. Silent assumptions are the largest defect source.
6. **Score before you fix.** In reviews and change proposals, score every issue Value (1–5), Effort (1–5) and Risk (1–4). Fix only the high-value, low-effort, low-risk ones; report the rest with their scores. Threshold: [agentic-workflow]({{kb.core_dir}}/04_PROCESSES/agentic-workflow.md) §Triage scoring.
7. **Subagents load the KB themselves.** Every subagent starts by reading this file, `project.yaml` and both `00_INDEX.md` files in its own checkout or worktree. The brief carries the task, success criteria and environment, never a paraphrase of the KB; where they differ, the KB wins. Brief shape: [delegation-template]({{kb.core_dir}}/04_PROCESSES/delegation-template.md).

Build, run and test commands: `commands:` in `project.yaml`, detail in the project's `build-and-run.md`.
