#!/usr/bin/env bash
# run-hook.sh <hook-name> - picks the PowerShell or bash implementation of a hook and runs it.
#
# settings.json wires every hook through this dispatcher so one wiring works on every OS:
#   Windows (Git Bash / MSYS / Cygwin) -> <hook-name>.ps1 via powershell.exe (or pwsh)
#   Linux / macOS                      -> <hook-name>.sh
# Force one with KB_HOOK_IMPL=ps1 or KB_HOOK_IMPL=sh.
# The hook itself decides whether to act (harness.hooks.<flag> and harness.hooks_platform in
# project.yaml); this file only chooses the language. stdin (the hook JSON) and the exit code
# (2 = block) pass straight through.

name="${1:?usage: run-hook.sh <hook-name>}"
dir="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"

impl="${KB_HOOK_IMPL:-}"
if [ -z "$impl" ]; then
    case "$(uname -s 2>/dev/null)" in
        MINGW*|MSYS*|CYGWIN*) impl=ps1 ;;
        *) impl=sh ;;
    esac
fi

if [ "$impl" = "ps1" ]; then
    ps=""
    if command -v powershell.exe >/dev/null 2>&1; then ps=powershell.exe
    elif command -v pwsh >/dev/null 2>&1; then ps=pwsh
    fi
    if [ -n "$ps" ]; then
        script="$dir/$name.ps1"
        if command -v cygpath >/dev/null 2>&1; then script="$(cygpath -w "$script")"; fi
        exec "$ps" -NoProfile -NonInteractive -ExecutionPolicy Bypass -File "$script"
    fi
    impl=sh   # no PowerShell available: fall back to the bash implementation
fi

exec bash "$dir/$name.sh"
