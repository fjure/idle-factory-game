<#
.SYNOPSIS
Lists the review lenses a change needs, derived from the paths it changes.

.DESCRIPTION
Process slimming (owner decision 2026-12-11): specialist reviews are triggered by
what a change touches, not by a role list the parent re-derives for every Issue.
Every non-trivial story always gets Test/QA and one combined Architecture +
Product review. This script adds the specialist lenses whose paths changed.

The mapping is deliberately coarse. The parent may add a lens with a recorded
reason (for example Performance for a hot path the paths do not reveal), and
may skip one only with a recorded reason. Play-Tester is not per change: it runs
once per feature or milestone, and the script only reminds when gameplay paths
changed.

.PARAMETER Base
Commit or ref to diff against. Default: the merge base of HEAD and origin/main.

.PARAMETER Head
Commit or ref to review. Default: HEAD (plus uncommitted changes when Head is HEAD).

.PARAMETER Json
Emit JSON instead of a table.

.EXAMPLE
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/review-lenses.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/review-lenses.ps1 -Base origin/main -Head <sha>
#>
[CmdletBinding()]
param(
    [string] $Base,
    [string] $Head = 'HEAD',
    [switch] $Json
)

$ErrorActionPreference = 'Stop'
$repositoryRoot = Split-Path -Parent $PSScriptRoot

if (-not $Base) {
    $Base = (& git -C $repositoryRoot merge-base $Head origin/main).Trim()
    if ($LASTEXITCODE -ne 0 -or -not $Base) { throw "Cannot find the merge base of $Head and origin/main; pass -Base." }
}

$paths = @(& git -C $repositoryRoot diff --name-only "$Base" "$Head")
if ($Head -eq 'HEAD') {
    $paths += @(& git -C $repositoryRoot diff --name-only HEAD)
    $paths += @(& git -C $repositoryRoot ls-files --others --exclude-standard)
}
$paths = @($paths | Where-Object { $_ } | ForEach-Object { $_.Replace('\', '/') } | Sort-Object -Unique)

# Lens -> regex over repository-relative paths. Order is the report order.
$rules = [ordered]@{
    'Game Systems/Economy' = '^Assets/IdleFactory/(Core/(Domain|Simulation|Numerics|Run|Application)|Content)/|^docs/content/|\.balance\.|/Balance/'
    'UI/UX Reviewer'       = '^Assets/IdleFactory/Unity/(UI|Presentation|Input)/|\.(uxml|uss)$|^Assets/IdleFactory/Scenes/'
    'World Designer'       = '^docs/world/|/World[^/]*\.(cs|asset)$|Layouts?\.(cs|asset)$'
    'Art Director'         = '^Assets/IdleFactory/Art/|^art-source/|^docs/art/'
    'Technical Artist'     = '^Assets/IdleFactory/(Art|Rendering)/|^tools/art-pipeline/|\.(prefab|anim|controller|mat|shader|shadergraph|spriteatlasv2)$'
    'Performance'          = '^Assets/IdleFactory/(Core/Simulation|Rendering)/|\.(shader|shadergraph)$'
    'Security/Privacy'     = '^Assets/IdleFactory/Unity/Persistence/|/Persistence/'
    'Sound Designer'       = '\.(wav|ogg|mp3)$|/Audio/'
    'DevOps/Operations'    = '^(scripts|\.github|\.githooks|Packages|ProjectSettings)/|^maqa-config\.yml$'
}

$report = New-Object System.Collections.Generic.List[object]
$report.Add([pscustomobject]@{ Lens = 'Test/QA'; Required = 'always'; Paths = $paths.Count; Example = '' })
$report.Add([pscustomobject]@{ Lens = 'Architecture + Product (one combined review)'; Required = 'always'; Paths = $paths.Count; Example = '' })
foreach ($lens in $rules.Keys) {
    $hits = @($paths | Where-Object { $_ -match $rules[$lens] })
    if ($hits.Count -gt 0) {
        $report.Add([pscustomobject]@{ Lens = $lens; Required = 'paths'; Paths = $hits.Count; Example = $hits[0] })
    }
}

$gameplay = @($paths | Where-Object { $_ -match $rules['Game Systems/Economy'] }).Count -gt 0
$docsOnly = @($paths | Where-Object { $_ -notmatch '^(docs|wiki|specs)/|\.md$' }).Count -eq 0

if ($Json) {
    [pscustomobject]@{
        base = $Base; head = $Head; changedPaths = $paths.Count; docsOnly = $docsOnly
        playTesterAtFeatureEnd = $gameplay; lenses = $report
    } | ConvertTo-Json -Depth 4
    return
}

Write-Output ("Review lenses for {0}..{1} ({2} changed paths)" -f $Base.Substring(0, [Math]::Min(7, $Base.Length)), $Head, $paths.Count)
$report | Format-Table -AutoSize | Out-String -Width 200 | Write-Output
if ($docsOnly) {
    Write-Output 'Docs-only change: Test/QA reduces to a link and consistency check; no Unity run is needed.'
}
if ($gameplay) {
    Write-Output 'Gameplay paths changed: schedule the Play-Tester for the feature-end (or milestone) run, not for this change.'
}
