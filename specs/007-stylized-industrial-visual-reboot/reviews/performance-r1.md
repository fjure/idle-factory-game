# F007 R1 performance: R1 (look F007-C, continuous zoom, cap 2.0) against F006 (T664, Issue #904)

Performance Engineer (Medium tier), 2026-12-16. Covers FR-014, FR-032, SC-011 input, PERF-1, PERF-4, PERF-5, PERF-7, PERF-10. Resources: `unity,emulator,gpu` leases, owner `issue-904` (taken by the parent; not touched here). Base commit of the worktree: `c9511ce2`; no commits made (the parent commits).

**Status: DONE (host and phone).** Phase 1 (host) ran first; the Pixel phase ran later the same day when the owner made the phone available (short variant, owner decision: ABAB at W007-D for R1 and F006, plus the 10-minute soak for **R1 only**). The F006 soak is **not run, owner decision 2026-12-16 (short variant)**; the optional release-config phone run and the R1 cold-load series were not run (section 7.3). The emulator was not used.

**Label legend.** *dev build* = development player (DevTools, IL2CPP or Mono). *release build* = non-development player (still with the DevTools define: a measurement build, never a release candidate). *measured* = read from a tool or log. *estimated* = derived, or an Editor proxy. R1 is the F007-C profile (`Art/F007/Profiles/F007-C.asset`: Universal renderer, meshes, plated indicators at a fixed 24 pt, continuous zoom between "whole loop fits" and 2.0). F006 is the shipped control. Editor numbers are Unity Editor Play Mode on the Windows host (D3D12, RTX 5070 Ti), 1080 x 2410, W005-L checkpoint (12 machines), **not device numbers**.

## 1. Builds and APKs (kept out of git; `Builds/` is ignored)

| Item | Value | Label |
|---|---|---|
| Dev APK, both looks | `C:\Users\Domenik\ai-projects\idle-factory-game\w\904\Builds\apk\F007-r1-dev-gles3.apk`, 48,935,502 B, SHA-256 `032d39184d54ca3afe2b8e9b9acb4d26d05a5b6c98bc1fc0007a53aced18ffae`. `PlatformBuildCommands.BuildAndroidArm64DevelopmentGles3DevTools -noProfilerAutoconnect` (log: `profiler autoconnect False`), Development, IL2CPP, ARM64, GLES3 only, DevTools + W007-D driver. Build 4:34 min. | dev build, measured |
| Release-config APK | `...\Builds\apk\F007-r1-release-gles3-devtools.apk`, 37,664,984 B, SHA-256 `7cb5cc9bd405b4fe2fd2ca95f4d31d83ace304a31465626b2bbd60acbbbee90a`. `BuildAndroidArm64ReleaseGles3DevTools` (BuildOptions.None, IL2CPP ARM64 GLES3, DevTools define so the look switch and the driver work; profiler counters read -1). Build 3:17 min. | release build, measured |
| One APK for "F006 and R1" | The look is chosen at run time by the dev look file `files/IdleFactory-Dev/IdleFactory/Preferences/look-profile-dev.txt` (`F007-C` = R1; no file = F006), written by `w007d-run.ps1` before each cold start (as in M2). So one profiler-free dev APK serves both looks; a second F006-only APK would add nothing. | measured |
| Size vs M2 | Dev APK vs the M2 APK (`F007-m2b-dev-gles3.apk`, 48,878,946 B): +56,556 B. | measured |

Both Android builds ran from a worktree whose Library was imported fresh in this session; Unity re-serialised `ProjectSettings/*`, `UniversalRenderPipelineGlobalSettings.asset`, `GraphicsSettings` (`m_LightsUseColorTemperature` 0 to 1), `QualitySettings` (`antiAliasing` 2 to 0) and the B prototype `.png.meta` files while doing so. **The APKs were therefore built from a tree with those re-serialised values; the files were restored with `git checkout` afterwards** (`check-settings-noise.ps1`: OK; working tree has only the T664 test/tool files and this folder). The editor's active build target was left on Android by the batch builds (the Library is now Android-targeted; the next Unity run in this worktree may need a target switch and will end with "Killing ADB server").

### 1.1 Release-config build, shader variants, `check-release-build.ps1`

`F007_SHADER_LOG` and `F007_REPORT_OUT` were set for the build, `F007BuildReportExport.DumpLatest` ran after it, and `check-release-build.ps1 -BuildPath <apk> -BuildReport <json> -BuildKind Release -RequireVariantCount` was run (raw: `performance-r1/builds/check-release-Release.txt`, `release-report.json`, `release-shader.log`). Android, `development: false`, result Succeeded.

| Item | Value | Label |
|---|---|---|
| Shader variants, GLES3x, R1 + Universal renderer + F006 + A + B prototypes in one build | **367** from 84 shaders (182 snippet lines) | release build, measured (the F004 B1 counter) |
| Frozen budget / release baseline | 490 / 356 (T615). **R1 build: +11 over the baseline, 123 below the budget**. The script reports `shader-variants ... 367; the release baseline is 356` because the baseline is pinned to equality; a deliberate change needs the baseline updated. The same 367 is counted for the dev build (dev log: 367 estimated in M2 from the build log; now a counter reading). | measured |
| Release-config APK size | 37.66 MB against the 150 MB budget; the dev APK is 48.94 MB | measured |
| Script verdict | **FAIL, 938 findings, all expected for a measurement build**: the DevTools metadata (4), the dev-only holder and showcase scenes and the dev URP asset/renderer, the prototype art and names (A, B, C), prototype profile GUIDs, `Assets/csc.rsp` (the temporary define file, since removed), and the 367-vs-356 baseline line. **This is not a shippable release APK**: R1 is a prototype profile until M4/M5 promote it, so a release gate that passes "with R1 and the Universal renderer" cannot exist yet. What the check delivers here is the variant count. Same script with `-BuildKind Dev` on the dev APK: positive control passes (holder and showcase scenes seen), only the csc.rsp and DevTools-metadata findings remain (expected for a dev build). | measured |

Open: the release APK's frame pacing, GPU busy time and PSS on the Pixel were not measured (optional, section 7.3); only a build with R1 promoted into the shipped profile (M5) answers SC-011.

## 2. Overdraw (PERF-1; Editor proxy, **estimated**, not a device measurement)

Method of M2 section 3B (`T632OverdrawProxyTests.Capture`, now `internal`; counts rasterised fragments per renderer with an additive-count shader, alpha not tested, world camera only, no UI/HUD/light/post pass), reduced motion on, time stopped, shell at touch 420 dpi. Driver: `T664R1MeasureTests.StatsAndOverdraw`. The F006 control lowest stop reproduces M2 (1.64, M2 1.65).

| Look, zoom | Renderers | Mean overdraw (screen) | Fragments (M) | p95 / p99 covered | Max | Covered |
|---|---|---|---|---|---|---|
| F006, 3 (fit) | 60 | 1.64 | 4.3 | 9 / 9 | 15 | 45 % of the screen |
| F006, 4 | 60 | 2.67 | 7.0 | 9 / 9 | 15 | 63 % |
| F006, 6 (top) | 60 | 4.57 | 11.9 | 9 / 10 | 15 | 92 % |
| **R1, 0.75 (fit, whole loop)** | 155 | **2.13** | 5.5 | 6 / 12 | 26 | 100 % |
| **R1, 1.375 (middle)** | 155 | **3.25** | 8.5 | 10 / 16 | 26 | 100 % |
| **R1, 2.0 (capped maximum)** | 155 | **4.04** | 10.5 | 11 / 16 | 26 | 100 % |
| R1 what-if 3.0 (camera size set directly; not reachable) | 155 | 4.43 | 11.5 | 12 / 17 | 26 | 100 % |
| R1 what-if 4.0 (not reachable) | 155 | 4.90 | 12.8 | 12 / 18 | 26 | 100 % |

Data and false-colour images: `performance-r1/editor/overdraw-*.json|png`. M2 comparison for the old C with integer zoom: 2.67 (fit), 4.67, 6.59 (top, 17.1 M fragments); R1's continuous camera with the cap lowers the top-stop mean from 6.59 to 4.04 and the p95 from 15 to 11.

**Rationale for the 2.0 zoom cap (estimated).** (1) Fill rate: at 2.0 R1 rasterises 10.5 M fragments per frame against F006's own top stop of 11.9 M, so the cap puts R1's worst-case fill at or below the shipped control. A zoom of 3.0 would be 11.5 M and 4.0 would be 12.8 M, above F006; the old uncapped C top stop was 17.1 M. (2) The draft v2 budget row (mean at the highest stop <= 7.0, p95 <= 15) is met with margin (4.04, 11). (3) The mean grows slowly beyond 2.0 because the screen is already fully covered by the floor; what grows is the number of heavy mesh layers under the finger (p99 16 to 18). The peak of 26 layers is constant at every zoom, so the hot spot is a fixed feature of the machine meshes (the white cores in the false-colour image: the machine glass and body stack), not of the zoom. (4) Honest limit: this is a proxy, and on the Pixel M2 measured GPU busy at only 12 to 17 % of the frame for A, B, C. The overdraw numbers support the cap as "no more fill than F006's top stop" and do not show it to be a hard performance requirement; the device GPU busy time at the fit zoom is 2.97 ms against F006's 2.00 ms (section 7.1); at zoom 2.0 it was not measured on the device. Zoom in R1 is cheaper for the CPU, not dearer: SetPass falls from 16 to 9 and draw calls from 168 to 103 between the fit and the cap (section 3).

## 3. Batches, SetPass, renderers (Editor and Windows player, dev build, measured)

### 3.1 Renderer inventory by state (Editor, enabled world renderers of the world camera)

| State | F006 | R1 |
|---|---|---|
| Fresh run (no checkpoint; empty site, 4 "build here" marks, plates) | 32 (29 sprite + 3 tilemap) | **50** (1 mesh + 46 sprite + 3 tilemap) |
| W005-L (12 machines built) at the fit view | 69 | **158 to 161** (38 mesh + 118 to 120 sprite + 3 tilemap) |
| Same at the capped zoom 2.0 | 65 | 157 to 159 (view culling drops a few) |
| R1 at the W005-L state by group | | Site environment 43 + **trunks 33** + machine bodies/carriages/spinners 13+12+12, plates 12 + blobs 12, upgrade glyphs 6 + state indicators 6, effects 3, depot, deck, links |

So the base count seen here is 133 to 138 without the cue layer and **158 to 161 with the 12 machines, 12 trunk runs (33 renderers), the plated cues and effects live**. The "up to +48 from trunks and build-here marks" is not reproduced as a flat +48: trunks add 33 at 12 built machines, "build here" marks add 4 on the fresh site (one per empty unlocked location, so the sum stays bounded by 12 locations); from fresh (50) to full (161) the whole world grows by 111. Distinct materials: F006 2, R1 17 to 18 (3 shaders). The R1 count at 158 is above the earlier 133 because the earlier number was C before T658 trunks and T656 plated cues.

### 3.2 Draw calls and SetPass

| Source | F006 | R1 | Label |
|---|---|---|---|
| Editor, W005-L: SetPass calls (recorder mean; fit / middle / cap) | 11.0 / 11.0 / 11.0 (max 12) | 16.0 / 16.0 / **9.0** (max 17 / 17 / 10) | dev build, measured, Editor |
| Editor: draw calls of the last frame (`UnityStats.drawCalls`; SRP batcher draws + standard) | 81 / 87 / 74 | **168** (155 SRP + 13) / 135 / **103** | measured, one frame per stop, Editor includes the UI pass |
| Editor: triangles | ~920 | 16,200 / 15,400 / 14,400 | measured |
| Windows player (Mono dev, deep-profile-capable, 540 x 1200 window, 40 s window, 2 runs each): SetPass mean / max | 35.2 / 47 (both runs) | 14.1 / 24, 14.0 / 25 | dev build, measured |
| Windows player: triangles | ~890 | 10,100 | dev build, measured |
| Windows player with the profiler recording (deep-profile run, 20 s): draw calls mean / batches mean | 47.6 / 4.8 | 47.0 / 4.5 | dev build, measured; **first time the player reports draws and batches: they read 0 unless the profiler is enabled** |

Reading: R1 uses **fewer SetPass calls than F006 on the Windows player (14 against 35) and more on the Editor (16 against 11)**; the two disagree because the Editor figure counts a different pipeline path (the F006 control renders through the Editor's default sprite path, the Pixel and Windows player count the player's pass structure). The M2 phone value for the old C was 16.2 to 16.7 against F006's 38.8; the R1 phone value is 16.0 to 16.2 mean against F006's 38.7 to 38.8 (section 7.1). Batches/draws: the SRP batcher batches the 155 world draw calls into about 4.5 batches in the player, so the draw count is not the cost driver; zoom lowers it (168 to 103). The frozen budget is not a count of batches. SetPass draft v2 rows (section 8): R1 is inside them on both platforms.

Frame pacing on the Windows host (control only, dev build, measured): 2,400 frames per 40 s window for every run, p95 16.67, p99 16.68, max 17.05 (F006) / 18.23 (R1), no interval at or above 33 ms; GPU mean 0.03 (F006) and 0.05 ms (R1) on the RTX 5070 Ti (not informative).

## 4. Allocation attribution (the ~5 KB / ~80 allocations per frame)

### 4.1 Total, where it is and is not reproduced

| Source | F006 | R1 | Label |
|---|---|---|---|
| Windows Mono dev player, W007-D driver window, GC bytes / allocations per frame (2 runs each, 2,400 frames) | 5.31 KB / 83 (5.31, 5.32 KB; 82.8, 83.2) | **5.48 KB / 88** (5.48, 5.48 KB; 88.2, 88.1) | dev build, measured (same as the Pixel M2 reading 5.0 KB / 79 and Windows 5.1 KB) |
| Windows dev player with the binary profiler log on (deep-profiling support, 300 frames analysed): GC bytes per frame / allocations | 4.50 KB / 74.2 | 4.73 KB / 80.3 | dev build, measured (the profiler perturbs the frame loop; use for shares, not the total) |
| Editor Play Mode | about 110 KB / 2,550 per frame | about 110 KB / 2,550 | **not usable**: the Editor's own IMGUI (`OnGUI`, 46 %, and the editor windows) dominates; kept only as the reason the attribution moved to the player |

### 4.2 Named sources (dev player with deep-profiling support, W005-L, 300 frames; raw: `performance-r1/editor/alloc-win-deep-*-sources.txt`)

Every allocation sits under one entry point: **`RunShellPresenter.Refresh()` called from `CoreGameFoundationBootstrap.UpdateRunShell()` each frame**. The expensive branch (the factory snapshot rebuild, `RenderFactory`) ran on 55 of the 300 frames (about every 5.5th frame) and it allocates about 16 KB and 250 objects each time; the other frames allocate close to nothing. The per-frame mean is therefore a duty-cycled figure.

| Rank | Source (F006, per-frame mean over 300 frames) | B/frame | Allocs/frame | Share |
|---|---|---|---|---|
| 1 | `RunShellPresenter.RenderFactory` (whole branch) | 3,251 | 52.3 | 72 % |
| 1a | inside it: `RunDerivation.Rates()` (arrays per machine) | 883 | 17.8 | 19.6 % |
| 1b | `RunSnapshots.Factory()` (snapshot lists and arrays) | 741 | 7.7 | 16.4 % |
| 1c | `SlotGridModel.Describe()` (string concat and int formatting per slot) + `DescribeAll()` array | 720 + 164 | 11.0 + 0.2 | 16.0 % + 3.6 % |
| 1d | `MachineRates..ctor`, `RunSnapshots.PreviewUpgrade`, `RunSnapshots.Rates/Blockers/Contracts/RewardViews`, `RunModifiers..ctor` | 380, 317, 202, 190, 110, 103, 146 | 11.9, 4.4, 1.7, 2.8, 0.9, 1.3, 2.8 | 8.4, 7.0, 4.5, 4.2, 2.4, 2.3, 3.2 % |
| 2 | `ProductionAttentionFeed.Update()` (a `RunSnapshots.Rates()` array) | 682 | 10.9 | 15 % |
| 3 | `ContractsShellFeed.Update()` | 277 | 3.8 | 6.2 % |
| 4 | `RunShellDocument.TryGetUnobstructedScreenRect()` (a string from `Scene.GetNameInternal`) | 56 | 1.0 | 1.2 % |
| 5 | dev only: `DevToolsOverlay.Update()` (scene name string), `W007DDriver.Emit/DescribeMachines` | 58 + 47 | 1.0 + 0.5 | 2.3 % |

**R1 differs by one source**: `DepotLinkView.Present() -> PresentDepot()` calls `Object.GetName()` every frame (a managed string per call): **+226 B and +6.1 allocations per frame, R1 only** (4.7 against 4.5 KB). The look-dependent part of the allocation is this one call; the rest is the shared shell presenter and domain snapshot code that F006 also runs. All of it is game-side (not the camera driver, not the profiler, not ANGLE, since it appears in the Windows player). The frozen 0-allocation steady-state budget is missed by the shell's periodic snapshot rebuild, not by anything R1 added except the 226 B depot-name string. Not fixed here (no production changes); suggested follow-ups: cache the depot name string (R1), and let the shell reuse the snapshot lists/arrays across rebuilds or only rebuild on a revision change (shared; larger).

## 5. Cue plate size in engine

See `performance-r1/cue-size-engine.md` (measured, editor): state plates 24.0 pt including the outline (22.2 pt fill), upgrade chevron 18.7 pt (by the 0.78 ratio), identical at 100 % and 200 % text, on emuP and phoneP-card, at the fit and the capped zoom.

## 6. Test code and scripts added (measurement only)

- `Assets/IdleFactory/Tests/DevTools/T664R1MeasureTests.cs` (new; `[Category("T664")]`, inert without `IDLEFACTORY_T664_OUT`): `StatsAndOverdraw` (inventory, SetPass, draws, GC, overdraw, what-if zoom), `AllocationAttribution` + `AnalyseAllocationLogs` (binary profiler log analysis), `CueSizeInEngine`.
- `Assets/IdleFactory/Tests/DevTools/T664Builds.cs` (new): Windows dev player with deep-profiling support (calls the private `PlatformBuildCommands.Run` by reflection).
- `Assets/IdleFactory/Tests/DevTools/T632OverdrawProxyTests.cs`: `Capture` made `internal` (one word).
- `Assets/IdleFactory/DevTools/W007DDriver.cs`, `W007DPlan.cs`: optional `prof=<file>` driver option records a binary profiler log of the sample window (default off; DevTools only, no production code).
- `scripts/f007-t664/w664-win.ps1`: `w007d-win.ps1` plus `-ExtraOptions`, `-PlayerArgs`.
- Raw data (8.5 MB): `performance-r1/editor/`, `windows-plain/`, `windows-deep/` (profiler `.raw` logs of 2.1 and 2.4 GB deleted after the analysis; regenerate with `w664-win.ps1 -ExtraOptions prof=__PROF__ -PlayerArgs -deepprofiling` on `Builds/win-deep/IdleFactory.exe`), `builds/`.
- Process findings: (a) `scripts/test-unity.ps1 -DevTools -Category X` throws "-Category requires -Suite..." although its help says -Category narrows a DevTools run; I ran Unity directly with `-assemblyNames IdleFactory.DevToolsTests -testFilter/-testCategory` and the temporary `Assets/csc.rsp` (deleted afterwards). (b) `test-unity.ps1` aborted before Unity because `tools/art-pipeline` pytest failed (`test_f007_c_environment.py::test_provenance_is_complete_and_hashes_match`); cause: #903 had hashed CRLF working copies; fixed in this branch by the parent (commit 93083bdf, LF hashes), art pipeline now passes. (c) Passing an array through `powershell -File ... -Looks F006,F007-C` arrives as one string; use `-Command "& script ... -Looks 'F006','F007-C'"`.

## 7. Phone sections (Pixel 11 Pro, 2026-12-16 afternoon, short variant)

Protocol: `scripts/f007-t632/w007d-run.ps1 -InApp` (in-app W007-D driver: W005-L checkpoint pushed before each run, 30 s warm-up, 60 s sample at the fit zoom, overlay hidden), PERF-7 device protocol (battery saver off, brightness 128 manual, 60 Hz fixed, `stayon true` + 30 min `screen_off_timeout`, adb commands only, WiFi adb `192.168.2.181:43827`). APK `Builds/apk/F007-r1-dev-gles3.apk`, on-device SHA-256 `032d3918…ffae` (matches section 1). Thermal status 0 and `wake=Awake` in every state line (29 lines); the phone was on AC power throughout (battery 32 % to 80 %, charging). Phone settings restored by the runner (original = restored for every phase). Leases `unity,emulator,gpu` held by `issue-904` for the whole run; no Unity process ran. Data: `performance-r1/pixel-abab/`, `pixel-abab-f006-rerun/`, `pixel-sustained/` (TimeStats, decoded Perfetto `*-gpu.json` via `pftrace-gpu.py`, meminfo, driver result, one screenshot per look and series). The raw Perfetto traces (about 1 MB each), the soak logcat and the duplicate screenshots stay outside git, as in M2. Summary: `uv run --with protobuf python -I scripts/f007-t632/summarize-run.py <dir> --uid 10358`.

**Deviations.** (1) The F006 runs of the planned ABAB (`pixel-abab/run01-F006`, `run03-F006`) are **invalid**: the phone's secure lock screen came back after the screen-off cool-down, so the game never reached the foreground (screenshot shows the lock screen; "driver warm-up marker NOT seen"; no SurfaceView layer). They are kept as evidence and excluded. (2) F006 was re-run twice right after (`pixel-abab-f006-rerun/`) with the owner having unlocked the phone and a new runner switch `-CooldownScreenOn` (app force-stopped for the 120 s cool-down, screen left on, so the lock screen cannot return). The order is therefore R1, R1, then F006, F006, not interleaved, and the F006 reruns started cooler (SoC 33 °C against 33 to 39 °C for the R1 runs). (3) The R1 runs `run02`/`run04` also met the lock screen and were cleared by hand (run04 waited about 73 s); the sample window starts only after the driver's warm-up marker, so both windows are valid. Cold-load times from this series are not usable for the same reason.

### 7.1 ABAB at W007-D (60 s windows)

| Look | Run | Frames (SF) | p50/p95/p99 (SF, ms) | SF >= 33 / >= 50 | Driver max frame (ms), >= 33 / >= 50 | GPU busy mean / p95 / p99 (ms), % | SetPass mean / max | Triangles | GC per frame | PSS / Graphics (MB) |
|---|---|---|---|---|---|---|---|---|---|---|
| R1 | run02 | 3487 | 16/16/16 | 1 / 1 | 49.9, 1 / 0 | 2.96 / 3.79 / 4.69, 17.7 % | 16.0 / 26 | 14,991 | 5.22 KB / 84.2 | 436.6 / 139.0 |
| R1 | run04 | 3492 | 16/16/16 | 2 / 2 | 49.9, 2 / 0 | 2.98 / 3.82 / 4.65, 17.9 % | 16.2 / 24 | 15,011 | 5.32 KB / 85.5 | 427.3 / 138.9 |
| F006 | rerun01 | 3490 | 16/16/16 | 0 / 0 | 19.1, 0 / 0 | 2.00 / 3.01 / 3.91, 12.0 % | 38.8 / 46 | 838 | 5.09 KB / 79.7 | 428.1 / 138.8 |
| F006 | rerun02 | 3496 | 16/16/16 | 0 / 0 | 17.7, 0 / 0 | 2.01 / 2.94 / 3.86, 12.1 % | 38.7 / 47 | 820 | 5.06 KB / 79.3 | 435.7 / 138.8 |

Reading (dev build, measured):
- **GPU:** R1 costs **+0.96 ms GPU busy per frame over F006 (+48 %)**, about the old C's +0.82 ms in M2. Mean 2.97 ms and p99 4.7 ms are inside the draft budget (3.5 / 6 ms). The fill-rate cap rationale (section 2) holds: at the fit zoom GPU time is about 18 % of the frame.
- **SetPass:** R1 needs **16 SetPass calls against F006's 39**, about 2.4 times fewer. R1 draws 18 times F006's triangles (15.0 k against 0.83 k).
- **Memory:** PSS and Graphics PSS show **no R1 delta**: 432 against 432 MB PSS, 139.0 against 138.8 MB Graphics.
- **GC per frame:** R1 +3.5 % bytes, +7 % allocations. This matches the Windows attribution in section 4 (`DepotLinkView.PresentDepot`).
- **Pacing:** All four runs hold 60 Hz with p95 and p99 at 16.7 ms. **R1 shows 1 to 2 three-vsync hitches per minute (about 50 ms), F006 none.** SurfaceFlinger counts them as >= 50 ms. The driver's own frame timer reads 49.9 ms, just under 50 ms.

### 7.2 10-minute soak, R1 only

| Minute | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 |
|---|---|---|---|---|---|---|---|---|---|---|
| Frames (SF) | 3500 | 3514 | 3519 | 3520 | 3521 | 3511 | 3513 | 3512 | 3509 | 3517 |
| SF >= 33 / >= 50 | 1/1 | 3/2 | 1/1 | 0/0 | 4/2 | 3/1 | 2/0 | 1/0 | 2/1 | 4/1 |
| Driver p95 / p99 (ms) | 16.68/16.73 | 16.68/16.73 | 16.68/16.72 | 16.72/16.79 | 16.70/16.77 | 16.74/16.87 | 16.71/16.78 | 16.73/16.80 | 16.75/16.85 | 16.68/16.74 |
| Driver max (ms) | 49.9 | 49.9 | 66.6 | 33.2 | 50.0 | 83.2 | 33.3 | 33.3 | 66.7 | 49.9 |

- **Stable over 10 minutes:**
  - Thermal status 0 in all 21 state lines; skin 37.0 to 38.5 °C, SoC 39 to 41.8 °C.
  - No window with missing frames (3,500 to 3,521 per minute).
  - p95 and p99 unchanged from minute 1 to minute 10.
  - GPU busy for the whole 600 s: mean 2.82 ms, p95 3.80, p99 5.18, 16.9 %.
  - SetPass 15.9 to 16.3; GC 5.2 to 5.4 KB per frame, flat.
- **Memory:** PSS at the end 405.8 MB, Graphics 139.0 MB, the same Graphics figure as the ABAB runs. There is no in-run Graphics drift reading, because the runner takes meminfo at the end only.
- **M2 minute-8 question: closed.** With the screen held on there is no pause or gap in any minute.
- **Hitches over the budget:**
  - Driver >= 50 ms: **3 intervals in 10 minutes**, of 66.6, 83.2 and 66.7 ms.
  - SurfaceFlinger >= 50 ms: 9 intervals.
  - The draft budget allows at most 1 per 10 minutes. The F006 soak was not run (owner decision), so the 10-minute comparison is missing. In the 60 s ABAB windows F006 had none.

### 7.3 Not run

| Item | Status |
|---|---|
| 10-minute soak, F006 | not run, owner decision 2026-12-16 (short variant) |
| Release-config APK on the Pixel | not run (optional; APK ready) |
| Cold load of R1 (3 starts) | not run; the ABAB launch times are lock-screen-distorted (F006 reruns read 3.3 to 3.5 s "loaded after", unlocked) |

## 8. Budget set v2 draft rows (PERF-5), updated for R1 (estimated; for the M4 task and the owner's approval)

Unchanged rows keep the M2 draft values (`performance-m2.md` section 8). Rows below are the ones R1 measurements touch. Pixel cells come from section 7 (dev build, measured).

| PERF-5 item | Draft v2 value | R1 reading | Verdict |
|---|---|---|---|
| FPS, p95/p99, intervals (phone) | 60 Hz; p95 and p99 <= 17 ms; >= 33 ms: at most 3 per 3,500 frames; >= 50 ms: 0 per 60 s and at most 1 per 10 min | Windows control: p95 16.67, p99 16.68, 0 intervals >= 33 ms. **Pixel R1: 60 Hz, p95/p99 16.7 ms; >= 33 ms 1 to 2 per 3,500 frames (met); >= 50 ms (SurfaceFlinger) 1 to 2 per 60 s and, in the soak, 3 per 10 min by the driver timer (66 to 83 ms), 9 by SurfaceFlinger.** F006 in the same session: 0 / 0 | p95/p99 and >= 33 ms met; **>= 50 ms not met by R1** (F006 met in the 60 s windows) |
| Allocations per frame | 0 (frozen), gated only after attribution; interim: no direction above the F006 control by more than 10 % in bytes per frame | R1 5.48 KB / 88 against F006 5.31 KB / 83 in the Windows player = **+3.2 % bytes, +6 % allocations**; the extra is `DepotLinkView.PresentDepot` (226 B, 6.1 allocs). Attributed (section 4); both looks miss the frozen 0 through the shared shell snapshot rebuild (72 % of the bytes) | interim rule met; 0 not met (shared, attributed) |
| GPU world-art memory (per format), phone PSS delta | <= 8 MB; PSS delta <= +20 MB over F006 | C art 1.65 MB + 0.64 MB meshes (M2 build report); R1 art not rebuilt here. **Pixel PSS R1 427 to 437 MB against F006 428 to 436 MB; Graphics 139.0 against 138.8 MB: delta about 0** | PSS delta met; art memory not re-measured |
| APK delta | <= +10 MB over the F006 release APK | One shared APK; release-config APK 37.66 MB (with all prototypes) | not separable |
| Variants and SetPass | variants <= 490 per API; SetPass at W007-D mean <= 50, max <= 90 | **Variants 367 (GLES3x, release build, with R1 and the Universal renderer): 123 below the budget, 11 above the T615 baseline of 356.** SetPass R1: Windows 14.1 mean / 25 max, Editor 16 / 17 (dev build); **Pixel 16.0 to 16.2 mean / 24 to 26 max (soak max 37), F006 38.7 to 38.8 / 46 to 47** | variants met; SetPass met on host and phone. **Propose baseline GLES3x 356 -> 367 for the R1 build** |
| GPU ms and overdraw ratio | GPU busy mean <= 3.5 ms, p99 <= 6 ms on the Pixel; overdraw at the highest zoom stop: mean <= 7.0, p95 <= 15 | **Overdraw at the capped top stop 2.0: mean 4.04, p95 11, p99 16, max 26 (Editor proxy, estimated)**; fit 2.13, middle 3.25. **GPU busy on the Pixel at the fit zoom: mean 2.96 to 2.98 ms, p99 4.65 to 4.69 (soak: 2.82 / p99 5.18); F006 2.00 / 3.9** (+0.96 ms, +48 %). GPU at zoom 2.0 on the device not measured (the driver samples at the fit zoom) | overdraw met; GPU met at the fit zoom |
| Cold load | <= 5 s (Pixel), <= 12 s (emulator) | not run for R1 (section 7.3); F006 reruns 3.3 to 3.5 s; M2 C 3.8 to 4.1 s | not measured for R1 |
| 10-minute drift and thermal | p95/p99 unchanged between minute 1 and 10; thermal 0; no window with > 5 % missing frames; Graphics PSS drift <= 3 MB; **the run holds the screen on** | **R1 soak: p95/p99 unchanged (16.68/16.73 at minute 1, 16.68/16.74 at minute 10), thermal 0 throughout, no window with missing frames, Graphics PSS 139.0 MB at the end equal to the ABAB runs (no in-run drift reading)**; F006 soak not run (owner decision) | met except the >= 50 ms row above |
| Zoom (new row, R1) | maximum zoom capped at 2.0; fragments per frame at the cap <= F006's top stop (11.9 M) | 10.5 M fragments at 2.0 (estimated) | met |
| Cue size (new row, R1, FR-029) | plated state cue >= 24 pt outer size; chevron per the 0.78 ratio | 24.0 pt outer / 22.2 pt fill; chevron 18.7 pt (measured, editor) | state plates met; chevron below 24 by design |

## 9. Risks and open items

- The Pixel numbers are dev-build numbers at the fit zoom; none is an SC-011 (release, shipped-profile) number. Open: the release-config phone run, the R1 cold load, the F006 soak (owner decision), GPU time at zoom 2.0 on the device.
- **New finding: R1 has periodic three-vsync hitches** (about 50 ms, 1 to 2 per minute; three of 66 to 83 ms in 10 minutes), F006 none in the same session. Not attributed: GC per frame is nearly equal to F006, thermal state is 0, and the hitches persist over all 10 minutes, so shader compilation at start-up is unlikely. Candidate for the R1.1 performance follow-up (a profiler capture of a hitch frame with a `-noProfilerAutoconnect` build attached on demand).
- F006 and R1 were not interleaved on the phone (deviation 7, lock screen); the F006 reruns started about 2 to 5 °C cooler.
- The SetPass count differs between Editor, Windows and (M2) phone for the same look; compare only within one platform.
- The overdraw proxy ignores alpha and the GPU's early-out; the cap rationale rests on fragment counts.
- The machine mix at the end of the warm-up is not controlled (8 running and 4 blocked in two runs, 6 running and 6 blocked in the other two); same caveat as M2.
- The Windows runs use a windowed 540 x 1200 player (the sample at the fit zoom differs from the phone framing).
- The release-config check passes no gate by design (section 1.1).
- Leases `unity,emulator,gpu` (owner `issue-904`) were released after the phone phase. Unity processes of this task have all exited; `Assets/csc.rsp` and the lock file are removed.
