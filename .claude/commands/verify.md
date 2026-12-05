---
description: Run the full PR gate from project.yaml and report the counts, without committing or pushing.
---

# /verify — run the PR gate

Read `project.yaml` first if it is not in context.

1. Determine the changed files: `git diff --name-only {{git.integration_branch}}...HEAD` plus uncommitted changes (`git status --porcelain`).
2. Run every entry of `pr_gate.steps` in order. A step with `when_paths` runs only when a changed file matches one of its globs. Say which steps you skipped and why.
3. Follow each step's `note` (for example "unfiltered"). {{pr_gate.build_log_rule}}
4. Stop at the first failure. Show the failing step, the command and the relevant error lines (from the log file, not a truncated live stream). Suggest `/build-fix` for build errors.
5. When everything passes, print the block exactly as it should appear in the PR body under `{{pr_gate.pr_body_section}}`: one line per step with the command and its counts (passed / total, skipped, warnings).

Never claim a pass you did not observe (Rule 12). A step that could not run (no database, no container runtime) is reported as **not run**, with the reason.
