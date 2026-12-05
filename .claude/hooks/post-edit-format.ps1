# post-edit-format.ps1 - PostToolUse hook for Edit / Write / MultiEdit.
# Runs commands.format_file with the edited .cs file appended (path relative to the project root).
# Never blocks: a formatter failure is reported on stderr with exit 1 (shown to the user, not to the model).
# No-op when project.yaml is absent, commands.format_file is empty or harness.hooks.post_edit_format is false.

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '..\lib\project-config.ps1')

try { $payload = Read-HookInput } catch { exit 0 }
$file = ''
if ($payload.Contains('tool_input') -and $payload['tool_input'] -is [System.Collections.IDictionary]) {
    $file = [string]$payload['tool_input']['file_path']
}
if (-not $file -or $file -notmatch '\.cs$') { exit 0 }
if (-not (Test-Path -LiteralPath $file)) { exit 0 }

$yaml = Find-ProjectYaml
if (-not $yaml) { exit 0 }
try { $cfg = Get-ProjectConfig -Path $yaml } catch {
    [Console]::Error.WriteLine("post-edit-format skipped: $($_.Exception.Message)"); exit 1
}
if (-not (Test-HookEnabled -Config $cfg -Name 'post_edit_format')) { exit 0 }
try { $format = [string](Get-ConfigValue -Config $cfg -Key 'commands.format_file' -Default '') } catch {
    [Console]::Error.WriteLine("post-edit-format skipped: $($_.Exception.Message)"); exit 1
}
if ([string]::IsNullOrWhiteSpace($format)) { exit 0 }

$root = (Resolve-Path -LiteralPath (Split-Path -Parent $yaml)).Path
$full = (Resolve-Path -LiteralPath $file).Path
$rel = $full
if ($full.StartsWith($root, [StringComparison]::OrdinalIgnoreCase)) {
    $rel = $full.Substring($root.Length).TrimStart('\', '/')
}
$rel = $rel.Replace('\', '/')

$log = [System.IO.Path]::GetTempFileName()
Push-Location $root
try {
    if (Test-PcIsWindows) { & cmd.exe /d /c "$format `"$rel`"" *> $log } else { & sh -c "$format '$rel'" *> $log }
    $exit = $LASTEXITCODE
} finally { Pop-Location }
if ($exit -ne 0) {
    [Console]::Error.WriteLine("post-edit-format: '$format $rel' failed (exit $exit):")
    Get-Content -LiteralPath $log -Tail 15 -ErrorAction SilentlyContinue | ForEach-Object { [Console]::Error.WriteLine("  $_") }
    Remove-Item -LiteralPath $log -ErrorAction SilentlyContinue
    exit 1
}
Remove-Item -LiteralPath $log -ErrorAction SilentlyContinue
exit 0
