<#
.SYNOPSIS
F007-X3.1 vertical slice (SPIKE ONLY): Pixel runs and clips of the slice APK (scene F007X3Slice, Assets/IdleFactory/DevTools/SpikeX3).
Forked from the D2 animation study's phone-run script (same device protocol, so the numbers compare with D2); a run is "preset:motion:text:prestige[:select]"
(for example dense:full:1:0, small:off:2:0, dense:full:1:0:4 with the dock open on slot 4).

.DESCRIPTION
Same device protocol as scripts/f007-t632/w007d-run.ps1 (PERF-7: battery saver off, brightness 128 manual, 60 Hz fixed, stay on; settings restored in a
finally block; adb only, no host input). Per run: app force-stopped, cool-down with the screen on, the run options pushed to
files/x3slice-cmd.txt, cold start, the driver's warm-up (marker "X3SLICE warmup-done"), then a -CaptureSeconds window with SurfaceFlinger TimeStats and a
Perfetto power/gpu_work_period trace (GPU busy time, decoded by scripts/f007-t604/pftrace-gpu.py), the driver's own result line (frame times, SetPass,
draw calls, triangles, GC, switch cost), meminfo (PSS), a screenshot and a state line (thermal, clocks). -Clips records screenrecord clips instead.
Run under the unity,emulator,gpu leases (owner x3-slice); the lease is not touched here. The screen stays on during the cool-down (stay-on), so the phone never locks.
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)] [string] $Serial,
    [Parameter(Mandatory)] [string] $OutDir,
    [string[]] $Runs = @('dense:full:1:2', 'dense:off:1:2', 'dense:full:1:2', 'dense:off:1:2', 'dense:reduced:1:2', 'small:full:1:0'),
    [int] $WarmupSeconds = 20,
    [int] $CaptureSeconds = 60,
    [int] $CooldownSeconds = 60,
    [string] $Matrix = '',
    [int] $Repeats = 1,
    [string] $ExtraKeys = '',
    [switch] $SchedTrace,
    [switch] $Clips,
    [int] $ClipSeconds = 12,
    [int] $ClipBitRate = 8000000,
    [string] $ClipSize = '',
    [string] $Package = 'com.DefaultCompany.idlefactorygame',
    [string] $Activity = 'com.idlefactory.player.IdleFactoryGameActivity',
    [string] $AdbPath = (Join-Path $env:LOCALAPPDATA 'Android\Sdk\platform-tools\adb.exe')
)
$ErrorActionPreference = 'Continue'
# powershell -File passes "a,b,c" as one string; accept both forms.
$Runs = @($Runs | ForEach-Object { $_ -split ',' } | Where-Object { $_ })
# -Matrix <tsv>: columns name, run (preset:motion:text:prestige[:select]), keys ("key=value;key=value", the extra x3slice-cmd.txt keys such as probe=2;probectl=3), optional capture.
# Rows run cycle by cycle (A B C A B C, -Repeats times); -ExtraKeys is appended to every run. -SchedTrace adds sched/cpu_frequency/cpu_idle to the Perfetto trace.
$RunKeys = @()
if ($Matrix) {
    $rows = @(Get-Content $Matrix | Where-Object { $_.Trim() -ne '' -and -not $_.TrimStart().StartsWith('#') })
    $head = $rows[0].Split("`t")
    $Runs = @(); $RunKeys = @()
    for ($rep = 1; $rep -le $Repeats; $rep++) {
        foreach ($l in $rows | Select-Object -Skip 1) {
            $c = $l.Split("`t"); $o = @{}
            for ($i = 0; $i -lt $head.Count; $i++) { $o[$head[$i].Trim()] = if ($i -lt $c.Count) { $c[$i].Trim() } else { '' } }
            $Runs += $o['run']; $RunKeys += $o['keys']
        }
    }
}
New-Item -ItemType Directory -Force -Path $OutDir | Out-Null
$filesRoot = "/sdcard/Android/data/$Package/files"
$perfCfg = @'
buffers { size_kb: 65536 fill_policy: DISCARD }
data_sources { config { name: "linux.ftrace" ftrace_config { ftrace_events: "power/gpu_frequency" ftrace_events: "power/gpu_work_period" ftrace_events: "gpu_mem/gpu_mem_total" } } }
duration_ms: __MS__
'@

$perfCfgSched = @'
buffers { size_kb: 196608 fill_policy: DISCARD }
data_sources { config { name: "linux.ftrace" ftrace_config { ftrace_events: "power/gpu_frequency" ftrace_events: "power/gpu_work_period" ftrace_events: "gpu_mem/gpu_mem_total" ftrace_events: "sched/sched_switch" ftrace_events: "sched/sched_waking" ftrace_events: "task/task_newtask" ftrace_events: "task/task_rename" ftrace_events: "power/cpu_frequency" ftrace_events: "power/cpu_idle" } } }
data_sources { config { name: "linux.process_stats" process_stats_config { scan_all_processes_on_start: true record_thread_names: true } } }
duration_ms: __MS__
'@
function Adb { & $AdbPath -s $Serial @args }
function AdbText { (& $AdbPath -s $Serial @args 2>&1 | Out-String) }
function Log([string] $Line) { Add-Content -Encoding utf8 (Join-Path $OutDir 'protocol.txt') $Line; Write-Host $Line }
function Get-StateLine {
    $b = AdbText shell dumpsys battery
    $d = AdbText shell dumpsys display
    $t = AdbText shell dumpsys thermalservice
    $lvl = if ($b -match 'level: (\d+)') { $Matches[1] } else { '?' }
    $ac = if ($b -match 'AC powered: (\w+)') { $Matches[1] } else { '?' }
    $rr = if ($d -match 'mActiveRenderFrameRate=([\d.]+)') { $Matches[1] } else { '?' }
    $ts = if ($t -match 'Thermal Status: (\d+)') { $Matches[1] } else { '?' }
    $wake = if ((AdbText shell dumpsys power) -match 'mWakefulness=(\w+)') { $Matches[1] } else { '?' }
    $i0 = $t.IndexOf('Current temperatures from HAL'); if ($i0 -ge 0) { $t = $t.Substring($i0) }
    $m = [regex]::Match($t, 'mValue=([-\d.]+), mType=-?\d+, mName=soc_therm,')
    $soc = if ($m.Success) { [math]::Round([double]$m.Groups[1].Value, 1) } else { '?' }
    "epoch=$([DateTimeOffset]::UtcNow.ToUnixTimeSeconds()) battery=$lvl% ac=$ac wake=$wake render_hz=$rr thermal_status=$ts soc=$soc"
}
function Push-Command([string] $Run, [string] $Keys = '') {
    $p = $Run.Split(':')
    $text = "preset=$($p[0])`nmotion=$($p[1])`ntext=$($p[2])`nprestige=$($p[3])`nwarmup=$WarmupSeconds`nsample=$CaptureSeconds`n"
    if ($p.Length -gt 4 -and $p[4]) { $text += "select=$($p[4])`n" }
    foreach ($k in @(($Keys + ';' + $ExtraKeys) -split '[;\s]+' | Where-Object { $_ -match '=' })) { $text += "$k`n" }
    $tmp = Join-Path $OutDir 'x3slice-cmd.txt'
    [IO.File]::WriteAllText($tmp, $text)
    Adb push $tmp "$filesRoot/x3slice-cmd.txt" | Out-Null
}
function Safe([string] $Run) { $Run.Replace(':', '-') }
function Start-App { Adb logcat -c | Out-Null; Adb shell am start -W -n "$Package/$Activity" | Out-Null }
function Wait-Marker([string] $Pattern, [int] $Seconds) {
    for ($i = 0; $i -lt $Seconds * 2; $i++) {
        $l = AdbText logcat -d -s Unity:I
        if ($l -match $Pattern) { return $true }
        Start-Sleep -Milliseconds 500
    }
    return $false
}
function Start-Perfetto([string] $Name, [int] $Seconds) {
    $cfgPath = Join-Path $OutDir "$Name-perfetto.cfg"
    $cfgText = if ($SchedTrace) { $perfCfgSched } else { $perfCfg }
    $cfgText.Replace('__MS__', [string]($Seconds * 1000)) | Set-Content -Encoding ascii $cfgPath
    $devPath = "/data/misc/perfetto-traces/$Name.pftrace"
    $p = Start-Process -FilePath $AdbPath -ArgumentList @('-s', $Serial, 'shell', "perfetto -c - --txt -o $devPath") -RedirectStandardInput $cfgPath -RedirectStandardOutput (Join-Path $OutDir "$Name-perfetto.out") -RedirectStandardError (Join-Path $OutDir "$Name-perfetto.err") -PassThru -WindowStyle Hidden
    [pscustomobject]@{ Proc = $p; Dev = $devPath; Name = $Name }
}
function Stop-Perfetto($h) {
    $null = $h.Proc.WaitForExit(90000)
    Adb pull $h.Dev (Join-Path $OutDir "$($h.Name).pftrace") | Out-Null
    Adb shell rm $h.Dev | Out-Null
}
function Save-Shot([string] $Name) { Adb shell screencap -p /sdcard/x3slice-shot.png | Out-Null; Adb pull /sdcard/x3slice-shot.png (Join-Path $OutDir "$Name.png") | Out-Null; Adb shell rm /sdcard/x3slice-shot.png | Out-Null }

$phoneSettings = @(@('global', 'low_power', '0'), @('system', 'screen_brightness_mode', '0'), @('system', 'screen_brightness', '128'),
    @('system', 'peak_refresh_rate', '60.0'), @('system', 'min_refresh_rate', '60.0'), @('system', 'screen_off_timeout', '1800000'))
$original = @{}
try {
    foreach ($e in $phoneSettings) { $original["$($e[0]).$($e[1])"] = (AdbText shell settings get $e[0] $e[1]).Trim() }
    ($original.GetEnumerator() | ForEach-Object { "$($_.Key)=$($_.Value)" }) | Set-Content -Encoding utf8 (Join-Path $OutDir 'phone-settings-original.txt')
    foreach ($e in $phoneSettings) { Adb shell settings put $e[0] $e[1] $e[2] | Out-Null }
    Adb shell svc power stayon true | Out-Null
    Adb shell input keyevent KEYCODE_WAKEUP | Out-Null
    $uidMatch = [regex]::Match((AdbText shell pm list packages -U), [regex]::Escape($Package) + ' uid:(\d+)')
    $uid = if ($uidMatch.Success) { $uidMatch.Groups[1].Value } else { '' }
    $apkHash = ((AdbText shell "sha256sum `$(pm path $Package | sed 's/package://')") -split '\s+')[0]
    Log "setup serial=$Serial package=$Package uid=$uid apk_sha256=$apkHash runs=$($Runs -join ',') warmup=$WarmupSeconds capture=$CaptureSeconds cooldown=$CooldownSeconds clips=$Clips"
    Adb shell dumpsys SurfaceFlinger --timestats -enable | Out-Null

    if ($Clips) {
        foreach ($Run in $Runs) {
            Adb shell am force-stop $Package | Out-Null
            Push-Command $Run
            Start-App
            Start-Sleep -Seconds 4
            $sizeArgs = if ($ClipSize) { @('--size', $ClipSize) } else { @() }
            $s = Safe $Run
            Adb shell screenrecord --time-limit $ClipSeconds --bit-rate $ClipBitRate @sizeArgs "/sdcard/x3slice-$s.mp4" | Out-Null
            Adb pull "/sdcard/x3slice-$s.mp4" (Join-Path $OutDir "clip-$s.mp4") | Out-Null
            Adb shell rm "/sdcard/x3slice-$s.mp4" | Out-Null
            Save-Shot "clip-$s-still"
            Log "clip $Run done"
        }
        return
    }

    $n = 0
    foreach ($Run in $Runs) {
        $n++
        $name = ('run{0:D2}-{1}' -f $n, (Safe $Run))
        Adb shell am force-stop $Package | Out-Null
        Start-Sleep -Seconds $CooldownSeconds
        Adb shell input keyevent KEYCODE_WAKEUP | Out-Null
        Push-Command $Run $(if ($RunKeys.Count -ge $n) { $RunKeys[$n - 1] } else { '' })
        Copy-Item (Join-Path $OutDir 'x3slice-cmd.txt') (Join-Path $OutDir "$name-cmd.txt") -Force
        Log "$name start: $(Get-StateLine)"
        Start-App
        if (-not (Wait-Marker 'X3SLICE warmup-done' ($WarmupSeconds + 60))) { Log "$name warm-up marker NOT seen"; continue }
        Adb shell dumpsys SurfaceFlinger --timestats -clear | Out-Null
        $h = Start-Perfetto $name $CaptureSeconds
        Start-Sleep -Seconds ($CaptureSeconds - 2)
        (AdbText shell dumpsys SurfaceFlinger --timestats -dump) | Set-Content -Encoding utf8 (Join-Path $OutDir "$name-timestats.txt")
        Stop-Perfetto $h
        [void](Wait-Marker 'X3SLICE result' 30)
        ((AdbText logcat -d -s Unity:I) -split "`r?`n" | Where-Object { $_ -match 'X3SLICE|Exception|Error' }) | Set-Content -Encoding utf8 (Join-Path $OutDir "$name-driver.txt")
        (AdbText shell dumpsys meminfo $Package) | Set-Content -Encoding utf8 (Join-Path $OutDir "$name-meminfo.txt")
        Save-Shot $name
        Log "$name end: $(Get-StateLine)"
    }
}
finally {
    foreach ($e in $phoneSettings) {
        $v = $original["$($e[0]).$($e[1])"]
        if ($v -eq 'null' -or [string]::IsNullOrEmpty($v)) { Adb shell settings delete $e[0] $e[1] | Out-Null } else { Adb shell settings put $e[0] $e[1] $v | Out-Null }
    }
    Adb shell svc power stayon false | Out-Null
    Adb shell am force-stop $Package | Out-Null
    $restored = foreach ($e in $phoneSettings) { "$($e[0]).$($e[1])=$((AdbText shell settings get $e[0] $e[1]).Trim())" }
    $restored | Set-Content -Encoding utf8 (Join-Path $OutDir 'phone-settings-restored.txt')
}
