#!/usr/bin/env bash
# pre-push-gate.sh - PreToolUse hook for the Bash and PowerShell tools (bash implementation).
# Before `git push` or `gh pr create`: runs every pr_gate.steps entry (in order) whose when_paths match a
# file changed on this branch versus git.integration_branch (steps without when_paths always run).
# The first failing step blocks the command (exit 2) with the tail of its output on stderr.
# No-op when project.yaml is absent or harness.hooks.pre_push_gate is false.

. "$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)/../lib/project-config.sh"

pc_read_input
command="$(pc_input_get tool_input.command)"
[ -z "$command" ] && exit 0

trigger=""
while IFS= read -r seg; do
    if [[ " $seg" =~ [[:space:]\"\']git(\.exe)?(([[:space:]]+-[Cc][[:space:]]+[^[:space:]]+|[[:space:]]+--?[A-Za-z][A-Za-z0-9_-]*(=[^[:space:]]+)?)*)[[:space:]]+push([[:space:]].*)?$ ]]; then
        rest=" ${BASH_REMATCH[5]} "
        if ! [[ "$rest" =~ [[:space:]](--dry-run|-n|--delete)[[:space:]] ]]; then trigger=1; fi
    fi
    if [[ " $seg" =~ [[:space:]]gh(\.exe)?[[:space:]]+pr[[:space:]]+create ]]; then trigger=1; fi
done <<<"$(printf '%s\n' "$command" | sed -e 's/&&/\n/g' -e 's/||/\n/g' -e 's/;/\n/g')"
[ -z "$trigger" ] && exit 0

yaml="$(pc_yaml_path)" || exit 0
pc_hook_enabled pre_push_gate || exit 0

steps="$(pc_rows pr_gate.steps name run when_paths)" || {
    echo "BLOCKED by pre-push-gate: pr_gate.steps cannot be resolved from project.yaml" >&2; exit 2; }
[ -z "$steps" ] && exit 0

root="$(dirname "$yaml")"
integration="$(pc_get git.integration_branch '')"
changed=""
for base in "origin/$integration" "$integration"; do
    [ -z "$integration" ] && break
    if git -C "$root" rev-parse --verify --quiet "$base" >/dev/null 2>&1; then
        changed="$(git -C "$root" diff --name-only "$base...HEAD" 2>/dev/null)"
        break
    fi
done

while IFS=$'\t' read -r name run when; do
    [ -z "$name" ] && continue
    if [ -n "$when" ]; then
        IFS='|' read -r -a globs <<<"$when"
        hit=""
        while IFS= read -r f; do
            [ -z "$f" ] && continue
            if pc_glob_match "$f" "${globs[@]}"; then hit=1; break; fi
        done <<<"$changed"
        [ -z "$hit" ] && continue
    fi
    echo "pre-push-gate: running '$name': $run" >&2
    log="$(mktemp)"
    ( cd "$root" && sh -c "$run" ) >"$log" 2>&1 </dev/null
    rc=$?
    if [ "$rc" -ne 0 ]; then
        echo "BLOCKED by pre-push-gate: PR-gate step '$name' failed (exit $rc): $run" >&2
        tail -n 30 "$log" | sed 's/^/  /' >&2
        echo "Fix the failure (see /build-fix), rerun the step, then push again. Never skip the gate." >&2
        rm -f "$log"
        exit 2
    fi
    rm -f "$log"
done <<<"$steps"
exit 0
