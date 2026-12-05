#!/usr/bin/env bash
# post-edit-format.sh - PostToolUse hook for Edit / Write / MultiEdit (bash implementation).
# Runs commands.format_file with the edited .cs file appended (path relative to the project root).
# Never blocks: a formatter failure is reported on stderr with exit 1 (shown to the user, not to the model).
# No-op when project.yaml is absent, commands.format_file is empty or harness.hooks.post_edit_format is false.

. "$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)/../lib/project-config.sh"

pc_read_input
file="$(pc_input_get tool_input.file_path)"
case "$file" in *.cs) ;; *) exit 0 ;; esac
[ -f "$file" ] || exit 0

yaml="$(pc_yaml_path)" || exit 0
pc_hook_enabled post_edit_format || exit 0
format="$(pc_get commands.format_file '')" || { echo "post-edit-format skipped: cannot read commands.format_file" >&2; exit 1; }
[ -z "$format" ] && exit 0

root="$(cd "$(dirname "$yaml")" && pwd)"
full="$(cd "$(dirname "$file")" && pwd)/$(basename "$file")"
rel="${full#"$root"/}"

log="$(mktemp)"
( cd "$root" && sh -c "$format '$rel'" ) >"$log" 2>&1 </dev/null
rc=$?
if [ "$rc" -ne 0 ]; then
    echo "post-edit-format: '$format $rel' failed (exit $rc):" >&2
    tail -n 15 "$log" | sed 's/^/  /' >&2
    rm -f "$log"
    exit 1
fi
rm -f "$log"
exit 0
