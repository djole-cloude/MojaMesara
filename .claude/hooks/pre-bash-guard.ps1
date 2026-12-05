# pre-bash-guard.ps1 - PreToolUse hook for the Bash and PowerShell tools.
# Blocks (exit 2, reason on stderr): force-push, git reset --hard, git clean -f, recursive deletes
# outside build/temp folders, --no-verify, and pushes to git.integration_branch / git.production_branch
# (any push at all when git.agents_may_push_feature_branches is false).
# No-op when project.yaml is absent or harness.hooks.pre_bash_guard is false.

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '..\lib\project-config.ps1')

try { $payload = Read-HookInput } catch { exit 0 }
$command = ''
if ($payload.Contains('tool_input') -and $payload['tool_input'] -is [System.Collections.IDictionary]) {
    $command = [string]$payload['tool_input']['command']
}
if ([string]::IsNullOrWhiteSpace($command)) { exit 0 }

$yaml = Find-ProjectYaml
if (-not $yaml) { exit 0 }
try { $cfg = Get-ProjectConfig -Path $yaml } catch {
    [Console]::Error.WriteLine("pre-bash-guard skipped: $($_.Exception.Message)"); exit 1
}
if (-not (Test-HookEnabled -Config $cfg -Name 'pre_bash_guard')) { exit 0 }

$integration = [string](Get-ConfigValue -Config $cfg -Key 'git.integration_branch' -Default '')
$production = [string](Get-ConfigValue -Config $cfg -Key 'git.production_branch' -Default '')
$mayPush = (Get-ConfigValue -Config $cfg -Key 'git.agents_may_push_feature_branches' -Default $false) -eq $true
$protected = @($integration, $production) | Where-Object { $_ }
$cwd = if ($payload.Contains('cwd') -and $payload['cwd']) { [string]$payload['cwd'] } else { (Get-Location).Path }

# Folder names a recursive delete may target (last path segment), plus anything under a temp dir.
$buildFolders = @('bin', 'obj', 'node_modules', 'TestResults', 'artifacts', 'publish', '.vs', 'coverage', 'out', 'dist', '.cache', 'logs')
$tempPattern = '(?i)(^|[\\/])(te?mp|scratchpad)([\\/]|$)|^\$(env:)?(TEMP|TMP|TMPDIR)\b|^/tmp\b'

function Get-Tokens([string]$text) {
    $list = New-Object System.Collections.ArrayList
    foreach ($m in [regex]::Matches($text, '"[^"]*"|''[^'']*''|\S+')) {
        [void]$list.Add($m.Value.Trim('"', "'"))
    }
    return , ([string[]]$list.ToArray())
}

function Test-AllowedDeleteTarget([string]$target) {
    $t = $target.TrimEnd('/', '\', '*').TrimEnd('/', '\')
    if (-not $t) { return $false }
    if ($t -match $tempPattern) { return $true }
    $leaf = ($t -split '[\\/]')[-1]
    return ($buildFolders -contains $leaf)
}

$reasons = New-Object System.Collections.ArrayList
$segments = [regex]::Split($command, '&&|\|\||;|\r?\n|(?<![<>])\|')

foreach ($raw in $segments) {
    $s = $raw.Trim()
    if (-not $s) { continue }

    # Identify the git subcommand itself, so a commit message that mentions "push" never triggers.
    $gitSub = ''
    $gitRest = ''
    $gm = [regex]::Match($s, '(?:^|[\s"''])git(?:\.exe)?((?:\s+-[Cc]\s+\S+|\s+--?[A-Za-z][\w-]*(?:=\S+)?)*)\s+([a-z][\w-]*)(.*)$')
    if ($gm.Success) { $gitSub = $gm.Groups[2].Value; $gitRest = ' ' + $gm.Groups[3].Value }
    if ($gitSub -and $gitRest -match '\s--no-verify\b') { [void]$reasons.Add('--no-verify skips the repository hooks') }
    if ($gitSub -eq 'commit' -and $gitRest -match '\s-n(\s|$)') { [void]$reasons.Add('git commit -n skips the repository hooks') }
    if ($gitSub -eq 'reset' -and $gitRest -match '\s--hard\b') { [void]$reasons.Add('git reset --hard discards work') }
    if ($gitSub -eq 'clean' -and $gitRest -match '(\s-[A-Za-z]*f[A-Za-z]*\b|\s--force\b)') { [void]$reasons.Add('git clean -f deletes untracked files') }

    if ($gitSub -eq 'push') {
        $tokens = Get-Tokens $gitRest
        $flags = @($tokens | Where-Object { $_ -like '-*' })
        $args2 = @($tokens | Where-Object { $_ -notlike '-*' })
        $dryRun = $flags -contains '--dry-run' -or $flags -contains '-n'
        if (-not $dryRun) {
            if ($flags | Where-Object { $_ -match '^(-f|--force(-with-lease|-if-includes)?(=.*)?|-[A-Za-z]*f[A-Za-z]*)$' }) {
                [void]$reasons.Add('force-push rewrites shared history')
            }
            if ($args2 | Where-Object { $_ -like '+*' }) { [void]$reasons.Add('a +refspec is a force-push') }
            if ($flags -contains '--mirror' -or $flags -contains '--all') { [void]$reasons.Add('push --all/--mirror can move protected branches') }
            if (-not $mayPush) {
                [void]$reasons.Add('git.agents_may_push_feature_branches is false in project.yaml: a human pushes')
            } else {
                $targets = @()
                if ($args2.Count -ge 2) {
                    foreach ($ref in $args2[1..($args2.Count - 1)]) {
                        $dst = if ($ref.Contains(':')) { $ref.Split(':')[-1] } else { $ref }
                        $targets += ($dst -replace '^\+', '' -replace '^refs/heads/', '')
                    }
                } else {
                    try {
                        $targets += (& git -C $cwd rev-parse --abbrev-ref HEAD 2>$null)
                    } catch { }
                }
                foreach ($t in $targets) {
                    if ($t -eq 'HEAD') { try { $t = (& git -C $cwd rev-parse --abbrev-ref HEAD 2>$null) } catch { } }
                    if ($protected -contains $t) { [void]$reasons.Add("agents never push to the protected branch '$t'") }
                }
            }
        }
    }

    # Recursive deletes: rm -r/-rf/-R/--recursive, Remove-Item/ri/del/rm -Recurse, rd/rmdir /s
    $isRm = $s -match '^(sudo\s+)?(rm|/bin/rm)\s' -and $s -match '\s(-[A-Za-z]*[rR][A-Za-z]*|--recursive)(\s|$)'
    $isPsRm = $s -match '(?i)^(Remove-Item|ri|rm|del|erase|rd|rmdir)\s' -and $s -match '(?i)\s-r(e(c(u(r(s(e)?)?)?)?)?)?(\s|$|:)'
    $isCmdRd = $s -match '(?i)^(cmd(\.exe)?\s+/c\s+)?(rd|rmdir)\s' -and $s -match '(?i)\s/s(\s|$)'
    if ($isRm -or $isPsRm -or $isCmdRd) {
        $tokens = Get-Tokens $s
        $targets = @()
        for ($i = 1; $i -lt $tokens.Count; $i++) {
            $tok = $tokens[$i]
            if ($tok -match '^(-|/[sSqQ]$)') { continue }
            if ($tokens[0] -match '^(sudo|cmd(\.exe)?)$' -and $i -le 2 -and $tok -match '^(?i)(rm|rd|rmdir|/c)$') { continue }
            $targets += $tok
        }
        if ($targets.Count -eq 0) {
            [void]$reasons.Add('recursive delete with no literal target')
        } else {
            foreach ($t in $targets) {
                if (-not (Test-AllowedDeleteTarget $t)) {
                    [void]$reasons.Add("recursive delete of '$t' (only build folders such as bin/obj/TestResults or temp folders)")
                }
            }
        }
    }
}

if ($reasons.Count -gt 0) {
    $unique = $reasons | Select-Object -Unique
    [Console]::Error.WriteLine("BLOCKED by pre-bash-guard (.claude/hooks): " + ($unique -join '; ') + '.')
    [Console]::Error.WriteLine('If this is really needed, explain why and ask the human to run it.')
    exit 2
}
exit 0
