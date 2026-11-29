# F007 Pixel baseline of the F006 look (T604)

Performance Engineer (Medium tier), Test/QA lens, 2026-11-29. Issue #801. Covers FR-014, FR-032, SC-011, PERF-1, PERF-7, PERF-9, OD7-1. This closes F006 PERF-9: the F006 parent cites this record for the physical-device baseline.

**Every number below is a dev build, measured on one device and one session (exploratory, FR-027). None is a release-build or SC-011 number.** SC-011 is measured on release builds at M5/M6.

## 1. Subject, device, build

| Item | Value |
|---|---|
| Code | `main` at `ce93b47e` (code identical to the T601 build base `9f9ab331`; the diff between them is docs and specs only) |
| Build | Development, IL2CPP, ARM64, OpenGL ES 3 only, profiler autoconnect off (`-noProfilerAutoconnect`), 46,768,774 B, SHA-256 `d8d388f1dbb0fba9d8c4489f48b49591abe0af34d93d34faeff6dc3c33b44ce8`. The T601 APK was reused (no rebuild, no Unity run in T604). Overlay and DevTools update were not enabled. |
| Device | Google Pixel 11 Pro, Android 17, Tensor G6, PowerVR CXTP-48-1536 MC1, 1080 x 2410 (record: `devices-f007.md`). GLES runs on ANGLE over Vulkan, so timings include ANGLE's translation cost. |
| Workload | **W005-L** (12 machines running, the committed device checkpoint set pushed before each run, 8 h offline credit, Welcome-back sheet dismissed with `adb shell input tap`; evidence `run1-A-after-continue.png`). The visual is the F006 look, including the black void around the world. |
| W006-V substitution | The task names W006-V for the sustained run. W006-V is a forced-presentation fixture that exists in the Play Mode/Windows player seam only; a device build has no such seam. W005-L is the device proxy (F006 B4b did the same). The F006 look on screen is identical; only forced visual states (card open, build card, markers forced on) are not covered. |
| Input | `adb shell input` only. No host mouse or keyboard injection. |
| Tools | `scripts/f007-t604/phone-run.ps1` (runner), `summarize-timestats.py`, `pftrace-gpu.py`; raw files in `baseline-device/`. |

## 2. Device protocol (R16, PERF-7), per run

Common to every phone run: battery saver off (`low_power` 0), brightness manual 128 (mode 0), render rate fixed at 60 Hz (`peak_refresh_rate`=`min_refresh_rate`=60.0; display vsync 120 Hz with the 60 Hz render-rate mode, `mActiveRenderFrameRate` 60.0 read in every run), Game Mode `standard` for the app (read only, not changed), thermal status 0 at the start of every run in the reported series, 120 s screen-off cool-down with the app stopped before each ABAB and sustained run (20 s for cold-load starts), ABAB order for the A/B series, adb over WiFi.

| Series | Charging | Battery | Skin temp at start | Notes |
|---|---|---|---|---|
| Cold load, 5 starts | AC powered | 47 to 49 % | 37.0 to 37.4 C | |
| ABAB runs 1-A to 4-B | AC powered | 77 to 87 % | 36.0 to 36.8 C | |
| Sustained 10 min | **not charging (protocol deviation, owner could not attach a charger)** | 90 to 89 % | 32.8 C | different thermal baseline from the ABAB series |

Deviations, all recorded not corrected: the cool-down is a fixed 120 s idle, not a temperature target (ABAB skin starts at 36 to 37 C because the phone charged); the sustained run was on battery, the others on AC; one aborted earlier series (Welcome-back sheet on screen, then two owner pauses) is not used in any number below.

A = W005-L producing, B = fresh-run control (`pm clear`, empty factory); order A B A B, 30 s warm-up, then about 58 s measured window.

## 3. Results (Pixel 11 Pro, dev build)

### 3.1 Frame pacing (method: `dumpsys SurfaceFlinger --timestats` present-to-present histogram of the game's SurfaceView layer, cleared after warm-up and dumped after about 58 s; buckets are 1 ms lower bounds, percentiles by nearest rank)

| Run | Frames | Dropped | p50 | p95 | p99 | Intervals >= 33 ms | Intervals >= 50 ms |
|---|---|---|---|---|---|---|---|
| 1-A W005-L | 3500 | 0 | 16 ms | 16 ms | 16 ms | 0 | 0 |
| 2-B control | 3497 | 1 | 16 ms | 16 ms | 16 ms | 1 | 0 |
| 3-A W005-L | 3504 | 0 | 16 ms | 16 ms | 16 ms | 0 | 0 |
| 4-B control | 3494 | 0 | 16 ms | 16 ms | 16 ms | 0 | 0 |

The pacing is a flat 60 Hz: the p95 bucket is the 16 ms bucket (a 16.67 ms interval) on the 1 ms histogram. SurfaceFlinger's own `averageFPS` reads 62.4 to 62.5 over its window; use the interval counts, not that figure, as the rate. Compared with the frozen budgets (emulator-derived: p95 19 ms, zero intervals >= 50 ms) the phone is inside all of them. Source: `abab-summary.tsv`, `run*-timestats.txt`.

### 3.2 GPU frame time (method: Perfetto `power/gpu_work_period`, uid of the app, 60 s trace per run, GPU active time binned into 16.667 ms wall-clock bins; decoded with `pftrace-gpu.py`)

| Run | GPU busy (of window) | Mean per bin | p95 | p99 | Max |
|---|---|---|---|---|---|
| 1-A | 10.4 % | 1.73 ms | 2.50 ms | 3.55 ms | 3.82 ms |
| 2-B | 9.5 % | 1.58 ms | 1.74 ms | 2.45 ms | 3.24 ms |
| 3-A | 10.3 % | 1.72 ms | 2.63 ms | 3.54 ms | 3.77 ms |
| 4-B | 9.5 % | 1.58 ms | 1.91 ms | 2.82 ms | 3.71 ms |

GPU frequency stayed at 460 MHz in the 60 s traces. The producing factory costs about 0.15 ms more GPU time per frame than an empty run. Limits: this is driver-attributed GPU busy time for the app, not a per-pass or per-draw trace, and the bins are not frame boundaries. GPU counter data sources (`gpu.counters`, render stages) do not exist on this device's Perfetto (only `gpu_work_period` and `gpu_mem`), so a finer breakdown was not possible.

### 3.3 Overdraw (PERF-1)

**Result (dev build/Editor, proxy, not device): mean 1.65 layers per screen pixel, 3.68 per covered pixel, maximum 15, on W005-L at 1080 x 2410.** The device measurement failed twice (AGI 3.3.3 in 3.3.2, then the driver's own Perfetto producer in 3.3.3: no GPU counter data source exists on this phone); the owner chose the Windows/Editor proxy as the value.

#### 3.3.1 Windows/Editor proxy (dev build/Editor, proxy, not device)

Workload: W005-L in the packaged scene `CoreGameFoundation` (the same committed device checkpoint, Welcome-back sheet dismissed, reduced motion on, simulation stopped, time scale 0), so it is the same factory state as the device runs. W006-V is not used: its forced presentation is a Player seam, and the Editor capture of the natural W005-L is the closest match to the device workload.

Method: Unity 6000.6.0f1 Editor Play Mode (D3D12 on the Windows host, not the Pixel), URP 2D renderer. The Game view is set to the phone resolution **1080 x 2410** with `PlayModeWindow.SetCustomRenderingResolution`; the shipped touch device profile (420 dpi) and text scale 100 % are applied. The URP Rendering Debugger has no overdraw mode for the 2D renderer, so a replacement-material count was used: every enabled world renderer in the camera's culling mask (65: 62 SpriteRenderer, 3 TilemapRenderer) gets a material whose shader is additive (`Blend One One`, `ZTest Always`, `ZWrite Off`, `Cull Off`) and adds exactly 1 per rasterised fragment; the world camera renders once into a 1080 x 2410 `RFloat` target (cleared to 0), which is read back; each pixel's value is its layer count. A plain frame of the same camera is saved for reference. The capture driver and shader are temporary and were not committed; their source is in `baseline-device/overdraw/T604OverdrawProxyTests.cs.txt` and `T604OverdrawCount.shader.txt`. The run is `scripts/test-unity.ps1 -TestFile` with `IDLEFACTORY_T604_OUT` set (1 test, passed; deterministic: three runs gave identical counts).

| Measure (1080 x 2410 = 2,602,800 pixels) | Value |
|---|---|
| Fragments in total | 4,301,550 |
| Pixels covered by at least one fragment | 1,170,306 (45.0 %); the rest is the black void and the area under the HUD |
| Mean overdraw over the whole screen | **1.65** layers per pixel |
| Mean overdraw over covered pixels | **3.68** |
| Median / p95 / p99 over covered pixels | 3 / 9 / 9 |
| Maximum | **15** (5,400 pixels) |
| Histogram (layers x pixels) | 0 x 1,432,494; 1 x 322,875; 2 x 222,651; 3 x 166,005; 4 x 36,117; 5 x 19,917; 6 x 243,396; 7 x 67,095; 8 x 3,780; 9 x 80,676; 10 x 2,394; 15 x 5,400 |

False-colour image: `baseline-device/overdraw/overdraw-falsecolour.png` (black 0, blue 1, green 2, yellow 3, orange 4, red 5, magenta 6 to 7, purple 8 to 9, violet 10 to 11, dark violet 12 to 14, white 15). The factory floor reads 6 to 9 layers (ground tilemaps, plates, deck, machines); plain reference: `world-plain.png`.

Limits of the proxy: it counts rasterised fragments of each sprite or tilemap mesh and does not test alpha, so transparent texels inside a mesh count, as in an overdraw view; it is the world camera only (the UI Toolkit overlay, HUD and sheets are not counted); 2D light passes and post-processing are not part of it (the replacement shader is unlit, one draw per renderer). **It does not represent PowerVR tiling or HSR behaviour on the Pixel.** A tile-based deferred GPU with hidden surface removal shades fewer fragments than this count for opaque layers and none for fully occluded ones; blended sprites are still shaded in full, so the device cost lies between a count over the visible layers and this upper bound. Dev build/Editor only.

#### 3.3.2 AGI 3.3.3 on the Pixel: does not support GPU counters on this device

Attempt 1: Perfetto data sources on the device (`perfetto --query-raw`) list no GPU counter producer (only `gpu_work_period` and `gpu_mem`).

Attempt 2 (owner decision, Android GPU Inspector 3.3.3 from `%LOCALAPPDATA%\idle-factory-toolsgi-3.3.3gi\`, not in the repo):
- `gapit validate_gpu_profiling -serial adb-69220DLKX003DQ-c9I7Bf._adb-tls-connect._tcp` (the phone's mDNS serial). The first call could not install `gapid-arm64-v8a.apk` itself (`adb install` exit 1); installing it with `adb install -r -d` succeeded and the validator then ran twice more with the screen awake, with the same verdict.
- **Verdict (exit 1): "Device validation failed: Passed 0 checks out of 62, expected to pass 1 check(s)."** The validator identified the PowerVR counter set (counter ids `0x1407540e0`) but the trace held only a subset: 48 expected counters missing (including `Fragments`, `Fragment Shader Load`, `Fragment Active`, `Triangles In`, `HSR Efficiency`, `GPU Utilization`, `GPU Clock Speed`) and 14 present with 0 samples (`ISP Pixel Load`, `ISP Throughput`, `USC Active`, `USC Occupancy`, ...). Full output: `baseline-device/overdraw/gapit-validate-gpu-profiling.txt`. The AGI frame profiler is Vulkan-only and the app is GLES on ANGLE, so it does not apply.
- Cleanup: the AGI agent package `com.google.android.gapid.arm64v8a` was uninstalled by me. At the owner's request the parent later removed the remaining AGI leftovers from the phone: `/data/local/tmp/agi_launch_producer` (26,800 B) and `agi_launch_producer.pid` (the producer, pid 26591, was not running). Verified afterwards by the parent: `/data/local/tmp` empty, no gapid package, `gpu_debug_app` and `gpu_debug_layers` null, `debug.graphics.gpu.profiler.perfetto` empty. The owner then turned on "allow GPU debug layers" (`enable_gpu_debug_layers=1`, previously null) themself; it stays as the owner set it.
- Phone settings were not changed for the AGI attempt (originals in `overdraw/phone-original-agi.txt`).

#### 3.3.3 Device retry with the driver's own Perfetto GPU counters

Owner decision: try once more on the real device with the driver's own Perfetto GPU producer. Phone state before: `enable_gpu_debug_layers=1` (turned on by the owner, previously null), vendor properties `graphics.gpu.profiler.support`, `.gpu_counters`, `.gpu_counters.groups`, `.gpu_counters.period`, `.gpu_counters.zeroes_optimization`, `.gpu_frequency`, `.render_stages` and `.render_stages.queue_submit` all `true`; `debug.graphics.gpu.profiler.perfetto` empty (`device-retry-phone-originals.txt`). Steps: the phone's settings were set as for the other runs (brightness manual 128, refresh 60.0, `low_power` 0); `setprop debug.graphics.gpu.profiler.perfetto 1` (read back 1); the app was force-stopped and started afterwards so its process saw the property (it ran, pid present); then `perfetto --query` and `--query-raw`.

**Result: no `gpu.counters` and no `gpu.renderstages` data source is registered, and no GPU-driver producer process connected.** The 44 registered data source names contain only one GPU-related entry, `android.gpu.memory` (from `gpuservice`); the dev app itself registered only `android.inputmethod` and `android.protolog`. The raw `--query-raw` string scan found only Chrome/Skia/Dawn trace categories (`gpu.angle`, `gpu.angle.texture_metrics`, `disabled-by-default-gpu.*`), which are trace-event categories, not counter producers. The list is `baseline-device/overdraw/device-retry-perfetto-datasources.txt` (names only: the full producer list names third-party apps on the phone and is not stored). So the properties advertise counter support, but nothing exposes the counters to Perfetto on this build with the owner's settings; no trace was recorded and no device overdraw number exists. **The Windows/Editor proxy of 3.3.1 stands as the overdraw value.** Relation to the device: the proxy counts every rasterised fragment of every layer; PowerVR's tile-based hidden surface removal shades fewer opaque fragments, so the device's pixels shaded per frame are expected to be at or below the proxy's 4.30 M fragments per frame (1.65 per pixel), but this was not measured.

After the retry: `debug.graphics.gpu.profiler.perfetto` reset to empty (read back empty), battery saver 0, refresh rates unset, brightness mode 1 (auto; the auto value drifts, read 7 after) and the original manual value was 9, `enable_gpu_debug_layers` left at 1 as the owner set it, app stopped, `/data/local/tmp` empty, no trace file left on the phone (none was written) (`device-retry-phone-restored.txt`). Run with the Windows host's adb server restarted after the Unity runs killed it.

### 3.4 PSS (method: `dumpsys meminfo` TOTAL PSS after the capture window, outside it, because it forces a GC)

| Run | TOTAL PSS | Graphics | Native heap |
|---|---|---|---|
| 1-A W005-L | 405,104 kB | 113,968 kB | 37,232 kB |
| 2-B control | 392,141 kB | 112,940 kB | 33,172 kB |
| 3-A W005-L | 403,705 kB | 112,944 kB | 37,200 kB |
| 4-B control | 392,855 kB | 112,944 kB | 33,312 kB |
| Sustained end (after 10 min) | 427,288 kB | see `sustained/sustained-end-meminfo.txt` | |

Dev-build totals including the Unity development player; not comparable with a release build.

### 3.5 Cold load to the first frame (method: 5 cold process starts of W005-L, set re-pushed each time, app force-stopped, screen off for 20 s; device clock `date +%s.%N` in the same shell call as `am start -W`; the playable frame is the Unity log line `SetGameState: isLoading: false ... label: 0`; the page cache is warm, the device was not rebooted)

| Start | `am start -W` TotalTime | Playable first frame | ResumeAndReconcile |
|---|---|---|---|
| 1 | 382 ms | 3.52 s | 163 ms |
| 2 | 424 ms | 3.65 s | 224 ms |
| 3 | 481 ms | 3.65 s | 170 ms |
| 4 | 402 ms | 3.62 s | 207 ms |
| 5 | 429 ms | 3.61 s | 210 ms |

Median 3.62 s. Source: `coldload-protocol.txt`.

### 3.6 Sustained 10 minutes on W005-L with thermal status (method: one run, 10 one-minute TimeStats windows, state every 30 s from `dumpsys battery`, `dumpsys thermalservice` live HAL temperatures, devfreq GPU and cpufreq frequencies, one 600 s Perfetto GPU trace; the phone was NOT charging)

| Minute | Frames | Dropped | p95 / p99 | >= 33 ms | >= 50 ms |
|---|---|---|---|---|---|
| 1 | 3489 | 0 | 16 / 16 ms | 0 | 0 |
| 2 | **1651** | 1 | 16 / 16 ms | 0 | 0 |
| 3 | 3171 | 1 | 16 / 16 ms | 5 | 1 |
| 4 | 3505 | 0 | 16 / 16 ms | 0 | 0 |
| 5 | 3234 | 0 | 16 / 16 ms | 0 | 0 |
| 6 | 3441 | 0 | 16 / 16 ms | 1 | 0 |
| 7 | 3410 | 0 | 16 / 16 ms | 0 | 0 |
| 8 | 3445 | 0 | 16 / 16 ms | 1 | 0 |
| 9 | 3167 | 1 | 16 / 16 ms | 2 | 1 |
| 10 | 3501 | 0 | 16 / 16 ms | 0 | 0 |

- **Open observation.** The ten windows hold 32,014 frames against about 35,000 at 60 Hz; minute 2 has 1,651. Frame counts below 3,500 mean the layer presented nothing for part of those windows. The cause is not identified (thermal status stayed 0 and the pid did not change, so it is not a throttle or a crash; display timeout or dimming between my 60 s wake keys is the likely candidate but was not recorded). The pacing figures above describe the delivered frames only. Treat minutes 2, 3, 5 and 9 as degraded evidence, not as a stability finding. **Owner decision (2026-11-29): caveat only, no re-run.** Those four minutes lost about 8 % of the expected frames in total (the likely cause is a screen timeout); every statement in this record that the sustained run is within budget excludes minutes 2, 3, 5 and 9.
- **Thermal.** Thermal status 0 at every sample, start and end. Skin 32.8 C at the start, 34.0 C at the end; battery 30.2 to 31.7 C; BIG/MID 31 to 37 C; GPU 31 to 33 C; battery 90 % to 89 %. GPU frequency mostly 460 MHz, with short bursts at 825 MHz (926 of about 69,000 frequency events) in the 600 s trace. Same process at the end.
- **GPU.** 600 s trace: GPU busy 10.6 %, mean 1.76 ms per 16.667 ms bin, p95 2.56 ms, p99 3.74 ms, max 5.22 ms (`sustained/sustained-gpu.json`).

## 4. Emulator control run (separate lease window, phone idle)

Method: the same `phone-run.ps1 -Phase Abab` runner and W005-L against the dedicated AVD `IdleFactory_Test_API_36` (API 36, 1080 x 2400, GLES via host GPU, arm64 translation), cold boot headless with `-gpu host -no-snapshot-load -no-snapshot-save`, started from the main checkout directory, same APK. The phone was idle (app stopped, settings restored, no phone call during the window; its mDNS entry stayed attached to adb but was not addressed). A 20 s cool-down is used (a thermal cool-down is meaningless on the emulator). Welcome-back Continue tapped at (921, 1776). Host: AMD Ryzen 7 7800X3D, RTX 5070 Ti; host CPU 6 to 29 % during the window (`Win32_Processor.LoadPercentage`), GPU 10 to 27 % at 1.4 to 2.0 GHz; idle background applications (Discord, iCUE, Battle.net, CurseForge, WoW client, Chrome, audio services); no Unity or other measurement process was running. This is a PF-9 note, not a clean-host claim.

| Run | Frames | Dropped | avg FPS (SF) | p50 | p95 | p99 | >= 33 ms | >= 50 ms | PSS |
|---|---|---|---|---|---|---|---|---|---|
| 1-A W005-L | 3461 | 3 | 61.44 | 16 ms | 17 ms | 19 ms | 15 | 0 | 554,283 kB |
| 2-B control | 3454 | 4 | 61.41 | 16 ms | 17 ms | 18 ms | 18 | 0 | 535,589 kB |
| 3-A W005-L | 3461 | 6 | 61.46 | 16 ms | 17 ms | 18 ms | 14 | 0 | 571,733 kB |
| 4-B control | 3458 | 2 | 61.43 | 16 ms | 17 ms | 18 ms | 18 | 0 | 509,156 kB |

Playable first frame on the emulator: 5.55 to 6.76 s (ResumeAndReconcile 804 to 807 ms). The emulator reads about 61.4 FPS this session with a few intervals at 33 ms, against the F006 B4b readings of 44 to 47 FPS on the same AVD; the environment differs (see F006 B4b.4), so the two emulator sessions are not comparable. The first emulator series (modal on screen, adb-created checkpoint folder on the first A) was discarded and re-run. Emulator numbers carry no GPU-time or thermal data.

## 5. Against the frozen budgets (R17), phone, dev build

| Budget | Phone reading | Status |
|---|---|---|
| Present-interval p95 19 ms | 16 ms bucket (16.67 ms), 4 of 4 ABAB runs | within |
| Intervals >= 50 ms | 0 in ABAB; sustained: 0 in minutes 1, 4, 6, 7, 8, 10 (the minutes counted), 1 each in minutes 3 and 9 | within budget for the ABAB runs and sustained minutes 1, 4, 6, 7, 8, 10; **the statement excludes the degraded sustained minutes 2, 3, 5 and 9** (about 8 % of the frames missing, likely a screen timeout; owner accepted a caveat, no re-run) |
| Emulator FPS 60 | n/a for the phone; emulator 61.4 this session | informational |
| World-art texture 8 MB, atlas page 1 MiB, SetPass, variants, APK 150 MB | not re-measured here (build-time and player figures are in the F006 B4b record; APK 46.8 MB) | carried from F006 |
| Steady-state allocations 0 | not measured on the device | open |

## 6. Phone settings

Originals read at resume (`phone-settings-original.txt`): `low_power` 0, brightness 9, brightness mode 1 (auto), peak and min refresh rate unset, AC/USB powered false, battery 90 %. Set for the runs: brightness mode 0 and brightness 128, peak and min refresh rate 60.0, `low_power` 0 (already 0). Restored after the sustained run and verified through adb: refresh rates deleted (null), brightness 9, mode 1, `low_power` 0. No other setting was changed. Earlier sessions of the same task applied and restored the same settings (originals then brightness 10, mode 1).

## 7. Risks and open items

- Overdraw is a Windows/Editor proxy, not a device measurement: AGI and the driver Perfetto producer expose no GPU counters on this phone (3.3).
- Sustained run has frame-count gaps and ran on battery (3.6, section 2).
- Percentiles are 1 ms bucket lower bounds; the true p95 of a 16.67 ms interval is 16.67 ms.
- Cold load is a process start with a warm page cache, not a reboot.
- Steady-state allocation and SetPass were not measured on the device.
- Numbers are one device, one session, dev build; release spot check (R16) is not part of T604.

## 8. Lease windows

All phone, AGI and emulator work ran under the `unity,emulator,gpu` leases held by owner `issue-801` (the parent releases them). Status at the end of the AGI attempt: held since 2026-11-29T15:01:51Z (latest renewal), expiring 2026-11-29T21:33:42Z. The phone windows and the emulator window never overlapped: the emulator control ran after the sustained phone run with the phone idle (no phone adb call), and the AGI validation ran afterwards with the emulator stopped. Per-run device epochs are in the protocol files (`abab-protocol.txt`, `sustained/sustained-protocol.txt`, `emulator/abab-protocol.txt`).
