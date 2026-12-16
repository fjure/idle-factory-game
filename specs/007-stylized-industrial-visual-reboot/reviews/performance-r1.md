# F007 R1 performance: R1 (look F007-C, continuous zoom, cap 2.0) against F006 (T664, Issue #904)

Performance Engineer (Medium tier), 2026-12-16. Covers FR-014, FR-032, SC-011 input, PERF-1, PERF-4, PERF-5, PERF-7, PERF-10. Resources: `unity,emulator,gpu` leases, owner `issue-904` (taken by the parent; not touched here). Base commit of the worktree: `c9511ce2`; no commits made (the parent commits).

**Status: PHASE 1 DONE (host side). PHONE SECTIONS PENDING** (no Pixel work on 2026-12-16 by owner decision; the phone phase runs next, short variant: ABAB at W007-D for R1 and F006, plus the 10-minute soak for **R1 only**). The F006 soak is **not run, owner decision 2026-12-16 (short variant)**. The Pixel was not connected or touched; the emulator was not used.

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

Open: the release APK's frame pacing, GPU busy time and PSS on the Pixel are PENDING (section 7); only a build with R1 promoted into the shipped profile (M5) answers SC-011.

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

**Rationale for the 2.0 zoom cap (estimated).** (1) Fill rate: at 2.0 R1 rasterises 10.5 M fragments per frame against F006's own top stop of 11.9 M, so the cap puts R1's worst-case fill at or below the shipped control. A zoom of 3.0 would be 11.5 M and 4.0 would be 12.8 M, above F006; the old uncapped C top stop was 17.1 M. (2) The draft v2 budget row (mean at the highest stop <= 7.0, p95 <= 15) is met with margin (4.04, 11). (3) The mean grows slowly beyond 2.0 because the screen is already fully covered by the floor; what grows is the number of heavy mesh layers under the finger (p99 16 to 18). The peak of 26 layers is constant at every zoom, so the hot spot is a fixed feature of the machine meshes (the white cores in the false-colour image: the machine glass and body stack), not of the zoom. (4) Honest limit: this is a proxy, and on the Pixel M2 measured GPU busy at only 12 to 17 % of the frame for A, B, C. The overdraw numbers support the cap as "no more fill than F006's top stop" and do not show it to be a hard performance requirement; the device GPU busy time at zoom 2.0 is PENDING (section 7) and should confirm or relax it. Zoom in R1 is cheaper for the CPU, not dearer: SetPass falls from 16 to 9 and draw calls from 168 to 103 between the fit and the cap (section 3).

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

Reading: R1 uses **fewer SetPass calls than F006 on the Windows player (14 against 35) and more on the Editor (16 against 11)**; the two disagree because the Editor figure counts a different pipeline path (the F006 control renders through the Editor's default sprite path, the Pixel and Windows player count the player's pass structure). The M2 phone value for the old C was 16.2 to 16.7 against F006's 38.8; the R1 phone value is PENDING and is expected near 14 to 17. Batches/draws: the SRP batcher batches the 155 world draw calls into about 4.5 batches in the player, so the draw count is not the cost driver; zoom lowers it (168 to 103). The frozen budget is not a count of batches. SetPass draft v2 rows (section 8): R1 is inside them on both platforms.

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
- Process findings: (a) `scripts/test-unity.ps1 -DevTools -Category X` throws "-Category requires -Suite..." although its help says -Category narrows a DevTools run; I ran Unity directly with `-assemblyNames IdleFactory.DevToolsTests -testFilter/-testCategory` and the temporary `Assets/csc.rsp` (deleted afterwards). (b) `test-unity.ps1` aborts before Unity because `tools/art-pipeline` pytest fails in this worktree (`test_f007_c_environment.py::test_provenance_is_complete_and_hashes_match[floor, boundary]` and a few more: source hash mismatches, 10 F in the run); not caused by this task, not investigated. (c) Passing an array through `powershell -File ... -Looks F006,F007-C` arrives as one string; use `-Command "& script ... -Looks 'F006','F007-C'"`.

## 7. Phone sections: PENDING (next session, short variant)

Protocol: `scripts/f007-t632/w007d-run.ps1` (in-app W007-D driver, `-InApp`), PERF-7 device protocol (battery saver off, brightness 128, 60 Hz, thermal status 0, 120 s cool-down, adb input/commands only, `-s 192.168.2.181:<port>`). APK: `Builds/apk/F007-r1-dev-gles3.apk` (hash in section 1; reinstall after any Unity run, which kills the adb server). Run the phase calls through `powershell -Command` so `-Looks` is an array.

| Item | Status |
|---|---|
| Pixel ABAB at W007-D, R1 and F006 (order F006, R1, F006, R1; 60 s windows): frame pacing, GPU busy, SetPass, triangles, GC per frame, PSS, Graphics PSS | **PENDING** |
| 10-minute soak, **R1 only**, screen held on (`stayon true` + 30 min `screen_off_timeout`, `wake=Awake` in every state line; battery/charging state recorded as a deviation if not charging): frame-time drift, thermal status, PSS and Graphics PSS per minute (closes the M2 minute-8 question) | **PENDING** |
| 10-minute soak, F006 | **not run, owner decision 2026-12-16 (short variant)** |
| Release-config APK on the Pixel (frame pacing, GPU busy, PSS; counters read -1): optional, `F007-r1-release-gles3-devtools.apk` ready | **PENDING / optional** |
| Cold load of R1 (3 starts) | PENDING |

## 8. Budget set v2 draft rows (PERF-5), updated for R1 (estimated; for the M4 task and the owner's approval)

Unchanged rows keep the M2 draft values (`performance-m2.md` section 8). Rows below are the ones R1 measurements touch. "Pixel" cells are PENDING until section 7 runs.

| PERF-5 item | Draft v2 value | R1 reading | Verdict |
|---|---|---|---|
| FPS, p95/p99, intervals (phone) | 60 Hz; p95 and p99 <= 17 ms; >= 33 ms: at most 3 per 3,500 frames; >= 50 ms: 0 per 60 s and at most 1 per 10 min | Windows control: p95 16.67, p99 16.68, 0 intervals >= 33 ms (dev build, measured). Pixel: PENDING | pending |
| Allocations per frame | 0 (frozen), gated only after attribution; interim: no direction above the F006 control by more than 10 % in bytes per frame | R1 5.48 KB / 88 against F006 5.31 KB / 83 in the Windows player = **+3.2 % bytes, +6 % allocations**; the extra is `DepotLinkView.PresentDepot` (226 B, 6.1 allocs). Attributed (section 4); both looks miss the frozen 0 through the shared shell snapshot rebuild (72 % of the bytes) | interim rule met; 0 not met (shared, attributed) |
| GPU world-art memory (per format), phone PSS delta | <= 8 MB; PSS delta <= +20 MB over F006 | C art 1.65 MB + 0.64 MB meshes (M2 build report); R1 art not rebuilt here; PSS PENDING | pending |
| APK delta | <= +10 MB over the F006 release APK | One shared APK; release-config APK 37.66 MB (with all prototypes) | not separable |
| Variants and SetPass | variants <= 490 per API; SetPass at W007-D mean <= 50, max <= 90 | **Variants 367 (GLES3x, release build, with R1 and the Universal renderer): 123 below the budget, 11 above the T615 baseline of 356.** SetPass R1: Windows 14.1 mean / 25 max, Editor 16 / 17 (dev build); Pixel PENDING (M2 old C: 16.2 to 16.7 / 28 to 29) | variants met; SetPass met on host, pending on phone. **Propose baseline GLES3x 356 -> 367 for the R1 build** |
| GPU ms and overdraw ratio | GPU busy mean <= 3.5 ms, p99 <= 6 ms on the Pixel; overdraw at the highest zoom stop: mean <= 7.0, p95 <= 15 | **Overdraw at the capped top stop 2.0: mean 4.04, p95 11, p99 16, max 26 (Editor proxy, estimated)**; fit 2.13, middle 3.25. GPU busy on the Pixel PENDING (M2 old C: 2.8 ms mean, p99 5.6 to 5.8) | overdraw met; GPU pending |
| Cold load | <= 5 s (Pixel), <= 12 s (emulator) | PENDING (M2: C 3.8 to 4.1 s) | pending |
| 10-minute drift and thermal | p95/p99 unchanged between minute 1 and 10; thermal 0; no window with > 5 % missing frames; Graphics PSS drift <= 3 MB; **the run holds the screen on** | R1 soak PENDING (F006 soak not run, owner decision) | pending |
| Zoom (new row, R1) | maximum zoom capped at 2.0; fragments per frame at the cap <= F006's top stop (11.9 M) | 10.5 M fragments at 2.0 (estimated) | met |
| Cue size (new row, R1, FR-029) | plated state cue >= 24 pt outer size; chevron per the 0.78 ratio | 24.0 pt outer / 22.2 pt fill; chevron 18.7 pt (measured, editor) | state plates met; chevron below 24 by design |

## 9. Risks and open items

- All R1 numbers above are Editor or Windows-host numbers, **none is a Pixel or SC-011 number**; the phone ABAB, the R1 soak and the optional release-config run are the open items for the next session.
- The SetPass count differs between Editor, Windows and (M2) phone for the same look; compare only within one platform.
- The overdraw proxy ignores alpha and the GPU's early-out; the cap rationale rests on fragment counts.
- The machine mix at the end of the warm-up is not controlled (8 running and 4 blocked in two runs, 6 running and 6 blocked in the other two); same caveat as M2.
- The Windows runs use a windowed 540 x 1200 player (the sample at the fit zoom differs from the phone framing).
- The release-config check passes no gate by design (section 1.1).
- Leases `unity,emulator,gpu` (owner `issue-904`) are still held by the parent. Unity processes of this task have all exited; `Assets/csc.rsp` and the lock file are removed.
