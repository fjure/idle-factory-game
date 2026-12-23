<#
.SYNOPSIS
T632 (F007 M2 performance) device runner: per look (F006, F007-A, F007-B, F007-C) on the Pixel (authoritative) or the emulator. Dev APK with the DevTools look switch, profiler-free,
adb input only (no host input injection). Adapted from scripts/f007-t604/phone-run.ps1 and scripts/f007-c1/c1-spike-run.ps1 (same device protocol: R16, PERF-7).

.DESCRIPTION
Workload (W007-D as far as the existing dev APK allows, see reviews/performance-m2.md): the W005-L checkpoint (12 machines) pushed before each run, the look chosen through the dev
look file (IdleFactory-Dev/IdleFactory/Preferences/look-profile-dev.txt), Welcome back dismissed, a fixed adb camera path (w007d-drive.sh), 30 s warm-up, 60 s sample.
Phases (-Phase):
  Abab       -Rounds rounds over -Looks (default F006,F007-A,F007-B,F007-C: order A B C D A B C D). Each run: screen-off cool-down, state record, cold start, warm-up, sample of
             SurfaceFlinger TimeStats and (phone) a Perfetto gpu_work_period trace, then PSS and screenshots.
  ColdLoad   -Count cold starts per look (device clock, am start -W, Unity log "SetGameState: isLoading: false ... label: 0").
  Sustained  one run per look of -SustainedMinutes minutes: per-minute TimeStats windows, state every 30 s, one Perfetto trace (phone).
The phone protocol settings are set here and restored in a finally block (as in c1-spike-run.ps1). -DeviceClass emulator skips them and Perfetto.
Run under the unity,emulator,gpu leases (owner issue-828). The lease is not touched here.

Saves: every phase first copies the whole files folder of the app to <OutDir>/save-backup-<time> and stops when the copy is not complete (same number of files and bytes). It writes only to
the development folder IdleFactory-Dev, never to the player's own folder IdleFactory, and puts the development checkpoints and preferences back at the end. It never uninstalls the app and never
clears its data. A marker on the device (w007d-open.txt) stops the next run when this one could not put everything back. Install the build with the measuring tools (BuildAndroidArm64DevelopmentGles3DevTools, passed as -Apk; the script compares the installed file with it) with "adb install -r" only; when that fails because of another signature, stop: an uninstall would delete the saves.
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)] [ValidateSet('Abab', 'ColdLoad', 'Sustained')] [string] $Phase,
    [Parameter(Mandatory)] [string] $Serial,
    [Parameter(Mandatory)] [string] $OutDir,
    [Parameter(Mandatory)] [string] $SetDir,
    [Parameter(Mandatory)] [string] $Apk,
    [ValidateSet('phone', 'emulator')] [string] $DeviceClass = 'phone',
    [string[]] $Looks = @('F006', 'F007-A', 'F007-B', 'F007-C'),
    [int] $Rounds = 2,
    [int] $Count = 3,
    [int] $WarmupSeconds = 30,
    [int] $CaptureSeconds = 60,
    [int] $CooldownSeconds = 120,
    [int] $SustainedMinutes = 10,
    [int] $TapX = 918,
    [int] $TapY = 1866,
    [switch] $InApp,
    [switch] $CooldownScreenOn,
    [string] $ExtraOptions = '',
    [string] $Package = 'com.DefaultCompany.idlefactorygame',
    [string] $Activity = 'com.idlefactory.player.IdleFactoryGameActivity',
    [string] $AdbPath = (Join-Path $env:LOCALAPPDATA 'Android\Sdk\platform-tools\adb.exe')
)
$ErrorActionPreference = 'Continue'
New-Item -ItemType Directory -Force -Path $OutDir | Out-Null
$isPhone = $DeviceClass -eq 'phone'
$filesRoot = "/sdcard/Android/data/$Package/files"
$root = "$filesRoot/IdleFactory-Dev/IdleFactory"
$ckDir = "$root/Checkpoints/v2"
$prefDir = "$root/Preferences"
$marker = "$filesRoot/w007d-open.txt"
$driveLocal = Join-Path $PSScriptRoot 'w007d-drive.sh'
$perfCfg = @'
buffers { size_kb: 65536 fill_policy: DISCARD }
data_sources { config { name: "linux.ftrace" ftrace_config { ftrace_events: "power/gpu_frequency" ftrace_events: "power/gpu_work_period" ftrace_events: "gpu_mem/gpu_mem_total" } } }
data_sources { config { name: "android.power" android_power_config { battery_poll_ms: 1000 battery_counters: BATTERY_COUNTER_CAPACITY_PERCENT battery_counters: BATTERY_COUNTER_CURRENT battery_counters: BATTERY_COUNTER_VOLTAGE collect_power_rails: true } } }
duration_ms: __MS__
'@

function Adb { & $AdbPath -s $Serial @args }
function AdbText { (& $AdbPath -s $Serial @args 2>&1 | Out-String) }
function Log([string] $Name, [string] $Line) { Add-Content -Encoding utf8 (Join-Path $OutDir "$Name-protocol.txt") $Line; Write-Host $Line }
function Wake { Adb shell input keyevent KEYCODE_WAKEUP | Out-Null }
function Get-AppPid { $p = (AdbText shell pidof $Package).Trim(); if ($p -match '^\d+') { return ($p -split '\s+')[0] } else { return $null } }

function Get-StateLine {
    $b = AdbText shell dumpsys battery
    $d = AdbText shell dumpsys display
    $lvl = if ($b -match 'level: (\d+)') { $Matches[1] } else { '?' }
    $ac = if ($b -match 'AC powered: (\w+)') { $Matches[1] } else { '?' }
    $usb = if ($b -match 'USB powered: (\w+)') { $Matches[1] } else { '?' }
    $bt = if ($b -match 'temperature: (\d+)') { [double]$Matches[1] / 10 } else { '?' }
    $rr = if ($d -match 'mActiveRenderFrameRate=([\d.]+)') { $Matches[1] } else { '?' }
    $bright = (AdbText shell settings get system screen_brightness).Trim()
    $bmode = (AdbText shell settings get system screen_brightness_mode).Trim()
    $saver = (AdbText shell settings get global low_power).Trim()
    $wake = if ((AdbText shell dumpsys power) -match 'mWakefulness=(\w+)') { $Matches[1] } else { '?' }
    $line = "epoch=$([DateTimeOffset]::UtcNow.ToUnixTimeSeconds()) battery=$lvl% ac=$ac usb=$usb batt_c=$bt brightness=$bright/mode$bmode saver=$saver wake=$wake render_hz=$rr"
    if ($isPhone) {
        $t = AdbText shell dumpsys thermalservice
        $ts = if ($t -match 'Thermal Status: (\d+)') { $Matches[1] } else { '?' }
        $i0 = $t.IndexOf('Current temperatures from HAL'); if ($i0 -ge 0) { $t = $t.Substring($i0) }
        $temp = @{}
        foreach ($n in 'BIG', 'MID', 'GPU', 'soc_therm', 'VIRTUAL-SKIN-LEGACY') {
            $m = [regex]::Match($t, "mValue=([-\d.]+), mType=-?\d+, mName=$([regex]::Escape($n)),")
            $temp[$n] = if ($m.Success) { [math]::Round([double]$m.Groups[1].Value, 1) } else { '?' }
        }
        $gpuf = (AdbText shell cat /sys/class/devfreq/34f00000.gpu0/cur_freq).Trim()
        $cf = ((AdbText shell 'cat /sys/devices/system/cpu/cpu0/cpufreq/scaling_cur_freq /sys/devices/system/cpu/cpu4/cpufreq/scaling_cur_freq /sys/devices/system/cpu/cpu6/cpufreq/scaling_cur_freq 2>/dev/null') -split '\s+' | Where-Object { $_ }) -join '/'
        $line += " thermal_status=$ts BIG=$($temp.BIG) MID=$($temp.MID) GPU=$($temp.GPU) soc=$($temp.soc_therm) skin=$($temp['VIRTUAL-SKIN-LEGACY']) gpu_hz=$gpuf cpu0/4/6_khz=$cf"
    }
    $line
}
function Wait-Cooldown {
    Adb shell am force-stop $Package | Out-Null
    if ($isPhone -and -not $CooldownScreenOn) { Adb shell input keyevent KEYCODE_SLEEP | Out-Null }  # -CooldownScreenOn: app stopped, screen kept on (a secure lock screen would block the next run)
    Start-Sleep -Seconds $CooldownSeconds
    Wake
    Start-Sleep -Seconds 2
    Adb shell wm dismiss-keyguard | Out-Null
}
function Push-State([string] $Look) {
    # Fresh W005-L set and the look selection; the app has created IdleFactory-Dev/IdleFactory at its first launch (adb-created parents make the game report persistence.failed).
    Adb shell am force-stop $Package | Out-Null
    Adb shell rm -rf "$root/Checkpoints/v1" | Out-Null
    Adb shell rm -rf $ckDir | Out-Null
    Adb shell mkdir -p $ckDir | Out-Null
    foreach ($n in 'run-checkpoint.data-a.json', 'run-checkpoint.manifest-a.bin') { Adb push (Join-Path $SetDir $n) "$ckDir/$n" | Out-Null }
    Adb shell mkdir -p $prefDir | Out-Null
    if ($InApp) {
        # The in-app W007-D driver (DevTools/W007DDriver.cs) is switched on by this options file and writes w007d-result.txt beside it.
        $win = if ($Phase -eq 'Sustained') { 60 } else { $CaptureSeconds }
        $wins = if ($Phase -eq 'Sustained') { $SustainedMinutes } else { 1 }
        Adb shell "rm -f $filesRoot/w007d-result.txt; printf 'warmup=$WarmupSeconds window=$win windows=$wins $ExtraOptions' > $filesRoot/w007d.txt" | Out-Null
    }
    # Every look by its name. Without the file the game starts its shipped default, which is F007-C since PR #914, not F006.
    Adb shell "printf '$Look' > $prefDir/look-profile-dev.txt" | Out-Null
}
function Start-AppWait {
    Adb logcat -c | Out-Null
    $o = AdbText shell "date +%s.%N; am start -W -n $Package/$Activity"
    $startEpoch = [double](($o -split "`n")[0].Trim())
    $tot = if ($o -match 'TotalTime: (\d+)') { [int]$Matches[1] } else { $null }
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
    # The dev look is applied after the holder scene loaded: the world recomposes with a second "isLoading: true, label: 1" then "isLoading: false, label: 0" pair. The last gate line after a
    # 4 s settle is the playable frame with the chosen look (the first one is the shell with the shipped default).
    Start-Sleep -Seconds 4
    $log2 = AdbText logcat -d -v epoch
    $all = [regex]::Matches($log2, '(\d{10}\.\d+)[^\r\n]*SetGameState: isLoading: false, [^\r\n]*label: 0,')
    $firstLoaded = $loaded
    if ($all.Count -gt 0) { $loaded = [double]$all[$all.Count - 1].Groups[1].Value }
    [pscustomobject]@{ Pid = $procId; StartEpoch = $startEpoch; ReconcileMs = $rec; AmTotalMs = $tot; LoadedAfterS = $(if ($loaded) { [math]::Round($loaded - $startEpoch, 2) } else { $null }); FirstGateAfterS = $(if ($firstLoaded) { [math]::Round($firstLoaded - $startEpoch, 2) } else { $null }) }
}
function Wait-DriverWarm([string] $Name) {
    # InApp: the driver logs "[W007D] warmup done" when its warm-up (after the settle and the Welcome back dismissal) ends; the sample window starts there.
    for ($i = 0; $i -lt 240; $i++) {
        $l = AdbText logcat -d -s Unity:I
        if ($l -match '\[W007D\] warmup done') { Log $Name 'driver warm-up done'; return $true }
        Start-Sleep -Milliseconds 500
    }
    Log $Name 'driver warm-up marker NOT seen within 120 s'
    return $false
}
function Pull-DriverResult([string] $Name) {
    if ($InApp) { Adb pull "$filesRoot/w007d-result.txt" (Join-Path $OutDir "$Name-w007d-result.txt") | Out-Null }
}
function Start-Perfetto([string] $Name, [int] $Seconds) {
    if (-not $isPhone) { return $null }
    $cfgPath = Join-Path $OutDir "$Name-perfetto.cfg"
    $perfCfg.Replace('__MS__', [string]($Seconds * 1000)) | Set-Content -Encoding ascii $cfgPath
    $devPath = "/data/misc/perfetto-traces/$Name.pftrace"
    $p = Start-Process -FilePath $AdbPath -ArgumentList @('-s', $Serial, 'shell', "perfetto -c - --txt -o $devPath") -RedirectStandardInput $cfgPath -RedirectStandardOutput (Join-Path $OutDir "$Name-perfetto.out") -RedirectStandardError (Join-Path $OutDir "$Name-perfetto.err") -PassThru -WindowStyle Hidden
    [pscustomobject]@{ Proc = $p; Dev = $devPath; Name = $Name }
}
function Stop-Perfetto($h) {
    if (-not $h) { return }
    $null = $h.Proc.WaitForExit(90000)
    Adb pull $h.Dev (Join-Path $OutDir "$($h.Name).pftrace") | Out-Null
    Adb shell rm $h.Dev | Out-Null
}
function Dump-Stats([string] $Name) { (AdbText shell dumpsys SurfaceFlinger --timestats -dump) | Set-Content -Encoding utf8 (Join-Path $OutDir "$Name-timestats.txt") }
function Dump-Pss([string] $Name) { (AdbText shell dumpsys meminfo $Package) | Set-Content -Encoding utf8 (Join-Path $OutDir "$Name-meminfo.txt") }
function Get-MemoryLine {
    # Light per-minute reading (T664): resident pages of the app and the GPU driver's total for it. "dumpsys meminfo" walks the whole process and would itself cause a long frame inside the sample.
    $id = Get-AppPid
    $rss = if ((AdbText shell run-as $Package cat "/proc/$id/statm") -match '^\d+ (\d+)') { [long]$Matches[1] * $pageKb } else { '?' }
    $gpu = if ((AdbText shell dumpsys gpu --gpumem) -match "(?m)^Proc $id total: (\d+)") { [math]::Round([long]$Matches[1] / 1024) } else { '?' }
    "rss_kb=$rss gpu_mem_kb=$gpu"
}
function Save-Shot([string] $Name) { Adb shell screencap -p /sdcard/t632-shot.png | Out-Null; Adb pull /sdcard/t632-shot.png (Join-Path $OutDir "$Name.png") | Out-Null; Adb shell rm /sdcard/t632-shot.png | Out-Null }
function Dismiss-Welcome([string] $Name) {
    Start-Sleep -Seconds 4
    Save-Shot "$Name-welcome"
    Adb shell input tap $TapX $TapY | Out-Null
    Start-Sleep -Seconds 3
    Save-Shot "$Name-after-continue"
}
function Start-Drive([int] $Seconds) {
    Adb push $driveLocal /sdcard/w007d-drive.sh | Out-Null
    Start-Process -FilePath $AdbPath -ArgumentList @('-s', $Serial, 'shell', "sh /sdcard/w007d-drive.sh $Seconds") -WindowStyle Hidden -RedirectStandardOutput (Join-Path $OutDir 'drive.out') -RedirectStandardError (Join-Path $OutDir 'drive.err') -PassThru
}
function Stop-Drive($proc) {
    if ($proc -and -not $proc.HasExited) { $null = $proc.WaitForExit(20000); if (-not $proc.HasExited) { Stop-Process -Id $proc.Id -Force } }
}
function Get-LookLogLines { ((AdbText logcat -d -s Unity) -split "`r?`n" | Where-Object { $_ -match 'look|Look|profile|Profile|E Unity|Exception' } | Select-Object -First 20) -join ' || ' }

function Get-DeviceFiles([string] $Path) {
    # "count bytes" of all files below the folder on the device.
    ((AdbText shell "if [ -d $Path ]; then find $Path -type f -exec stat -c %s {} + | awk '{n++; s+=`$1} END {print n+0, s+0}'; else echo 0 0; fi").Trim())
}
function Get-LocalFiles([string] $Path) {
    $m = @(Get-ChildItem -LiteralPath $Path -Recurse -File -Force -ErrorAction SilentlyContinue) | Measure-Object -Property Length -Sum
    "$($m.Count) $([long]$m.Sum)"
}
function Backup-Saves {
    $installed = AdbText shell pm list packages $Package
    if ($installed -notmatch [regex]::Escape("package:$Package")) { throw "the app $Package is not installed on $Serial" }
    # Only the development build keeps its saves in IdleFactory-Dev. A release build would play on in the player's own folder.
    if ((AdbText shell dumpsys package $Package) -notmatch '(?m)^\s*(pkgFlags|flags)=\[[^\]]*\bDEBUGGABLE\b') { throw "the installed app is not the development build; nothing was changed" }
    if (-not $Apk -or -not (Test-Path -LiteralPath $Apk -PathType Leaf)) { throw "the build '$Apk' does not exist; nothing was changed" }
    # A development build without the measuring tools would play on the player's save as well, so the installed file must be exactly the build that was meant.
    $path = [regex]::Match((AdbText shell pm path $Package), 'package:(\S+base\.apk)').Groups[1].Value
    $onDevice = [regex]::Match((AdbText shell sha256sum $path), '^\s*([0-9a-f]{64})').Groups[1].Value
    if (-not $path -or $onDevice -ne (Get-FileHash -Algorithm SHA256 -LiteralPath $Apk).Hash.ToLowerInvariant()) { throw "the installed app is not $Apk; nothing was changed" }
    if ((AdbText shell "ls -d $filesRoot && echo READABLE") -notmatch 'READABLE') { throw "the folder $filesRoot cannot be read (start the app once first); nothing was changed" }
    Adb shell am force-stop $Package | Out-Null
    # Left behind by a run that ended before it put the saves and settings back: a second run would take the test state for the original.
    if ((AdbText shell "[ -e $marker ] && cat $marker") -match 'copy=(.+)') { throw "an earlier run did not put everything back. Put back the development saves from $($Matches[1].Trim()) and the settings in the file phone-settings-original-<phase>.txt beside it, then delete $marker on the device; nothing was changed" }
    $dir = Join-Path $OutDir ("save-backup-" + (Get-Date -Format 'yyyyMMdd-HHmmss'))
    New-Item -ItemType Directory -Force -Path $dir | Out-Null
    $device = Get-DeviceFiles $filesRoot
    if ($device -notmatch '^\d+ \d+$') { throw "the files of $Package cannot be read; nothing was changed ('$device')" }
    if ($device -ne '0 0') { Adb pull "$filesRoot/." $dir | Out-Null }
    $local = Get-LocalFiles $dir
    if ($local -ne $device) { throw "the copy of the saves is not complete (device '$device', copy '$local'); nothing was changed" }
    Adb shell "printf 'copy=%s' '$((Resolve-Path -LiteralPath $dir).Path.Replace('\', '/'))' > $marker" | Out-Null
    if ((AdbText shell cat $marker) -notmatch 'copy=') { throw "the marker $marker cannot be written; nothing was changed" }
    Log 'setup' "saves copied to ${dir}: files and bytes $local"
    $dir
}
function Restore-DevSaves([string] $Backup) {
    Adb shell am force-stop $Package | Out-Null
    Adb shell "rm -rf $ckDir $prefDir/look-profile-dev.txt $filesRoot/w007d.txt $filesRoot/w007d-result.txt" | Out-Null
    $bad = @()
    foreach ($sub in 'Checkpoints/v1', 'Checkpoints/v2', 'Preferences') {
        $from = Join-Path $Backup "IdleFactory-Dev/IdleFactory/$sub"
        if (Test-Path -LiteralPath $from) {
            Adb shell mkdir -p "$root/$sub" | Out-Null
            Adb push "$from/." "$root/$sub/" | Out-Null
            foreach ($file in Get-ChildItem -LiteralPath $from -Recurse -File -Force) {
                $rel = $file.FullName.Substring((Resolve-Path -LiteralPath $from).Path.Length + 1).Replace('\', '/')
                if ((AdbText shell stat -c %s "$root/$sub/$rel").Trim() -ne [string]$file.Length) { $bad += "$sub/$rel" }
            }
        }
    }
    if (Test-Path -LiteralPath (Join-Path $Backup 'w007d.txt')) { Adb push (Join-Path $Backup 'w007d.txt') "$filesRoot/w007d.txt" | Out-Null }
    if ($bad.Count -gt 0) { Log 'setup' "RESTORE NOT COMPLETE: $($bad -join ', '). The full copy is in $Backup; do not start another run before it is put back"; throw "the development saves were not put back completely; the full copy is in $Backup" }
    $own = Get-DeviceFiles "$filesRoot/IdleFactory"
    $kept = Get-LocalFiles (Join-Path $Backup 'IdleFactory')
    Log 'setup' "development saves put back; the player's own folder: before '$kept', now '$own' -> $(if ($own -eq $kept) { 'unchanged' } else { 'CHANGED, restore it from the copy' })"
}

$phoneSettings = @(
    @('global', 'low_power', '0'), @('system', 'screen_brightness_mode', '0'), @('system', 'screen_brightness', '128'),
    @('system', 'peak_refresh_rate', '60.0'), @('system', 'min_refresh_rate', '60.0'), @('system', 'screen_off_timeout', $null)
)
$originalSettings = @{}
function Get-PhoneSetting([string] $Namespace, [string] $Key) { (AdbText shell settings get $Namespace $Key).Trim() }
function Save-PhoneSettings([string] $File) { $phoneSettings | ForEach-Object { "{0}.{1}={2}" -f $_[0], $_[1], (Get-PhoneSetting $_[0] $_[1]) } | Set-Content -Encoding utf8 (Join-Path $OutDir $File) }
function Restore-PhoneSettings {
    foreach ($entry in $phoneSettings) {
        $key = "$($entry[0]).$($entry[1])"
        if (-not $originalSettings.ContainsKey($key)) { continue }
        $value = $originalSettings[$key]
        if ($value -eq 'null' -or [string]::IsNullOrEmpty($value)) { Adb shell settings delete $entry[0] $entry[1] | Out-Null } else { Adb shell settings put $entry[0] $entry[1] $value | Out-Null }
    }
    Save-PhoneSettings "phone-settings-restored-$Phase.txt"
}

$saves = @(Backup-Saves)[-1]
try {
    if ($isPhone) {
        Save-PhoneSettings "phone-settings-original-$Phase.txt"
        foreach ($entry in $phoneSettings) { $originalSettings["$($entry[0]).$($entry[1])"] = Get-PhoneSetting $entry[0] $entry[1] }
        foreach ($entry in $phoneSettings) { if ($null -ne $entry[2]) { Adb shell settings put $entry[0] $entry[1] $entry[2] | Out-Null } }
        # The in-app driver sends no input, so the screen would time out in the long runs (observed 2026-12-09: 30 to 56 s app pauses in the sustained series). Stay awake while on AC power.
        if ($InApp) { Adb shell svc power stayon true | Out-Null; Adb shell settings put system screen_off_timeout 1800000 | Out-Null }
    }
    $pageKb = [int](AdbText shell getconf PAGE_SIZE).Trim() / 1024
    $uid = ''
    $uidMatch = [regex]::Match((AdbText shell pm list packages -U), [regex]::Escape($Package) + ' uid:(\d+)')
    if ($uidMatch.Success) { $uid = $uidMatch.Groups[1].Value }
    Log 'setup' "phase=$Phase device=$DeviceClass serial=$Serial package=$Package uid=$uid looks=$($Looks -join ',') rounds=$Rounds"
    Adb shell dumpsys SurfaceFlinger --timestats -enable | Out-Null

    switch ($Phase) {
        'Abab' {
            $n = 0
            for ($round = 1; $round -le $Rounds; $round++) {
                foreach ($look in $Looks) {
                    $n++
                    $name = ('run{0:D2}-{1}' -f $n, $look)
                    Wait-Cooldown
                    Push-State $look
                    Log 'abab' "$name start: $(Get-StateLine)"
                    $r = Start-AppWait
                    Log 'abab' "$name launch: pid=$($r.Pid) loaded_after_s=$($r.LoadedAfterS) reconcile_ms=$($r.ReconcileMs) am_total_ms=$($r.AmTotalMs)"
                    if ($InApp) { $drive = $null; [void](Wait-DriverWarm $name) } else {
                    Dismiss-Welcome $name
                    $drive = Start-Drive ($WarmupSeconds + $CaptureSeconds + 6)
                    Start-Sleep -Seconds ($WarmupSeconds - 7)
                    }
                    Wake
                    Adb shell dumpsys SurfaceFlinger --timestats -clear | Out-Null
                    $h = Start-Perfetto $name $CaptureSeconds
                    $t0 = Get-Date
                    Start-Sleep -Seconds ($CaptureSeconds - 2)
                    Dump-Stats $name
                    $win = [math]::Round(((Get-Date) - $t0).TotalSeconds, 1)
                    Stop-Perfetto $h
                    Log 'abab' "$name end: $(Get-StateLine) | timestats_window_s=$win | same_pid=$((Get-AppPid) -eq $r.Pid)"
                    if ($InApp) { Start-Sleep -Seconds 4 }
                    Pull-DriverResult $name
                    Save-Shot $name
                    Dump-Pss $name
                    Log 'abab' "$name unity-log: $(Get-LookLogLines)"
                    Stop-Drive $drive
                }
            }
        }
        'ColdLoad' {
            foreach ($look in $Looks) {
                for ($i = 1; $i -le $Count; $i++) {
                    Push-State $look
                    if ($isPhone -and -not $CooldownScreenOn) { Adb shell input keyevent KEYCODE_SLEEP | Out-Null }
                    Start-Sleep -Seconds 20; Wake; Start-Sleep -Seconds 2
                    $st = Get-StateLine
                    $r = Start-AppWait
                    Log 'coldload' "$look cold${i}: am_total_ms=$($r.AmTotalMs) loaded_after_s=$($r.LoadedAfterS) first_gate_after_s=$($r.FirstGateAfterS) reconcile_ms=$($r.ReconcileMs) | $st"
                    Adb shell am force-stop $Package | Out-Null
                }
            }
        }
        'Sustained' {
            foreach ($look in $Looks) {
                $name = "sustained-$look"
                Wait-Cooldown
                Push-State $look
                Log $name "start: $(Get-StateLine)"
                $r = Start-AppWait
                Log $name "launch: pid=$($r.Pid) loaded_after_s=$($r.LoadedAfterS) reconcile_ms=$($r.ReconcileMs)"
                if ($InApp) { $drive = $null; [void](Wait-DriverWarm $name) } else {
                Dismiss-Welcome $name
                $drive = Start-Drive ($WarmupSeconds + $SustainedMinutes * 60 + 10)
                Start-Sleep -Seconds ($WarmupSeconds - 7)
                }
                Wake
                Log $name "memory at the start: $(Get-MemoryLine)"
                Adb shell dumpsys SurfaceFlinger --timestats -clear | Out-Null
                $h = Start-Perfetto $name ($SustainedMinutes * 60)
                $t0 = Get-Date
                for ($m = 1; $m -le $SustainedMinutes; $m++) {
                    for ($s = 1; $s -le 2; $s++) {
                        Start-Sleep -Seconds 28
                        Log $name "t=$([math]::Round(((Get-Date) - $t0).TotalSeconds))s $(Get-StateLine)"
                    }
                    Dump-Stats ("$name-min{0:D2}" -f $m)
                    Log $name "memory after minute ${m}: $(Get-MemoryLine)"
                    Adb shell dumpsys SurfaceFlinger --timestats -clear | Out-Null
                    Wake
                }
                Stop-Perfetto $h
                Log $name "end: same_pid=$((Get-AppPid) -eq $r.Pid)"
                Pull-DriverResult $name
                Save-Shot "$name-end"
                Dump-Pss "$name-end"
                Adb logcat -d | Set-Content -Encoding utf8 (Join-Path $OutDir "$name-logcat.txt")
                Stop-Drive $drive
            }
        }
    }
    Adb shell dumpsys SurfaceFlinger --timestats -disable | Out-Null
    Adb shell am force-stop $Package | Out-Null
    Adb shell rm /sdcard/w007d-drive.sh | Out-Null
    Log 'setup' "done; decode traces: python -I scripts/f007-t604/pftrace-gpu.py <run>.pftrace --uid $uid"
}
finally {
    if ($isPhone -and $InApp) { Adb shell svc power stayon false | Out-Null }
    if ($isPhone -and $originalSettings.Count -gt 0) { Restore-PhoneSettings }
    Restore-DevSaves $saves
    Adb shell rm -f $marker | Out-Null
}
