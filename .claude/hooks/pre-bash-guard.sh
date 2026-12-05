#!/usr/bin/env bash
# pre-bash-guard.sh - PreToolUse hook for the Bash and PowerShell tools (bash implementation).
# Blocks (exit 2, reason on stderr): force-push, git reset --hard, git clean -f, recursive deletes
# outside build/temp folders, --no-verify, and pushes to git.integration_branch / git.production_branch
# (any push at all when git.agents_may_push_feature_branches is false).
# No-op when project.yaml is absent or harness.hooks.pre_bash_guard is false.

. "$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)/../lib/project-config.sh"

pc_read_input
command="$(pc_input_get tool_input.command)"
[ -z "$command" ] && exit 0
pc_yaml_path >/dev/null || exit 0
if ! pc_get harness.hooks_platform both >/dev/null 2>"${TMPDIR:-/tmp}/pc_err.$$"; then
    echo "pre-bash-guard skipped: $(cat "${TMPDIR:-/tmp}/pc_err.$$")" >&2; rm -f "${TMPDIR:-/tmp}/pc_err.$$"; exit 1
fi
rm -f "${TMPDIR:-/tmp}/pc_err.$$"
pc_hook_enabled pre_bash_guard || exit 0

integration="$(pc_get git.integration_branch '')"
production="$(pc_get git.production_branch '')"
may_push="$(pc_get git.agents_may_push_feature_branches false)"
cwd="$(pc_input_get cwd)"; [ -z "$cwd" ] && cwd="$PWD"

build_folders=" bin obj node_modules TestResults artifacts publish .vs coverage out dist .cache logs "
reasons=()
add() { reasons+=("$1"); }

allowed_delete_target() {
    local t="$1" leaf
    t="${t%\*}"; t="${t%/}"; t="${t%\\}"
    [ -z "$t" ] && return 1
    shopt -s nocasematch
    if [[ "$t" =~ (^|[\\/])(te?mp|scratchpad)([\\/]|$) ]] || [[ "$t" =~ ^\$(env:)?(TEMP|TMP|TMPDIR) ]] || [[ "$t" =~ ^/tmp ]]; then
        shopt -u nocasematch; return 0
    fi
    shopt -u nocasematch
    leaf="${t##*[\\/]}"
    [[ "$build_folders" == *" $leaf "* ]]
}

current_branch() { git -C "$cwd" rev-parse --abbrev-ref HEAD 2>/dev/null; }

# Split the command line into simple segments on && || ; | and newlines.
segments="$(printf '%s\n' "$command" | sed -e 's/&&/\n/g' -e 's/||/\n/g' -e 's/;/\n/g' -e 's/|/\n/g')"

while IFS= read -r seg; do
    seg="$(printf '%s' "$seg" | sed -e 's/^[[:space:]]*//' -e 's/[[:space:]]*$//')"
    [ -z "$seg" ] && continue

    # git subcommand detection: git [-C dir] [--opt] <sub> <rest>
    sub=""; rest=""
    if [[ " $seg" =~ [[:space:]\"\']git(\.exe)?(([[:space:]]+-[Cc][[:space:]]+[^[:space:]]+|[[:space:]]+--?[A-Za-z][A-Za-z0-9_-]*(=[^[:space:]]+)?)*)[[:space:]]+([a-z][a-z0-9_-]*)(.*)$ ]]; then
        sub="${BASH_REMATCH[5]}"; rest=" ${BASH_REMATCH[6]}"
    fi
    if [ -n "$sub" ]; then
        [[ "$rest" =~ [[:space:]]--no-verify ]] && add "--no-verify skips the repository hooks"
        [ "$sub" = commit ] && [[ "$rest" =~ [[:space:]]-n([[:space:]]|$) ]] && add "git commit -n skips the repository hooks"
        [ "$sub" = reset ] && [[ "$rest" =~ [[:space:]]--hard ]] && add "git reset --hard discards work"
        [ "$sub" = clean ] && [[ "$rest" =~ [[:space:]](-[A-Za-z]*f[A-Za-z]*|--force)([[:space:]]|$) ]] && add "git clean -f deletes untracked files"
    fi

    if [ "$sub" = push ]; then
        read -r -a toks <<<"$rest"
        flags=(); args=()
        for tk in "${toks[@]}"; do tk="${tk//\"/}"; tk="${tk//\'/}"; if [[ "$tk" == -* ]]; then flags+=("$tk"); else args+=("$tk"); fi; done
        dry=""
        for f in "${flags[@]}"; do [ "$f" = "--dry-run" ] || [ "$f" = "-n" ] && dry=1; done
        if [ -z "$dry" ]; then
            for f in "${flags[@]}"; do
                [[ "$f" =~ ^(-f|--force(-with-lease|-if-includes)?(=.*)?|-[A-Za-z]*f[A-Za-z]*)$ ]] && add "force-push rewrites shared history"
                [ "$f" = "--all" ] || [ "$f" = "--mirror" ] && add "push --all/--mirror can move protected branches"
            done
            for a in "${args[@]}"; do [[ "$a" == +* ]] && add "a +refspec is a force-push"; done
            if [ "$may_push" != "true" ]; then
                add "git.agents_may_push_feature_branches is false in project.yaml: a human pushes"
            else
                targets=()
                if [ "${#args[@]}" -ge 2 ]; then
                    for a in "${args[@]:1}"; do
                        dst="${a##*:}"; dst="${dst#+}"; dst="${dst#refs/heads/}"
                        targets+=("$dst")
                    done
                else
                    targets+=("$(current_branch)")
                fi
                for t in "${targets[@]}"; do
                    [ "$t" = "HEAD" ] && t="$(current_branch)"
                    if [ -n "$t" ] && { [ "$t" = "$integration" ] || [ "$t" = "$production" ]; }; then
                        add "agents never push to the protected branch '$t'"
                    fi
                done
            fi
        fi
    fi

    # Recursive deletes: rm -r/-rf/--recursive, Remove-Item/ri/del -Recurse, rd/rmdir /s
    is_del=""
    shopt -s nocasematch
    if [[ "$seg" =~ ^(sudo[[:space:]]+)?(/bin/)?rm[[:space:]] ]] && [[ " $seg " =~ [[:space:]](-[A-Za-z]*[rR][A-Za-z]*|--recursive)[[:space:]] ]]; then is_del=1; fi
    if [[ "$seg" =~ ^(Remove-Item|ri|del|erase|rd|rmdir)[[:space:]] ]] && [[ " $seg " =~ [[:space:]]-r(e(c(u(r(s(e)?)?)?)?)?)?[[:space:]:] ]]; then is_del=1; fi
    if [[ "$seg" =~ ^(cmd(\.exe)?[[:space:]]+/c[[:space:]]+)?(rd|rmdir)[[:space:]] ]] && [[ " $seg " =~ [[:space:]]/s[[:space:]] ]]; then is_del=1; fi
    shopt -u nocasematch
    if [ -n "$is_del" ]; then
        read -r -a toks <<<"$seg"
        n=0
        for tk in "${toks[@]:1}"; do
            tk="${tk//\"/}"; tk="${tk//\'/}"
            [[ "$tk" == -* ]] && continue
            [[ "$tk" =~ ^/[sSqQ]$ ]] && continue
            [[ "$tk" =~ ^(rm|rd|rmdir|/c)$ ]] && continue
            n=$((n + 1))
            allowed_delete_target "$tk" || add "recursive delete of '$tk' (only build folders such as bin/obj/TestResults or temp folders)"
        done
        [ "$n" -eq 0 ] && add "recursive delete with no literal target"
    fi
done <<<"$segments"

if [ "${#reasons[@]}" -gt 0 ]; then
    msg="$(printf '%s\n' "${reasons[@]}" | awk '!seen[$0]++' | paste -sd ';' - | sed 's/;/; /g')"
    echo "BLOCKED by pre-bash-guard (.claude/hooks): $msg." >&2
    echo "If this is really needed, explain why and ask the human to run it." >&2
    exit 2
fi
exit 0
