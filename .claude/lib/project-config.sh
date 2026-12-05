#!/usr/bin/env bash
# project-config.sh - shared loader for project.yaml (source this file from bash).
#
#   . "$(dirname "${BASH_SOURCE[0]}")/../lib/project-config.sh"
#   pc_get git.integration_branch            # resolved scalar (lists/maps print as JSON)
#   pc_get release.release_day "none"        # default when the key is missing
#   pc_rows pr_gate.steps name run when_paths   # one TAB-separated row per list item
#   pc_hook_enabled pre_bash_guard || exit 0
#   pc_input_get tool_input.command          # field from the hook JSON read by pc_read_input
#
# Backends, in order: Python 3 with PyYAML (via project_config.py; override with KB_PYTHON),
# then mikefarah yq v4. Neither -> pc_get fails with a clear message.
# {{a.b}} placeholders in values resolve recursively in both backends.

PC_LIB_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
PC_PY_HELPER="$PC_LIB_DIR/project_config.py"
PC_PYTHON=""
PC_PYTHON_HAS_YAML=""
PC_YQ=""
PC_INPUT=""

pc_detect() {
    [ -n "$PC_PYTHON$PC_YQ" ] && return 0
    local c
    for c in "${KB_PYTHON:-}" python3 python; do
        [ -z "$c" ] && continue
        if command -v "$c" >/dev/null 2>&1 && "$c" -c "import json" >/dev/null 2>&1; then
            PC_PYTHON="$c"
            if "$c" -c "import yaml" >/dev/null 2>&1; then PC_PYTHON_HAS_YAML=1; fi
            break
        fi
    done
    if command -v yq >/dev/null 2>&1 && yq --version 2>&1 | grep -q 'version v\?4'; then
        PC_YQ=yq
    fi
    return 0
}

pc_is_windows() {
    case "$(uname -s 2>/dev/null)" in
        MINGW*|MSYS*|CYGWIN*) return 0 ;;
    esac
    [ "${OS:-}" = "Windows_NT" ]
}

pc_root() {
    if [ -n "${CLAUDE_PROJECT_DIR:-}" ] && [ -d "$CLAUDE_PROJECT_DIR" ]; then
        printf '%s\n' "$CLAUDE_PROJECT_DIR"; return 0
    fi
    local dir="${1:-$PWD}"
    while [ -n "$dir" ] && [ "$dir" != "/" ]; do
        if [ -f "$dir/project.yaml" ] || [ -e "$dir/.git" ]; then printf '%s\n' "$dir"; return 0; fi
        dir="$(dirname "$dir")"
    done
    printf '%s\n' "${1:-$PWD}"
}

pc_yaml_path() {
    if [ -n "${KB_PROJECT_YAML:-}" ]; then
        [ -f "$KB_PROJECT_YAML" ] && printf '%s\n' "$KB_PROJECT_YAML" && return 0
        return 1
    fi
    local f
    f="$(pc_root)/project.yaml"
    [ -f "$f" ] && printf '%s\n' "$f" && return 0
    return 1
}

pc_backend_error() {
    echo "project-config: cannot read YAML - install PyYAML ('pip install pyyaml', or set KB_PYTHON) or mikefarah yq v4" >&2
    return 2
}

# --- yq backend -----------------------------------------------------------------------------
_pc_yq_expr() {  # dotted key -> yq path: a.b.0.c -> .a.b[0].c
    printf '%s' "$1" | awk -F. '{ out=""; for (i=1;i<=NF;i++) { if ($i ~ /^[0-9]+$/) out=out "[" $i "]"; else out=out "." $i }; if (out == "") out="."; print out }'
}

_pc_yq_resolve() {  # resolve {{...}} in $1 using yq lookups; depth guard 10
    local text="$1" depth="${2:-0}" key val
    if [ "$depth" -gt 10 ]; then echo "project.yaml: placeholder nesting too deep (cycle?)" >&2; return 3; fi
    while [[ "$text" =~ \{\{[[:space:]]*([A-Za-z_][A-Za-z0-9_.]*)[[:space:]]*\}\} ]]; do
        key="${BASH_REMATCH[1]}"
        val="$(yq -r "$(_pc_yq_expr "$key") // \"__PC_MISSING__\"" "$PC_YAML")"
        if [ "$val" = "__PC_MISSING__" ]; then
            # distinguish null/false from missing
            if [ "$(yq "$(_pc_yq_expr "$(dirname_key "$key")") | has(\"${key##*.}\")" "$PC_YAML" 2>/dev/null)" != "true" ]; then
                echo "project.yaml: placeholder {{$key}} is not defined in project.yaml" >&2; return 3
            fi
            val="$(yq -r "$(_pc_yq_expr "$key")" "$PC_YAML")"
            [ "$val" = "null" ] && val=""
        fi
        val="$(_pc_yq_resolve "$val" $((depth + 1)))" || return 3
        text="${text/"${BASH_REMATCH[0]}"/$val}"
    done
    printf '%s' "$text"
}

dirname_key() { case "$1" in *.*) printf '%s' "${1%.*}" ;; *) printf '' ;; esac; }

# --- public API -----------------------------------------------------------------------------
# pc_get <key> [default]: print the resolved value. Exit 1 when missing and no default given.
pc_get() {
    pc_detect
    PC_YAML="${PC_YAML:-$(pc_yaml_path)}" || { echo "project-config: project.yaml not found" >&2; return 2; }
    if [ -n "$PC_PYTHON_HAS_YAML" ]; then
        "$PC_PYTHON" "$PC_PY_HELPER" get "$PC_YAML" "$@"
        return $?
    fi
    if [ -n "$PC_YQ" ]; then
        local expr kind out
        expr="$(_pc_yq_expr "$1")"
        kind="$(yq "$expr | type" "$PC_YAML" 2>/dev/null)"
        if [ "$kind" = "!!null" ] && [ "$(yq "$(_pc_yq_expr "$(dirname_key "$1")") | has(\"${1##*.}\")" "$PC_YAML" 2>/dev/null)" != "true" ]; then
            if [ $# -ge 2 ]; then printf '%s' "$2"; return 0; fi
            return 1
        fi
        case "$kind" in
            '!!map'|'!!seq') out="$(yq -o=json -I=0 "$expr" "$PC_YAML")" ;;
            '!!null') out="" ;;
            *) out="$(yq -r "$expr" "$PC_YAML")" ;;
        esac
        _pc_yq_resolve "$out"
        return $?
    fi
    pc_backend_error
}

# pc_rows <list-key> <field>...: one line per list item, fields TAB-separated, list fields joined by '|'.
pc_rows() {
    pc_detect
    PC_YAML="${PC_YAML:-$(pc_yaml_path)}" || { echo "project-config: project.yaml not found" >&2; return 2; }
    if [ -n "$PC_PYTHON_HAS_YAML" ]; then
        "$PC_PYTHON" "$PC_PY_HELPER" rows "$PC_YAML" "$@" | tr -d '\r'
        return "${PIPESTATUS[0]}"
    fi
    if [ -n "$PC_YQ" ]; then
        local key="$1"; shift
        local parts="" f line
        if [ $# -eq 0 ]; then
            parts='(. | tostring)'
        else
            for f in "$@"; do
                [ -n "$parts" ] && parts="$parts, "
                parts="$parts((.${f} // \"\") | (select(tag == \"!!seq\") | join(\"|\")) // (. | tostring))"
            done
            parts="[$parts] | @tsv"
        fi
        yq -r "($(_pc_yq_expr "$key") // [])[] | $parts" "$PC_YAML" | while IFS= read -r line; do
            _pc_yq_resolve "$line"; printf '\n'
        done
        return 0
    fi
    pc_backend_error
}

# pc_hook_enabled <flag>: 0 when harness.hooks.<flag> is true and harness.hooks_platform covers this OS.
pc_hook_enabled() {
    local flag platform
    flag="$(pc_get "harness.hooks.$1" false 2>/dev/null)" || return 1
    [ "$flag" = "true" ] || return 1
    platform="$(pc_get harness.hooks_platform both 2>/dev/null)"
    case "$platform" in
        both) return 0 ;;
        windows) pc_is_windows ;;
        linux) ! pc_is_windows ;;
        *) return 1 ;;
    esac
}

# pc_read_input: read the hook JSON payload from stdin once.
pc_read_input() { PC_INPUT="$(cat)"; }

# pc_input_get <dotted.key>: print a field of the hook payload ("" when absent).
pc_input_get() {
    pc_detect
    if [ -n "$PC_PYTHON" ]; then
        printf '%s' "$PC_INPUT" | "$PC_PYTHON" "$PC_PY_HELPER" json-get "$1" ""
        return 0
    fi
    if [ -n "$PC_YQ" ]; then
        printf '%s' "$PC_INPUT" | yq -p=json -r "$(_pc_yq_expr "$1") // \"\"" -
        return 0
    fi
    # Last resort for flat string fields: crude extraction, good enough for "command" and "file_path".
    printf '%s' "$PC_INPUT" | sed -n "s/.*\"${1##*.}\"[[:space:]]*:[[:space:]]*\"\(\([^\"\\\\]\|\\\\.\)*\)\".*/\1/p" | head -n 1 | sed 's/\\"/"/g; s/\\\\/\\/g'
}

# pc_glob_match <path> <glob>...: 0 when the path matches any glob ('**/' any depth, '*' one segment).
pc_glob_match() {
    local path="${1//\\//}" g re; shift
    for g in "$@"; do
        [ -z "$g" ] && continue
        re="$(printf '%s' "$g" | sed -e 's/[.+^$(){}|[\]\\]/\\&/g' \
                                   -e 's#\*\*/#\x01#g' -e 's#\*\*#\x02#g' -e 's#\*#[^/]*#g' -e 's#?#[^/]#g' \
                                   -e 's#\x01#(.*/)?#g' -e 's#\x02#.*#g')"
        if [[ "$path" =~ ^${re}$ ]]; then return 0; fi
    done
    return 1
}
