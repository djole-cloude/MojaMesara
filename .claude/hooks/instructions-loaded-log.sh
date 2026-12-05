#!/usr/bin/env bash
# instructions-loaded-log.sh - InstructionsLoaded hook (bash implementation).
# Appends one JSON line per loaded instruction file (CLAUDE.md, .claude/rules/*.md, ...) to
# .claude/logs/instructions-loaded.jsonl. The folder gets its own .gitignore ('*') on first use.
# Never blocks. No-op when project.yaml is absent or harness.hooks.instructions_loaded_log is false.

. "$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)/../lib/project-config.sh"

pc_read_input
pc_yaml_path >/dev/null || exit 0
pc_hook_enabled instructions_loaded_log || exit 0

log_dir="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)/logs"
if [ ! -d "$log_dir" ]; then
    mkdir -p "$log_dir" && printf '*\n' >"$log_dir/.gitignore"
fi
ts="$(date -u +%Y-%m-%dT%H:%M:%SZ)"
payload="$(printf '%s' "$PC_INPUT" | tr -d '\r\n')"
[ -z "$payload" ] && payload="{}"
# Prefix the payload object with a timestamp field: {"ts":"...", <original fields>}
case "$payload" in
    '{}') printf '{"ts":"%s"}\n' "$ts" ;;
    '{'*) printf '{"ts":"%s",%s\n' "$ts" "${payload#\{}" ;;
    *) printf '{"ts":"%s","raw":"unparsed"}\n' "$ts" ;;
esac >>"$log_dir/instructions-loaded.jsonl" 2>/dev/null
exit 0
