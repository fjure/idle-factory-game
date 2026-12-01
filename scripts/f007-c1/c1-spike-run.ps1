<#
.SYNOPSIS
T625 (F007 C1 feasibility spike) Pixel gate runner. Dev APK of the F007CSpike scene, profiler-free, adb input only (no host input injection).

.DESCRIPTION
Same device protocol as scripts/f007-t604/phone-run.ps1 (R16, PERF-7): battery saver off, brightness manual 128, render rate fixed at 60 Hz, thermal state recorded, a screen-off
cool-down with the app stopped before every run, order A B C A B C, 30 s warm-up, then 60 s of SurfaceFlinger TimeStats (present-to-present histogram) and a Perfetto
power/gpu_work_period trace of the app uid (GPU busy time per 16.667 ms bin), PSS after the window. The in-app counters (SetPass, draw calls, batches, CPU frame time) are read
from logcat ([F007C] lines) afterwards.

Variants (-Variants, default all four; one option file per run is pushed to <persistentDataPath>/f007c.txt, the app reads it in Awake):
  2d-unlit        -f007c-pipeline 2d                       the shipped 2D renderer, floor and overlays, no mesh (control, A)
  uni-b-unlit     -f007c-pipeline universal -f007c-route b -f007c-floor unlit    Universal renderer, transparent-queue mesh, unlit floor (B)
  uni-b-lit       -f007c-pipeline universal -f007c-route b -f007c-floor lit      same, lit floor (C)
  uni-a-unlit     -f007c-pipeline universal -f007c-route a -f007c-floor unlit    depth-placed sprites, opaque mesh, unlit floor (D, route comparison)

Phone settings (N7, T626): the runner sets the protocol settings itself (battery saver off, brightness mode manual and 128, render rate fixed at 60 Hz) and restores them in a `finally`:
the original values are read first (phone-settings-original.txt), every key is put back, a key that had no value is deleted again, and the read-back is written to
phone-settings-restored.txt. A stopped or failed run therefore never leaves the phone on the protocol settings. Pass -KeepPhoneSettings to leave them to the operator (the T625 way).

Run under the unity,emulator,gpu leases (owner issue-817); the lease is not touched here. Pass -Serial (the phone) whenever the emulator is also attached.
Summaries: python -I scripts/f007-t604/summarize-timestats.py <OutDir>/*-timestats.txt ; python -I scripts/f007-t604/pftrace-gpu.py <trace> --uid <uid> (run per trace below).
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)] [string] $Serial,
    [Parameter(Mandatory)] [string] $OutDir,
    [string] $Apk = 'test-results/android/f007-c1/F007CSpike-gles3-dev.apk',
    [string[]] $Variants = @('2d-unlit', 'uni-b-unlit', 'uni-b-lit', 'uni-a-unlit'),
    [int] $Rounds = 2,
    [int] $WarmupSeconds = 30,
    [int] $CaptureSeconds = 60,
    [int] $CooldownSeconds = 120,
    [switch] $SkipInstall,
    [switch] $KeepPhoneSettings,
    [string] $Package = 'com.DefaultCompany.idlefactorygame.c1spike',
    [string] $Activity = 'com.idlefactory.player.IdleFactoryGameActivity',
    [string] $AdbPath = (Join-Path $env:LOCALAPPDATA 'Android\Sdk\platform-tools\adb.exe')
)
$ErrorActionPreference = 'Continue'
New-Item -ItemType Directory -Force -Path $OutDir | Out-Null
$optionLines = @{
    '2d-unlit'    = '-f007c-pipeline 2d -f007c-floor unlit -f007c-stats 10'
    'uni-b-unlit' = '-f007c-pipeline universal -f007c-route b -f007c-floor unlit -f007c-stats 10'
    'uni-b-lit'   = '-f007c-pipeline universal -f007c-route b -f007c-floor lit -f007c-stats 10'
    'uni-a-unlit' = '-f007c-pipeline universal -f007c-route a -f007c-floor unlit -f007c-stats 10'
}
$perfCfg = @'
buffers { size_kb: 65536 fill_policy: DISCARD }
data_sources { config { name: "linux.ftrace" ftrace_config { ftrace_events: "power/gpu_frequency" ftrace_events: "power/gpu_work_period" ftrace_events: "gpu_mem/gpu_mem_total" } } }
duration_ms: __MS__
'@

function Adb { & $AdbPath -s $Serial @args }
function AdbText { (& $AdbPath -s $Serial @args 2>&1 | Out-String) }
function Log([string] $Name, [string] $Line) { Add-Content -Encoding utf8 (Join-Path $OutDir "$Name-protocol.txt") $Line; Write-Host $Line }
function Wake { Adb shell input keyevent KEYCODE_WAKEUP | Out-Null }
function Get-AppPid { $p = (AdbText shell pidof $Package).Trim(); if ($p -match '^\d+') { return ($p -split '\s+')[0] } else { return $null } }

function Get-StateLine {
    $b = AdbText shell dumpsys battery
    $t = AdbText shell dumpsys thermalservice
    $d = AdbText shell dumpsys display
    $lvl = if ($b -match 'level: (\d+)') { $Matches[1] } else { '?' }
    $ac = if ($b -match 'AC powered: (\w+)') { $Matches[1] } else { '?' }
    $ts = if ($t -match 'Thermal Status: (\d+)') { $Matches[1] } else { '?' }
    $i0 = $t.IndexOf('Current temperatures from HAL'); if ($i0 -ge 0) { $t = $t.Substring($i0) }
    $skin = if ($t -match 'mValue=([-\d.]+), mType=-?\d+, mName=VIRTUAL-SKIN-LEGACY,') { $Matches[1] } else { '?' }
    $gpuf = (AdbText shell cat /sys/class/devfreq/34f00000.gpu0/cur_freq).Trim()
    $saver = (AdbText shell settings get global low_power).Trim()
    $rr = if ($d -match 'mActiveRenderFrameRate=([\d.]+)') { $Matches[1] } else { '?' }
    "epoch=$([DateTimeOffset]::UtcNow.ToUnixTimeSeconds()) battery=$lvl% ac=$ac thermal_status=$ts skin=$skin gpu_hz=$gpuf saver=$saver render_hz=$rr"
}
function Wait-Cooldown {
    Adb shell am force-stop $Package | Out-Null
    Adb shell input keyevent KEYCODE_SLEEP | Out-Null
    Start-Sleep -Seconds $CooldownSeconds
    Wake
    Start-Sleep -Seconds 2
    Adb shell wm dismiss-keyguard | Out-Null
}
function Push-Options([string] $Variant) {
    $local = Join-Path $OutDir 'f007c.txt'
    Set-Content -Encoding ascii -NoNewline -Path $local -Value $optionLines[$Variant]
    Adb shell mkdir -p "/sdcard/Android/data/$Package/files" | Out-Null
    Adb push $local "/sdcard/Android/data/$Package/files/f007c.txt" | Out-Null
}
function Start-Perfetto([string] $Name, [int] $Seconds) {
    $cfgPath = Join-Path $OutDir "$Name-perfetto.cfg"
    $perfCfg.Replace('__MS__', [string]($Seconds * 1000)) | Set-Content -Encoding ascii $cfgPath
    $devPath = "/data/misc/perfetto-traces/$Name.pftrace"
    $p = Start-Process -FilePath $AdbPath -ArgumentList @('-s', $Serial, 'shell', "perfetto -c - --txt -o $devPath") -RedirectStandardInput $cfgPath -RedirectStandardOutput (Join-Path $OutDir "$Name-perfetto.out") -RedirectStandardError (Join-Path $OutDir "$Name-perfetto.err") -PassThru -WindowStyle Hidden
    [pscustomobject]@{ Proc = $p; Dev = $devPath; Name = $Name }
}
function Stop-Perfetto($h) {
    $null = $h.Proc.WaitForExit(90000)
    Adb pull $h.Dev (Join-Path $OutDir "$($h.Name).pftrace") | Out-Null
    Adb shell rm $h.Dev | Out-Null
}
function Save-Shot([string] $Name) { Adb shell screencap -p /sdcard/c1-shot.png | Out-Null; Adb pull /sdcard/c1-shot.png (Join-Path $OutDir "$Name.png") | Out-Null; Adb shell rm /sdcard/c1-shot.png | Out-Null }

# The protocol settings (device protocol of T604): namespace, key, value during the runs. Originals are read first and restored in the finally block below.
$phoneSettings = @(
    @('global', 'low_power', '0'),
    @('system', 'screen_brightness_mode', '0'),
    @('system', 'screen_brightness', '128'),
    @('system', 'peak_refresh_rate', '60.0'),
    @('system', 'min_refresh_rate', '60.0'),
    @('system', 'screen_off_timeout', $null),
    @('global', 'stay_on_while_plugged_in', $null)
)
$originalSettings = @{}
function Get-PhoneSetting([string] $Namespace, [string] $Key) { (AdbText shell settings get $Namespace $Key).Trim() }
function Save-PhoneSettings([string] $File) {
    $phoneSettings | ForEach-Object { "{0}.{1}={2}" -f $_[0], $_[1], (Get-PhoneSetting $_[0] $_[1]) } | Set-Content -Encoding utf8 (Join-Path $OutDir $File)
}
function Restore-PhoneSettings {
    foreach ($entry in $phoneSettings) {
        $key = "$($entry[0]).$($entry[1])"
        if (-not $originalSettings.ContainsKey($key)) { continue }
        $value = $originalSettings[$key]
        if ($value -eq 'null' -or [string]::IsNullOrEmpty($value)) { Adb shell settings delete $entry[0] $entry[1] | Out-Null }
        else { Adb shell settings put $entry[0] $entry[1] $value | Out-Null }
    }
    Save-PhoneSettings 'phone-settings-restored.txt'
}
if (-not $KeepPhoneSettings) {
    Save-PhoneSettings 'phone-settings-original.txt'
    foreach ($entry in $phoneSettings) { $originalSettings["$($entry[0]).$($entry[1])"] = Get-PhoneSetting $entry[0] $entry[1] }
}

try {
if (-not $KeepPhoneSettings) {
    foreach ($entry in $phoneSettings) { if ($null -ne $entry[2]) { Adb shell settings put $entry[0] $entry[1] $entry[2] | Out-Null } }
}
if (-not $SkipInstall) {
    if (-not (Test-Path -LiteralPath $Apk)) { throw "APK not found: $Apk" }
    Log 'setup' "apk=$Apk sha256=$((Get-FileHash -Algorithm SHA256 -LiteralPath $Apk).Hash) bytes=$((Get-Item -LiteralPath $Apk).Length)"
    # Only the spike package (distinct from the game's) is replaced; nothing else on the phone is touched.
    Adb uninstall $Package | Out-Null
    Adb install -r -d $Apk | Out-Null
}
$uid = ''
$uidMatch = [regex]::Match((AdbText shell pm list packages -U), [regex]::Escape($Package) + ' uid:(\d+)')
if ($uidMatch.Success) { $uid = $uidMatch.Groups[1].Value }
Log 'setup' "package=$Package uid=$uid"
Adb shell dumpsys SurfaceFlinger --timestats -enable | Out-Null

$n = 0
for ($round = 1; $round -le $Rounds; $round++) {
    foreach ($variant in $Variants) {
        $n++
        $name = ('run{0:D2}-{1}' -f $n, $variant)
        Wait-Cooldown
        Push-Options $variant
        Log 'series' "$name start: $(Get-StateLine)"
        Adb logcat -c | Out-Null
        $o = AdbText shell "am start -W -n $Package/$Activity"
        Log 'series' "$name launch: $(($o -split "`n" | Where-Object { $_ -match 'TotalTime|WaitTime' }) -join ' ')"
        Start-Sleep -Seconds $WarmupSeconds
        Wake
        Adb shell dumpsys SurfaceFlinger --timestats -clear | Out-Null
        $h = Start-Perfetto $name $CaptureSeconds
        $t0 = Get-Date
        Start-Sleep -Seconds ($CaptureSeconds - 2)
        (AdbText shell dumpsys SurfaceFlinger --timestats -dump) | Set-Content -Encoding utf8 (Join-Path $OutDir "$name-timestats.txt")
        $win = [math]::Round(((Get-Date) - $t0).TotalSeconds, 1)
        Stop-Perfetto $h
        Log 'series' "$name end: $(Get-StateLine) | timestats_window_s=$win | pid=$(Get-AppPid)"
        Save-Shot $name
        (AdbText shell dumpsys meminfo $Package) | Set-Content -Encoding utf8 (Join-Path $OutDir "$name-meminfo.txt")
        ((AdbText logcat -d -s Unity) -split "`r?`n" | Where-Object { $_ -match '\[F007C\]' }) | Set-Content -Encoding utf8 (Join-Path $OutDir "$name-inapp.txt")
    }
}
Adb shell dumpsys SurfaceFlinger --timestats -disable | Out-Null
Adb shell am force-stop $Package | Out-Null
Adb shell rm "/sdcard/Android/data/$Package/files/f007c.txt" | Out-Null
Log 'setup' "done; decode each trace: python -I scripts/f007-t604/pftrace-gpu.py <OutDir>/<run>.pftrace --uid $uid"
}
finally {
    # N7: always put the phone settings back, also when the run was stopped, failed or the APK was missing.
    if (-not $KeepPhoneSettings -and $originalSettings.Count -gt 0) { Restore-PhoneSettings }
}
