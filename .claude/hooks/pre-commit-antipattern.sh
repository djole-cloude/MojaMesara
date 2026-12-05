#!/usr/bin/env bash
# pre-commit-antipattern.sh - PreToolUse hook for the Bash and PowerShell tools (bash implementation).
# On `git commit`, scans the lines the commit adds to .cs files inside conventions.forbidden_patterns_scope
# (every .cs file when the scope is empty) against conventions.forbidden_patterns and blocks (exit 2) on a hit.
# Comment lines are skipped; a line containing `kb-allow:` plus a reason is accepted on purpose.
# No-op when project.yaml is absent or harness.hooks.pre_commit_antipattern is false.

. "$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)/../lib/project-config.sh"

pc_read_input
command="$(pc_input_get tool_input.command)"
[ -z "$command" ] && exit 0

commit_rest=""
found=""
while IFS= read -r seg; do
    if [[ " $seg" =~ [[:space:]\"\']git(\.exe)?(([[:space:]]+-[Cc][[:space:]]+[^[:space:]]+|[[:space:]]+--?[A-Za-z][A-Za-z0-9_-]*(=[^[:space:]]+)?)*)[[:space:]]+commit([[:space:]].*)?$ ]]; then
        commit_rest=" ${BASH_REMATCH[5]}"; found=1; break
    fi
done <<<"$(printf '%s\n' "$command" | sed -e 's/&&/\n/g' -e 's/||/\n/g' -e 's/;/\n/g')"
[ -z "$found" ] && exit 0
[[ "$commit_rest" =~ [[:space:]]--dry-run ]] && exit 0

pc_yaml_path >/dev/null || exit 0
pc_hook_enabled pre_commit_antipattern || exit 0

cwd="$(pc_input_get cwd)"; [ -z "$cwd" ] && cwd="$PWD"
patterns="$(pc_rows conventions.forbidden_patterns regex message)" || { echo "pre-commit-antipattern skipped: cannot read project.yaml" >&2; exit 1; }
[ -z "$patterns" ] && exit 0
scope="$(pc_rows conventions.forbidden_patterns_scope)"

if [[ "$commit_rest" =~ [[:space:]](-[A-Za-z]*a[A-Za-z]*|--all)([[:space:]]|$) ]]; then
    diff="$(git -C "$cwd" diff HEAD -U0 --diff-filter=ACMR --no-color -- '*.cs' 2>/dev/null)"
else
    diff="$(git -C "$cwd" diff --cached -U0 --diff-filter=ACMR --no-color -- '*.cs' 2>/dev/null)"
fi
[ -z "$diff" ] && exit 0

grep_mode="-P"
echo x | grep -qP 'x' 2>/dev/null || grep_mode="-E"

in_scope() {
    local f="$1" s
    [ -z "$scope" ] && return 0
    while IFS= read -r s; do
        s="${s//\\//}"; s="${s%/}"
        [ -z "$s" ] && continue
        if [ "$f" = "$s" ] || [[ "$f" == "$s/"* ]]; then return 0; fi
    done <<<"$scope"
    return 1
}

findings=()
file=""; ok=""; line_no=0
while IFS= read -r line; do
    case "$line" in
        '+++ '*) file="${line#+++ }"; file="${file#b/}"; if in_scope "$file"; then ok=1; else ok=""; fi; continue ;;
        '@@ '*) line_no="$(printf '%s' "$line" | sed -n 's/^@@ -[^ ]* +\([0-9]*\).*/\1/p')"; continue ;;
        '+'*)
            [ -z "$ok" ] && { line_no=$((line_no + 1)); continue; }
            text="${line#+}"
            if ! [[ "$text" =~ ^[[:space:]]*(//|/\*|\*) ]] && [[ "$text" != *"kb-allow:"* ]]; then
                while IFS=$'\t' read -r re msg; do
                    [ -z "$re" ] && continue
                    if printf '%s\n' "$text" | grep -q $grep_mode -- "$re" 2>/dev/null; then
                        findings+=("$file:$line_no: $msg  [$(printf '%s' "$text" | sed 's/^[[:space:]]*//')]")
                    fi
                done <<<"$patterns"
            fi
            line_no=$((line_no + 1)) ;;
    esac
done <<<"$diff"

if [ "${#findings[@]}" -gt 0 ]; then
    echo "BLOCKED by pre-commit-antipattern: staged C# lines match conventions.forbidden_patterns in project.yaml:" >&2
    printf '  %s\n' "${findings[@]:0:20}" >&2
    [ "${#findings[@]}" -gt 20 ] && echo "  ... and $(( ${#findings[@]} - 20 )) more" >&2
    echo 'Fix the code. A deliberate exception needs a `// kb-allow: <reason>` comment on the same line.' >&2
    exit 2
fi
exit 0
