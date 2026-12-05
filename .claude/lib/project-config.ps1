# project-config.ps1 - shared loader for project.yaml (dot-source this file).
#
#   . "$PSScriptRoot/../lib/project-config.ps1"
#   $cfg = Get-ProjectConfig                      # finds project.yaml, returns nested hashtables
#   Get-ConfigValue -Config $cfg -Key 'git.integration_branch'
#   Get-ConfigValue -Config $cfg -Key 'pr_gate.steps'            # arrays/maps come back resolved
#   Test-HookEnabled -Config $cfg -Name 'pre_bash_guard'
#
# YAML parsing, in order of preference:
#   1. the powershell-yaml module (Install-Module powershell-yaml -Scope CurrentUser)
#   2. Python 3 with PyYAML (pip install pyyaml); override the interpreter with $env:KB_PYTHON
#   3. otherwise a clear error naming both options.
# Placeholders of the form {{a.b.c}} inside string values resolve recursively against the same file.
# Works on Windows PowerShell 5.1 and PowerShell 7+.

$script:PcPlaceholderRegex = '(?<!\$)\{\{\s*([A-Za-z_][A-Za-z0-9_]*(?:\.[A-Za-z0-9_]+)*)\s*\}\}'

function Get-ProjectRoot {
    [CmdletBinding()]
    param([string]$StartDir)
    if ($env:CLAUDE_PROJECT_DIR -and (Test-Path -LiteralPath $env:CLAUDE_PROJECT_DIR)) {
        return (Resolve-Path -LiteralPath $env:CLAUDE_PROJECT_DIR).Path
    }
    if (-not $StartDir) { $StartDir = (Get-Location).Path }
    $dir = $StartDir
    while ($dir) {
        if ((Test-Path -LiteralPath (Join-Path $dir 'project.yaml')) -or (Test-Path -LiteralPath (Join-Path $dir '.git'))) {
            return $dir
        }
        $parent = Split-Path -Parent $dir
        if (-not $parent -or $parent -eq $dir) { break }
        $dir = $parent
    }
    return $StartDir
}

function Find-ProjectYaml {
    [CmdletBinding()]
    param([string]$Root)
    if ($env:KB_PROJECT_YAML) {
        if (Test-Path -LiteralPath $env:KB_PROJECT_YAML) { return (Resolve-Path -LiteralPath $env:KB_PROJECT_YAML).Path }
        return $null
    }
    if (-not $Root) { $Root = Get-ProjectRoot }
    $candidate = Join-Path $Root 'project.yaml'
    if (Test-Path -LiteralPath $candidate) { return $candidate }
    return $null
}

function ConvertTo-PcPlain {
    # Normalises parser output: PSCustomObject / dictionaries -> ordered hashtable, lists -> object[],
    # DateTime -> 'yyyy-MM-dd' (or ISO 8601 when a time part is present).
    param($Value)
    if ($null -eq $Value) { return $null }
    if ($Value -is [string]) { return $Value }
    if ($Value -is [datetime]) {
        if ($Value.TimeOfDay.Ticks -eq 0) { return $Value.ToString('yyyy-MM-dd') }
        return $Value.ToString('o')
    }
    if ($Value -is [System.Collections.IDictionary]) {
        $h = [ordered]@{}
        foreach ($k in $Value.Keys) { $h[[string]$k] = ConvertTo-PcPlain $Value[$k] }
        return $h
    }
    if ($Value -is [System.Management.Automation.PSCustomObject]) {
        $h = [ordered]@{}
        foreach ($p in $Value.PSObject.Properties) { $h[$p.Name] = ConvertTo-PcPlain $p.Value }
        return $h
    }
    if ($Value -is [System.Collections.IEnumerable]) {
        $list = New-Object System.Collections.ArrayList
        foreach ($item in $Value) { [void]$list.Add((ConvertTo-PcPlain $item)) }
        return , ([object[]]$list.ToArray())
    }
    return $Value
}

function Find-PcPython {
    $candidates = @()
    if ($env:KB_PYTHON) { $candidates += , @($env:KB_PYTHON) }
    $candidates += , @('python3')
    $candidates += , @('python')
    $candidates += , @('py', '-3')
    foreach ($c in $candidates) {
        $exe = $c[0]
        if (-not (Get-Command $exe -ErrorAction SilentlyContinue)) { continue }
        $extra = @()
        if ($c.Count -gt 1) { $extra = $c[1..($c.Count - 1)] }
        try {
            $out = & $exe @extra -c "import yaml, json; print('ok')" 2>$null
            if ($LASTEXITCODE -eq 0 -and ($out -join '') -match 'ok') { return , $c }
        } catch { }
    }
    return $null
}

function ConvertFrom-YamlFile {
    [CmdletBinding()]
    param([Parameter(Mandatory)][string]$Path)
    if (-not (Test-Path -LiteralPath $Path)) { throw "YAML file not found: $Path" }
    $text = [System.IO.File]::ReadAllText((Resolve-Path -LiteralPath $Path).Path, [System.Text.Encoding]::UTF8)

    if (Get-Module -ListAvailable -Name powershell-yaml) {
        Import-Module powershell-yaml -ErrorAction Stop
        $parsed = ConvertFrom-Yaml -Yaml $text
        return (ConvertTo-PcPlain $parsed)
    }

    $py = Find-PcPython
    if ($py) {
        $exe = $py[0]
        $extra = @()
        if ($py.Count -gt 1) { $extra = $py[1..($py.Count - 1)] }
        # The helper prints ASCII-only JSON, so the console code page cannot corrupt it.
        $helper = Join-Path $PSScriptRoot 'project_config.py'
        $errFile = [System.IO.Path]::GetTempFileName()
        try {
            $json = & $exe @extra $helper dump-ascii $Path 2>$errFile
            $exit = $LASTEXITCODE
            $errText = [System.IO.File]::ReadAllText($errFile)
        } finally { Remove-Item -LiteralPath $errFile -ErrorAction SilentlyContinue }
        if ($exit -ne 0) { throw "Python could not parse ${Path}: $errText" }
        $jsonText = ($json | Where-Object { $_ -is [string] }) -join "`n"
        if ([string]::IsNullOrWhiteSpace($jsonText) -or $jsonText -eq 'null') { return [ordered]@{} }
        return (ConvertTo-PcPlain ($jsonText | ConvertFrom-Json))
    }

    throw ("Cannot parse YAML: neither the 'powershell-yaml' module nor Python 3 with PyYAML is available. " +
           "Install one: 'Install-Module powershell-yaml -Scope CurrentUser' or 'pip install pyyaml' " +
           "(set `$env:KB_PYTHON to pick a specific interpreter).")
}

function Get-ProjectConfig {
    [CmdletBinding()]
    param([string]$Path)
    if (-not $Path) { $Path = Find-ProjectYaml }
    if (-not $Path) { throw 'project.yaml not found (looked at $env:KB_PROJECT_YAML and <project root>/project.yaml).' }
    $cfg = ConvertFrom-YamlFile -Path $Path
    if ($null -eq $cfg) { $cfg = [ordered]@{} }
    return $cfg
}

function Get-ConfigRaw {
    # Returns the unresolved node at a dotted key path, or $Default when any segment is missing.
    # Numeric segments index arrays: pr_gate.steps.0.run
    param($Config, [string]$Key, $Default = $null, [ref]$Found)
    $node = $Config
    foreach ($seg in $Key.Split('.')) {
        if ($null -eq $node) { if ($Found) { $Found.Value = $false }; return $Default }
        if ($node -is [System.Collections.IDictionary]) {
            if (-not $node.Contains($seg)) { if ($Found) { $Found.Value = $false }; return $Default }
            $node = $node[$seg]
        } elseif (($node -is [System.Array]) -and ($seg -match '^\d+$')) {
            $i = [int]$seg
            if ($i -ge $node.Count) { if ($Found) { $Found.Value = $false }; return $Default }
            $node = $node[$i]
        } else {
            if ($Found) { $Found.Value = $false }; return $Default
        }
    }
    if ($Found) { $Found.Value = $true }
    return , $node
}

function Resolve-ConfigPlaceholders {
    # Replaces every {{key.path}} in $Text with its (recursively resolved) value from $Config.
    # Throws on an undefined key or a cycle (Rule 12: fail loud). ${{ ... }} (CI syntax) is left alone.
    param($Config, [string]$Text, [string[]]$Stack = @())
    if ($null -eq $Text) { return $null }
    return [regex]::Replace($Text, $script:PcPlaceholderRegex, {
        param($m)
        $k = $m.Groups[1].Value
        if ($Stack -contains $k) { throw "Placeholder cycle: $(($Stack + $k) -join ' -> ')" }
        $found = $false
        $raw = Get-ConfigRaw -Config $Config -Key $k -Found ([ref]$found)
        if (-not $found) { throw "Placeholder {{$k}} is not defined in project.yaml" }
        if ($null -eq $raw) { return '' }
        if ($raw -is [System.Collections.IDictionary] -or $raw -is [System.Array]) {
            throw "Placeholder {{$k}} points to a list or map; only scalars can be inlined"
        }
        if ($raw -is [bool]) { return $raw.ToString().ToLowerInvariant() }
        return (Resolve-ConfigPlaceholders -Config $Config -Text ([string]$raw) -Stack ($Stack + $k))
    })
}

function Resolve-ConfigNode {
    param($Config, $Node)
    if ($null -eq $Node) { return $null }
    if ($Node -is [string]) { return (Resolve-ConfigPlaceholders -Config $Config -Text $Node) }
    if ($Node -is [System.Collections.IDictionary]) {
        $h = [ordered]@{}
        foreach ($k in $Node.Keys) { $h[$k] = Resolve-ConfigNode -Config $Config -Node $Node[$k] }
        return $h
    }
    if ($Node -is [System.Array]) {
        $list = New-Object System.Collections.ArrayList
        foreach ($i in $Node) { [void]$list.Add((Resolve-ConfigNode -Config $Config -Node $i)) }
        return , ([object[]]$list.ToArray())
    }
    return $Node
}

function Get-ConfigValue {
    # The get-key function: dotted path in, fully resolved value out.
    [CmdletBinding()]
    param([Parameter(Mandatory)]$Config, [Parameter(Mandatory)][string]$Key, $Default = $null)
    $found = $false
    $raw = Get-ConfigRaw -Config $Config -Key $Key -Found ([ref]$found)
    if (-not $found) { return $Default }
    return , (Resolve-ConfigNode -Config $Config -Node $raw)
}

function Get-ConfigList {
    # Like Get-ConfigValue, but always returns an object[] (missing/null -> empty, scalar -> one item).
    # Assign the result ($x = Get-ConfigList ...); do not wrap the call in @().
    [CmdletBinding()]
    param([Parameter(Mandatory)]$Config, [Parameter(Mandatory)][string]$Key)
    $v = Get-ConfigValue -Config $Config -Key $Key
    if ($null -eq $v) { return , ([object[]]@()) }
    if ($v -is [System.Array]) { return , ([object[]]$v) }
    return , ([object[]]@($v))
}

function Test-PcIsWindows {
    if ($PSVersionTable.PSEdition -eq 'Desktop') { return $true }
    return [bool](Get-Variable -Name IsWindows -ValueOnly -ErrorAction SilentlyContinue)
}

function Test-HookEnabled {
    # True when harness.hooks.<Name> is true AND harness.hooks_platform covers this OS.
    # A missing flag counts as false: hooks are opt-in per project.yaml.
    [CmdletBinding()]
    param([Parameter(Mandatory)]$Config, [Parameter(Mandatory)][string]$Name)
    $flag = Get-ConfigValue -Config $Config -Key "harness.hooks.$Name" -Default $false
    if ($flag -ne $true) { return $false }
    $platform = Get-ConfigValue -Config $Config -Key 'harness.hooks_platform' -Default 'both'
    if ($platform -eq 'both') { return $true }
    if (Test-PcIsWindows) { return ($platform -eq 'windows') }
    return ($platform -eq 'linux')
}

function ConvertTo-GlobRegex {
    # Glob -> anchored regex. '**/' = any depth (incl. none), '**' = anything, '*' = within a segment, '?' = one char.
    param([Parameter(Mandatory)][string]$Glob)
    $g = $Glob.Replace('\', '/')
    $sb = New-Object System.Text.StringBuilder
    [void]$sb.Append('^')
    $i = 0
    while ($i -lt $g.Length) {
        $ch = $g[$i]
        if ($ch -eq '*') {
            if (($i + 1) -lt $g.Length -and $g[$i + 1] -eq '*') {
                if (($i + 2) -lt $g.Length -and $g[$i + 2] -eq '/') { [void]$sb.Append('(?:.*/)?'); $i += 3; continue }
                [void]$sb.Append('.*'); $i += 2; continue
            }
            [void]$sb.Append('[^/]*')
        } elseif ($ch -eq '?') {
            [void]$sb.Append('[^/]')
        } else {
            [void]$sb.Append([regex]::Escape([string]$ch))
        }
        $i++
    }
    [void]$sb.Append('$')
    return $sb.ToString()
}

function Test-GlobMatch {
    param([string]$Path, [string[]]$Globs)
    $p = $Path.Replace('\', '/')
    foreach ($g in $Globs) {
        if ([string]::IsNullOrWhiteSpace($g)) { continue }
        if ($p -match (ConvertTo-GlobRegex $g)) { return $true }
    }
    return $false
}

function Read-HookInput {
    # Reads the hook payload (JSON on stdin) and returns it as nested hashtables; empty input -> empty map.
    try { [Console]::InputEncoding = [System.Text.Encoding]::UTF8 } catch { }
    $text = [Console]::In.ReadToEnd()
    if ([string]::IsNullOrWhiteSpace($text)) { return [ordered]@{} }
    return (ConvertTo-PcPlain ($text | ConvertFrom-Json))
}
