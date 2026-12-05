---
title: "Release Process"
category: "processes/release"
tags: [process, git, branches, release, hotfix, versioning, pr-gate, attribution]
summary: "How code travels from a feature branch to production, driven by project.yaml: branch roles, train or on-demand cadence, versioning, the PR gate, merge rules, the hotfix recipe with its same-day back-merge, attribution, and what agents may and may not do in git."
---

# Release Process

## Purpose

This page defines how code travels from a feature branch to production on `{{project.name}}`: which branch means what, how often production ships, how a hotfix bypasses the normal cadence, and which checks stand in the way. It is the contract for humans and agents alike. Every project-specific value comes from `project.yaml` (`git.*`, `release.*`, `pr_gate.*`, `attribution.*`); the mechanical deploy steps live in the project's deployment doc, `{{release.doc}}`.

## Core Concepts

### Branch roles

| Branch | Role | Who pushes | Deploys to |
|---|---|---|---|
| `{{git.production_branch}}` | Production. Moves only by a release merge, a hotfix PR, or a pipeline's own deploy commit | Humans via PR merge; the release automation | The environment(s) in `git.environments` whose `branch` is `{{git.production_branch}}` |
| `{{git.integration_branch}}` | Integration. Every feature PR targets it | Humans via PR merge only | The environment(s) in `git.environments` whose `branch` is `{{git.integration_branch}}` (`auto_deploy` says whether a merge deploys) |
| Work branches, prefixes `{{git.branch_prefixes}}` | Short-lived, off `{{git.integration_branch}}` | Humans and agents | Nothing |
| `hotfix/…` | Short-lived, off `{{git.production_branch}}` | Humans and agents | Nothing until merged |

### Cadence

`release.cadence` is `{{release.cadence}}`. Two models exist; the project picks one.

| Cadence | How it works |
|---|---|
| **Train** (`weekly`, `biweekly`, `monthly`) | Production ships on `{{release.release_day}}` at that interval. `{{git.integration_branch}}` freezes at `{{release.freeze}}`; after the freeze only fixes for the candidate merge, and the candidate soaks on the test environment until release day. Anything merged after the freeze waits for the next train. An off-train release happens only on a decision of `{{project.owners.release_owner}}`, with its own announced freeze; the regular calendar does not move |
| **On demand** (`on-demand`) | `{{project.owners.release_owner}}` decides when `{{git.integration_branch}}` is released. No fixed day or freeze, but the same discipline: pick a tested integration commit, let it run on the test environment long enough to exercise the changed paths, announce before cutting, and treat everything merged after the cut as the next release |

In both models a **hotfix** may ship any time, for a production defect that cannot wait.

### Versioning

`release.versioning` is `{{release.versioning}}`. With `semver`:

| Part | Bumped by |
|---|---|
| MAJOR | A breaking change in a public API or a shared data contract (team decision) |
| MINOR | A release from `{{git.integration_branch}}` the team counts as a milestone; PATCH resets to 0 |
| PATCH | Every hotfix, and any regular release the team chooses not to count as a milestone |

- Tag as `vMAJOR.MINOR.PATCH` on the **tested integration commit** that production was released with. The tag is the single source of the version: builds stamp assemblies and the UI from it, and the release notes hang off it.
- A new version must be higher than every existing release tag. After hotfix `v1.2.1`, the next regular release is at least `v1.2.2`.
- **The tag triggers the release builds**, not the merge into `{{git.production_branch}}`.
- **Recommended build-number pattern.** Keep a placeholder version in the source tree and let CI stamp it. Use the commit count of the built commit (`git rev-list --count HEAD`, with a full-depth checkout) as the fourth number: the same commit always gets the same number, so the build tested on the test environment and the build in production show the same number. Untagged builds show the *next* version with a `-dev` suffix (next MINOR on integration, next PATCH on production or hotfix branches). Do not use the CI run number: every workflow counts its own runs.

### What agents may do in git

| Allowed | Forbidden |
|---|---|
| Create branches with the prefixes `{{git.branch_prefixes}}` | Push to `{{git.integration_branch}}` or `{{git.production_branch}}` |
| Commit on those branches (`/checkpoint`) when `git.agents_may_commit_on_feature_branches` is true | Force-push or rewrite shared history |
| Push the work branch and open a PR, only when `git.agents_may_push_feature_branches` is true | Merge a PR |
| Run the PR gate and quote the counts | Skip hooks (`--no-verify`) |

### Attribution

`attribution.ai_attribution_allowed` is `{{attribution.ai_attribution_allowed}}`.

- **false:** commit messages, PR descriptions, issues and release notes never mention Claude or any AI tool: no `Co-Authored-By` trailer, no "Generated with" line, no session link, even when the harness supplies them. Copyright belongs to `{{attribution.copyright_owner}}` ({{attribution.reason}}). Set `"attribution": { "commit": "", "pr": "", "sessionUrl": false }` in the harness settings; the checker verifies `.claude/settings.json` matches. A human who squash-merges must delete any trailer the git host proposes in the squash message.
- **true:** the harness's default attribution lines are allowed; do not add others.

## How It Works

### Feature flow

1. Branch from `{{git.integration_branch}}` with one of the prefixes `{{git.branch_prefixes}}`.
2. Work; agents commit with `/checkpoint`.
3. Run the **PR gate** (below) and paste the counts into the PR body.
4. If the change touches a project invariant (schema parity, shared databases, concurrency tokens, …), the PR body states how the invariant's doc was satisfied.
5. `{{git.approvals_required}}` reviewer(s) who are not the author approve; a human merges into `{{git.integration_branch}}` with **{{git.merge_into_integration}}**. Merge rules:
   - Right before the merge, bring the branch up to date with `{{git.integration_branch}}` the way the merge style expects (rebase for `squash` and `rebase`). Agents never force-push, so after the first push use the git host's "update branch" action. If the new base brought source changes, re-run the gate.
   - Never merge `{{git.integration_branch}}` into a work branch when the history is kept linear; rebase instead. A branch that depends on another waits for it to land, then rebases.
   - Back-merges of `{{git.production_branch}}` into `{{git.integration_branch}}` and the release merge into `{{git.production_branch}}` keep their merge commit. Never squash them, or the two branches diverge.
   - Do not merge while an agent is still pushing to the branch: wait for its final report.

### PR gate

`pr_gate.steps` is the one definition of the gate. `CLAUDE.md`, the `/checkpoint`, `/verify` and `/wrap-up` commands, the pre-push hook and the PR template point here instead of copying it.

- Run every step **in order**; a step with `when_paths` runs only when the change touches a matching path.
- Quote each step's command and its counts (passed / failed / skipped) under `{{pr_gate.pr_body_section}}` in the PR body.
- A step marked `note: unfiltered` runs without a test filter: category filters can silently skip nested test classes.
- {{pr_gate.build_log_rule}}
- A step that cannot run in the current environment is listed as **"not run, because …"**, never omitted and never reported as passed (Rule 12). Name the environment you ran in.

| Environment | Build, unit, architecture and other no-database steps | Database suites | Browser tests |
|---|---|---|---|
| Local workstation with a database | Yes | Yes, against the local database | Yes, with the app running |
| Cloud sandbox (routines, web sessions) | Only when the SDK and package restore work; otherwise "not run" | No | No |
| CI runner | Whatever the pipeline runs after merge or nightly | If the pipeline provisions a database | If wired |

Confirm the real values per project in its `build-and-run.md` ([[delegation-template]] §Environment capabilities).

### Release

**Train:**

1. **Freeze** at `{{release.freeze}}`. Announce it. From now on only candidate fixes merge.
2. **Soak.** The team and pilot users exercise the test environment. Defects go through the feature flow as fix branches.
3. **Cut** on `{{release.release_day}}`. Pick the integration build that passed the soak (its build number). Collect every schema or data script that must run in production since the previous release.
4. **Release:** merge exactly that integration commit into `{{git.production_branch}}` with a merge commit, tag it, create the release with generated notes. If `{{git.production_branch}}` has changes `{{git.integration_branch}}` lacks (an un-back-merged hotfix), stop and push nothing. Automate this as one pipeline action on {{git.host}} where possible.
5. **Deploy** per `{{release.doc}}`. When the deploy commits back to `{{git.production_branch}}` (e.g. image tags), it back-merges into `{{git.integration_branch}}` itself; if that fails, back-merge by hand before the next release.
6. **Smoke-check** production on the paths the release changed and the critical business paths the deployment doc lists. Announce the release with its link.

**On demand:** the same steps 3 to 6, preceded by an announcement instead of a calendar freeze.

`{{git.production_branch}}` never gets work of its own except hotfixes and infrastructure changes, and each is merged back into `{{git.integration_branch}}` the same day.

### Hotfix

The project's flow: **{{release.hotfix_flow}}**. In detail:

1. Branch `hotfix/<short-name>` from `{{git.production_branch}}` (or from the release tag being fixed).
2. Fix with a regression test. Run the PR gate.
3. PR to `{{git.production_branch}}`, review, merge, tag the next **PATCH**, deploy per `{{release.doc}}`. Never release a hotfix through the regular release action: that releases `{{git.integration_branch}}`.
4. **The same day**, merge `{{git.production_branch}}` back into `{{git.integration_branch}}` (a PR titled "Back-merge … into {{git.integration_branch}}"). Otherwise the next release stops because production has changes integration lacks. Never cherry-pick in the other direction.

**Infrastructure changes** that a GitOps tool or pipeline applies from `{{git.production_branch}}` follow the hotfix recipe without a tag. Never edit image tags or other pipeline-owned values by hand.

**Rollback** is owned by `{{release.doc}}`; the back-merge that follows is the same-day rule above.

### Release tracking (optional pattern)

Projects on a git host with milestones can keep one rolling milestone, **`Next release`**, meaning "merged into `{{git.integration_branch}}` and not yet released":

- A merged PR and every issue it closes (`Fixes #N`) go into `Next release`, by CI rather than by hand. Back-merge PRs are skipped.
- The release renames it to the version, closes it and opens a fresh one.
- The deploy labels the milestone's issues `deployed` and appends the deploy time and commit to the release notes. These steps are fail-soft: they never fail a deploy.
- PR-title prefixes (`feat`, `fix`, `docs`, `test`, `ci`/`chore`) map to `type:*` labels that group the generated release notes; a `skip-changelog` label leaves a PR out.

### Enforcement

| Rule | Mechanism |
|---|---|
| No direct pushes to `{{git.integration_branch}}` / `{{git.production_branch}}` | Branch protection: PR required, `{{git.approvals_required}}` non-author approval(s); the release automation is the only exception. Locally: the `pre-bash-guard` hook |
| PR gate run and counts quoted | Self-reported under `{{pr_gate.pr_body_section}}`; the `pre-push-gate` hook; a CI check that warns when the section is missing; the reviewer checks the counts |
| Red code on integration caught fast | A post-merge pipeline runs the fast suites on every merge that touches source and alerts on red. It does not block the test deploy, so the alert means fix or revert before the next merge |
| No red release | The release build runs the suites on the tag; check them before deploying |
| No destructive git from agents | `pre-bash-guard` hook |
| Attribution policy | `.claude/settings.json` matches `attribution.*` (checker) |

If a mechanism is not switched on yet, the rule still applies; humans enforce it in review until it is.

## Examples

A PR body section for a change touching the UI:

```
{{pr_gate.pr_body_section}}
Environment: local workstation
- build: `dotnet build …` → 0 errors, 0 warnings
- unit (unfiltered): passed 418, failed 0, skipped 0
- architecture: passed 37, failed 0
- ui components (paths matched *.razor): passed 96, failed 0
- integration: not run, because no database in this environment
```

## Trade-offs and Decisions

- **Train vs on demand.** A train gives users a predictable window and a soak; it suits products in daily use with shared data. On demand suits small teams and pre-production phases. Hotfixes cover genuine emergencies in both.
- **Agents commit but never merge.** Agent-amplified PR volume is high; a human must own every change that lands on a shared branch.
- **Tags, not release branches, carry the version.** `{{git.production_branch}}` plus tags is enough; a hotfix branches from the tag it fixes.
- **No cherry-picks into a release.** If a change must ship early, it goes through the hotfix path; partial releases are how production diverges from what was tested.
- **Same-day back-merge.** Delaying it means the next release silently drops the fix or stops on a conflict at the worst moment.

## Related Files

- [[agentic-workflow]] — the agent loop and tier routing the PR gate assumes.
- [[delegation-template]] — environment capabilities.
- [[feature-implementation]] — the work before the gate.
- [[testing-strategy]] — what the suites in the gate cover.
