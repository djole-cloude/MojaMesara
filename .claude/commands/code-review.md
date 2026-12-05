---
description: Review the current branch (or a given ref, PR or path) against the knowledge base, scored and ranked.
argument-hint: "[base ref | PR number | path]"
---

# /code-review — KB-driven review

Read `project.yaml`, then `{{kb.core_dir}}/05_CODE_REVIEW/code-review.md` (the method), before you start.

1. **Scope.** Default: `git diff {{git.integration_branch}}...HEAD`. With `$ARGUMENTS`: a ref, a PR number (fetch its diff with the CLI for `{{git.host}}`) or a path.
2. **Load the rules that apply.** The review dimensions in `{{kb.core_dir}}/05_CODE_REVIEW/` that match the diff, the `## Hard rules` and `## Review checklist` of every active module (`stack.*`), the project invariants whose `scope` matches a changed path, and every `overrides:` entry.
3. **Delegate large diffs.** Split by layer or feature and give each part to the `code-reviewer` agent; you merge and de-duplicate the findings.
4. **Findings.** One line each: `path:line — severity — problem — fix`. Severity: blocker (breaks a hard rule, an invariant or correctness), major, minor. No praise, no nits the formatter fixes.
5. **Score before you fix.** Each finding gets Value (1–5), Effort (1–5) and Risk (1–4). Rank by value. Only when asked to fix: fix the high-value, low-effort, low-risk ones and report the rest with their scores.
6. **Gate.** State whether `/verify` has run on this diff; if not, say so.
