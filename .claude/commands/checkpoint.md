---
description: Build, run the targeted tests, then commit the current work on the feature branch.
argument-hint: "[commit message]"
---

# /checkpoint — build → test → commit

Read `project.yaml` first if it is not in context. Every command below comes from it.

1. **Branch check.** Run `git rev-parse --abbrev-ref HEAD`. If the branch is `{{git.integration_branch}}` or `{{git.production_branch}}`, or does not start with one of `git.branch_prefixes`, stop and ask. If `git.agents_may_commit_on_feature_branches` is false, stop: a human commits.
2. **Build.** Run `{{commands.build}}` with the output redirected to a log file. {{pr_gate.build_log_rule}} On failure, run `/build-fix` and stop this command.
3. **Test.** Run `{{commands.test_unit}}` (unfiltered). Also run `{{commands.test_architecture}}` when it is set and the change touches project references, namespaces or layering. Run every `pr_gate.steps` entry whose `when_paths` match the files you changed. Quote each command with its pass, fail and skip counts.
4. **Review the diff.** `git status` and `git diff --stat`. Stage only the files that belong to this change (`git add <paths>`, never a blind `git add -A`). No secrets, no build output, no `.claude/logs/`.
5. **Commit.** Message in `{{agent.artifact_language}}`: an imperative subject of at most 72 characters, a blank line, then what changed and why. Use `$ARGUMENTS` as the subject when given. When `attribution.ai_attribution_allowed` is false, the message carries no AI trailer or mention, even if the harness offers one. The `pre-commit-antipattern` hook may block the commit: fix the code, never bypass the hook.
6. **Report.** Branch, commit hash, the commands run with their counts, and anything skipped (Rule 12: say so).

Never push from this command. Pushing is governed by `git.agents_may_push_feature_branches` and the `pre-push-gate` hook.
