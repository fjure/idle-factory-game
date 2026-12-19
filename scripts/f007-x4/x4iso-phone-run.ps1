<#
.SYNOPSIS
F007-X5 rendering-cost isolation (SPIKE ONLY): Pixel runs of the X4 slice APK as a named matrix of configurations (addendum 3 and 6), ABAB interleaved, with one
results table.

.DESCRIPTION
Same device protocol as scripts/f007-x4/x4slice-phone-run.ps1 (PERF-7: battery saver off, brightness 128 manual, 60 Hz fixed, stay on; settings restored in a
finally block; adb only, no host input): per run the app is force-stopped, the phone cools down with the screen on, the configuration's keys are pushed to
files/x4slice-cmd.txt, the app is cold-started, the driver warms up (marker "X4SLICE warmup-done"), then a capture window runs with SurfaceFlinger TimeStats and a
Perfetto power/gpu_work_period trace (decoded by scripts/f007-t604/pftrace-gpu.py: per 16.667 ms bin mean/p50/p95/p99 of GPU busy time), the driver's own result
line (frame times, over-25/33/50 ms counts, SetPass/draw/batch/triangle counters, GC), its self-describing configuration echo, 30 s window means, the list of
frames over 33 ms, meminfo, a screenshot and state lines (thermal, SoC temperature, battery).

-Matrix is a .tsv (header: name, keys, optional capture, warmup, note; keys are "key=value;key=value", lines starting with # are skipped) or a .json array of
{ name, keys (object or string), capture, warmup }. Keys are the X4IsoConfig keys of the driver (shadows, shadowres, shadowdist, casters, addlights, addlightmode,
normal, orm, lod, mat, machines, anim, msaa, hdr, renderscale, style); an empty keys cell is the as-measured Soft configuration. -Repeats N runs the whole list N
times in the order A B C ... A B C ... (cycle by cycle, never AABB) so thermal and background drift spread over every configuration. matrix-results.tsv gets one
row per run, appended as the run ends, so a stopped session keeps its rows. -FromRun N resumes the order at run N (the run numbers stay stable).

Run under the unity,emulator,gpu leases (the parent's); this script never touches a lease. -DryRun prints the run order and the command files without adb.
.EXAMPLE
powershell -NoProfile -File scripts/f007-x4/x4iso-phone-run.ps1 -Serial <serial> -OutDir test-results/x5-iso/a -Matrix scripts/f007-x4/x4iso-matrix.tsv -Repeats 2
powershell -NoProfile -File scripts/f007-x4/x4iso-phone-run.ps1 -Serial <serial> -OutDir test-results/x5-iso/sustained -Matrix scripts/f007-x4/x4iso-sustained.tsv -Repeats 1 -CooldownSeconds 120
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)] [string] $Serial,
    [Parameter(Mandatory)] [string] $OutDir,
    [Parameter(Mandatory)] [string] $Matrix,
    [int] $Repeats = 2,
    [int] $WarmupSeconds = 20,
    [int] $CaptureSeconds = 45,
    [int] $CooldownSeconds = 45,
    [int] $FromRun = 1,
    [string] $Only = '',
    [switch] $DryRun,
    [switch] $SchedTrace,
    [string] $ExpectedApk = (Join-Path $PSScriptRoot '..\..\Builds\apk\F007-x4slice-dev-gles3.apk'),
    [string] $Package = 'com.DefaultCompany.idlefactorygame',
    [string] $Activity = 'com.idlefactory.player.IdleFactoryGameActivity',
    [string] $AdbPath = (Join-Path $env:LOCALAPPDATA 'Android\Sdk\platform-tools\adb.exe'),
    [string] $PythonPath = 'python',
    [string] $GpuDecoder = ''
)
$ErrorActionPreference = 'Continue'
if (-not $GpuDecoder) { $GpuDecoder = Join-Path (Split-Path -Parent $MyInvocation.MyCommand.Path) '..\f007-t604\pftrace-gpu.py' }
New-Item -ItemType Directory -Force -Path $OutDir | Out-Null
$ci = [Globalization.CultureInfo]::InvariantCulture
$filesRoot = "/sdcard/Android/data/$Package/files"
$perfCfg = @'
buffers { size_kb: 65536 fill_policy: DISCARD }
data_sources { config { name: "linux.ftrace" ftrace_config { ftrace_events: "power/gpu_frequency" ftrace_events: "power/gpu_work_period" ftrace_events: "gpu_mem/gpu_mem_total" } } }
duration_ms: __MS__
'@

# ------------------------------------------------------------------ matrix
function ConvertTo-KeyList($keys) {
    if ($null -eq $keys) { return @() }
    if ($keys -is [string]) { return @(($keys -split '[;\s]+') | Where-Object { $_ -match '=' }) }
    return @($keys.PSObject.Properties | ForEach-Object { "$($_.Name)=$($_.Value)" })
}
function Read-Matrix([string] $Path) {
    $rows = @()
    if ($Path -match '\.json$') {
        foreach ($o in (Get-Content -Raw $Path | ConvertFrom-Json)) {
            $rows += [pscustomobject]@{ Name = [string]$o.name; Keys = (ConvertTo-KeyList $o.keys); Capture = [int]($o.capture); Warmup = [int]($o.warmup) }
        }
    }
    else {
        $lines = Get-Content $Path | Where-Object { $_.Trim() -ne '' -and -not $_.TrimStart().StartsWith('#') }
        $head = $lines[0].Split("`t")
        foreach ($l in $lines | Select-Object -Skip 1) {
            $c = $l.Split("`t")
            $o = @{}
            for ($i = 0; $i -lt $head.Count; $i++) { $o[$head[$i].Trim()] = if ($i -lt $c.Count) { $c[$i].Trim() } else { '' } }
            $cap = 0; [void][int]::TryParse([string]$o['capture'], [ref]$cap)
            $wu = 0; [void][int]::TryParse([string]$o['warmup'], [ref]$wu)
            $rows += [pscustomobject]@{ Name = $o['name']; Keys = (ConvertTo-KeyList $o['keys']); Capture = $cap; Warmup = $wu }
        }
    }
    foreach ($r in $rows) { if ($r.Name -notmatch '^[A-Za-z0-9._+-]+$') { throw "bad configuration name '$($r.Name)' (letters, digits, . _ + - only)" } }
    $dupes = $rows | Group-Object Name | Where-Object Count -gt 1
    if ($dupes) { throw "duplicate configuration names: $($dupes.Name -join ', ')" }
    return $rows
}
$configs = @(Read-Matrix $Matrix)
if ($Only) { $configs = @($configs | Where-Object { $_.Name -like $Only }) }
if ($configs.Count -eq 0) { throw "no configurations in $Matrix (Only='$Only')" }
$order = @()
for ($rep = 1; $rep -le $Repeats; $rep++) { foreach ($c in $configs) { $order += [pscustomobject]@{ Cycle = $rep; Config = $c } } }

function Command-Text($c) {
    $cap = if ($c.Capture -gt 0) { $c.Capture } else { $CaptureSeconds }
    $wu = if ($c.Warmup -gt 0) { $c.Warmup } else { $WarmupSeconds }
    $lines = @("name=$($c.Name)") + $c.Keys + @("warmup=$wu", "sample=$cap")
    return (($lines -join "`n") + "`n"), $cap, $wu
}

if ($DryRun) {
    $n = 0
    foreach ($o in $order) {
        $n++
        $text, $cap, $wu = Command-Text $o.Config
        "run{0:D3} cycle{1} {2}: {3} (warmup {4} s, capture {5} s)" -f $n, $o.Cycle, $o.Config.Name, ($o.Config.Keys -join ' '), $wu, $cap
    }
    $total = ($order | ForEach-Object { $t, $c2, $w2 = Command-Text $_.Config; $c2 + $w2 + $CooldownSeconds + 25 } | Measure-Object -Sum).Sum
    "{0} runs, about {1:N0} min (cool-down {2} s, app start and pulls about 25 s per run)" -f $order.Count, ($total / 60), $CooldownSeconds
    return
}

# ------------------------------------------------------------------ adb helpers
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
function Push-Command([string] $Text) {
    $tmp = Join-Path $OutDir 'x4slice-cmd.txt'
    [IO.File]::WriteAllText($tmp, $Text)
    Adb push $tmp "$filesRoot/x4slice-cmd.txt" | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'Cannot install the measurement configuration' }
}
function Start-App {
    Adb logcat -c | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'Cannot clear old markers' }
    Adb shell am start -W -n "$Package/$Activity" | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'Cannot start the measurement build' }
}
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
    $null = $p.Handle   # keep ExitCode readable after WaitForExit in PowerShell 5.1
    [pscustomobject]@{ Proc = $p; Dev = $devPath; Name = $Name }
}
function Stop-Perfetto($h) {
    if (!$h.Proc.WaitForExit(90000) -or $h.Proc.ExitCode -ne 0) { throw "Perfetto failed for $($h.Name)" }
    Adb pull $h.Dev (Join-Path $OutDir "$($h.Name).pftrace") | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "Cannot retrieve trace for $($h.Name)" }
    Adb shell rm $h.Dev | Out-Null
}
function Save-Shot([string] $Name) { Adb shell screencap -p /sdcard/x4slice-shot.png | Out-Null; Adb pull /sdcard/x4slice-shot.png (Join-Path $OutDir "$Name.png") | Out-Null; Adb shell rm /sdcard/x4slice-shot.png | Out-Null }

function Pick([string] $Text, [string] $Pattern) { $m = [regex]::Match($Text, $Pattern); if ($m.Success) { $m.Groups[1].Value } else { '' } }
$resultsPath = Join-Path $OutDir 'matrix-results.tsv'
$columns = @('run', 'cycle', 'name', 'keys', 'capture_s', 'frames', 'frameMs_mean', 'frameMs_p50', 'frameMs_p95', 'frameMs_p99', 'frameMs_max', 'over25', 'over33', 'over50',
    'gpu_mean_ms', 'gpu_p50_ms', 'gpu_p95_ms', 'gpu_p99_ms', 'gpu_max_ms', 'gpu_busy_pct', 'gpu_periods', 'ftmGpu_p50', 'setPass', 'drawCalls', 'batches', 'casters', 'tris', 'gc_mean', 'gc_max',
    'soc_start', 'soc_end', 'thermal_end', 'state_end', 'config_echo', 'driver_result_seen')
if (-not (Test-Path $resultsPath)) { ($columns -join "`t") | Set-Content -Encoding utf8 $resultsPath }

function Add-ResultRow($o, [string] $Name, [string] $RunName, [int] $Cap, [string] $StartState, [string] $EndState, [string] $Uid) {
    $driver = Get-Content (Join-Path $OutDir "$RunName-driver.txt") -Raw -ErrorAction SilentlyContinue
    $res = ([regex]::Matches($driver, 'X4SLICE result[^\r\n]*') | Select-Object -Last 1).Value
    $echo = ([regex]::Matches($driver, 'X4SLICE (?:cfg|config) [^\r\n]*') | Select-Object -Last 1).Value
    if ($echo) { $echo = ($echo -replace '^.*X4SLICE (?:cfg|config) ', '') }
    $g = @{}
    $pf = Join-Path $OutDir "$RunName.pftrace"
    if ((Test-Path $pf) -and $Uid) {
        $json = (& $PythonPath -I $GpuDecoder $pf --uid $Uid 2>&1 | Out-String).Trim()
        try {
            $j = $json | ConvertFrom-Json
            $g = @{ mean = $j.gpu_ms_per_bin.mean; p50 = $j.gpu_ms_per_bin.p50; p95 = $j.gpu_ms_per_bin.p95; p99 = $j.gpu_ms_per_bin.p99; max = $j.gpu_ms_per_bin.max; busy = $j.gpu_busy_percent_of_window; periods = $j.periods }
            $json | Set-Content -Encoding utf8 (Join-Path $OutDir "$RunName-gpu.json")
        }
        catch { Log "$RunName GPU decode failed: $json" }
    }
    if (!$res -or !$echo -or $echo -notmatch ('^name=' + [regex]::Escape($Name) + ' ') -or
        $driver -match 'COMMAND ERRORS' -or $g.periods -le 0 -or $null -eq $g.mean) {
        throw "Invalid driver or GPU evidence for $RunName"
    }
    if ($echo -notmatch 'recorders valid gc=True\b' -or $res -notmatch 'gcPerFrame mean=\d+(\.\d+)? max=\d+') {
        throw "Missing allocation evidence for $RunName"
    }
    # Validate controls for sustained and probe runs as well as still comparisons.
    if ($echo) {
        $actualKeys = ($echo -split ' \| ')[0] -split ' '
        foreach ($requested in (@($o.Config.Keys) + "sample=$Cap")) {
            $canonical = $requested -replace '^stills=(true|1)$', 'stills=on'
            if ($actualKeys -notcontains $canonical) { throw "Unexpected configuration for $RunName ($requested)" }
        }
        if ($echo -notmatch 'reflectionErrors=none' -or $res -notmatch ' frames=[1-9]') { throw "Incomplete counters for $RunName" }
    }
    $soc0 = Pick $StartState 'soc=([\d.?]+)'; $soc1 = Pick $EndState 'soc=([\d.?]+)'; $th = Pick $EndState 'thermal_status=(\d+)'
    $row = @($RunName.Substring(3, 3), $o.Cycle, $Name, ($o.Config.Keys -join ';'), $Cap,
        (Pick $res ' frames=(\d+)'), (Pick $res 'frameMsMean=([\d.]+)'), (Pick $res 'frameMs p50=([\d.]+)'), (Pick $res ' p95=([\d.]+)'), (Pick $res ' p99=([\d.]+) max'), (Pick $res ' max=([\d.]+) ftm'),
        (Pick $res 'over25=(\d+)'), (Pick $res 'over33=(\d+)'), (Pick $res 'over50=(\d+)'),
        $g.mean, $g.p50, $g.p95, $g.p99, $g.max, $g.busy, $g.periods, (Pick $res 'ftmGpuMs p50=([\d.]+)'),
        (Pick $res 'setPass mean=([\d.]+)'), (Pick $res 'drawCalls mean=([\d.]+)'), (Pick $res 'batches mean=([\d.]+)'), (Pick $res 'casters mean=([\d.]+)'), (Pick $res 'tris mean=([\d.]+)'),
        (Pick $res 'gcPerFrame mean=([\d.]+)'), (Pick $res ' max=(\d+) setPass'), $soc0, $soc1, $th, $EndState, $echo, [string]([bool]$res))
    ($row | ForEach-Object { ([string]$_) -replace "[`t`r`n]", ' ' }) -join "`t" | Add-Content -Encoding utf8 $resultsPath
}

function Receive-Stills([string] $ConfigName, [string] $RunName) {
    foreach ($view in 'phone', 'close') {
        $remote = "$filesRoot/x4still-$ConfigName-$view.png"
        $local = Join-Path $OutDir "$RunName-still-$view.png"
        # Android writes screenshots asynchronously. A partial PNG has no complete IEND trailer.
        $deadline = [DateTime]::UtcNow.AddSeconds(15)
        $complete = $false
        do {
            Start-Sleep -Milliseconds 500
            Adb pull $remote $local 2>$null | Out-Null
            if ($LASTEXITCODE -ne 0) { continue }
            $bytes = [IO.File]::ReadAllBytes($local)
            if ($bytes.Length -gt 20 -and [BitConverter]::ToString($bytes, $bytes.Length - 8) -eq '49-45-4E-44-AE-42-60-82') {
                Adb shell rm -f $remote | Out-Null
                $complete = $true
                break
            }
        } while ([DateTime]::UtcNow -lt $deadline)
        if (!$complete) { throw "Missing or incomplete still $remote for $RunName" }
    }
}

# ------------------------------------------------------------------ run
$phoneSettings = @(@('global', 'low_power', '0'), @('system', 'screen_brightness_mode', '0'), @('system', 'screen_brightness', '128'),
    @('system', 'peak_refresh_rate', '60.0'), @('system', 'min_refresh_rate', '60.0'), @('system', 'screen_off_timeout', '1800000'))
$phoneSettings += ,@('global', 'stay_on_while_plugged_in', '7')
$original = @{}
$expectedHash = (Get-FileHash -LiteralPath $ExpectedApk -Algorithm SHA256 -ErrorAction Stop).Hash
Copy-Item $Matrix (Join-Path $OutDir (Split-Path $Matrix -Leaf)) -Force
try {
    foreach ($e in $phoneSettings) {
        $value = (AdbText shell settings get $e[0] $e[1]).Trim()
        if (!$value -or $LASTEXITCODE -ne 0) { throw "Cannot read original setting $($e[1])" }
        $original["$($e[0]).$($e[1])"] = $value
    }
    ($original.GetEnumerator() | ForEach-Object { "$($_.Key)=$($_.Value)" }) | Set-Content -Encoding utf8 (Join-Path $OutDir 'phone-settings-original.txt')
    foreach ($e in $phoneSettings) {
        Adb shell settings put $e[0] $e[1] $e[2] | Out-Null
        if ($LASTEXITCODE -ne 0) { throw "Cannot apply setting $($e[1])" }
    }
    Adb shell input keyevent KEYCODE_WAKEUP | Out-Null
    $uidMatch = [regex]::Match((AdbText shell pm list packages -U), [regex]::Escape($Package) + ' uid:(\d+)')
    $uid = if ($uidMatch.Success) { $uidMatch.Groups[1].Value } else { '' }
    $apkHash = ((AdbText shell "sha256sum `$(pm path $Package | sed 's/package://')") -split '\s+')[0]
    if (!$uid -or $apkHash -ne $expectedHash) { throw 'Missing package UID or installed APK differs from ExpectedApk' }
    Log "setup serial=$Serial package=$Package uid=$uid apk_sha256=$apkHash matrix=$Matrix configs=$($configs.Count) repeats=$Repeats runs=$($order.Count) from=$FromRun warmup=$WarmupSeconds capture=$CaptureSeconds cooldown=$CooldownSeconds order=ABAB(cycle by cycle)"
    Adb shell dumpsys SurfaceFlinger --timestats -enable | Out-Null

    $n = 0
    foreach ($o in $order) {
        $n++
        if ($n -lt $FromRun) { continue }
        $text, $cap, $wu = Command-Text $o.Config
        $name = ('run{0:D3}-c{1}-{2}' -f $n, $o.Cycle, $o.Config.Name)
        Adb shell am force-stop $Package | Out-Null
        Start-Sleep -Seconds $CooldownSeconds
        Adb shell input keyevent KEYCODE_WAKEUP | Out-Null
        Push-Command $text
        $stills = [bool](@($o.Config.Keys) -match '^stills=(on|true|1)$')
        if ($stills) {
            Adb shell touch "$filesRoot/x4still.hold" | Out-Null
            if ($LASTEXITCODE -ne 0) { throw "Cannot defer screenshots until after Perfetto" }
            # A previous interrupted cycle must never supply this cycle's comparison.
            foreach ($view in 'phone', 'close') {
                Adb shell rm -f "$filesRoot/x4still-$($o.Config.Name)-$view.png" | Out-Null
                if ($LASTEXITCODE -ne 0) { throw "Cannot clear previous $view still" }
            }
        }
        $text | Set-Content -Encoding utf8 (Join-Path $OutDir "$name-cmd.txt")
        $startState = Get-StateLine
        Log "$name start: $startState keys=[$($o.Config.Keys -join ' ')]"
        Start-App
        if (-not (Wait-Marker 'X4SLICE warmup-done' ($wu + 60))) { throw "$name warm-up marker NOT seen" }
        Adb shell dumpsys SurfaceFlinger --timestats -clear | Out-Null
        $h = Start-Perfetto $name $cap
        $waited = 0
        while ($waited -lt ($cap - 2)) {
            $step = [Math]::Min(60, $cap - 2 - $waited)
            Start-Sleep -Seconds $step
            $waited += $step
            if ($cap -ge 180 -and $waited -lt ($cap - 2)) { Log "$name t+${waited}s: $(Get-StateLine)" }
        }
        (AdbText shell dumpsys SurfaceFlinger --timestats -dump) | Set-Content -Encoding utf8 (Join-Path $OutDir "$name-timestats.txt")
        Stop-Perfetto $h
        if (!(Wait-Marker 'X4SLICE result' 40)) { throw "Missing result for $name" }
        ((AdbText logcat -d -s Unity:I) -split "`r?`n" | Where-Object { $_ -match 'X4SLICE|Exception|Error' }) | Set-Content -Encoding utf8 (Join-Path $OutDir "$name-driver.txt")
        (AdbText shell dumpsys meminfo $Package) | Set-Content -Encoding utf8 (Join-Path $OutDir "$name-meminfo.txt")
        Save-Shot $name
        $endState = Get-StateLine
        Add-ResultRow $o $o.Config.Name $name $cap $startState $endState $uid
        if ($stills) {
            Adb shell rm -f "$filesRoot/x4still.hold" | Out-Null
            if ($LASTEXITCODE -ne 0) { throw "Cannot release screenshots for $name" }
            Receive-Stills $o.Config.Name $name
        }
        Log "$name end: $endState"
    }
}
finally {
    if ($stills) { Adb shell rm -f "$filesRoot/x4still.hold" | Out-Null }
    foreach ($e in $phoneSettings) {
        if (!$original.ContainsKey("$($e[0]).$($e[1])")) { continue }
        $v = $original["$($e[0]).$($e[1])"]
        if ($v -eq 'null' -or [string]::IsNullOrEmpty($v)) { Adb shell settings delete $e[0] $e[1] | Out-Null } else { Adb shell settings put $e[0] $e[1] $v | Out-Null }
    }
    Adb shell am force-stop $Package | Out-Null
    $restored = foreach ($e in $phoneSettings) { "$($e[0]).$($e[1])=$((AdbText shell settings get $e[0] $e[1]).Trim())" }
    $restored | Set-Content -Encoding utf8 (Join-Path $OutDir 'phone-settings-restored.txt')
    if ($original.Count -eq $phoneSettings.Count -and (Compare-Object @($original.GetEnumerator() | ForEach-Object { "$($_.Key)=$($_.Value)" }) $restored)) {
        throw "Phone settings differ after restoration. Check phone-settings-restored.txt"
    }
}
