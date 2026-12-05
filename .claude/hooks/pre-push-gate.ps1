# pre-push-gate.ps1 - PreToolUse hook for the Bash and PowerShell tools.
# Before `git push` or `gh pr create`: runs every pr_gate.steps entry (in order) whose when_paths match a
# file changed on this branch versus git.integration_branch (steps without when_paths always run).
# The first failing step blocks the command (exit 2) with the tail of its output on stderr.
# No-op when project.yaml is absent or harness.hooks.pre_push_gate is false.

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '..\lib\project-config.ps1')

try { $payload = Read-HookInput } catch { exit 0 }
$command = ''
if ($payload.Contains('tool_input') -and $payload['tool_input'] -is [System.Collections.IDictionary]) {
    $command = [string]$payload['tool_input']['command']
}
if ([string]::IsNullOrWhiteSpace($command)) { exit 0 }

$trigger = $false
foreach ($seg in [regex]::Split($command, '&&|\|\||;|\r?\n')) {
    $m = [regex]::Match($seg, '(?:^|[\s"''])git(?:\.exe)?((?:\s+-[Cc]\s+\S+|\s+--?[A-Za-z][\w-]*(?:=\S+)?)*)\s+push\b(.*)$')
    if ($m.Success -and $m.Groups[2].Value -notmatch '\s(--dry-run|-n)(\s|$)|\s--delete\b') { $trigger = $true }
    if ($seg -match '(^|\s)gh(\.exe)?\s+pr\s+create\b') { $trigger = $true }
}
if (-not $trigger) { exit 0 }

$yaml = Find-ProjectYaml
if (-not $yaml) { exit 0 }
try { $cfg = Get-ProjectConfig -Path $yaml } catch {
    [Console]::Error.WriteLine("pre-push-gate skipped: $($_.Exception.Message)"); exit 1
}
if (-not (Test-HookEnabled -Config $cfg -Name 'pre_push_gate')) { exit 0 }

try { $steps = Get-ConfigList -Config $cfg -Key 'pr_gate.steps' } catch {
    [Console]::Error.WriteLine("BLOCKED by pre-push-gate: pr_gate.steps cannot be resolved: $($_.Exception.Message)"); exit 2
}
if ($steps.Count -eq 0) { exit 0 }

$root = Split-Path -Parent $yaml
$integration = [string](Get-ConfigValue -Config $cfg -Key 'git.integration_branch' -Default '')
$changed = @()
foreach ($base in @("origin/$integration", $integration)) {
    if (-not $integration) { break }
    & git -C $root rev-parse --verify --quiet $base *> $null
    if ($LASTEXITCODE -eq 0) {
        $changed = @(& git -C $root diff --name-only "$base...HEAD" 2>$null)
        break
    }
}

$isWin = Test-PcIsWindows
foreach ($step in $steps) {
    $name = [string]$step['name']
    $run = [string]$step['run']
    $when = @()
    if ($step.Contains('when_paths') -and $step['when_paths']) { $when = @($step['when_paths']) }
    if ($when.Count -gt 0) {
        $hit = $false
        foreach ($f in $changed) { if (Test-GlobMatch -Path $f -Globs $when) { $hit = $true; break } }
        if (-not $hit) { continue }
    }

    [Console]::Error.WriteLine("pre-push-gate: running '$name': $run")
    $log = [System.IO.Path]::GetTempFileName()
    Push-Location $root
    try {
        if ($isWin) { & cmd.exe /d /c "$run" *> $log } else { & sh -c "$run" *> $log }
        $exit = $LASTEXITCODE
    } finally { Pop-Location }
    if ($exit -ne 0) {
        [Console]::Error.WriteLine("BLOCKED by pre-push-gate: PR-gate step '$name' failed (exit $exit): $run")
        Get-Content -LiteralPath $log -Tail 30 -ErrorAction SilentlyContinue | ForEach-Object { [Console]::Error.WriteLine("  $_") }
        [Console]::Error.WriteLine('Fix the failure (see /build-fix), rerun the step, then push again. Never skip the gate.')
        Remove-Item -LiteralPath $log -ErrorAction SilentlyContinue
        exit 2
    }
    Remove-Item -LiteralPath $log -ErrorAction SilentlyContinue
}
exit 0
