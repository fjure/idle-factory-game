<#
.SYNOPSIS
T664 (derived from w007d-win.ps1): Windows player control and allocation-attribution runs. The in-app W007-D driver in the Windows Mono development player (BuildWindows64DevelopmentDevTools), ABAB over the four looks. No input injection: the driver
runs the camera in process and quits the player after its window. The dev save folder IdleFactory-Dev under LocalLow is renamed aside for the run and restored in a finally block
(the same session-folder convention earlier tasks used); each run gets a fresh W005-L checkpoint and the look file.
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)] [string] $Player,
    [Parameter(Mandatory)] [string] $SetDir,
    [Parameter(Mandatory)] [string] $OutDir,
    [string[]] $Looks = @('F006', 'F007-A', 'F007-B', 'F007-C'),
    [int] $Rounds = 2,
    [int] $WarmupSeconds = 30,
    [int] $CaptureSeconds = 60,
    [int] $CooldownSeconds = 30,
    [int] $Width = 540,
    [int] $Height = 1200,
    [string] $ExtraOptions = '',
    [string[]] $PlayerArgs = @(),
    [string] $Order = ''
)
$ErrorActionPreference = 'Stop'
New-Item -ItemType Directory -Force -Path $OutDir | Out-Null
$base = Join-Path $env:USERPROFILE 'AppData\LocalLow\DefaultCompany\idle-factory-game'
$dev = Join-Path $base 'IdleFactory-Dev'
$aside = Join-Path $base 'IdleFactory-Dev.t632-backup'
$log = Join-Path $OutDir 'win-protocol.txt'
function Log([string] $l) { Add-Content -Encoding utf8 $log $l; Write-Host $l }

function Reset-State([string] $Look, [int] $Warm, [int] $Win, [string] $Extra = '') {
    foreach ($d in 'Checkpoints', 'Preferences', 'SessionLog') { $x = Join-Path $dev "IdleFactory\$d"; if (Test-Path $x) { Remove-Item -Recurse -Force $x } }
    $ck = Join-Path $dev 'IdleFactory\Checkpoints\v2'
    New-Item -ItemType Directory -Force -Path $ck | Out-Null
    foreach ($n in 'run-checkpoint.data-a.json', 'run-checkpoint.manifest-a.bin') { Copy-Item (Join-Path $SetDir $n) (Join-Path $ck $n) }
    $pref = Join-Path $dev 'IdleFactory\Preferences'
    New-Item -ItemType Directory -Force -Path $pref | Out-Null
    if ($Look -ne 'F006') { Set-Content -NoNewline -Encoding ascii (Join-Path $pref 'look-profile-dev.txt') $Look }
    Set-Content -NoNewline -Encoding ascii (Join-Path $base 'w007d.txt') "warmup=$Warm window=$Win quit=1 $Extra"
    Remove-Item -Force -ErrorAction SilentlyContinue (Join-Path $base 'w007d-result.txt')
}

function Invoke-Player([string] $Name, [int] $TimeoutSeconds) {
    $logFile = Join-Path $OutDir "$Name-player.log"
    $p = Start-Process $Player -ArgumentList (@('-screen-fullscreen', '0', '-screen-width', "$Width", '-screen-height', "$Height", '-logFile', $logFile) + $PlayerArgs) -PassThru
    if (-not $p.WaitForExit($TimeoutSeconds * 1000)) { Stop-Process -Id $p.Id -Force; Log "$Name TIMEOUT, player killed" }
    Copy-Item (Join-Path $base 'w007d-result.txt') (Join-Path $OutDir "$Name-w007d-result.txt") -ErrorAction SilentlyContinue
}

try {
    if (Test-Path $aside) { throw "backup folder already exists: $aside" }
    if (Test-Path $dev) { Move-Item $dev $aside; Log "moved existing dev save aside: $aside" }
    $gpu = (Get-CimInstance Win32_VideoController | Select-Object -First 1).Name
    Log "player=$Player gpu=$gpu window=${Width}x${Height} warmup=$WarmupSeconds window_s=$CaptureSeconds looks=$($Looks -join ',') rounds=$Rounds"
    # Prime: one short launch creates the persistence folders the way the game does.
    Reset-State 'F006' 1 1
    Invoke-Player 'prime' 90
    $n = 0
    for ($r = 1; $r -le $Rounds; $r++) {
        foreach ($look in $Looks) {
            $n++
            $name = ('run{0:D2}-{1}' -f $n, $look)
            $profPath = Join-Path $OutDir "$name.raw"; $extra = $ExtraOptions.Replace('__PROF__', $profPath)
            Reset-State $look $WarmupSeconds $CaptureSeconds $extra
            Start-Sleep -Seconds $CooldownSeconds
            Log "$name start $(Get-Date -Format s) host_cpu_pct=$((Get-CimInstance Win32_Processor).LoadPercentage)"
            Invoke-Player $name ($WarmupSeconds + $CaptureSeconds + 120)
            Log "$name end $(Get-Date -Format s)"
        }
    }
}
finally {
    Get-Process IdleFactory -ErrorAction SilentlyContinue | Stop-Process -Force
    Remove-Item -Force -ErrorAction SilentlyContinue (Join-Path $base 'w007d.txt'), (Join-Path $base 'w007d-result.txt')
    if (Test-Path $aside) {
        if (Test-Path $dev) { Remove-Item -Recurse -Force $dev }
        Move-Item $aside $dev
        Log 'restored the original dev save folder'
    }
}
