# instructions-loaded-log.ps1 - InstructionsLoaded hook.
# Appends one JSON line per loaded instruction file (CLAUDE.md, .claude/rules/*.md, ...) to
# .claude/logs/instructions-loaded.jsonl. The folder gets its own .gitignore ('*') on first use.
# Never blocks. No-op when project.yaml is absent or harness.hooks.instructions_loaded_log is false.

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '..\lib\project-config.ps1')

try { $payload = Read-HookInput } catch { exit 0 }
$yaml = Find-ProjectYaml
if (-not $yaml) { exit 0 }
try { $cfg = Get-ProjectConfig -Path $yaml } catch { exit 0 }
if (-not (Test-HookEnabled -Config $cfg -Name 'instructions_loaded_log')) { exit 0 }

try {
    $logDir = Join-Path (Split-Path -Parent $PSScriptRoot) 'logs'
    if (-not (Test-Path -LiteralPath $logDir)) {
        New-Item -ItemType Directory -Path $logDir -Force | Out-Null
        [System.IO.File]::WriteAllText((Join-Path $logDir '.gitignore'), "*`n", (New-Object System.Text.UTF8Encoding($false)))
    }
    # Keep the payload as-is (field names vary by harness version); drop nothing, add a timestamp.
    $entry = [ordered]@{ ts = (Get-Date).ToUniversalTime().ToString('o') }
    foreach ($k in $payload.Keys) { if ($k -ne 'transcript_path') { $entry[$k] = $payload[$k] } }
    $line = ($entry | ConvertTo-Json -Compress -Depth 6) + "`n"
    [System.IO.File]::AppendAllText((Join-Path $logDir 'instructions-loaded.jsonl'), $line, (New-Object System.Text.UTF8Encoding($false)))
} catch { }
exit 0
