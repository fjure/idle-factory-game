<#
.SYNOPSIS
T614 cold-load runner: N cold starts of the installed ASTC page-cap probe APK, timed from the device clock, gated on the
Unity "SetGameState: isLoading: false, ..., label: 0" line (the F006 journey gate). Dev build, input through adb only.
Each start: am force-stop, logcat -c, device-clock epoch, am start -W, poll logcat -v epoch for the gate or a timeout.
On timeout it records process state and CPU (hang signature) and stops the app.
#>
param(
    [Parameter(Mandatory)] [string] $Serial,
    [Parameter(Mandatory)] [string] $Variant,
    [Parameter(Mandatory)] [string] $OutDir,
    [int] $Count = 3,
    [int] $TimeoutSeconds = 120,
    [string] $Package = 'com.DefaultCompany.idlefactorygame',
    [string] $Activity = 'com.idlefactory.player.IdleFactoryGameActivity',
    [string] $AdbPath = (Join-Path $env:LOCALAPPDATA 'Android\Sdk\platform-tools\adb.exe')
)
$ErrorActionPreference = 'Continue'
New-Item -ItemType Directory -Force -Path $OutDir | Out-Null
function AdbText { (& $AdbPath -s $Serial @args 2>&1 | Out-String) }
$rows = @()
for ($i = 1; $i -le $Count; $i++) {
    AdbText shell am force-stop $Package | Out-Null
    Start-Sleep -Seconds 3
    AdbText logcat -c | Out-Null
    $t0 = [double]((AdbText shell date +%s.%N).Trim())
    $start = AdbText shell am start -W -n "$Package/$Activity"
    $wait = if ($start -match 'TotalTime: (\d+)') { [int]$Matches[1] } else { $null }
    $gate = $null; $loadTrue = $null; $gfx = $null; $log = ''
    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    do {
        Start-Sleep -Seconds 1
        $log = AdbText logcat -d -v epoch
        if (-not $gfx -and $log -match '(\d+\.\d+)\s+\d+\s+\d+ \w Unity\s*:\s*Creating (OpenGL ES [\d.]+|Vulkan)') { $gfx = [double]$Matches[1] }
        if (-not $loadTrue -and $log -match '(\d+\.\d+)\s+\d+\s+\d+ \w \w+\s*:\s*SetGameState: isLoading: true') { $loadTrue = [double]$Matches[1] }
        if ($log -match '(\d+\.\d+)\s+\d+\s+\d+ \w \w+\s*:\s*SetGameState: isLoading: false, mode: \w+, label: 0') { $gate = [double]$Matches[1] }
    } while (-not $gate -and (Get-Date) -lt $deadline)
    $row = [ordered]@{ Variant = $Variant; Run = $i; AmStartTotalMs = $wait; GfxDeviceS = $null; LoadingTrueS = $null; GateS = $null; Hang = $false; CpuAtEnd = $null }
    if ($gfx) { $row.GfxDeviceS = [math]::Round($gfx - $t0, 2) }
    if ($loadTrue) { $row.LoadingTrueS = [math]::Round($loadTrue - $t0, 2) }
    if ($gate) { $row.GateS = [math]::Round($gate - $t0, 2) } else {
        $row.Hang = $true
        $row.CpuAtEnd = (AdbText shell "top -b -n 1 -m 5" | Select-String $Package | Out-String).Trim()
    }
    $log | Set-Content -Encoding utf8 (Join-Path $OutDir "$Variant-run$i-logcat.txt")
    $rows += [pscustomobject]$row
    $rows[-1] | ConvertTo-Json -Compress | Write-Host
}
AdbText shell am force-stop $Package | Out-Null
$rows | ConvertTo-Json | Set-Content -Encoding utf8 (Join-Path $OutDir "$Variant-summary.json")
