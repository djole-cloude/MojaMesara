---
description: Quick read-only health check of the repository, the harness and the knowledge base.
---

# /health-check — is everything in place?

Read-only. Change nothing; score every problem Value (1–5), Effort (1–5), Risk (1–4).

1. **Configuration.** Run `.claude/skills/kb-curator/scripts/Check-KnowledgeBase.ps1` (with `pwsh -File` or `powershell -File`). Summarise errors and warnings: schema, missing modules, missing docs, placeholders, core drift, attribution parity.
2. **Toolchain.** `dotnet --version` fits `{{solution.dotnet_version}}`; `{{commands.restore}}` succeeds.
3. **Build and tests.** `{{commands.build}}` (redirected to a log) and `{{commands.test_unit}}`. Quote the counts.
4. **Git state.** Current branch, ahead/behind `{{git.integration_branch}}`, uncommitted changes, local branches already merged.
5. **Packages.** `dotnet list {{solution.file}} package --outdated` and `--vulnerable`. Flag anything listed in `stack.forbidden_packages`.
6. **Harness.** Every hook enabled in `harness.hooks` exists under `.claude/hooks/` for `harness.hooks_platform`, `.claude/settings.json` wires it, and the config helper has a YAML backend (the `powershell-yaml` module, or Python 3 with PyYAML).
7. **Report** as a table: area, status (ok / warning / broken), finding, score. End with the top three actions.
