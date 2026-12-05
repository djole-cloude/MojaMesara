# pre-commit-antipattern.ps1 - PreToolUse hook for the Bash and PowerShell tools.
# On `git commit`, scans the lines the commit adds to .cs files inside conventions.forbidden_patterns_scope
# (every .cs file when the scope is empty) against conventions.forbidden_patterns and blocks (exit 2) on a hit.
# Comment lines are skipped; a line containing `kb-allow:` plus a reason is accepted on purpose.
# No-op when project.yaml is absent or harness.hooks.pre_commit_antipattern is false.

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '..\lib\project-config.ps1')

try { $payload = Read-HookInput } catch { exit 0 }
$command = ''
if ($payload.Contains('tool_input') -and $payload['tool_input'] -is [System.Collections.IDictionary]) {
    $command = [string]$payload['tool_input']['command']
}
if ([string]::IsNullOrWhiteSpace($command)) { exit 0 }

# Only act on an actual `git commit` (not a commit message that mentions the word).
$commitSeg = $null
foreach ($seg in [regex]::Split($command, '&&|\|\||;|\r?\n')) {
    $m = [regex]::Match($seg, '(?:^|[\s"''])git(?:\.exe)?((?:\s+-[Cc]\s+\S+|\s+--?[A-Za-z][\w-]*(?:=\S+)?)*)\s+commit\b(.*)$')
    if ($m.Success) { $commitSeg = ' ' + $m.Groups[2].Value; break }
}
if ($null -eq $commitSeg) { exit 0 }
if ($commitSeg -match '\s--dry-run\b') { exit 0 }

$yaml = Find-ProjectYaml
if (-not $yaml) { exit 0 }
try { $cfg = Get-ProjectConfig -Path $yaml } catch {
    [Console]::Error.WriteLine("pre-commit-antipattern skipped: $($_.Exception.Message)"); exit 1
}
if (-not (Test-HookEnabled -Config $cfg -Name 'pre_commit_antipattern')) { exit 0 }

$patterns = Get-ConfigList -Config $cfg -Key 'conventions.forbidden_patterns'
if ($patterns.Count -eq 0) { exit 0 }
$scope = @(Get-ConfigList -Config $cfg -Key 'conventions.forbidden_patterns_scope' |
    ForEach-Object { ([string]$_).Replace('\', '/').TrimEnd('/') } | Where-Object { $_ })

$cwd = if ($payload.Contains('cwd') -and $payload['cwd']) { [string]$payload['cwd'] } else { (Get-Location).Path }
$all = $commitSeg -match '\s(-[A-Za-z]*a[A-Za-z]*|--all)(\s|$)'
$diffArgs = if ($all) { @('diff', 'HEAD') } else { @('diff', '--cached') }
$diff = & git -C $cwd @diffArgs '-U0' '--diff-filter=ACMR' '--no-color' '--' '*.cs' 2>$null
if ($LASTEXITCODE -ne 0 -or -not $diff) { exit 0 }

$findings = New-Object System.Collections.ArrayList
$file = $null
$inScope = $false
$lineNo = 0
foreach ($line in $diff) {
    if ($line -like '+++ *') {
        $file = $line.Substring(4) -replace '^b/', ''
        $inScope = ($scope.Count -eq 0)
        foreach ($s in $scope) { if ($file -eq $s -or $file.StartsWith("$s/")) { $inScope = $true } }
        continue
    }
    if ($line -match '^@@ -\S+ \+(\d+)') { $lineNo = [int]$Matches[1]; continue }
    if ($line -like '+*' -and $file -and $inScope) {
        $text = $line.Substring(1)
        if ($text -notmatch '^\s*(//|/\*|\*)' -and $text -notmatch 'kb-allow:') {
            foreach ($p in $patterns) {
                if ($text -match [string]$p['regex']) {
                    [void]$findings.Add("${file}:${lineNo}: $($p['message'])  [$($text.Trim())]")
                }
            }
        }
        $lineNo++
    }
}

if ($findings.Count -gt 0) {
    [Console]::Error.WriteLine('BLOCKED by pre-commit-antipattern: staged C# lines match conventions.forbidden_patterns in project.yaml:')
    $findings | Select-Object -First 20 | ForEach-Object { [Console]::Error.WriteLine("  $_") }
    if ($findings.Count -gt 20) { [Console]::Error.WriteLine("  ... and $($findings.Count - 20) more") }
    [Console]::Error.WriteLine('Fix the code. A deliberate exception needs a `// kb-allow: <reason>` comment on the same line.')
    exit 2
}
exit 0
