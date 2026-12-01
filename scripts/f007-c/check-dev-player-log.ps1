<#
.SYNOPSIS
S5 (C-spike safeguard, F007 T626): runs the Windows development player of the checkpoint-2 build through the showcase self-test and checks its log for shader and resource errors.

.DESCRIPTION
The dev-only Universal pipeline asset (F007C_UniversalURP.asset) is in no quality level and in no Graphics setting, so the URP shader prefiltering of a player build sees only the shipped asset
(C-spike finding F5): a dev player could silently lose a shader variant or a resource that look C needs. This script proves it does not, on the Windows player at least:

  1. starts the player (built with PlatformBuildCommands.BuildWindows64DevelopmentDevTools) as
     `<exe> -batchmode -f007-showcase-selftest -logFile <log>`: no window, no input. The built-in self-test (IdleFactory.DevTools.ShowcaseSelfTest) loads the showcase scene, visits A, C (clay,
     the six states, reduced motion), B and A, renders the showcase camera into textures, checks that C drew its mesh under the dev pipeline and that leaving C restored the shipped renderer,
     and quits with exit code 0 or 1;
  2. waits for the exit (timeout), reads the player log and fails on any line that reports a shader or resource problem (patterns below), a missing script, an exception or an error that is not
     on the allow list, and on a log without the `[F007Selftest] pass` line;
  3. prints one line per finding and a summary; exit code 0 = no findings, 1 = findings.

No host input is injected (gate agents never drive the host mouse or keyboard). The player is a separate process in its own folder; stop it with -TimeoutSeconds if it hangs.

.EXAMPLE
powershell -NoProfile -File scripts/f007-c/check-dev-player-log.ps1 -PlayerExe Builds/Windows/t626-dev/IdleFactory.exe -Log test-results/t626/dev-player.log
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)] [string] $PlayerExe,
    [Parameter(Mandatory)] [string] $Log,
    [int] $TimeoutSeconds = 240,
    [switch] $LogOnly
)

$ErrorActionPreference = 'Stop'
$findings = New-Object System.Collections.Generic.List[string]

if (-not $LogOnly) {
    if (-not (Test-Path -LiteralPath $PlayerExe -PathType Leaf)) { throw "Player not found: $PlayerExe" }
    $logFull = [IO.Path]::GetFullPath($Log)
    New-Item -ItemType Directory -Force -Path (Split-Path -Parent $logFull) | Out-Null
    if (Test-Path -LiteralPath $logFull) { Remove-Item -LiteralPath $logFull -Force }
    $process = Start-Process -FilePath $PlayerExe -ArgumentList @('-batchmode', '-f007-showcase-selftest', '-logFile', "`"$logFull`"") -PassThru -WindowStyle Hidden
    if (-not $process.WaitForExit($TimeoutSeconds * 1000)) {
        try { $process.Kill() } catch { }
        $findings.Add("the player did not exit within $TimeoutSeconds s (killed)") | Out-Null
    }
    elseif ($process.ExitCode -ne 0) {
        $findings.Add("the player exited with code $($process.ExitCode)") | Out-Null
    }
}

if (-not (Test-Path -LiteralPath $Log -PathType Leaf)) { throw "Player log not found: $Log" }
$lines = Get-Content -LiteralPath $Log

# What counts as a shader or resource problem in a Unity player log.
$patterns = @(
    'Shader error', 'shader.*(is not supported|failed to|could not be|not found|missing)', 'Unsupported shader', 'Failed to compile',
    'Resource.*(not found|missing|failed)', 'Failed to load', 'Could not load', 'Missing Prefab', 'referenced script', 'The referenced script', 'MissingReferenceException', 'MissingComponentException',
    'NullReferenceException', 'Exception', 'Error while', 'Assertion failed'
)
# Lines that are about the host, not about the game's shaders or resources.
$allow = @('Licensing', 'Curl error', 'Failed to get a valid license', 'AssetDatabase', 'Subsystem')
$errorLines = New-Object System.Collections.Generic.List[string]
for ($i = 0; $i -lt $lines.Count; $i++) {
    $line = [string]$lines[$i]
    if ($line -match '\[F007Selftest\]' -and $line -notmatch 'FAIL') { continue }
    $skip = $false
    foreach ($a in $allow) { if ($line -like "*$a*") { $skip = $true } }
    if ($skip) { continue }
    foreach ($pattern in $patterns) {
        if ($line -match $pattern) { $errorLines.Add(("line {0}: {1}" -f ($i + 1), $line.Trim())) | Out-Null; break }
    }
}
foreach ($e in ($errorLines | Select-Object -First 30)) { $findings.Add($e) | Out-Null }

$pass = @($lines | Where-Object { $_ -match '\[F007Selftest\] pass' }).Count
if ($pass -eq 0) { $findings.Add('the log has no "[F007Selftest] pass" line') | Out-Null }
$visited = @($lines | Where-Object { $_ -match '\[F007Selftest\] \S+ machineShown=True' }).Count
if ($visited -lt 6) { $findings.Add("only $visited showcase visits report machineShown=True (expected A, C, C-clay, C-reduced, B, A-again)") | Out-Null }
$dev = @($lines | Where-Object { $_ -match '\[F007Selftest\] C machineShown=True meshLook=True pipeline=F007C' }).Count
if ($dev -lt 1) { $findings.Add('the C visit does not report the dev pipeline (pipeline=F007C...)') | Out-Null }

foreach ($f in $findings) { Write-Output ("FINDING " + $f) }
Write-Output ("Dev player log check: {0} finding(s); {1} line(s) read; self-test pass lines {2}; showcase visits {3}." -f $findings.Count, $lines.Count, $pass, $visited)
if ($findings.Count -gt 0) { exit 1 }
exit 0
