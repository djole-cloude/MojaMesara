---
description: End-of-session wrap-up — verify, commit, record what was learned, and hand over.
---

# /wrap-up — close the session cleanly

1. **State of the work.** What was done, what is unfinished, which decisions are still open. Be explicit about anything not verified (Rule 12).
2. **Verify.** If code changed since the last green run, run `/verify` (at least `{{commands.build}}` and `{{commands.test_unit}}`) and quote the counts.
3. **Commit.** If uncommitted changes belong to the task and `git.agents_may_commit_on_feature_branches` is true, run `/checkpoint`. Never push to `{{git.integration_branch}}` or `{{git.production_branch}}`.
4. **Knowledge capture** (the Reflect step of the loop). Did the session surface a trap, a rule or a decision the next agent needs?
   - A project trap goes to `{{kb.project_dir}}/04_STANDARDS/gotchas.md` (template: `{{kb.core_dir}}/_templates/gotcha-entry.md`).
   - A feature fact goes to the feature file in `{{kb.project_dir}}/03_FEATURES/`.
   - A deliberate deviation from core goes to `overrides:` in `project.yaml`, with its doc.
   - Never edit `{{kb.core_dir}}`; propose core changes upstream in the template instead.
   Use the `kb-curator` skill for every KB edit and run its checker afterwards.
5. **Hand-over note.** Five lines at most, for the human, in `{{agent.reply_language}}`: branch, last commit, what is next, blockers, who has to decide what.
