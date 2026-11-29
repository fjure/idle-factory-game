<#
.SYNOPSIS
T604 Pixel baseline runner (F007). Dev APK, profiler-free, installed beforehand. Input only through adb (no host input injection).

.DESCRIPTION
Phases (-Phase):
  ColdLoad   -Count cold starts of W005-L: device-clock start epoch, am start -W, time to the playable first frame
             (Unity log "SetGameState: isLoading: false") and ResumeAndReconcile ms.
  Abab       A = W005-L producing capture, B = fresh-run control (pm clear), order A B A B. Each run: -CooldownSeconds screen-off
             cool-down, state record, launch, -WarmupSeconds, then -CaptureSeconds of SurfaceFlinger TimeStats and a Perfetto
             gpu_work_period trace, then PSS (dumpsys meminfo, outside the timed window).
  Sustained  one W005-L run of -SustainedMinutes minutes: per-minute TimeStats windows, a state sample every 30 s, one Perfetto trace.
The W005-L checkpoint pair must exist in -SetDir (built by scripts/android-emulator-journey.ps1 -Scenario F005 -Steps ...W005Push,
OutDir/w005l-set). Run under the unity,emulator,gpu leases (owner issue-801); the lease is not touched here.
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)] [ValidateSet('ColdLoad', 'Abab', 'Sustained')] [string] $Phase,
    [Parameter(Mandatory)] [string] $Serial,
    [Parameter(Mandatory)] [string] $OutDir,
    [string] $SetDir = 'test-results/android/t604/setup/w005l-set',
    [int] $Count = 5,
    [int] $WarmupSeconds = 30,
    [int] $CaptureSeconds = 60,
    [int] $CooldownSeconds = 120,
    [int] $SustainedMinutes = 10,
    [int] $TapX = 921,   # Welcome-back Continue button; phone 1080x2410 default, emulator 1080x2400 sheet sits higher (921, 1776)
    [int] $TapY = 1873,
    [string] $Package = 'com.DefaultCompany.idlefactorygame',
    [string] $Activity = 'com.idlefactory.player.IdleFactoryGameActivity',
    [string] $AdbPath = (Join-Path $env:LOCALAPPDATA 'Android\Sdk\platform-tools\adb.exe')
)
$ErrorActionPreference = 'Continue'
New-Item -ItemType Directory -Force -Path $OutDir | Out-Null
$ckDir = "/sdcard/Android/data/$Package/files/IdleFactory/Checkpoints/v2"
$perfCfg = @'
buffers { size_kb: 65536 fill_policy: DISCARD }
data_sources { config { name: "linux.ftrace" ftrace_config { ftrace_events: "power/gpu_frequency" ftrace_events: "power/gpu_work_period" ftrace_events: "gpu_mem/gpu_mem_total" } } }
duration_ms: __MS__
'@

function Adb { & $AdbPath -s $Serial @args }
function AdbText { (& $AdbPath -s $Serial @args 2>&1 | Out-String) }

function Get-StateLine {
    $b = AdbText shell dumpsys battery
    $t = AdbText shell dumpsys thermalservice
    $d = AdbText shell dumpsys display
    $lvl = if ($b -match 'level: (\d+)') { $Matches[1] } else { '?' }
    $ac = if ($b -match 'AC powered: (\w+)') { $Matches[1] } else { '?' }
    $usb = if ($b -match 'USB powered: (\w+)') { $Matches[1] } else { '?' }
    $bt = if ($b -match 'temperature: (\d+)') { [double]$Matches[1] / 10 } else { '?' }
    $ts = if ($t -match 'Thermal Status: (\d+)') { $Matches[1] } else { '?' }
    # live HAL readings only (the "Cached temperatures" block is a stale snapshot)
    $i0 = $t.IndexOf('Current temperatures from HAL'); if ($i0 -ge 0) { $t = $t.Substring($i0) }
    $temp = @{}
    foreach ($n in 'BIG', 'MID', 'GPU', 'soc_therm', 'VIRTUAL-SKIN-LEGACY') {
        $m = [regex]::Match($t, "mValue=([-\d.]+), mType=-?\d+, mName=$([regex]::Escape($n)),")
        $temp[$n] = if ($m.Success) { [math]::Round([double]$m.Groups[1].Value, 1) } else { '?' }
    }
    $gpuf = (AdbText shell cat /sys/class/devfreq/34f00000.gpu0/cur_freq).Trim()
    $cf = ((AdbText shell 'cat /sys/devices/system/cpu/cpu0/cpufreq/scaling_cur_freq /sys/devices/system/cpu/cpu4/cpufreq/scaling_cur_freq /sys/devices/system/cpu/cpu6/cpufreq/scaling_cur_freq 2>/dev/null') -split '\s+' | Where-Object { $_ }) -join '/'
    $bright = (AdbText shell settings get system screen_brightness).Trim()
    $bmode = (AdbText shell settings get system screen_brightness_mode).Trim()
    $saver = (AdbText shell settings get global low_power).Trim()
    $rr = if ($d -match 'mActiveRenderFrameRate=([\d.]+)') { $Matches[1] } else { '?' }
    "epoch=$([DateTimeOffset]::UtcNow.ToUnixTimeSeconds()) battery=$lvl% ac=$ac usb=$usb batt_c=$bt thermal_status=$ts BIG=$($temp.BIG) MID=$($temp.MID) GPU=$($temp.GPU) soc=$($temp.soc_therm) skin=$($temp['VIRTUAL-SKIN-LEGACY']) gpu_hz=$gpuf cpu0/4/6_khz=$cf brightness=$bright/mode$bmode saver=$saver render_hz=$rr"
}

function Wake { Adb shell input keyevent KEYCODE_WAKEUP | Out-Null }
function Wait-Cooldown {
    # Cool-down start (R16): app stopped, screen off for -CooldownSeconds, then the state is recorded before every run.
    Adb shell am force-stop $Package | Out-Null
    Adb shell input keyevent KEYCODE_SLEEP | Out-Null
    Start-Sleep -Seconds $CooldownSeconds
    Wake
    Start-Sleep -Seconds 2
    Adb shell wm dismiss-keyguard | Out-Null
}
function Push-Set {
    Adb shell am force-stop $Package | Out-Null
    Adb shell rm -rf "/sdcard/Android/data/$Package/files/IdleFactory/Checkpoints/v1" | Out-Null
    Adb shell rm -rf $ckDir | Out-Null
    Adb shell mkdir -p $ckDir | Out-Null
    foreach ($n in 'run-checkpoint.data-a.json', 'run-checkpoint.manifest-a.bin') { Adb push (Join-Path $SetDir $n) "$ckDir/$n" | Out-Null }
}
function Get-AppPid { $p = (AdbText shell pidof $Package).Trim(); if ($p -match '^\d+') { return ($p -split '\s+')[0] } else { return $null } }
function Start-AppWait {
    Adb logcat -c | Out-Null
    $o = AdbText shell "date +%s.%N; am start -W -n $Package/$Activity"
    $startEpoch = [double](($o -split "`n")[0].Trim())
    $tot = if ($o -match 'TotalTime: (\d+)') { [int]$Matches[1] } else { $null }
    $wait = if ($o -match 'WaitTime: (\d+)') { [int]$Matches[1] } else { $null }
    $procId = $null; $loaded = $null; $rec = $null
    for ($i = 0; $i -lt 120; $i++) {
        if (-not $procId) { $procId = Get-AppPid }
        $log = AdbText logcat -d -v epoch
        $m = [regex]::Match($log, '(\d{10}\.\d+)[^\r\n]*SetGameState: isLoading: false, [^\r\n]*label: 0,')
        if ($m.Success -and -not $loaded) { $loaded = [double]$m.Groups[1].Value }
        $r = [regex]::Match($log, 'ResumeAndReconcile ms=(\d+)')
        if ($r.Success) { $rec = [int]$r.Groups[1].Value }
        if ($loaded -and ($rec -or $i -gt 8)) { break }
        Start-Sleep -Milliseconds 500
    }
    [pscustomobject]@{ Pid = $procId; StartEpoch = $startEpoch; ReconcileMs = $rec; AmTotalMs = $tot; AmWaitMs = $wait; LoadedAfterS = $(if ($loaded) { [math]::Round($loaded - $startEpoch, 2) } else { $null }) }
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
function Dump-Stats([string] $Name) { (AdbText shell dumpsys SurfaceFlinger --timestats -dump) | Set-Content -Encoding utf8 (Join-Path $OutDir "$Name-timestats.txt") }
function Dump-Pss([string] $Name) { (AdbText shell dumpsys meminfo $Package) | Set-Content -Encoding utf8 (Join-Path $OutDir "$Name-meminfo.txt") }
function Dismiss-Welcome {
    # The W005-L start shows the "Welcome back" sheet (8 h offline credit). Its Continue button is tapped through adb input
    # (1080x2410 fractions 0.853, 0.777) so the capture shows the producing factory, not the modal. Evidence: <name>-after-continue.png.
    param([string] $Name)
    Start-Sleep -Seconds 2
    Adb shell input tap $TapX $TapY | Out-Null
    Start-Sleep -Seconds 3
    Save-Shot "$Name-after-continue"
}
function Save-Shot([string] $Name) { Adb shell screencap -p /sdcard/t604-shot.png | Out-Null; Adb pull /sdcard/t604-shot.png (Join-Path $OutDir "$Name.png") | Out-Null; Adb shell rm /sdcard/t604-shot.png | Out-Null }
function Log([string] $Name, [string] $Line) { Add-Content -Encoding utf8 (Join-Path $OutDir "$Name-protocol.txt") $Line; Write-Host $Line }

switch ($Phase) {
    'ColdLoad' {
        for ($i = 1; $i -le $Count; $i++) {
            Push-Set
            Adb shell input keyevent KEYCODE_SLEEP | Out-Null; Start-Sleep -Seconds 20; Wake; Start-Sleep -Seconds 2
            $st = Get-StateLine
            $r = Start-AppWait
            Log 'coldload' "cold$i state: $st | am_total_ms=$($r.AmTotalMs) am_wait_ms=$($r.AmWaitMs) loaded_after_s=$($r.LoadedAfterS) reconcile_ms=$($r.ReconcileMs)"
            Adb logcat -d | Set-Content -Encoding utf8 (Join-Path $OutDir "cold$i-logcat.txt")
            Adb shell am force-stop $Package | Out-Null
        }
    }
    'Abab' {
        $n = 0
        Adb shell dumpsys SurfaceFlinger --timestats -enable | Out-Null
        foreach ($kind in 'A', 'B', 'A', 'B') {
            $n++
            $name = "run$n-$kind"
            if ($kind -eq 'B') { Adb shell am force-stop $Package | Out-Null; Adb shell pm clear $Package | Out-Null }
            Wait-Cooldown
            if ($kind -eq 'A') { Push-Set }
            Log 'abab' "$name start: $(Get-StateLine)"
            $r = Start-AppWait
            Log 'abab' "$name launch: pid=$($r.Pid) loaded_after_s=$($r.LoadedAfterS) reconcile_ms=$($r.ReconcileMs)"
            if ($kind -eq 'A') { Dismiss-Welcome $name }
            Start-Sleep -Seconds $WarmupSeconds
            Wake
            Adb shell dumpsys SurfaceFlinger --timestats -clear | Out-Null
            $h = Start-Perfetto $name $CaptureSeconds
            $t0 = Get-Date
            Start-Sleep -Seconds ($CaptureSeconds - 2)
            Dump-Stats $name
            $win = [math]::Round(((Get-Date) - $t0).TotalSeconds, 1)
            Stop-Perfetto $h
            Log 'abab' "$name end: $(Get-StateLine) | timestats_window_s=$win | same_pid=$((Get-AppPid) -eq $r.Pid)"
            Save-Shot $name
            Dump-Pss $name
        }
        Adb shell dumpsys SurfaceFlinger --timestats -disable | Out-Null
    }
    'Sustained' {
        Adb shell dumpsys SurfaceFlinger --timestats -enable | Out-Null
        Wait-Cooldown
        Push-Set
        Log 'sustained' "start: $(Get-StateLine)"
        $r = Start-AppWait
        Log 'sustained' "launch: pid=$($r.Pid) loaded_after_s=$($r.LoadedAfterS) reconcile_ms=$($r.ReconcileMs)"
        Dismiss-Welcome 'sustained'
        Start-Sleep -Seconds $WarmupSeconds
        Wake
        Adb shell dumpsys SurfaceFlinger --timestats -clear | Out-Null
        $h = Start-Perfetto 'sustained' ($SustainedMinutes * 60)
        $t0 = Get-Date
        for ($m = 1; $m -le $SustainedMinutes; $m++) {
            for ($s = 1; $s -le 2; $s++) {
                Start-Sleep -Seconds 28
                Log 'sustained' "t=$([math]::Round(((Get-Date) - $t0).TotalSeconds))s $(Get-StateLine)"
            }
            Dump-Stats ('sustained-min{0:D2}' -f $m)
            Adb shell dumpsys SurfaceFlinger --timestats -clear | Out-Null
            Wake
        }
        Stop-Perfetto $h
        Log 'sustained' "end: same_pid=$((Get-AppPid) -eq $r.Pid)"
        Save-Shot 'sustained-end'
        Dump-Pss 'sustained-end'
        Adb logcat -d | Set-Content -Encoding utf8 (Join-Path $OutDir 'sustained-logcat.txt')
        Adb shell dumpsys SurfaceFlinger --timestats -disable | Out-Null
    }
}
