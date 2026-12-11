<#
.SYNOPSIS
Runs the engine-free IdleFactory.Core Edit Mode tests with `dotnet test`, without Unity.

.DESCRIPTION
IdleFactory.Core has `noEngineReferences: true`, so its logic and every Edit Mode
test that uses only Core, NUnit and the base library can run on plain .NET in
seconds. This run needs no `unity` lease and may run in parallel with anything.
It is the preferred while-working check for Core changes; the full Unity suites
through scripts/test-unity.ps1 remain the per-story gate (AGENTS.md, "Tests").

File selection is automatic, so new tests need no registration:
  1. Every .cs file under Assets/IdleFactory/Core is compiled.
  2. Every .cs file under Assets/IdleFactory/Tests/EditMode that does not mention
     UnityEngine, UnityEditor, UnityTest, LogAssert, IdleFactory.Unity or
     IdleFactory.Editor is a candidate.
  3. The project is built; a candidate test file with a compile error (usually
     because it needs a Unity-only fixture) is dropped, and the build repeats.
     A compile error inside Core itself fails the run.

The selected list is written to tools/core-tests/obj/CoreTests.files.props
(generated, not committed). Results go to test-results/core/.

.PARAMETER Filter
Optional `dotnet test --filter` expression, for example "FullyQualifiedName~Contract".

.PARAMETER List
Print the included and dropped test files and exit without running tests.

.EXAMPLE
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/test-core.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/test-core.ps1 -Filter "FullyQualifiedName~ContractRewards"
#>
[CmdletBinding()]
param(
    [string] $Filter,
    [switch] $List
)

$ErrorActionPreference = 'Stop'
$env:DOTNET_CLI_UI_LANGUAGE = 'en'
$env:DOTNET_NOLOGO = '1'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'

$repositoryRoot = Split-Path -Parent $PSScriptRoot
$projectDir = Join-Path $repositoryRoot 'tools/core-tests'
$project = Join-Path $projectDir 'CoreTests.csproj'
$propsPath = Join-Path $projectDir 'obj/CoreTests.files.props'
$testsRoot = Join-Path $repositoryRoot 'Assets/IdleFactory/Tests/EditMode'

if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    Write-Output 'BLOCKED: the dotnet SDK is not installed.'
    exit 3
}

$unityMarker = 'UnityEngine|UnityEditor|UnityTest|LogAssert|IdleFactory\.(Unity|Editor)\b'
$all = @(Get-ChildItem -LiteralPath $testsRoot -Recurse -Filter '*.cs' -File)
$candidates = @{}
foreach ($file in $all) {
    if (-not (Select-String -LiteralPath $file.FullName -Pattern $unityMarker -Quiet)) {
        $candidates[$file.FullName] = $true
    }
}
$dropped = New-Object System.Collections.Generic.List[string]

function Write-Props {
    $lines = @('<Project>', '  <ItemGroup>')
    foreach ($path in ($candidates.Keys | Sort-Object)) {
        $lines += ('    <Compile Include="{0}" />' -f [Security.SecurityElement]::Escape($path))
    }
    $lines += @('  </ItemGroup>', '</Project>')
    New-Item -ItemType Directory -Force -Path (Split-Path $propsPath) | Out-Null
    [IO.File]::WriteAllLines($propsPath, $lines, (New-Object System.Text.UTF8Encoding($false)))
}

$built = $false
for ($attempt = 1; $attempt -le 15; $attempt++) {
    Write-Props
    $output = & dotnet build $project -c Debug -nologo -clp:NoSummary 2>&1 | ForEach-Object { "$_" }
    if ($LASTEXITCODE -eq 0) { $built = $true; break }

    $errorFiles = @($output | ForEach-Object {
            if ($_ -match '^(?<file>[^(]+\.cs)\(\d+,\d+\): error ') { [IO.Path]::GetFullPath($Matches.file.Trim()) }
        } | Sort-Object -Unique)
    if ($errorFiles.Count -eq 0) {
        $output | Select-Object -Last 30 | Write-Output
        Write-Output 'FAIL: the build failed without a file-level compile error.'
        exit 1
    }
    $coreErrors = @($errorFiles | Where-Object { -not $candidates.ContainsKey($_) })
    if ($coreErrors.Count -gt 0) {
        $output | Where-Object { $_ -match ': error ' } | Select-Object -First 20 | Write-Output
        Write-Output 'FAIL: compile errors outside the candidate test files (Core itself, or a test-only type Core cannot see).'
        exit 1
    }
    foreach ($file in $errorFiles) {
        $candidates.Remove($file)
        $dropped.Add($file)
    }
}
if (-not $built) {
    Write-Output 'FAIL: the build did not converge after 15 rounds of dropping test files.'
    exit 1
}

$relative = { param($p) $p.Substring($repositoryRoot.Length + 1).Replace('\', '/') }
Write-Output ("Core tests: {0} test files included, {1} dropped (need a Unity-only fixture), {2} Unity-only by marker." -f
    $candidates.Count, $dropped.Count, ($all.Count - $candidates.Count - $dropped.Count))
if ($List) {
    Write-Output 'Included:'; $candidates.Keys | Sort-Object | ForEach-Object { '  ' + (& $relative $_) }
    Write-Output 'Dropped after compile errors:'; $dropped | Sort-Object | ForEach-Object { '  ' + (& $relative $_) }
    exit 0
}

$resultsDir = Join-Path $repositoryRoot 'test-results/core'
New-Item -ItemType Directory -Force -Path $resultsDir | Out-Null
$testArgs = @('test', $project, '--no-build', '-nologo', '--logger', 'trx;LogFileName=core.trx', '--results-directory', $resultsDir)
if ($Filter) { $testArgs += @('--filter', $Filter) }
& dotnet @testArgs 2>&1 | ForEach-Object { "$_" } | Where-Object { $_ -match '^(Passed!|Failed!|  Failed |Total tests|     Passed|     Failed|  Error Message|   )' -or $_ -match 'error' } | Write-Output
$code = $LASTEXITCODE
Write-Output $(if ($code -eq 0) { 'Core tests: PASS.' } else { 'Core tests: FAIL.' })
exit $code
