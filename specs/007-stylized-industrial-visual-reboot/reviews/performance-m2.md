# F007 M2 performance: F006 control and directions A, B, C (T632, Issue #828)

Performance Engineer (Medium tier), Test/QA lens, 2026-12-09. Covers FR-014, FR-032, SC-011 (M2 part), PERF-1, PERF-3, PERF-4, PERF-5, PERF-8, PERF-9. Resources: `unity,emulator,gpu` leases, owner `issue-828`.

**Status: COMPLETE EXCEPT TWO OPEN GAPS CARRIED TO T635 (owner decision 2026-12-10, "Ohne Handy abschließen": the task closes without further phone work).** Done: the Pixel W007-D series with the in-app driver (ABAB, cold load; section 3A), the earlier adb-driven Pixel and emulator series, the emulator re-run (5A), the Windows control (5B), the overdraw proxy per direction (3B) and the budget set v2 draft (8). **OPEN GAP 1: the 10-minute sustained Pixel repeat** (the first in-app attempt is invalid because the screen timed out, 3A.4; the stay-on fix in `w007d-run.ps1` is untested on a device and the repeat was not run). **OPEN GAP 2: the release-config spot check for B** (the release build entry `BuildAndroidArm64ReleaseGles3DevTools` is committed and untested; no release APK was built). Draw and batch counts stay unobtainable (the player does not expose them); the steady-state allocation source is unattributed.

**Label legend.** *dev build* = a number from a development player (with DevTools overlay, IL2CPP, GLES3). *measured* = read from the device or the build log. *estimated* = derived or apportioned. Every number below is **dev build** and **measured** unless a row says *estimated*. None is an SC-011 (release) number; SC-011 is measured at M5/M6.

## 1. Subject, build, devices

| Item | Value |
|---|---|
| Build | The T633 dev APK, reused (no rebuild, no Unity run in T632): `main` d63369fd + T629 (`dda0ad8b`), `BuildAndroidArm64DevelopmentGles3DevTools -noProfilerAutoconnect`, Development, IL2CPP, ARM64, **GLES3 only** (ANGLE over Vulkan on the Pixel), profiler-free, 48,878,946 B, SHA-256 `0bd6f358685cc480537b35e2f5412a8e3e5381cef0318ce2306ff8a94d9e5088` (recorded in `playtest-f007-m2.md`; re-hashed before the runs). Code since then is tests and docs only. |
| Phone | Google Pixel 11 Pro, Android 17, Tensor G6, PowerVR CXTP-48-1536 MC1, 1080 x 2410, WiFi adb (`devices-f007.md`). |
| Emulator | `IdleFactory_Test_API_36`, cold boot, `-gpu host`, headless, 1080 x 2400, Android 16, arm64 translation. |
| Look switch | The persisted dev look file `files/IdleFactory-Dev/IdleFactory/Preferences/look-profile-dev.txt` (`F007-A`, `F007-B`, `F007-C`; no file = F006), written before each cold start. The end-of-window screenshots of F006 (run 1), A (run 6) and C (run 8) and the probe screenshots of B were checked to show the requested look; the other runs' screenshots were not individually inspected. |
| Workload (**W007-D substitute**) | The W005-L checkpoint pair (12 machines, committed fixture `SaveV3/01-w005-l.json`, SHA-256 `7066eed1…`, built by `scripts/f007-t632/make-w005l-set.ps1`) pushed before each run, Welcome back dismissed with `adb shell input tap`, a fixed camera path of four one-finger pans (`scripts/f007-t632/w007d-drive.sh`, adb input only), 30 s warm-up, 60 s sample. See section 7 for what this is not. |
| Tools | `scripts/f007-t632/w007d-run.ps1` (runner; adapted from `f007-t604/phone-run.ps1` and `f007-c1/c1-spike-run.ps1`), `summarize-run.py`, and the T604 `summarize-timestats.py` and `pftrace-gpu.py`. Raw Perfetto traces (about 0.9 MB each) stay in the session scratchpad; the per-run decoded GPU JSON, timestats, meminfo and protocol files are in `performance-m2/`. |

Methods (the T604 methods, same limits): frame pacing is the SurfaceFlinger TimeStats present-to-present histogram of the game's layer (1 ms buckets, nearest-rank percentiles, so "16 ms" is the 16.67 ms interval); GPU time is the driver-attributed `power/gpu_work_period` busy time of the app uid, binned per 16.667 ms wall-clock bin (not per pass); PSS is `dumpsys meminfo` after the window.

## 2. Device protocol (R16, PERF-7) and deviations

Phone, every run: battery saver off, brightness manual 128, render rate fixed at 60 Hz (`peak`/`min_refresh_rate` 60.0; `render_hz=60.000004` read at run start), Game Mode not touched, thermal status 0 at every recorded start, 120 s screen-off cool-down with the app stopped before every ABAB and sustained run (20 s before a cold-load start), ABAB-style order, adb over WiFi. The runner restored the settings (`pixel-abab/phone-settings-restored-Abab.txt`: identical to the originals).

| Deviation | Effect |
|---|---|
| **Not charging, battery 38 % down to 23 %.** The owner could not attach a charger (as in T604's sustained run); T604's ABAB series ran on AC. | Skin temperature 27.6 to 31 C throughout (cooler than T604's 36 C AC series). Thermal status stayed 0. Series are comparable with each other, not with T604's ABAB. |
| **DevTools overlay on screen** (time-scale and look rows, 640 px at the top). The protocol says the overlay is off; no build option exists to hide it without a new build. | Constant for all four looks. It adds a small UI Toolkit panel to every frame, including F006. |
| **Order is round-robin over four looks** (F006, A, B, C, F006, A, B, C), not strict ABAB of one pair. | Each look has two runs, one per round, with the same cool-down before each. |
| **State lines for ABAB runs 2 to 8 were lost** (`Add-Content` collided with my own `tail -F` monitor; the data files are intact). Run 1 has its state line. | The thermal state at the start of the other seven ABAB runs is not recorded. The cold-load and sustained series record it for every start (status 0 each time, skin 28 to 29.4 C). |
| **Emulator is not quiet** (section 5). | Emulator frame numbers are not usable for comparing looks. |

## 3. Pixel results (authoritative; dev build, measured)

### 3.1 Frame pacing and GPU time, 60 s sample after 30 s warm-up, two runs per look

| Look | Run | Frames | p50/p95/p99 | >= 33 ms | >= 50 ms | GPU mean / p95 / p99 (ms) | GPU busy | PSS (kB) |
|---|---|---|---|---|---|---|---|---|
| F006 (control) | 1 | 3502 | 16 / 16 / 16 | 0 | 0 | 1.90 / 2.97 / 3.87 | 11.4 % | 433,898 |
| F006 (control) | 5 | 3498 | 16 / 16 / 16 | 0 | 0 | 1.90 / 2.82 / 3.88 | 11.4 % | 434,689 |
| F007-A | 2 | 3494 | 16 / 16 / 16 | 0 | 0 | 2.19 / 2.60 / 3.36 | 13.2 % | 450,413 |
| F007-A | 6 | 3496 | 16 / 16 / 16 | 0 | 0 | 2.19 / 2.63 / 3.48 | 13.1 % | 438,220 |
| F007-B | 3 | 3492 | 16 / 16 / 16 | 0 | 0 | 2.35 / 2.84 / 3.78 | 14.1 % | 452,903 |
| F007-B | 7 | 3493 | 16 / 16 / 16 | 0 | 0 | 2.32 / 2.84 / 3.72 | 14.0 % | 439,167 |
| F007-C | 4 | 3493 | 16 / 16 / 16 | 1 | 1 | 2.67 / 3.59 / 5.21 | 16.0 % | 455,301 |
| F007-C | 8 | 3488 | 16 / 16 / 16 | 1 | 0 | 2.78 / 4.38 / 5.64 | 16.7 % | 434,162 |

Source: `pixel-abab/summary.tsv`, `*-timestats.txt`, `*-gpu.json`. All eight runs paced at the 60 Hz present interval (16 ms bucket for p50, p95 and p99; SurfaceFlinger `averageFPS` about 62.5, not used). Dropped frames: 0 in every run.

**Cost against the F006 control (mean of two runs, GPU time per frame):** A +0.29 ms (+15 %), B +0.43 ms (+23 %), C +0.82 ms (+43 %). The frame budget at 60 Hz is 16.67 ms; the highest GPU p99 (C, 5.64 ms) is inside the C1 spike gate of 8 ms. The one >= 50 ms interval in run 4 (C) and the one in sustained minute 6 of F006 show that single hitches happen in every look at a rate of about one per several thousand frames; no look is separable from noise on interval counts. The GPU time, not the pacing, separates the looks.

PSS: the run-to-run spread inside one look (up to 16 MB, A and C) is larger than the spread between looks, so **PSS shows no reliable per-direction delta in the ABAB series.** The sustained-run end values are in 3.3. The `Graphics` line is 138.77 (F006), 138.79 (A), 138.80 (B) and 138.87 MB (C) in the ABAB runs: **the dev build keeps every look's art resident whichever look is selected** (the holder scene references all prototype atlases), so on-device graphics memory cannot give a per-direction figure. The per-direction art memory is the build report (section 4.2).

### 3.2 Cold load to the playable frame (3 starts per look, dev build, page cache warm; PERF-2 asks for the maximum)

The playable frame is the last `SetGameState: isLoading: false ... label: 0` after a 4 s settle: the dev look recomposes the world after the holder scene loads (a second `isLoading: true, label: 1` pair), so the first gate line is the shell with the shipped default and is reported separately.

| Look | Playable with the chosen look (s) | Max | First gate (s) | `am start -W` TotalTime (ms) |
|---|---|---|---|---|
| F006 | 4.40, 3.95, 3.91 | **4.40** | 3.85, 3.52, 3.51 | 550, 376, 340 |
| F007-A | 3.98, 3.83, 3.92 | **3.98** | 3.55, 3.41, 3.51 | 384, 305, 366 |
| F007-B | 3.99, 3.92, 4.06 | **4.06** | 3.61, 3.49, 3.57 | 436, 352, 402 |
| F007-C | 4.05, 3.96, 3.96 | **4.05** | 3.57, 3.58, 3.54 | 429, 376, 398 |

`ResumeAndReconcile` 166 to 215 ms in all 12 starts. No look is slower than the F006 control by more than 0.1 s on the maximum; the F006 control's first start (4.40 s) is the slowest start. The T604 baseline (first-gate method) was a median of 3.62 s. Source: `pixel-cold/coldload-protocol.txt`; `coldload-first-gate-only.txt` is an earlier series that used only the first gate.

### 3.3 Sustained 10 minutes per look (one run per look, drive loop running, not charging)

| Look | Frames in 10 windows | Windows with a gap | >= 33 ms (sum) | >= 50 ms (sum) | p95 / p99 each minute | GPU mean / p95 / p99 (ms), busy | Skin start to end (C) | PSS end (kB), Graphics (kB) |
|---|---|---|---|---|---|---|---|---|
| F006 | 34,993 | none | 4 (min 6) | 1 | 16 / 16 | 2.05 / 2.44 / 3.19, 12.3 % | 28.0 to 28.6 | 437,025; 138,768 |
| F007-A | 35,033 | none | 3 | 1 | 16 / 16 | 2.24 / 3.29 / 4.52, 13.5 % | 28.8 to 29.3 | 435,596; 138,788 |
| F007-B | 34,999 | none | 1 | 1 | 16 / 16 | 2.34 / 2.85 / 3.76, 14.0 % | 28.6 to 30.0 | 439,649; 138,804 |
| F007-C | 33,527 | **min 8: 2,029 frames** | 6 | 1 | 16 / 16 | 2.66 / 3.67 / 5.16, 15.9 % | 29.1 to 30.8 | 451,791; **147,636** |

Source: `pixel-sustained/`. Thermal status 0 at every 30 s sample of all four runs; battery 34 to 29 % over the four runs (not charging); GPU frequency 460 MHz at the samples except one sample of 1,286 MHz at the start of B; the same process at the end of every run. **No drift in frame time:** every minute has p95 = p99 = 16 ms, and the GPU mean/p99 over 600 s match the 60 s runs within 0.1 to 0.2 ms.

Findings in this table:

- **C minute 8 lost about 24 s of frames** (2,029 of about 3,500) with thermal status 0, no pid change and the drive running. Cause not identified (T604 saw the same kind of gap in minutes 2, 3, 5 and 9 of its sustained run; its likely screen-timeout cause does not apply here because the drive keeps touching the screen). Treat the window as degraded evidence. It happened only in the heaviest look, once in four runs; four runs cannot show whether that is a pattern.
- **C Graphics PSS is 147.6 MB at the end of the sustained run against 138.8 MB in the ABAB runs of every look** (+8.8 MB). The other three looks stay at 138.8 MB. One run each: this needs a repeat run to confirm that C's graphics memory grows over time (mesh or light resources) and does not come from one event. It is the one sustained-drift signal in this series.

## 3A. Pixel with the in-app W007-D driver (dev build, measured; supersedes the adb-pan workload of section 3 for the frame, SetPass and allocation figures)

Driver: `DevTools/W007DDriver.cs` (commit 198dde87 and a36da92f; options file `files/w007d.txt`, `warmup=30 window=60`). APK `F007-m2b-dev-gles3.apk`, sha256 `bfac7b0addd8e20b2ea8bb59dc829eb3ec802de85895df1fb2f6558a7ff81552`, development build, IL2CPP ARM64, GLES3 (ANGLE on Vulkan). The driver closes the Welcome back sheet in process, hides the DevTools overlay (UIDocument disabled), waits 4 s, discards a 30 s warm-up, then samples 60 s; the camera runs 10 s per zoom stop (three stops, a down/up/left/right pan loop in each, through `FactoryCameraController.ZoomFromVisibleControl` and `PanByScreenDelta`). The runner started the SurfaceFlinger TimeStats and the Perfetto GPU trace at the driver's "warm-up done" marker. Device protocol as in section 2 (battery saver off, brightness 128, 60 Hz, 120 s screen-off cool-down, thermal status 0). ABAB order F006, A, B, C, F006, A, B, C. Data: `performance-m2/pixel-w007d/abab/`.

**3A.1 Conformance corrections to section 7.** The zoom range depends on the look (the world size sets the fit level). Levels read from the camera model: F006 3 to 6 (4 levels, stops 3/4/6), A 2 to 6 (5 levels, stops 2/4/6), B and C 1 to 6 (6 levels, stops 1/3/6). So the phone does have zoom levels; the earlier statement that none exist was wrong (the shell hides the buttons only for a single-level range, and the DevTools overlay layout covered them). The machine mix at the end of warm-up varied between runs: 12 machines, with 6 running and the rest waiting or paused on a full store in runs 1, 2, 3, 5 and 8, and 10 running (2 missing input) in runs 4 and 6 and 12 running in run 7. The 12 machines are the W005-L checkpoint; it is one build-out stage; effects run with the running machines. The mix is not controlled (the store fills at a rate that depends on timing), so the SetPass difference between looks mixes direction and state; the F006 control pair (38.8 and 38.7) shows the repeat spread is small when the mix matches.

**3A.2 ABAB results (60 s window, two runs per look; the second value is round 2).**

| Metric | F006 | A | B | C |
|---|---|---|---|---|
| Frames in 60 s window (driver) | 3607 / 3606 | 3607 / 3606 | 3607 / 3607 | 3607 / 3607 |
| Frame interval p95 / p99 / max (driver, ms) | 16.66 / 16.68 / 17.68; 16.66 / 16.69 / 17.47 | 16.66 / 16.68 / 17.31; 16.66 / 16.68 / 17.41 | 16.66 / 16.67 / 17.22; 16.65 / 16.66 / 17.02 | 16.66 / 16.67 / 17.18; 16.66 / 16.68 / 17.07 |
| Intervals >= 33 / >= 50 ms (driver) | 0 / 0 both | 0 / 0 both | 0 / 0 both | 0 / 0 both |
| SurfaceFlinger intervals >= 33 / >= 50 ms | 1 / 0; 0 / 0 | 0 / 0; 0 / 0 | 2 / 0; 1 / 0 | 0 / 0; 0 / 0 |
| SetPass calls mean / max (in-app recorder) | 38.8 / 48; 38.7 / 48 | 46.0 / 67; 46.0 / 67 | 41.6 / 81; 42.8 / 78 | 16.2 / 28; 16.7 / 29 |
| Triangles per frame, mean | 831; 822 | 1,348; 1,332 | 1,919; 1,961 | 10,776; 10,781 |
| GPU busy ms, mean (p95 / p99), Perfetto | 1.95 (2.96 / 4.03); 1.93 (2.94 / 4.17) | 2.57 (3.89 / 5.46); 2.54 (3.84 / 5.26) | 2.34 (3.37 / 4.77); 2.89 (3.46 / 4.47) | 2.75 (4.30 / 5.84); 2.76 (4.25 / 5.72) |
| GPU frame time, mean ms (FrameTimingManager; other method, higher) | 4.38; 4.34 | 4.77; 4.78 | 5.14; 5.32 | 4.60; 4.64 |
| PSS MB | 453.3; 445.4 | 456.1; 445.6 | 455.9; 472.9 | 456.3; 449.5 |
| Graphics PSS MB | 137.7; 138.8 | 138.8; 138.8 | 137.8; 147.6 | 139.0; 138.9 |
| GC allocation per frame (bytes / allocations) | 5.0 KB / 79; 5.0 KB / 79 | 5.2 KB / 81; 5.0 KB / 79 | 5.1 KB / 79; 5.1 KB / 79 | 5.4 KB / 87; 5.3 KB / 85 |

Reading: all four looks hold the 60 Hz present interval with no interval at or above 50 ms (the 60 FPS and p95 budgets of the phone are met by every look at W007-D; the emulator budget is separate, sections 5 and 5A). On GPU busy time the directions cost 0.4 to 1.0 ms over F006 (C +0.8, A +0.6, B +0.4 in round 1 and +0.95 in round 2; the B pair is noisy, so no order among the three is claimed), small against the 16.7 ms frame. C draws about 13 times F006's triangles (10,780 against 830) with the fewest SetPass calls (16 against 39); A and B add SetPass calls over F006 (+7 and +3 to +4). The frozen SetPass budget (<= 0.86 of the F006 delta reading) cannot be evaluated from this absolute count; the draft v2 proposes an absolute figure (section 8). Round 2 of B reads 17 MB more PSS (472.9 against 455.9) with 10 MB more Graphics; one pair, not a pattern.

**Allocation.** Every frame of every run allocated about 5 KB in about 80 to 87 allocations (3607 of 3607 frames). The same values (5.4 KB, 82 allocations per frame) appear with the driver's camera movement off (`cam=0`) and with its frame-timing capture off (`gpu=0`) on a 20 s test window, so neither explains it; the driver's remaining per-frame code is not fully excluded, so this is a dev build, measured, **unattributed** reading that exceeds the frozen 0-allocation budget and needs an attribution run (Unity Profiler or deep profile in the editor) before it is read as a game finding. **Draw and batch counts:** the player does not expose the Draw Calls, Batches or Render-category statistics through `ProfilerRecorder` (they read 0; only SetPass Calls and Triangles/Vertices counts work), so on-device draw counts are not obtained; the SRP Batcher is active (SRPBatcher markers exist).

**3A.3 Cold load (3 starts per look, driver off, 20 s screen-off before each start, dev build, measured).** Playable frame (the last gate after the look recompose) 3.8 to 4.1 s after launch (F006 3.81 to 4.08, A 3.80 to 3.89, B 3.98 to 4.03, C 3.82 to 3.92); first gate 3.4 to 3.6 s; `am start -W` TotalTime 274 to 474 ms; `ResumeAndReconcile` 167 to 231 ms. No direction is slower than the F006 control. Maximum 4.08 s: inside the draft 5 s budget.

**3A.4 Ten-minute runs with the driver: INVALID, repeat pending.** The in-app runs sent no input, so the screen timed out and the app was paused for 30 to 56 s in alternating minutes (driver max intervals 32 to 57 s; 1,600 to 1,660 frames in minute 2; SurfaceFlinger shows the same deficits, 150 to 2,800 frames in minutes 5, 7, 8, 9). The runs of A, B and the repeat of C also ended with seven driver windows instead of ten. The minutes that were not interrupted read p95 16.65 to 16.70 ms and p99 16.66 to 17.2 ms, but no drift, thermal or gap conclusion is drawn from this set; the data are kept as `pixel-w007d/sustained-INVALID/` and `sustained-c2-INVALID/`. The runner was changed to hold the screen on during in-app runs (`svc power stayon true` plus a 30 min `screen_off_timeout`, both restored at the end, and a `wake=` field in each state line to verify the screen state); **this fix has not been tested on a device**: on 2026-12-10 the phone was on battery (stayon only holds while plugged in, the timeout setting is the part that applies) and the owner then decided to close without further phone work. The most likely explanation of the C minute-8 frame loss in section 3.3 is the same effect (no input in a screen-timeout window) but that is not confirmed until the repeat. **OPEN GAP 1, carried to T635 (owner decision 2026-12-10): sustained 10 minutes per look (F006, A, B, C) and C a second time, with the screen verified on (`wake=Awake` in every state line).**

## 3B. Overdraw per direction (PERF-1; Editor proxy, **estimated**, not a device measurement)

Method of T604 (`baseline-device.md` 3.3): Unity 6000.6.0f1 Editor Play Mode on the Windows host (D3D12), the packaged scene with the W005-L checkpoint at 1080 x 2410, the shell at the touch profile (420 dpi), reduced motion on, time stopped. Each world renderer is drawn once with an additive-count replacement material into a float target; the value per pixel is the number of rasterised fragments (alpha is not tested, so transparent texels inside a mesh count; world camera only; no UI Toolkit overlay, no HUD, no 2D light or post pass). The look is applied through the shipped switch path (held profile assets, the resolver's key check, the bootstrap handler). Captured at the lowest, middle and highest zoom stop of each look (the stops of section 3A.1). Test: `Tests/DevTools/T632OverdrawProxyTests.cs` (inert without `IDLEFACTORY_T632_OUT`; the shader is `T632OverdrawCount.shader`; the DevTools assembly now sees the PlayMode fixtures through `T632InternalsVisible.cs`). The F006 lowest stop reproduces the T604 baseline exactly (mean 1.6527 per screen pixel, 4,301,550 fragments), so the method is unchanged. Data and false-colour images: `performance-m2/overdraw/`.

| Look, zoom level (stop) | Renderers | Mean overdraw, whole screen | Mean over covered pixels | p95 over covered | Max | Covered pixels of 2,602,800 |
|---|---|---|---|---|---|---|
| F006, 3 (fit) | 65 | 1.65 | 3.68 | 9 | 15 | 1,170,306 |
| F006, 4 | 65 | 2.69 | 4.29 | 9 | 15 | 1,632,960 |
| F006, 6 | 65 | 4.61 | 5.03 | 9 | 15 | 2,384,640 |
| A, 2 (fit) | 99 | 3.01 | 3.01 | 8 | 14 | 2,602,800 (all) |
| A, 4 | 99 | 5.23 | 5.23 | 10 | 14 | all |
| A, 6 | 99 | 6.71 | 6.71 | 14 | 14 | all |
| B, 1 (fit) | 125 | 2.95 | 2.95 | 6 | 8 | all |
| B, 3 | 125 | 4.59 | 4.59 | 7 | 8 | all |
| B, 6 | 125 | 5.33 | 5.33 | 7 | 8 | all |
| C, 1 (fit) | 133 (37 mesh) | 2.67 | 2.67 | 9 | 26 | all |
| C, 3 | 133 | 4.67 | 4.67 | 12 | 26 | all |
| C, 6 | 133 | 6.59 | 6.59 | 15 | 26 | all |

Reading: at the fit stop A, B and C overdraw 1.6 to 1.8 times F006 over the screen (2.7 to 3.0 against 1.65), because every directional world covers the whole screen (ground and backdrop) while the F006 world leaves 55 % of the screen uncovered; per covered pixel the fit-stop values are lower than F006's 3.68 (3.0, 2.9, 2.7). At the highest stop the order is A (6.7) ≈ C (6.6) > B (5.3) > F006 (4.6). The peak is sharpest in C (up to 26 layers in places; p95 15 at the top stop), where the mesh machines stack on the lit floor; B has the lowest peak (8). With the GPU busy at 12 to 17 % on the Pixel (section 3A.2) none of these values is a measured bottleneck, but C's 26-layer hot spots and A's p95 of 14 at the top stop are the places to watch on a thermally limited device. Proxy limits as above; the device value is expected to differ with texture alpha and with the GPU's early-out.

## 4. Build-time measurements (same APK; dev build, measured from `test-results/android/f007-m2/build.log`)

### 4.1 APK, variants

| Item | Value | Label |
|---|---|---|
| APK, this build (dev, DevTools, all three prototypes) | 48,878,946 B (46.6 MiB) | measured |
| APK, T601/T604 F006 dev build (`main` 9f9ab331, no DevTools) | 46,768,774 B | measured (record `devices-f007.md`) |
| APK delta between the two | +2,110,172 B (+2.0 MiB) | measured, **not a per-direction number**: the two builds differ by DevTools, all prototypes, the dev scenes and every commit between them; a per-direction APK delta needs one build per direction |
| Shader variants (this build log, GLES3, sum of "After scriptable stripping" over 182 snippet entries) | 367 | **estimated**: the dev log lacks the `F007_SHADER_LOG` counter that `check-release-build.ps1` uses (release baseline GLES3x = 356, budget 490). The release count and the per-direction variants need a counter build |

### 4.2 World-art memory from the build report (serialized texture, mesh and shader data of the player build; atlas pages have mips off in all importers)

| Group | Atlas and image data | Meshes | Pages (largest) | Format (Android override) | Label |
|---|---|---|---|---|---|
| F006 shipped (`Art/F004`, `Art/F006`) | 3.72 MB (217 assets) | 0 | 1.30 MB (`machines`) | RGBA32 (format 4), 512 max | measured |
| F007-A | **15.1 MB** (177 assets, 15 pages of 1.00 MiB) | 0 | 1.00 MiB | RGBA32, 512 max | measured |
| F007-B | 2.61 MB (161 assets) | 0 | 0.34 MB | ASTC 6x6 (format 50), 512 max | measured |
| F007-C | 1.65 MB (119 assets; 0.86 MB atlases, 0.12 MB images) | 0.64 MB (fbx) + shader and material 0.02 MB | 0.28 MB | ASTC 6x6, 512 max | measured |

GPU residency equals the serialized size for these formats with mips off and no CPU copy (**estimated**). No separate shadow or emissive texture asset appears in the report for B or C; any emissive or shadow cost is in the GPU time of 3.1, not in memory (**estimated**: not itemised by the build report). The F006 group is shared by every look (the indicators and UI use it), so the per-direction figure is the row without it plus the shared 3.7 MB. **A is over the frozen 8 MB world-art budget on its own (15.1 MB), B and C are well inside it.** Frozen page budget 1 MiB: A's pages sit exactly at it; the shipped F004 `machines` page (1.30 MB in this report, which may include sprite metadata) is above it and predates F007.

## 5. Emulator results (informational; dev build, measured; NOT usable to rank the looks)

The emulator is not authoritative (T604, TA-3). In this session it was also loaded by the host: `Win32_Processor.LoadPercentage` read 71 to 100 % during the second series (`emulator-abab2/host-load.txt`) with a foreign process (`QuantumEngine`) on the machine; this is the T604 PF-9 situation again. No Unity or measurement process of mine was running.

| Series | Run | Frames | Dropped | p50 / p95 / p99 | >= 33 ms | >= 50 ms |
|---|---|---|---|---|---|---|
| 1 (first boot) | 1 F006 | 3429 | 6 | 16 / 18 / 32 | 28 | 5 |
| 1 | 2 A | 3440 | 5 | 16 / 18 / 30 | 23 | 1 |
| 1 | 3 B | 2429 | 151 | 19 / 44 / 66 | 365 | 50 |
| 1 | 4 C | 2403 | 154 | 20 / 44 / 54 | 506 | 37 |
| 1 | 5 F006 | 2369 | 141 | 22 / 44 / 54 | 551 | 46 |
| 1 | 6 A | 2497 | 148 | 19 / 44 / 50 | 450 | 31 |
| 1 | 7 B | 2473 | 246 | 20 / 42 / 50 | 433 | 33 |
| 1 | 8 C | 2414 | 152 | 20 / 46 / 50 | 464 | 33 |
| 2 (re-boot, re-run) | 1 F006 | 2470 | 115 | 19 / 44 / 62 | 347 | 38 |
| 2 | 2 A | 1858 | 81 | 25 / 70 / 200 | 581 | 206 |
| 2 | 3 B | 2349 | 209 | 22 / 46 / 58 | 533 | 69 |
| 2 | 4 C | 2474 | 151 | 20 / 44 / 50 | 487 | 31 |
| 2 | 5 F006 | 2446 | 105 | 20 / 46 / 50 | 458 | 42 |
| 2 | 6 A | 2511 | 102 | 17 / 44 / 48 | 296 | 11 |
| 2 | 7 B | 3054 | 59 | 17 / 34 / 46 | 182 | 21 |
| 2 | 8 C | 2755 | 110 | 17 / 40 / 54 | 319 | 40 |

Reading: the first two runs of series 1 (host quiet at the start) paced near 61 FPS (3429 and 3440 frames in 60 s) for F006 and A; from run 3 on, every run including the F006 controls (runs 5) fell to about 40 FPS, and the re-run under a 71 to 100 % host load did not recover. The F006 control degrades together with the directions, so **the emulator series shows host contention, not a direction effect, and no look is shown to pass or fail the 60 FPS and p95 19 ms emulator budgets.** The budget is therefore **not demonstrated on the emulator in this session**, for any look (the T604 emulator session read 61.4 FPS for F006 on a quieter host). A repeat on a quiet host is needed. Emulator sustained (F007-B only, 10 minutes): 2,049 to 2,356 frames per minute, p95 42 to 46 ms, >= 50 ms 26 to 79 per minute (`emulator-sustained/summary.tsv`), same contention. Emulator cold load (playable, 3 starts): F006 11.57/10.20/10.17 s, A 9.91/9.92/9.87, B 10.05/10.25/9.28, C 9.64/9.44/9.50 (max 11.57 s, host loaded; first-gate 7.2 to 8.3 s). Emulator PSS 509 to 580 MB with no per-look pattern. The emulator has no GPU-time data.

## 5A. Emulator re-run with the in-app W007-D driver (dev build, measured; host load recorded)

Same APK as section 3A (GLES3, host GPU), AVD `IdleFactory_Test_API_36` cold boot, 20 s between runs, ABAB x 2 (30 s warm-up, 60 s window), then cold load (3 starts per look). Host CPU sampled every 30 s during the run (`emulator-w007d/host-load.txt`, 47 samples): **min 2 %, median 24 %, max 68 %**; the foreign process QuantumEngine used 0.4 cores when checked before the run (it had loaded the host to 71 to 100 % in the first session), so the host was mostly quiet. Data: `performance-m2/emulator-w007d/`.

| Run | frames in window (driver) | SurfaceFlinger p95 / p99 (ms) | intervals >= 33 / >= 50 ms (SF) | SetPass mean |
|---|---|---|---|---|
| 1 F006 | 2,767 | 38 / 48 | 174 / 8 | 38.7 |
| 2 A | 2,817 | 38 / 46 | 185 / 6 | 46.5 |
| 3 B | 2,978 | 33 / 44 | 142 / 4 | 41.9 |
| 4 C | 2,737 | 42 / 48 | 231 / 6 | 16.6 |
| 5 F006 | 2,843 | 40 / 46 | 206 / 4 | 38.7 |
| 6 A | 2,799 | 38 / 46 | 197 / 4 | 46.5 |
| 7 B | 2,767 | 42 / 46 | 209 / 4 | 41.5 |
| 8 C | 2,699 | 44 / 48 | 266 / 8 | 16.8 |

Reading: the emulator paces about 45 to 50 FPS (2,700 to 2,980 frames in 60 s) with p95 33 to 44 ms in every run, **including the two F006 controls**, so the 60 FPS and p95 19 ms emulator budgets are **not met by any look, and the F006 control does not meet them either**; the look order shows no consistent direction effect (B 2,978 then 2,767 frames; C 2,737 then 2,699; A 2,817 then 2,799; F006 2,767 then 2,843, within run-to-run spread). With the host median at 24 % this is not the heavy contention of the first session, but it is not shown to be free of host effects either; the T604 emulator session read 61.4 FPS for F006 with an easier workload (adb pans, overlay on) on a quieter host. Conclusion: **the emulator budget is not demonstrated for any look; the emulator is device-limited for this workload and cannot rank the looks**; the Pixel (section 3A) carries the frame-rate verdict. Emulator PSS 507 to 598 MB (no per-look pattern); the emulator has no GPU-time source. Cold load (playable frame): F006 7.78 to 8.85 s, A 7.66 to 7.76 s, B 7.64 to 7.65 s, C 7.67 to 7.80 s (first gate 6.0 to 6.6 s; ResumeAndReconcile 786 to 952 ms; `am start -W` 951 to 1,190 ms); the draft 12 s emulator cold-load budget holds. The 10-minute emulator run was not repeated (the 60 s series already shows the device limit).

## 5B. Windows control (dev build, measured; control only, not a phone budget)

Windows Mono development player with the DevTools define (`BuildWindows64DevelopmentDevTools`, 204 MB, built from this worktree at the driver commit), in-app W007-D driver (30 s warm-up, 60 s window, `quit=1`), windowed 540 x 1200, host GPU NVIDIA GeForce RTX 5070 Ti (D3D12; the host also has an AMD iGPU), display at 60 Hz (present interval 16.67 ms), ABAB x 2, 30 s between runs, host CPU 6 to 14 % at the starts. The dev save folder `IdleFactory-Dev` under LocalLow was renamed aside for the run and restored afterwards (`windows-control/win-protocol.txt`). Data: `performance-m2/windows-control/`. FrameTimingManager GPU time reads 0.04 to 0.06 ms mean on this host (not informative; the GPU is nearly idle).

| Metric | F006 | A | B | C |
|---|---|---|---|---|
| Frames in 60 s (round 1 / round 2) | 3,596 / 3,597 | 3,598 / 3,597 | 3,597 / 3,596 | 3,595 / 3,597 |
| p95 / p99 / max (ms), round 1 | 16.67 / 16.81 / 38.2 | 16.67 / 16.77 / 25.0 | 16.67 / 16.80 / 28.8 | 16.67 / 16.80 / 28.4 |
| Intervals >= 33 / >= 50 ms (both rounds) | 1 / 0 ; 0 / 0 | 0 / 0 ; 0 / 0 | 0 / 0 ; 1 / 0 | 0 / 0 ; 0 / 0 |
| SetPass mean / max (in-app recorder) | 34.5 / 47 (both) | 38.4 / 68; 38.3 / 67 | 27.6 / 62; 27.4 / 62 | 12.7 / 19; 12.6 / 19 |
| Triangles per frame, mean | 896; 901 | 1,415; 1,414 | 1,718; 1,713 | 7,202; 7,170 |
| GC allocation per frame | about 5.1 KB (18.1 to 18.3 MB per window) | about 5.1 KB | about 5.1 KB | about 5.3 to 5.4 KB |

Reading: every look holds the 60 Hz present interval on the host with no interval at or above 50 ms and at most one at or above 33 ms, so the Windows control shows no direction slower than F006 and no stutter. SetPass ranks like the phone (C lowest with 12.7, F006 34.5, A 38.4; B reads 27.6 on Windows against 41.6 on the phone, so the SetPass count of B depends on the platform, probably through machine state, the shadow or emissive path and the D3D12 compare). Triangle counts differ from the phone (C 7,200 against 10,780) because the machine mix at the sample time differs (the windowed 540 x 1200 viewport frames the world differently from the 1080 x 2410 phone screen). The in-app allocation (about 5 KB per frame, about 80 allocations) appears on Windows as well, so it is not device-specific and not the ANGLE layer; still unattributed. Machine mix at the end of the warm-up varied (12 running in runs 4, 6 and 7, otherwise 4 running and the rest blocked), the same uncontrolled-state caveat as on the phone.

## 6. Each direction against the frozen budgets (R17)

| Budget (frozen) | F006 control | F007-A | F007-B | F007-C | Source and label |
|---|---|---|---|---|---|
| Emulator FPS 60 | **not met: about 46 to 47 FPS, host median 24 %** | not met (about 47) | not met (about 46 to 50) | not met (about 45) | section 5A (the F006 control misses it too, so it is device-limited for this workload and not a direction effect); the phone held 60 Hz in all 16 in-app and adb runs |
| Present-interval p95 19 ms | 16 ms | 16 ms | 16 ms | 16 ms | Pixel, dev build, measured |
| Intervals >= 50 ms (zero allowed in R17) | 0 (ABAB), 1 in 10 min | 0 (ABAB), 1 in 10 min | 0 (ABAB), 1 in 10 min | 1 in ABAB (run 4), 1 in 10 min | Pixel; one hitch per several thousand frames appears in every look |
| Steady-state allocations 0 | **about 5.0 KB / 79 per frame (over; unattributed)** | 5.0 to 5.2 KB / 79 to 81 | 5.1 KB / 79 | 5.3 to 5.4 KB / 85 to 87 | section 3A.2 and 5B; present in all looks on Pixel and Windows, with the camera driver and timing capture off, so it is mostly game-side or in the dev build; needs an attribution run |
| World-art texture 8 MB | 3.72 MB | **15.1 MB (over)** | 2.61 MB | 1.65 MB + 0.64 MB meshes | build report, measured; GPU residency estimated |
| Atlas page 1 MiB | 1.30 MB largest page (pre-existing) | 1.00 MiB (at the limit) | 0.34 MB | 0.28 MB | build report, measured |
| SetPass delta <= 0.86 (F006 same-state delta) | 38.8 absolute (phone), 34.5 (Windows) | 46.0 (+19 %); Windows 38.4 | 41.6 to 42.8 (+7 to +10 %); Windows 27.6 | 16.2 to 16.7 (-58 %); Windows 12.7 | in-app recorder, dev build, measured; the frozen budget is a delta reading against the F006 same-state value, and the machine mix is uncontrolled, so these are indicative; draw and batch counts are not exposed by the player |
| Shader variants 490 | 367 estimated for the whole dev build, not per direction | same build | same build | same build (C adds the dev Universal renderer and toon shader) | build log, estimated (section 4.1) |
| APK 150 MB | 48.9 MB (one APK carries all looks) | | | | measured; per-direction delta not separable |

Within the measured set, no look misses a frozen budget on the Pixel except **A on world-art texture memory**; **allocations per frame exceed the frozen 0 in every look including the F006 control** (unattributed, section 3A.2). On GPU busy time (Perfetto, section 3A.2) C costs +0.8 ms, A +0.6 ms and B +0.4 to +0.95 ms over F006's 1.9 ms, all small against 16.7 ms. The earlier remark that C alone showed memory growth and a frame gap is not supported by the in-app series: the gap windows are the screen timeout (section 3A.4), and the sustained drift question is open until the repeat.

## 7. What the Pixel runs are not (W007-D conformance)

W007-D is "12 running machines with effects, a fixed seed, three zoom stops, one build-out stage and a fixed camera path". What was run, and where it differs:

1. **Twelve machines, W005-L, not W007-D.** The same 12-machine checkpoint as T604, loaded identically for every look (the fixed seed is the committed fixture; the simulation is deterministic). Its store reads 98 to 100 % full within the first minute, and the first screenshots show part of the machines with the orange "blocked" badge, so not all twelve produce all the time. Whether the effects (smoke, spark, belt items) are active is only what the screenshots show. A strict W007-D with all machines running needs a state in which the store is emptied continuously.
2. **Zoom stops: not driven.** At 1080 x 2410 the shell shows no zoom controls in any of the four looks (no zoom button is on screen) and a mouse-wheel event sent with `adb shell input mouse scroll` changed nothing; with one scale level there is no zoom to step. The shell's own rule hides the zoom buttons for a single-level range. I did not verify the level count with the camera model; a driver that reads `FactoryCameraController.Model.LowerBound`/`UpperBound` would settle it. The three-stop requirement is therefore **not covered** on the phone or the emulator.
3. **Camera path: adb pans, not an in-app path.** Four 600 ms one-finger pans every 16 s (down, up, left, right). In B and C the world is larger than the screen and the screenshots show the camera panned (A and C checked); in F006 the world fits the screen and the pans do nothing visible. The input process itself costs a little CPU on the device (about four `input` launches per 16 s), the same for every look.
4. **One build-out stage.** The checkpoint is a single stage (the one W005-L stage).
5. **Overlay on, no in-app counters.** See section 2 and 9.

## 8. Draft of budget set v2 (PERF-5; for the M4 task and the owner's approval; estimated)

Draft values are proposals taken from the M2 readings and labelled **estimated**. The owner approves budget set v2 and Art Bible v2 records it (R17). Items follow the PERF-5 list.

| PERF-5 item | Draft v2 value (phone = Pixel 11 Pro, release build at M5) | Basis |
|---|---|---|
| FPS target, p95, p99, intervals >= 33 / >= 50 ms (phone) | 60 Hz; p95 and p99 <= 17 ms present interval; >= 33 ms: at most 3 per 3,500-frame window; >= 50 ms: 0 per 60 s window and at most 1 per 10 min | All 8 ABAB runs 16 ms, <= 1 interval >= 33 ms; sustained: 0 to 6 per 10 min |
| FPS and p95/p99 (emulator) | keep 60 FPS, p95 19 ms, measured on a quiet host only, informational | Section 5: contention made it unusable; require a recorded host load below 30 % before the run |
| Allocations per frame | 0 (frozen), gated only after attribution; interim: no direction above the F006 control by more than 10 % in bytes per frame | In-app reading 5.0 to 5.4 KB / 79 to 87 allocations per frame in every look including the F006 control (3A.2, 5B); source unattributed (needs an Editor deep-profile run) |
| GPU world-art memory per format, phone PSS delta | <= 8 MB (frozen) for the chosen direction, reported per format (ASTC 6x6, RGBA32), mips included; phone PSS delta <= +20 MB over the F006 control | A 15.1 MB would fail; B 2.6 and C 1.7 + 0.6 MB pass. PSS spread between runs reached 16 MB, so a PSS delta needs repeated runs (>= 3 per look) |
| Page rule (size, format, mips) | <= 1 MiB per page, ASTC 6x6 for B and C, mips off for atlas pages | R13; A's RGBA32 pages sit exactly at 1 MiB |
| APK delta | <= +10 MB over the F006 release APK, measured per direction build | One shared dev APK here; no per-direction number |
| Variants and SetPass | variants <= 490 per graphics API (release baseline 356); SetPass at W007-D on the Pixel: mean <= 50 and max <= 90 per frame (in-app recorder, dev build; release to be re-read at M5) | Phone mean 38.8 (F006), 46.0 (A), 41.6 to 42.8 (B), 16.2 to 16.7 (C); max 48, 67, 78 to 81, 28 to 29 |
| GPU ms and overdraw ratio | GPU busy mean <= 3.5 ms and p99 <= 6 ms per frame at W007-D on the Pixel; overdraw (Editor proxy until a device source exists), mean per screen pixel at the highest zoom stop <= 7.0 and p95 over covered pixels <= 15 | GPU busy mean 1.9 (F006), 2.6, 2.3 to 2.9, 2.8 ms; p99 4.0 to 5.8 ms. Overdraw at the top stop: 4.6 (F006), 6.7 (A), 5.3 (B), 6.6 (C); p95 9, 14, 7, 15; peak 15, 14, 8, 26 (section 3B) |
| Cold load time to the first frame | <= 5 s on the Pixel (maximum of 3 starts), <= 12 s on the emulator | Pixel max 4.40 s; emulator max 11.57 s under load |
| 10-minute drift and thermal status | frame-time p95 and p99 unchanged between minute 1 and minute 10; thermal status 0; no window with more than 5 % missing frames; Graphics PSS drift <= 3 MB; the run holds the screen on | Open gap 1, carried to T635 (the in-app set is invalid, 3A.4); the earlier adb-driven set showed C +8.8 MB and one gap window |
| Maximum resident sprite memory while zooming | `Texture.currentTextureMemory` over the three zoom stops of W007-D, per look | The driver logs 24.5 MB in every look and window (it did not change with zoom or look; the per-direction world-art figure stays the build-report number of 4.2), so this runtime counter does not discriminate; use the build report plus a Memory Profiler snapshot at M4 |

## 9. Not obtained, and why (and what unblocks it)

| Item | Status | Reason |
|---|---|---|
| In-app 10-minute runs, drift, thermal and the C minute-8 question | **OPEN GAP 1, carried to T635** (owner decision 2026-12-10) | The first attempt is invalid (screen timeout, 3A.4). The runner fix (30 min screen-off timeout, `wake=` logging, stay-on) is committed and untested on a device. Needs the phone, about 1 hour of device time (F006, A, B, C, C again, screen on while charging or with the timeout setting). |
| Release-config spot check for B | **OPEN GAP 2, carried to T635** (owner decision 2026-12-10) | Needs the Android release build with DevTools (`BuildAndroidArm64ReleaseGles3DevTools`, committed, untested; about 940 MB output) and the phone. The release player's profiler counters read -1, so it yields frame pacing, GPU busy time and PSS only. |
| On-device draw and batch counts (PERF-4) | **partly obtained** | SetPass and triangles/vertices come from the in-app recorder; the player does not expose Draw Calls or Batches (3A.2). The Pixel's Perfetto has no GPU counter source (T604 section 3.3). |
| Overdraw capture per direction (PERF-1) | **obtained as an Editor proxy** (3B) | No device source. |
| Windows control | **done** (5B) | |
| Emulator | **done, budget not met by any look including the control** (5A) | |
| Steady-state allocation source | **not attributed** | Needs an Editor deep-profile run or a Unity Profiler capture of the dev player; the per-frame values are in 3A.2 and 5B. |
| Per-direction APK delta, per-direction shader variants | **not obtained** | One APK carries all looks (section 4). |

## 10. Risks and open items

- One device, one session, two runs per look in the ABAB series; dev build; ANGLE over Vulkan on the Pixel (the timings include ANGLE's translation).
- The GPU figure is driver busy time per wall-clock bin, not per pass; it ranks the looks (C, A, B above F006) but gives no pass breakdown. The FrameTimingManager GPU time (4.3 to 5.3 ms) uses another method and is higher; both are dev build.
- The machine mix during the 60 s windows is not controlled (6 to 12 of 12 machines running), so SetPass and triangle differences mix direction and state.
- The in-app sustained set is invalid; the earlier adb-driven set still stands for what it measured, but its C minute-8 gap is probably the same screen-timeout effect (it ran with the swipe loop, which should have held the screen; unconfirmed). Do not use either set as a drift verdict until the repeat.
- The 5 KB per frame allocation is above the frozen budget in every look; it is not attributed.
- The emulator cannot hold 60 FPS with this workload even for F006 (host median 24 %, max 68 %).
- Phone: the dev APK `F007-m2b-dev-gles3.apk` (sha256 bfac7b0addd8e20b2ea8bb59dc829eb3ec802de85895df1fb2f6558a7ff81552) is installed on the Pixel; its settings are the originals (screen-off timeout 120000 ms, stayon off). The two open gaps above are carried to T635 by owner decision of 2026-12-10.
- Leases `unity,emulator,gpu` (owner `issue-828`) are still held by this assignment's parent; I released nothing.

## 11. Files

- `performance-m2/pixel-abab/`, `pixel-sustained/`, `pixel-cold/`: per-run timestats, meminfo, GPU JSON, protocol, summaries.
- `performance-m2/emulator-abab1/`, `emulator-abab2/` (with `host-load.txt`), `emulator-sustained/`, `emulator-cold/`.
- `performance-m2/pixel-abab-run01-F006.png`, `pixel-abab-run06-F007-A.png`: screenshots at the end of two sample windows.
- Tools: `scripts/f007-t632/` (`w007d-run.ps1`, `w007d-drive.sh`, `make-w005l-set.ps1`, `summarize-run.py`).
- `performance-m2/pixel-w007d/abab/`, `cold/`: the in-app series (per-run driver result lines, timestats, meminfo, protocol, `summary.tsv`); `sustained-INVALID/` and `sustained-c2-INVALID/` kept for the record only.
- `performance-m2/emulator-w007d/` (with `host-load.txt`), `windows-control/`, `overdraw/` (12 JSON files and 12 false-colour images).
- Code: `Assets/IdleFactory/DevTools/W007DPlan.cs`, `W007DDriver.cs`; `Tests/DevTools/W007DPlanTests.cs`, `T632OverdrawProxyTests.cs`, `T632OverdrawCount.shader`; `Tests/PlayMode/T632InternalsVisible.cs`; `scripts/f007-t632/w007d-run.ps1` (phone and emulator), `w007d-win.ps1` (Windows control).
