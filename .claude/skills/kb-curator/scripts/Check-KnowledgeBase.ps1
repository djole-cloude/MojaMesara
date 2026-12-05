<#
.SYNOPSIS
    Validates project.yaml, the knowledge base (kb-core + kb-project overlays) and the harness parity.

.DESCRIPTION
    Implements the checks of the template's DESIGN.md section 8:
      1. project.yaml validates against project.schema.json (built-in draft 2020-12 subset validator),
         and every {{placeholder}} inside project.yaml values resolves.
      2. Every stack.* value points to an existing module file; values the schema marks x-not-authored
         fail with "module not written yet".
      3. invariants[*].doc, routines[*].doc, release.doc, overrides[*].doc (+ core_file) exist.
      4. Every {{placeholder}} in kb-core, the overlays, CLAUDE.md and .claude/**/*.md|json is defined
         in the schema; every required one is set in project.yaml.
      5. kb-core matches kb-core/_meta/core-version.json (warning on local edits).
      6. Frontmatter, sections, [[links]], relative links, 00_INDEX routes, manifest and TOC drift,
         unique basenames, length and byte budgets, BOM/CRLF, TODO/FILL markers, reference allowlist.
      7. The attribution block in .claude/settings.json matches attribution.*; enabled hooks exist.

    Layouts:
      Target repo   : <Root>/project.yaml, kb.core_dir (docs/kb-core), kb.project_dir (docs/kb-project).
      Template repo : <Root>/project.yaml.template exists. Defaults to example/project.yaml; kb-core/ is
                      the core; example/kb-project/ AND kb-project.template/ are checked as two separate
                      overlay roots (each compared with kb-core only, never with each other).

.PARAMETER Root
    Repository root. Default: git top-level of the current directory, else the current directory.
.PARAMETER ProjectYaml
    Path to project.yaml (alias -Config). Default: <Root>/project.yaml, or example/project.yaml in the template repo.
.PARAMETER SchemaPath
    Default: <Root>/project.schema.json.
.PARAMETER WriteToc
    Regenerate _meta/TOC.md of every KB root from its manifest.
.PARAMETER WriteManifest
    Regenerate _meta/file-manifest.json of every KB root from the files' frontmatter.
.PARAMETER WriteCoreHash
    Regenerate kb-core/_meta/core-version.json (template maintainers only). -CoreVersion sets its version.
.PARAMETER Strict
    Warnings fail the run too.

.EXAMPLE
    pwsh .claude/skills/kb-curator/scripts/Check-KnowledgeBase.ps1
.EXAMPLE
    powershell -File .claude/skills/kb-curator/scripts/Check-KnowledgeBase.ps1 -ProjectYaml example/project.yaml -WriteManifest -WriteToc
#>
[CmdletBinding()]
param(
    [string]$Root,
    [Alias('Config')][string]$ProjectYaml,
    [string]$SchemaPath,
    [switch]$WriteToc,
    [switch]$WriteManifest,
    [switch]$WriteCoreHash,
    [string]$CoreVersion,
    [switch]$Strict
)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '..\..\..\lib\project-config.ps1')

# ------------------------------------------------------------------ reporting
$script:Errors = New-Object System.Collections.ArrayList
$script:Warnings = New-Object System.Collections.ArrayList
function Add-Err([string]$check, [string]$where, [string]$msg) {
    $line = "ERROR [$check] ${where}: " + ($msg -replace '\s+', ' ')
    if (-not $script:Errors.Contains($line)) { [void]$script:Errors.Add($line) }
}
function Add-Warn([string]$check, [string]$where, [string]$msg) {
    $line = "WARN  [$check] ${where}: " + ($msg -replace '\s+', ' ')
    if (-not $script:Warnings.Contains($line)) { [void]$script:Warnings.Add($line) }
}

$Utf8NoBom = New-Object System.Text.UTF8Encoding($false)
function Read-Text([string]$path) { return [System.IO.File]::ReadAllText($path, [System.Text.Encoding]::UTF8) }
function Write-Text([string]$path, [string]$text) {
    $dir = Split-Path -Parent $path
    if (-not (Test-Path -LiteralPath $dir)) { New-Item -ItemType Directory -Path $dir -Force | Out-Null }
    [System.IO.File]::WriteAllText($path, $text.Replace("`r`n", "`n"), $Utf8NoBom)
}
function Get-RelPath([string]$base, [string]$full) {
    $b = [System.IO.Path]::GetFullPath($base).TrimEnd('\', '/')
    $f = [System.IO.Path]::GetFullPath($full)
    if ($f.StartsWith($b, [StringComparison]::OrdinalIgnoreCase)) { return $f.Substring($b.Length).TrimStart('\', '/').Replace('\', '/') }
    return $f.Replace('\', '/')
}

# ------------------------------------------------------------------ locate everything
if (-not $Root) {
    $top = $null
    try { $top = (& git rev-parse --show-toplevel 2>$null) } catch { }
    $Root = if ($top) { $top } else { (Get-Location).Path }
}
$Root = [System.IO.Path]::GetFullPath($Root)
$TemplateMode = Test-Path -LiteralPath (Join-Path $Root 'project.yaml.template')

if (-not $ProjectYaml) {
    $ProjectYaml = Join-Path $Root 'project.yaml'
    if (-not (Test-Path -LiteralPath $ProjectYaml) -and $TemplateMode) { $ProjectYaml = Join-Path $Root 'example/project.yaml' }
} elseif (-not [System.IO.Path]::IsPathRooted($ProjectYaml)) {
    $ProjectYaml = Join-Path $Root $ProjectYaml
}
if (-not $SchemaPath) { $SchemaPath = Join-Path $Root 'project.schema.json' }
elseif (-not [System.IO.Path]::IsPathRooted($SchemaPath)) { $SchemaPath = Join-Path $Root $SchemaPath }

Write-Host "Root:        $Root$(if ($TemplateMode) { '  (template repository)' })"
Write-Host "project.yaml: $ProjectYaml"

$cfg = $null
if (-not (Test-Path -LiteralPath $ProjectYaml)) {
    Add-Err 'config' $ProjectYaml 'project.yaml not found; copy project.yaml.template to the repo root and fill it in'
} else {
    try { $cfg = Get-ProjectConfig -Path $ProjectYaml } catch { Add-Err 'config' $ProjectYaml $_.Exception.Message }
}
$schema = $null
if (-not (Test-Path -LiteralPath $SchemaPath)) {
    Add-Err 'schema' $SchemaPath 'project.schema.json not found (copy it from the template next to project.yaml, or pass -SchemaPath)'
} else {
    try { $schema = ConvertTo-PcPlain ((Read-Text $SchemaPath) | ConvertFrom-Json) } catch { Add-Err 'schema' $SchemaPath "invalid JSON: $($_.Exception.Message)" }
}

function Get-Cfg([string]$key, $default = $null) {
    if ($null -eq $cfg) { return $default }
    try { return (Get-ConfigValue -Config $cfg -Key $key -Default $default) } catch { return $default }
}

function Resolve-RepoPath([string]$p) {
    if ([string]::IsNullOrWhiteSpace($p)) { return $null }
    if ([System.IO.Path]::IsPathRooted($p)) { return $p }
    return [System.IO.Path]::GetFullPath((Join-Path $Root $p))
}

$coreRel = [string](Get-Cfg 'kb.core_dir' 'docs/kb-core')
$CoreDir = Resolve-RepoPath $coreRel
if (-not (Test-Path -LiteralPath $CoreDir) -and $TemplateMode) { $CoreDir = Join-Path $Root 'kb-core' }
$projRel = [string](Get-Cfg 'kb.project_dir' 'docs/kb-project')
$ProjectDir = Resolve-RepoPath $projRel
if (-not (Test-Path -LiteralPath $ProjectDir) -and $TemplateMode) { $ProjectDir = Join-Path $Root 'example/kb-project' }

# KB roots: core + one or more overlays (template repo: example overlay AND the empty skeleton).
$KbRoots = New-Object System.Collections.ArrayList
if (Test-Path -LiteralPath $CoreDir) { [void]$KbRoots.Add([pscustomobject]@{ Name = 'kb-core'; Dir = $CoreDir; Kind = 'core' }) }
else { Add-Err 'layout' $CoreDir 'kb-core directory not found (kb.core_dir)' }
if (Test-Path -LiteralPath $ProjectDir) { [void]$KbRoots.Add([pscustomobject]@{ Name = (Get-RelPath $Root $ProjectDir); Dir = $ProjectDir; Kind = 'overlay' }) }
else { Add-Err 'layout' $ProjectDir 'kb-project directory not found (kb.project_dir)' }
$SkeletonDir = Join-Path $Root 'kb-project.template'
if ($TemplateMode -and (Test-Path -LiteralPath $SkeletonDir)) {
    [void]$KbRoots.Add([pscustomobject]@{ Name = 'kb-project.template'; Dir = $SkeletonDir; Kind = 'skeleton' })
}
foreach ($r in $KbRoots) { Write-Host ("KB root:     {0} ({1})" -f (Get-RelPath $Root $r.Dir), $r.Kind) }
Write-Host ''

# ================================================================== 1. schema validation
function Get-JsonType($v) {
    if ($null -eq $v) { return 'null' }
    if ($v -is [bool]) { return 'boolean' }
    if ($v -is [string]) { return 'string' }
    if ($v -is [int] -or $v -is [long] -or $v -is [int16] -or $v -is [byte] -or $v -is [uint32] -or $v -is [uint64]) { return 'integer' }
    if ($v -is [double] -or $v -is [decimal] -or $v -is [single]) {
        if ([math]::Floor([double]$v) -eq [double]$v) { return 'integer' }
        return 'number'
    }
    if ($v -is [System.Collections.IDictionary]) { return 'object' }
    if ($v -is [System.Array]) { return 'array' }
    return 'unknown'
}

function Test-JsonEqual($a, $b) {
    $ta = Get-JsonType $a; $tb = Get-JsonType $b
    if ($ta -eq 'null' -or $tb -eq 'null') { return ($ta -eq $tb) }
    if (@('integer', 'number') -contains $ta -and @('integer', 'number') -contains $tb) { return ([double]$a -eq [double]$b) }
    if ($ta -ne $tb) { return $false }
    if ($ta -eq 'string') { return [string]::Equals($a, $b, [StringComparison]::Ordinal) }
    if ($ta -eq 'boolean') { return ($a -eq $b) }
    return (($a | ConvertTo-Json -Depth 20 -Compress) -eq ($b | ConvertTo-Json -Depth 20 -Compress))
}

function Test-SchemaNode($value, $node, [string]$path, $errs) {
    if ($node -is [bool]) { if (-not $node) { [void]$errs.Add("${path}: not allowed") }; return }
    if ($null -eq $node) { return }
    if ($node.Contains('$ref')) {
        $ref = [string]$node['$ref']
        if ($ref -notlike '#/*') { [void]$errs.Add("${path}: unsupported `$ref $ref"); return }
        $target = $schema
        foreach ($seg in $ref.Substring(2).Split('/')) { $target = $target[$seg] }
        Test-SchemaNode $value $target $path $errs
    }
    if ($node.Contains('anyOf') -or $node.Contains('oneOf')) {
        $branches = if ($node.Contains('anyOf')) { $node['anyOf'] } else { $node['oneOf'] }
        $ok = 0; $msgs = @()
        foreach ($b in $branches) {
            $sub = New-Object System.Collections.ArrayList
            Test-SchemaNode $value $b $path $sub
            if ($sub.Count -eq 0) { $ok++ } else { $msgs += $sub }
        }
        if ($ok -eq 0 -or ($node.Contains('oneOf') -and $ok -gt 1)) { [void]$errs.Add("${path}: matches none of the allowed shapes ($(($msgs | Select-Object -Unique) -join '; '))") }
    }
    if ($node.Contains('const') -and -not (Test-JsonEqual $value $node['const'])) {
        [void]$errs.Add("${path}: must be $($node['const'] | ConvertTo-Json -Compress)")
    }
    if ($node.Contains('enum')) {
        $hit = $false
        foreach ($e in $node['enum']) { if (Test-JsonEqual $value $e) { $hit = $true; break } }
        if (-not $hit) {
            $allowed = ($node['enum'] | ForEach-Object { if ($null -eq $_) { 'null' } else { [string]$_ } }) -join ' | '
            [void]$errs.Add("${path}: '$value' is not one of: $allowed")
            return
        }
    }
    $t = Get-JsonType $value
    if ($node.Contains('type')) {
        $types = @($node['type'])
        $okType = ($types -contains $t) -or ($t -eq 'integer' -and $types -contains 'number')
        if (-not $okType) { [void]$errs.Add("${path}: expected $($types -join ' or '), got $t"); return }
    }
    if ($t -eq 'string') {
        if ($node.Contains('minLength') -and $value.Length -lt [int]$node['minLength']) { [void]$errs.Add("${path}: must not be empty") }
        if ($node.Contains('pattern') -and -not [regex]::IsMatch($value, [string]$node['pattern'])) { [void]$errs.Add("${path}: '$value' does not match $($node['pattern'])") }
    }
    if ($t -eq 'integer' -or $t -eq 'number') {
        if ($node.Contains('minimum') -and [double]$value -lt [double]$node['minimum']) { [void]$errs.Add("${path}: must be >= $($node['minimum'])") }
        if ($node.Contains('maximum') -and [double]$value -gt [double]$node['maximum']) { [void]$errs.Add("${path}: must be <= $($node['maximum'])") }
    }
    if ($t -eq 'object') {
        if ($node.Contains('required')) {
            foreach ($req in $node['required']) { if (-not $value.Contains($req)) { [void]$errs.Add("${path}: missing required key '$req'") } }
        }
        $props = if ($node.Contains('properties')) { $node['properties'] } else { @{} }
        $pprops = if ($node.Contains('patternProperties')) { $node['patternProperties'] } else { @{} }
        foreach ($k in @($value.Keys)) {
            $child = if ($path) { "$path.$k" } else { $k }
            $matched = $false
            if ($props.Contains($k)) { Test-SchemaNode $value[$k] $props[$k] $child $errs; $matched = $true }
            foreach ($pk in @($pprops.Keys)) { if ([regex]::IsMatch($k, $pk)) { Test-SchemaNode $value[$k] $pprops[$pk] $child $errs; $matched = $true } }
            if (-not $matched -and $node.Contains('additionalProperties')) {
                $ap = $node['additionalProperties']
                if ($ap -is [bool]) { if (-not $ap) { [void]$errs.Add("${child}: unknown key (not in project.schema.json; typo? local extensions use an 'x-' prefix)") } }
                else { Test-SchemaNode $value[$k] $ap $child $errs }
            }
        }
    }
    if ($t -eq 'array') {
        if ($node.Contains('minItems') -and $value.Count -lt [int]$node['minItems']) { [void]$errs.Add("${path}: needs at least $($node['minItems']) items") }
        if ($node.Contains('items')) { for ($i = 0; $i -lt $value.Count; $i++) { Test-SchemaNode $value[$i] $node['items'] "$path[$i]" $errs } }
        if ($node.Contains('uniqueItems') -and $node['uniqueItems']) {
            $seen = @{}
            foreach ($item in $value) { $key = ($item | ConvertTo-Json -Compress -Depth 10); if ($seen.Contains($key)) { [void]$errs.Add("${path}: duplicate item $key") }; $seen[$key] = 1 }
        }
    }
}

if ($cfg -and $schema) {
    $schemaErrs = New-Object System.Collections.ArrayList
    Test-SchemaNode $cfg $schema '' $schemaErrs
    foreach ($e in $schemaErrs) { Add-Err 'schema' 'project.yaml' $e }
    try { [void](Resolve-ConfigNode -Config $cfg -Node $cfg) } catch { Add-Err 'schema' 'project.yaml' $_.Exception.Message }
}

# ================================================================== 2. stack modules
if ($cfg -and $schema -and (Test-Path -LiteralPath $CoreDir)) {
    $stackProps = $schema['properties']['stack']['properties']
    foreach ($area in @($stackProps.Keys)) {
        $def = $stackProps[$area]
        if (-not $def.Contains('x-module-dir')) { continue }
        $raw = Get-Cfg "stack.$area"
        if ($null -eq $raw) { continue }
        $notAuthored = if ($def.Contains('x-not-authored')) { @($def['x-not-authored']) } else { @() }
        foreach ($v in @($raw)) {
            if ([string]::IsNullOrWhiteSpace([string]$v) -or $v -eq 'none') { continue }
            $file = Join-Path $CoreDir ("modules/{0}/{1}.md" -f $def['x-module-dir'], $v)
            $rel = Get-RelPath $Root $file
            if (Test-Path -LiteralPath $file) { continue }
            if ($notAuthored -contains $v) {
                Add-Err 'modules' "stack.$area" "'$v' is reserved but its module is not written yet; author $rel from _templates/module.md (or pick another value)"
            } else {
                Add-Err 'modules' "stack.$area" "'$v' activates $rel, which does not exist"
            }
        }
    }
    if ((Get-Cfg 'tools.roslyn_navigator' $false) -eq $true -and -not (Test-Path -LiteralPath (Join-Path $CoreDir '06_TOOLS/roslyn-navigator.md'))) {
        Add-Err 'modules' 'tools.roslyn_navigator' '06_TOOLS/roslyn-navigator.md is missing from kb-core'
    }
}

# ================================================================== 3. referenced docs exist
if ($cfg) {
    function Test-DocRef([string]$key, $p) {
        if ([string]::IsNullOrWhiteSpace([string]$p)) { return }
        $full = Resolve-RepoPath ([string]$p)
        if (-not (Test-Path -LiteralPath $full)) { Add-Err 'docs' $key "'$p' does not exist" }
    }
    $i = 0; foreach ($inv in (Get-ConfigList -Config $cfg -Key 'invariants')) { if ($inv -is [System.Collections.IDictionary]) { Test-DocRef "invariants[$i].doc ($($inv['id']))" $inv['doc'] }; $i++ }
    $i = 0; foreach ($r in (Get-ConfigList -Config $cfg -Key 'routines')) { if ($r -is [System.Collections.IDictionary]) { Test-DocRef "routines[$i].doc ($($r['id']))" $r['doc'] }; $i++ }
    Test-DocRef 'release.doc' (Get-Cfg 'release.doc')
    $i = 0
    foreach ($o in (Get-ConfigList -Config $cfg -Key 'overrides')) {
        if ($o -is [System.Collections.IDictionary]) {
            Test-DocRef "overrides[$i].doc" $o['doc']
            if ($o['core_file'] -and -not (Test-Path -LiteralPath (Join-Path $CoreDir ([string]$o['core_file'])))) {
                Add-Err 'docs' "overrides[$i].core_file" "'$($o['core_file'])' does not exist in kb-core"
            }
        }
        $i++
    }
    $tail = Get-Cfg 'kb.claude_tail'
    if ($tail -and -not (Test-Path -LiteralPath (Resolve-RepoPath $tail))) { Add-Warn 'docs' 'kb.claude_tail' "'$tail' does not exist (set it to \"\" when the project has no tail)" }
}

# ================================================================== markdown helpers
function Split-Markdown([string]$text) {
    # Returns prose (code replaced by blanks, line structure kept) and the code text, so checks can
    # treat fenced blocks and inline code spans differently from running text.
    $prose = New-Object System.Text.StringBuilder
    $code = New-Object System.Text.StringBuilder
    $inFence = $false; $fence = ''
    foreach ($line in ($text -split "`n")) {
        $m = [regex]::Match($line, '^\s{0,3}(`{3,}|~{3,})')
        if ($m.Success) {
            if (-not $inFence) { $inFence = $true; $fence = $m.Groups[1].Value.Substring(0, 3) }
            elseif ($m.Groups[1].Value.StartsWith($fence)) { $inFence = $false }
            [void]$prose.Append("`n"); [void]$code.Append($line + "`n"); continue
        }
        if ($inFence) { [void]$prose.Append("`n"); [void]$code.Append($line + "`n"); continue }
        $spans = [regex]::Matches($line, '(`+)(.+?)\1')
        foreach ($s in $spans) { [void]$code.Append($s.Groups[2].Value + "`n") }
        [void]$prose.Append([regex]::Replace($line, '(`+)(.+?)\1', ' ') + "`n")
    }
    return [pscustomobject]@{ Prose = $prose.ToString(); Code = $code.ToString() }
}

function Get-Frontmatter([string]$text) {
    $lines = $text -split "`n"
    if ($lines.Count -lt 2 -or $lines[0].TrimEnd() -ne '---') { return $null }
    $fm = [ordered]@{}
    $lastKey = $null
    for ($i = 1; $i -lt $lines.Count; $i++) {
        $l = $lines[$i].TrimEnd()
        if ($l -eq '---') { $fm['__end'] = $i; return $fm }
        $m = [regex]::Match($l, '^([A-Za-z_][\w-]*)\s*:\s*(.*)$')
        if ($m.Success) {
            $lastKey = $m.Groups[1].Value
            $v = $m.Groups[2].Value.Trim()
            if ($v.Length -ge 2 -and (($v[0] -eq '"' -and $v[-1] -eq '"') -or ($v[0] -eq "'" -and $v[-1] -eq "'"))) { $v = $v.Substring(1, $v.Length - 2) }
            $fm[$lastKey] = $v
        } elseif ($lastKey -and $l -match '^\s+-\s*(.+)$') {
            $fm[$lastKey] = ([string]$fm[$lastKey] + ' ' + $Matches[1]).Trim()
        }
    }
    return $null
}

function Get-H1([string]$text, [int]$startLine) {
    $lines = $text -split "`n"
    $inFence = $false
    for ($i = $startLine; $i -lt $lines.Count; $i++) {
        if ($lines[$i] -match '^\s{0,3}(```|~~~)') { $inFence = -not $inFence; continue }
        if (-not $inFence -and $lines[$i] -match '^#\s+(.+?)\s*#*\s*$') { return $Matches[1] }
    }
    return $null
}

function Get-H2s([string]$prose) {
    return @([regex]::Matches($prose, '(?m)^##\s+(.+?)\s*$') | ForEach-Object { $_.Groups[1].Value.Trim() })
}

# ================================================================== 4. placeholders
$IgnoredPlaceholders = @('key.path', 'key', 'placeholder', 'a.b', 'a.b.c', 'key.path.here')
$SchemaRoots = if ($schema) { @($schema['properties'].Keys) } else { @() }

function Get-SchemaNodeForKey([string]$key) {
    # Returns @{ Node; Required } or $null when undefined. Supports '*' segments and [..] array suffixes.
    if (-not $schema) { return $null }
    $node = $schema; $required = $true
    foreach ($segRaw in $key.Split('.')) {
        $seg = $segRaw -replace '\[[^\]]*\]$', ''
        $isIndexed = $segRaw -ne $seg
        while ($node.Contains('$ref')) { $t = $schema; foreach ($s in ([string]$node['$ref']).Substring(2).Split('/')) { $t = $t[$s] }; $node = $t }
        if ($node.Contains('anyOf')) { $obj = @($node['anyOf'] | Where-Object { $_ -is [System.Collections.IDictionary] -and $_.Contains('properties') }); if ($obj.Count -gt 0) { $node = $obj[0] } }
        if ($node.Contains('items') -and -not $node.Contains('properties')) { $node = $node['items']; $required = $false }
        if ($seg -match '^\d+$') { continue }
        $props = if ($node.Contains('properties')) { $node['properties'] } else { $null }
        if ($seg -eq '*') {
            if (-not $props) { return $null }
            return @{ Node = $node; Required = $false }
        }
        if ($props -and $props.Contains($seg)) {
            $req = $node.Contains('required') -and (@($node['required']) -contains $seg)
            $required = $required -and $req
            $node = $props[$seg]
        } elseif ($node.Contains('additionalProperties') -and $node['additionalProperties'] -is [System.Collections.IDictionary]) {
            $node = $node['additionalProperties']; $required = $false
        } else { return $null }
        if ($isIndexed -and $node.Contains('items')) { $node = $node['items']; $required = $false }
    }
    return @{ Node = $node; Required = $required }
}

$PlaceholderFiles = New-Object System.Collections.ArrayList
foreach ($r in $KbRoots) { Get-ChildItem -LiteralPath $r.Dir -Recurse -File -Filter *.md | ForEach-Object { [void]$PlaceholderFiles.Add($_.FullName) } }
$claudeMd = Join-Path $Root 'CLAUDE.md'
if (Test-Path -LiteralPath $claudeMd) { [void]$PlaceholderFiles.Add($claudeMd) }
$claudeDir = Join-Path $Root '.claude'
if (Test-Path -LiteralPath $claudeDir) {
    Get-ChildItem -LiteralPath $claudeDir -Recurse -File | Where-Object { $_.Extension -in '.md', '.json' -and $_.FullName -notmatch '[\\/]logs[\\/]' } |
        ForEach-Object { [void]$PlaceholderFiles.Add($_.FullName) }
}

$UsedKeys = @{}
$phRegex = '(?<!\$)\{\{([^{}]*)\}\}'
foreach ($f in $PlaceholderFiles) {
    $text = (Read-Text $f).Replace("`r`n", "`n")
    $rel = Get-RelPath $Root $f
    $parts = if ($f -like '*.md') { Split-Markdown $text } else { [pscustomobject]@{ Prose = $text; Code = '' } }
    foreach ($pass in @(@{ T = $parts.Prose; InCode = $false }, @{ T = $parts.Code; InCode = $true })) {
        foreach ($m in [regex]::Matches($pass.T, $phRegex)) {
            $key = $m.Groups[1].Value.Trim()
            if (-not $key -or $IgnoredPlaceholders -contains $key) { continue }
            $first = ($key -split '[.\[]')[0]
            # Inside code a token whose root is not a config section is a literal syntax example: skip it.
            if ($pass.InCode -and $SchemaRoots -notcontains $first) { continue }
            if ($key -notmatch '^[A-Za-z_][A-Za-z0-9_]*(\[[^\]]*\])?(\.([A-Za-z0-9_]+|\*)(\[[^\]]*\])?)*$') {
                Add-Err 'placeholders' $rel "'{{$key}}' is not a plain key path (no filters or logic inside placeholders)"; continue
            }
            if (-not $UsedKeys.Contains($key)) { $UsedKeys[$key] = New-Object System.Collections.ArrayList }
            if (-not $UsedKeys[$key].Contains($rel)) { [void]$UsedKeys[$key].Add($rel) }
        }
    }
}
if ($schema) {
    foreach ($key in ($UsedKeys.Keys | Sort-Object)) {
        $files = ($UsedKeys[$key] | Select-Object -First 3) -join ', '
        $more = if ($UsedKeys[$key].Count -gt 3) { " (+$($UsedKeys[$key].Count - 3) more)" } else { '' }
        $info = Get-SchemaNodeForKey $key
        if (-not $info) { Add-Err 'placeholders' $files$more "'{{$key}}' is not defined in project.schema.json"; continue }
        if ($cfg -and $info.Required -and $key -notmatch '[\*\[]') {
            $found = $false
            $v = Get-ConfigRaw -Config $cfg -Key $key -Found ([ref]$found)
            if (-not $found -or $null -eq $v -or ($v -is [string] -and $v.Trim() -eq '')) {
                Add-Err 'placeholders' 'project.yaml' "required key '$key' (used in $files$more) is not set"
            }
        }
    }
}

# ================================================================== 6. per-root document checks
$StandardOrder = @('Purpose', 'Core Concepts', 'How It Works|Detailed Implementation', 'Examples', 'Trade-offs and Decisions', 'Related Files')
$ModuleOrder = @('Purpose', 'Hard rules', 'Shapes', 'Gotchas', 'Glossary', 'Review checklist', 'Trade-offs and Decisions', 'Related Files')
$ModuleRequired = @('Hard rules', 'Shapes', 'Gotchas', 'Glossary', 'Review checklist')
$BannedKeys = @('version', 'last_updated', 'updated', 'date', 'created')
$ExemptUnique = @('README.md', '00_INDEX.md')

function Test-SectionOrder([string[]]$h2s, [string[]]$order, [string]$check, [string]$where) {
    $last = -1; $lastName = ''
    foreach ($h in $h2s) {
        for ($i = 0; $i -lt $order.Count; $i++) {
            if ([regex]::IsMatch($h, "^($($order[$i]))$", 'IgnoreCase')) {
                if ($i -lt $last) { Add-Warn $check $where "section '## $h' comes after '## $lastName'; expected order: $(($order | ForEach-Object { $_.Split('|')[0] }) -join ' > ')" }
                else { $last = $i; $lastName = $h }
                break
            }
        }
    }
}

function ConvertTo-JsonString([string]$s) {
    $sb = New-Object System.Text.StringBuilder
    [void]$sb.Append('"')
    foreach ($ch in $s.ToCharArray()) {
        switch ($ch) {
            '"' { [void]$sb.Append('\"') }
            '\' { [void]$sb.Append('\\') }
            "`n" { [void]$sb.Append('\n') }
            "`r" { [void]$sb.Append('\r') }
            "`t" { [void]$sb.Append('\t') }
            default { if ([int]$ch -lt 32) { [void]$sb.Append(('\u{0:x4}' -f [int]$ch)) } else { [void]$sb.Append($ch) } }
        }
    }
    [void]$sb.Append('"')
    return $sb.ToString()
}

function Get-GroupName([string]$relPath) {
    $dir = [System.IO.Path]::GetDirectoryName($relPath)
    if (-not $dir) { return 'Root' }
    $segs = $dir.Replace('\', '/').Split('/') | ForEach-Object {
        $m = [regex]::Match($_, '^(\d\d)_(.+)$')
        if ($m.Success) {
            $words = $m.Groups[2].Value.ToLowerInvariant().Split('_') | ForEach-Object { if ($_.Length) { $_.Substring(0, 1).ToUpperInvariant() + $_.Substring(1) } }
            "$($m.Groups[1].Value) $($words -join ' ')"
        } else { $_ }
    }
    return ($segs -join ' / ')
}

function Get-TocText($kbRoot, $entries) {
    $title = if ($kbRoot.Kind -eq 'core') { 'kb-core' } else { 'kb-project' }
    $sb = New-Object System.Text.StringBuilder
    [void]$sb.Append("# $title $([char]0x2014) Table of Contents`n`n")
    [void]$sb.Append("Generated from ``_meta/file-manifest.json``; do not edit by hand. Regenerate with`n")
    [void]$sb.Append("``pwsh .claude/skills/kb-curator/scripts/Check-KnowledgeBase.ps1 -WriteToc``. Task routing: [00_INDEX](../00_INDEX.md).`n")
    $group = $null
    foreach ($e in $entries) {
        if ($e['path'] -eq '00_INDEX.md') { continue }
        $g = Get-GroupName $e['path']
        if ($g -ne $group) { [void]$sb.Append("`n## $g`n`n"); $group = $g }
        $summary = if ($e['summary']) { " $([char]0x2014) $($e['summary'])" } else { '' }
        [void]$sb.Append("- [$($e['title'])](../$($e['path']))$summary`n")
    }
    return $sb.ToString()
}

function Resolve-LinkTarget([string]$fromDir, [string]$target) {
    $t = $target.Split('#')[0]
    if (-not $t) { return '' }
    $t = [uri]::UnescapeDataString($t)
    if ($t -match '\{\{') {
        if (-not $cfg) { return $null }
        try { $t = Resolve-ConfigPlaceholders -Config $cfg -Text $t } catch { return $null }
        # kb.* paths are repo-root relative
        return [System.IO.Path]::GetFullPath((Join-Path $Root $t))
    }
    if ([System.IO.Path]::IsPathRooted($t)) { return $t }
    return [System.IO.Path]::GetFullPath((Join-Path $fromDir $t))
}

# Basename index: core basenames are shared with every overlay (extension rule); overlays never see each other.
$CoreBasenames = @{}
$RootFiles = @{}
foreach ($r in $KbRoots) {
    $RootFiles[$r.Dir] = @(Get-ChildItem -LiteralPath $r.Dir -Recurse -File -Filter *.md | Where-Object { (Get-RelPath $r.Dir $_.FullName) -ne '_meta/TOC.md' })
    if ($r.Kind -eq 'core') { foreach ($f in $RootFiles[$r.Dir]) { $CoreBasenames[[System.IO.Path]::GetFileNameWithoutExtension($f.Name)] = $true } }
}
# Core may point at overlay files the skeleton defines (solution-structure, tech-stack, ...).
$OverlayBasenames = @{}
foreach ($r in $KbRoots) { if ($r.Kind -ne 'core') { foreach ($f in $RootFiles[$r.Dir]) { $OverlayBasenames[[System.IO.Path]::GetFileNameWithoutExtension($f.Name)] = $true } } }

$allowlistCache = @{}
function Test-Allowlisted($kbRoot, [string]$token) {
    if (-not $allowlistCache.Contains($kbRoot.Dir)) {
        $list = @()
        $al = Join-Path $kbRoot.Dir '_meta/reference-allowlist.txt'
        if (Test-Path -LiteralPath $al) { $list = @((Read-Text $al) -split "`n" | ForEach-Object { ($_ -replace '#.*$', '').Trim() } | Where-Object { $_ }) }
        $allowlistCache[$kbRoot.Dir] = $list
    }
    foreach ($pat in $allowlistCache[$kbRoot.Dir]) { if ($token -like $pat) { return $true } }
    return $false
}

foreach ($r in $KbRoots) {
    $files = $RootFiles[$r.Dir]
    $isSkeleton = $r.Kind -eq 'skeleton'
    $basenames = @{}
    foreach ($f in $files) { $basenames[[System.IO.Path]::GetFileNameWithoutExtension($f.Name)] = $true }
    $h1Seen = @{}
    $nameSeen = @{}
    $diskEntries = New-Object System.Collections.ArrayList

    foreach ($f in $files) {
        $rel = Get-RelPath $r.Dir $f.FullName
        $where = "$($r.Name)/$rel"
        $bytes = [System.IO.File]::ReadAllBytes($f.FullName)
        if ($bytes.Length -ge 3 -and $bytes[0] -eq 0xEF -and $bytes[1] -eq 0xBB -and $bytes[2] -eq 0xBF) { Add-Err 'encoding' $where 'starts with a UTF-8 byte-order mark' }
        $rawText = [System.Text.Encoding]::UTF8.GetString($bytes).TrimStart([char]0xFEFF)
        if ($rawText.Contains("`r`n")) { Add-Warn 'encoding' $where 'CRLF line endings (use LF)' }
        $text = $rawText.Replace("`r`n", "`n")
        $isIndex = $rel -eq '00_INDEX.md'
        $isTemplate = $rel -like '_templates/*'
        $isModule = $rel -like 'modules/*'
        $isMeta = $rel -like '_meta/*'

        # unique basenames (README.md exempt; overlay vs core = extension, allowed)
        $leaf = $f.Name
        if ($ExemptUnique -notcontains $leaf) {
            if ($nameSeen.Contains($leaf)) { Add-Err 'unique' $where "basename '$leaf' also used by $($nameSeen[$leaf]); basenames must be unique within a KB root" }
            else { $nameSeen[$leaf] = $rel }
        }

        # frontmatter
        $fm = Get-Frontmatter $text
        $title = $null; $summary = ''
        $bodyStart = 0
        if ($null -eq $fm) {
            if (-not $isIndex) { Add-Err 'frontmatter' $where 'missing YAML frontmatter (title, category, tags, summary)' }
        } else {
            $bodyStart = [int]$fm['__end'] + 1
            foreach ($k in @('title', 'category', 'tags', 'summary')) { if (-not $fm.Contains($k) -or [string]::IsNullOrWhiteSpace([string]$fm[$k])) { Add-Err 'frontmatter' $where "missing '$k'" } }
            foreach ($k in $BannedKeys) { if ($fm.Contains($k)) { Add-Err 'frontmatter' $where "banned key '$k' (history lives in git)" } }
            $title = [string]$fm['title']; $summary = [string]$fm['summary']
        }
        $h1 = Get-H1 $text $bodyStart
        if (-not $title) { $title = if ($h1) { $h1 } else { [System.IO.Path]::GetFileNameWithoutExtension($f.Name) } }
        [void]$diskEntries.Add([ordered]@{ path = $rel; title = $title; summary = $summary })

        if (-not $h1) { if (-not $isMeta) { Add-Warn 'structure' $where 'no # H1 heading' } }
        else {
            if ($h1Seen.Contains($h1) -and -not $isTemplate) { Add-Err 'structure' $where "H1 '$h1' duplicates $($h1Seen[$h1])" } else { $h1Seen[$h1] = $rel }
            if ($fm -and $title) {
                $a = $h1.ToLowerInvariant(); $b = $title.ToLowerInvariant()
                $n = [math]::Min($a.Length, $b.Length); $p = 0
                while ($p -lt $n -and $a[$p] -eq $b[$p]) { $p++ }
                if ($p -lt [math]::Min(8, $n) -and -not $a.Contains($b) -and -not $b.Contains($a)) { Add-Warn 'structure' $where "H1 '$h1' does not match frontmatter title '$title'" }
            }
        }

        $parts = Split-Markdown $text
        $h2s = Get-H2s $parts.Prose
        if ($h2s | Where-Object { $_ -match '^(change\s*log|changelog)$' }) { Add-Err 'structure' $where "'## Change Log' is not allowed (git log is the history)" }
        if (-not $isTemplate -and -not $isIndex -and -not $isMeta) {
            if ($isModule) {
                foreach ($req in $ModuleRequired) { if (-not ($h2s | Where-Object { $_ -ieq $req })) { Add-Err 'structure' $where "module is missing '## $req'" } }
                Test-SectionOrder $h2s $ModuleOrder 'structure' $where
            } else {
                Test-SectionOrder $h2s $StandardOrder 'structure' $where
            }
        }

        # length budget
        $lineCount = ($text.TrimEnd("`n") -split "`n").Count
        if ($lineCount -gt 800) { Add-Err 'length' $where "$lineCount lines (hard limit 800; split the file)" }
        elseif ($lineCount -gt 500) { Add-Warn 'length' $where "$lineCount lines (budget 40-500)" }
        if ($isIndex) {
            $size = $Utf8NoBom.GetByteCount($text)
            if ($size -gt 4096) { Add-Err 'budget' $where "$size bytes; 00_INDEX.md is capped at 4 KB (a ratchet: shrink it, never raise the cap)" }
        }

        # fill-in markers: fine in the skeleton and in _templates, warn elsewhere
        if (-not $isSkeleton -and -not $isTemplate) {
            $mk = [regex]::Matches($parts.Prose, '<!--\s*FILL:|\bTODO\b')
            if ($mk.Count -gt 0) { Add-Warn 'markers' $where "$($mk.Count) unfilled TODO / <!-- FILL: --> marker(s)" }
        }

        # [[wikilinks]] in prose only
        foreach ($m in [regex]::Matches($parts.Prose, '\[\[([^\]\|#]+)(#[^\]\|]*)?(\|[^\]]*)?\]\]')) {
            $slug = $m.Groups[1].Value.Trim()
            if ($slug -match '\{\{|[<>]' -or $isTemplate) { continue }
            if ($slug.Contains('/')) { Add-Warn 'links' $where "[[${slug}]] uses a path; link by basename only"; $slug = $slug.Split('/')[-1] }
            $known = $basenames.Contains($slug) -or $CoreBasenames.Contains($slug) -or ($r.Kind -eq 'core' -and $OverlayBasenames.Contains($slug))
            if (-not $known) { Add-Warn 'links' $where "[[${slug}]] does not resolve (dangling links mark something worth writing; fix if it is a typo)" }
        }

        # relative Markdown links in prose
        foreach ($m in [regex]::Matches($parts.Prose, '(?<!!)\[[^\]]*\]\(([^)\s]+)(\s+"[^"]*")?\)')) {
            $target = $m.Groups[1].Value
            if ($target -match '^(https?:|mailto:|#|<)') { continue }
            $resolved = Resolve-LinkTarget $f.DirectoryName $target
            if ($null -eq $resolved) { Add-Warn 'links' $where "link '$target' has a placeholder that does not resolve"; continue }
            if ($resolved -eq '') { continue }
            if (-not (Test-Path -LiteralPath $resolved)) {
                if ($isIndex) { Add-Err 'links' $where "route '$target' does not resolve" }
                elseif (-not $isTemplate) { Add-Warn 'links' $where "link '$target' does not resolve" }
            }
        }

        # reference checks: backticked repo paths in a real overlay (not core, not the skeleton)
        if ($r.Kind -eq 'overlay') {
            foreach ($m in [regex]::Matches($text, '`((?:src|deploy|scripts|docs|tools|\.github|\.claude)/[^`\s]*)`')) {
                $p = $m.Groups[1].Value
                if ($p -match '[{}<>*]' -or $p -match '^[^/]+/$' -or (Test-Allowlisted $r $p)) { continue }
                if (-not (Test-Path -LiteralPath (Join-Path $Root $p))) { Add-Warn 'references' $where "'$p' does not exist in the repository (fix it, or list it in _meta/reference-allowlist.txt)" }
            }
        }
    }

    # ---- manifest
    $manifestPath = Join-Path $r.Dir '_meta/file-manifest.json'
    $sortedList = New-Object 'System.Collections.Generic.List[object]'
    $entryByPath = @{}
    $rest = New-Object 'System.Collections.Generic.List[string]'
    foreach ($e in $diskEntries) { $entryByPath[$e['path']] = $e; if ($e['path'] -ne '00_INDEX.md') { $rest.Add($e['path']) } }
    $rest.Sort([System.StringComparer]::Ordinal)
    if ($entryByPath.Contains('00_INDEX.md')) { $sortedList.Add($entryByPath['00_INDEX.md']) }
    foreach ($p in $rest) { $sortedList.Add($entryByPath[$p]) }

    if ($WriteManifest) {
        $sb = New-Object System.Text.StringBuilder
        [void]$sb.Append("{`n  `"files`": [`n")
        for ($k = 0; $k -lt $sortedList.Count; $k++) {
            $e = $sortedList[$k]
            $comma = if ($k -lt $sortedList.Count - 1) { ',' } else { '' }
            [void]$sb.Append("    {`n      `"path`": $(ConvertTo-JsonString $e['path']),`n      `"title`": $(ConvertTo-JsonString $e['title']),`n      `"summary`": $(ConvertTo-JsonString $e['summary'])`n    }$comma`n")
        }
        [void]$sb.Append("  ]`n}`n")
        Write-Text $manifestPath $sb.ToString()
        Write-Host "Wrote $(Get-RelPath $Root $manifestPath) ($($sortedList.Count) files)"
    }

    $manifest = $null
    if (Test-Path -LiteralPath $manifestPath) {
        try { $manifest = ConvertTo-PcPlain ((Read-Text $manifestPath) | ConvertFrom-Json) } catch { Add-Err 'manifest' "$($r.Name)/_meta/file-manifest.json" "invalid JSON: $($_.Exception.Message)" }
    } else {
        Add-Err 'manifest' "$($r.Name)/_meta/file-manifest.json" 'missing (run with -WriteManifest)'
    }
    $manifestEntries = @()
    if ($manifest -and $manifest.Contains('files')) { $manifestEntries = @($manifest['files']) }
    if ($manifest) {
        $byPath = @{}
        foreach ($e in $manifestEntries) { $byPath[[string]$e['path']] = $e }
        foreach ($e in $diskEntries) {
            $p = $e['path']
            if (-not $byPath.Contains($p)) { Add-Err 'manifest' "$($r.Name)/$p" 'not registered in _meta/file-manifest.json (run with -WriteManifest)'; continue }
            $me = $byPath[$p]
            if ($p -like '_templates/*') { continue }
            if ([string]$me['title'] -ne [string]$e['title']) { Add-Err 'manifest' "$($r.Name)/$p" "manifest title '$($me['title'])' differs from the file's '$($e['title'])'" }
            if ([string]$me['summary'] -ne [string]$e['summary']) { Add-Err 'manifest' "$($r.Name)/$p" 'manifest summary differs from the frontmatter summary (word for word)' }
        }
        $diskPaths = @($diskEntries | ForEach-Object { $_['path'] })
        foreach ($p in $byPath.Keys) { if ($diskPaths -notcontains $p) { Add-Err 'manifest' "$($r.Name)/$p" 'listed in the manifest but the file does not exist' } }
    }

    # ---- TOC
    $tocPath = Join-Path $r.Dir '_meta/TOC.md'
    $tocSource = if ($manifestEntries.Count -gt 0) { $manifestEntries } else { $sortedList }
    $expectedToc = Get-TocText $r $tocSource
    if ($WriteToc) {
        Write-Text $tocPath $expectedToc
        Write-Host "Wrote $(Get-RelPath $Root $tocPath)"
    } elseif (-not (Test-Path -LiteralPath $tocPath)) {
        Add-Err 'toc' "$($r.Name)/_meta/TOC.md" 'missing (run with -WriteToc)'
    } elseif ((Read-Text $tocPath).Replace("`r`n", "`n") -ne $expectedToc) {
        Add-Err 'toc' "$($r.Name)/_meta/TOC.md" 'differs from what the manifest renders (never edit it by hand; run with -WriteToc)'
    }

    # ---- 00_INDEX routes point to registered files
    $indexPath = Join-Path $r.Dir '00_INDEX.md'
    if (-not (Test-Path -LiteralPath $indexPath)) { Add-Err 'index' $r.Name '00_INDEX.md is missing' }
    elseif ($manifestEntries.Count -gt 0) {
        $registered = @{}
        foreach ($e in $manifestEntries) { $registered[[System.IO.Path]::GetFullPath((Join-Path $r.Dir ([string]$e['path'])))] = $true }
        $parts = Split-Markdown ((Read-Text $indexPath).Replace("`r`n", "`n"))
        foreach ($m in [regex]::Matches($parts.Prose, '(?<!!)\[[^\]]*\]\(([^)\s]+)\)')) {
            $target = $m.Groups[1].Value
            if ($target -match '^(https?:|mailto:|#)') { continue }
            $resolved = Resolve-LinkTarget $r.Dir $target
            if (-not $resolved) { continue }
            if ($resolved.StartsWith([System.IO.Path]::GetFullPath($r.Dir), [StringComparison]::OrdinalIgnoreCase) -and $resolved -like '*.md' -and $resolved -notmatch '[\\/]_meta[\\/]' -and (Test-Path -LiteralPath $resolved) -and -not $registered.Contains($resolved)) {
                Add-Err 'index' "$($r.Name)/00_INDEX.md" "route '$target' points to a file that is not in the manifest"
            }
        }
    }
}

# CLAUDE.md byte budget and links
if (Test-Path -LiteralPath $claudeMd) {
    $ct = (Read-Text $claudeMd).Replace("`r`n", "`n")
    $size = $Utf8NoBom.GetByteCount($ct)
    if ($size -gt 11264) { Add-Err 'budget' 'CLAUDE.md' "$size bytes; capped at 11 KB (a ratchet: shrink it, never raise the cap)" }
}
$harnessMd = @()
if (Test-Path -LiteralPath $claudeMd) { $harnessMd += $claudeMd }
if (Test-Path -LiteralPath $claudeDir) { $harnessMd += @(Get-ChildItem -LiteralPath $claudeDir -Recurse -File -Filter *.md | Where-Object { $_.FullName -notmatch '[\\/]logs[\\/]' } | ForEach-Object { $_.FullName }) }
foreach ($f in $harnessMd) {
    $parts = Split-Markdown ((Read-Text $f).Replace("`r`n", "`n"))
    foreach ($m in [regex]::Matches($parts.Prose, '(?<!!)\[[^\]]*\]\(([^)\s]+)\)')) {
        $target = $m.Groups[1].Value
        if ($target -match '^(https?:|mailto:|#)') { continue }
        $resolved = Resolve-LinkTarget (Split-Path -Parent $f) $target
        if ($resolved -and -not (Test-Path -LiteralPath $resolved)) {
            # template repo: kb.core_dir of the example may point elsewhere; retry against the real core dir
            $alt = $null
            if ($cfg -and $target -match '^\{\{\s*kb\.core_dir\s*\}\}/(.+)$') { $alt = Join-Path $CoreDir $Matches[1] }
            if (-not ($alt -and (Test-Path -LiteralPath $alt))) { Add-Err 'links' (Get-RelPath $Root $f) "link '$target' does not resolve" }
        }
    }
}

# ================================================================== 5. core hash (after the manifest/TOC writers, so -Write* runs hash the final files)
function Get-CoreHashes([string]$dir) {
    $sha = [System.Security.Cryptography.SHA256]::Create()
    $map = [ordered]@{}
    $sorted = New-Object 'System.Collections.Generic.List[string]'
    Get-ChildItem -LiteralPath $dir -Recurse -File | ForEach-Object { Get-RelPath $dir $_.FullName } |
        Where-Object { $_ -ne '_meta/core-version.json' } | ForEach-Object { $sorted.Add($_) }
    $sorted.Sort([System.StringComparer]::Ordinal)
    foreach ($r in $sorted) {
        $bytes = [System.IO.File]::ReadAllBytes((Join-Path $dir $r))
        $text = [System.Text.Encoding]::UTF8.GetString($bytes).Replace("`r`n", "`n")
        $h = $sha.ComputeHash($Utf8NoBom.GetBytes($text))
        $map[$r] = -join ($h | ForEach-Object { $_.ToString('x2') })
    }
    $joined = -join ($map.Keys | ForEach-Object { "$_`t$($map[$_])`n" })
    $total = -join ($sha.ComputeHash($Utf8NoBom.GetBytes($joined)) | ForEach-Object { $_.ToString('x2') })
    return @{ Files = $map; Hash = $total }
}

if (Test-Path -LiteralPath $CoreDir) {
    $versionFile = Join-Path $CoreDir '_meta/core-version.json'
    $current = Get-CoreHashes $CoreDir
    $recorded = $null
    if (Test-Path -LiteralPath $versionFile) {
        try { $recorded = ConvertTo-PcPlain ((Read-Text $versionFile) | ConvertFrom-Json) } catch { Add-Err 'core-hash' '_meta/core-version.json' "invalid JSON: $($_.Exception.Message)" }
    }
    if ($WriteCoreHash) {
        $ver = if ($CoreVersion) { $CoreVersion } elseif ($recorded -and $recorded['version']) { [string]$recorded['version'] } else { '0.1.0' }
        $sb = New-Object System.Text.StringBuilder
        [void]$sb.Append("{`n  `"version`": `"$ver`",`n  `"algorithm`": `"sha256 over LF-normalised files; hash = sha256 of 'path<TAB>filehash<LF>' lines in ordinal path order`",`n  `"hash`": `"$($current.Hash)`",`n  `"files`": {`n")
        $keys = @($current.Files.Keys)
        for ($k = 0; $k -lt $keys.Count; $k++) {
            $comma = if ($k -lt $keys.Count - 1) { ',' } else { '' }
            [void]$sb.Append("    `"$($keys[$k])`": `"$($current.Files[$keys[$k]])`"$comma`n")
        }
        [void]$sb.Append("  }`n}`n")
        Write-Text $versionFile $sb.ToString()
        Write-Host "Wrote $(Get-RelPath $Root $versionFile) (version $ver, $($keys.Count) files)"
    } elseif (-not $recorded) {
        Add-Warn 'core-hash' (Get-RelPath $Root $versionFile) 'missing; core drift cannot be detected (template maintainers: run with -WriteCoreHash)'
    } elseif ($recorded['hash'] -ne $current.Hash) {
        $changed = @(); $added = @(); $removed = @()
        $rec = if ($recorded['files'] -is [System.Collections.IDictionary]) { $recorded['files'] } else { @{} }
        foreach ($k in $current.Files.Keys) { if (-not $rec.Contains($k)) { $added += $k } elseif ($rec[$k] -ne $current.Files[$k]) { $changed += $k } }
        foreach ($k in $rec.Keys) { if (-not $current.Files.Contains($k)) { $removed += $k } }
        $detail = @()
        if ($changed) { $detail += "changed: $(($changed | Select-Object -First 8) -join ', ')" }
        if ($added) { $detail += "added: $(($added | Select-Object -First 8) -join ', ')" }
        if ($removed) { $detail += "removed: $(($removed | Select-Object -First 8) -join ', ')" }
        $hint = if ($TemplateMode) { 'run -WriteCoreHash before releasing the template' } else { 'kb-core is read-only in a project: move the change to the overlay (same basename extends the core file, or record it under overrides:) and re-sync kb-core from the template' }
        Add-Warn 'core-hash' 'kb-core' "differs from core-version $($recorded['version']) ($($detail -join '; ')); $hint"
    }
}

# ================================================================== 7. harness parity
$settingsPath = Join-Path $claudeDir 'settings.json'
if ($cfg) {
    $settings = $null
    if (Test-Path -LiteralPath $settingsPath) {
        try { $settings = ConvertTo-PcPlain ((Read-Text $settingsPath) | ConvertFrom-Json) } catch { Add-Err 'harness' '.claude/settings.json' "invalid JSON: $($_.Exception.Message)" }
    } else { Add-Warn 'harness' '.claude/settings.json' 'missing; hooks are not wired' }
    if ($settings) {
        $allowed = (Get-Cfg 'attribution.ai_attribution_allowed' $true) -eq $true
        $attr = if ($settings.Contains('attribution') -and $settings['attribution'] -is [System.Collections.IDictionary]) { $settings['attribution'] } else { $null }
        $commitBlank = ($attr -and $attr.Contains('commit') -and [string]$attr['commit'] -eq '') -or ($settings.Contains('includeCoAuthoredBy') -and $settings['includeCoAuthoredBy'] -eq $false)
        $prBlank = $attr -and $attr.Contains('pr') -and [string]$attr['pr'] -eq ''
        if (-not $allowed -and -not ($commitBlank -and $prBlank)) {
            # The template ships a generic settings.json; the example's policy is illustrative only.
            $report = if ($TemplateMode) { 'Add-Warn' } else { 'Add-Err' }
            & $report 'attribution' '.claude/settings.json' 'attribution.ai_attribution_allowed is false, but the harness still adds attribution. Add: "attribution": { "commit": "", "pr": "", "sessionUrl": false }'
        }
        if ($allowed -and ($commitBlank -or $prBlank)) {
            Add-Warn 'attribution' '.claude/settings.json' 'attribution is blanked although attribution.ai_attribution_allowed is true; align the two'
        }
        # enabled hooks exist and are wired
        $hookFlags = Get-Cfg 'harness.hooks' @{}
        $platform = [string](Get-Cfg 'harness.hooks_platform' 'both')
        $settingsText = Read-Text $settingsPath
        if ($hookFlags -is [System.Collections.IDictionary]) {
            foreach ($flag in $hookFlags.Keys) {
                if ($hookFlags[$flag] -ne $true) { continue }
                $name = $flag.Replace('_', '-')
                $exts = switch ($platform) { 'windows' { @('ps1') } 'linux' { @('sh') } default { @('ps1', 'sh') } }
                foreach ($x in $exts) {
                    if (-not (Test-Path -LiteralPath (Join-Path $claudeDir "hooks/$name.$x"))) { Add-Err 'harness' "harness.hooks.$flag" ".claude/hooks/$name.$x is missing" }
                }
                if ($settingsText -notmatch [regex]::Escape($name)) { Add-Err 'harness' "harness.hooks.$flag" "enabled, but .claude/settings.json does not wire '$name'" }
            }
        }
    }
}

# ================================================================== summary
Write-Host ''
foreach ($e in $script:Errors) { Write-Host $e -ForegroundColor Red }
foreach ($w in $script:Warnings) { Write-Host $w -ForegroundColor Yellow }
Write-Host ''
Write-Host ("{0} error(s), {1} warning(s). Checked {2} KB root(s), {3} placeholder key(s)." -f $script:Errors.Count, $script:Warnings.Count, $KbRoots.Count, $UsedKeys.Count)
if ($script:Errors.Count -gt 0 -or ($Strict -and $script:Warnings.Count -gt 0)) { exit 1 }
exit 0
