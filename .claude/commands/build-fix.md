---
description: Diagnose and fix the current build errors with the smallest possible change.
argument-hint: "[path to build log]"
---

# /build-fix — make the build green, surgically

Read `project.yaml` first if it is not in context.

1. **Get the errors.** Use the log at `$ARGUMENTS` when given; otherwise run `{{commands.build}}` with the output redirected to `build.log`. {{pr_gate.build_log_rule}}
2. **Group.** Extract the distinct error codes and files (`error CS…`, `error NU…`, `error MSB…`). Fix the **first root cause** first: a missing type or a broken project reference often explains dozens of follow-on errors.
3. **Delegate when it is mechanical.** Many independent errors of the same kind can go to the `build-error-resolver` agent with the log path and the error list.
4. **Fix rules.**
   - Change the minimum. No refactors, no renames, no new packages unless the error is literally a missing package; then check `stack.forbidden_packages` and `{{solution.paths.central_packages}}` first.
   - Never silence an error: no `#pragma warning disable`, no `<NoWarn>`, no null-forgiving `!` to dodge a real nullability error, no deleting or skipping tests.
   - Respect layer boundaries: a "fix" that adds a forbidden project reference is not a fix (`{{kb.core_dir}}/02_ARCHITECTURE/layer-boundaries.md`).
5. **Rebuild** and repeat until clean, then run `{{commands.test_unit}}`.
6. **Report** each error, its root cause and the fix, plus the final build and test counts. If an error needs a design decision, stop and ask instead of guessing.
