# Direction C, first machine (T626): Miner mesh, toon shader, `F007-C` profile, lit floor

**Status**: built and tested in the editor and on the Windows player (workstation). **Nothing here ran on the Pixel** (the Pixel run is the owner's, T642 and T645). Evidence labels: **E-test** (an automated test in this commit), **E-build** (a build or check of this commit), **E-meas** (measured on the workstation, editor or Windows player, not the phone), **H** (hypothesis, owner or device decides).
**Author**: 3D and Render Artist with Technical Artist, Medium tier (Sonnet, high reasoning). **Independent review**: Art Director and Software Architect reviews follow the commit; the author does not review this document. `provenance.json` `reviewedBy` records the Art Director (Technical Artist lens) review of b444bdbc, 2026-12-01: APPROVE_WITH_CONDITIONS, F1 resolved in ddc2e705, knownGaps F2, F4, F6 (the record lives in the driver, so it stays regenerable).
**Source of intent**: brief [C.md](C.md) sections 3 to 10, 15, the spike [C-spike.md](C-spike.md) section 7 ("T626 must own"), owner checkpoint decisions Q6, Q7, Q10, G2, G3 in [owner-checkpoints.md](../owner-checkpoints.md).

## 1. What was built

| Item | Path | Role |
|---|---|---|
| Miner source and export | `art-source/f007/prototype/C/miner/` (`miner_mesh_build.py`, `miner-mesh.params.json`, `pipeline_miner.py`, `export/`, `manifest.json`, `provenance.json`, `check-report.json`, `reference/silhouette-mask.png`) | Direction B's Miner adapted for real time, exported once through headless Blender on the `mesh-export` route |
| Mesh-export checks | `tools/art-pipeline/art_pipeline/mesh_export.py`, `checks_v2.py` (`check_mesh_nodes`, `read_gltf_summary` node and primitive data), `blender/export_mesh.py` (`builder` hook) | Unit and scale, pivot, triangle count, material and variant counts, shadow-caster flag, named nodes and draw budget |
| C shaders | `Assets/IdleFactory/Art/F007/Prototype/C/Rendering/F007CToon.shader`, `F007CClay.shader`, `F007CLitFloor.shader` and their materials | Toon (ramp, rim, emissive), clay frame, lit floor |
| Mesh assets | `Art/F007/Prototype/C/Mesh/` (FBX, swatch atlas, emissive mask, shared ramp, blob) and `Machines/F007CMiner.prefab` | Imported byte for byte by `F007CArtIntegration`, rules in `F007CMeshImport` |
| Profile | `Art/F007/Profiles/F007-C.asset` | Mesh set, dev pipeline asset, sort-order table (F2), S3 depth data, glyph rows |
| Runtime | `Unity/Presentation/World/MeshMachineView.cs`, `LampPool.cs`, `MinerMotion.cs`; `Unity/Presentation/Look/MeshLookSettings.cs` (`SortOrderTable`, `MeshDepthSettings`, `DuskKeyLight`), `LampAllocator.cs` (allocator, fade, floor chunk plan) | Pure data and rules below the engine boundary, and the views that apply them |
| Showcase | `DevTools/FirstMachineShowcase.cs` (the C path), `DevRenderPipelineSwitch.ApplyFor` | C joins the T647 seam; the C renderer is applied on entering C and restored on leaving it |

## 2. Model reuse and the real-time adaptations (brief C section 7)

The Miner is Direction B's model (`B/miner/miner_render.py`): the same wedge hull rising to the rear, the feed rail from the mast head to the bit guide, the carriage assembly on the rail, the work lamp and the bumper lamp, the ore vein. Adapted only for real time: a one-segment bevel on the main masses (whose strip faces take the worn-edge swatch) instead of the bevel stack, no bolts, 10-sided cylinders, three rock facets instead of an icosphere scatter. Result: **1,556 triangles** (brief allows 3,000), **one material**, **three mesh nodes** (`Body`, `Carriage`, `Spinner`) so three draws share one material instance, and the empties `RailStart`, `RailEnd`, `SpinnerPivot`, `LampWork`, `IndicatorAnchor`. Footprint centre at the origin, ground at y 0, 1 unit = 1 world unit. The clay frame (brief C section 7) is rendered in Unity from the exact exported mesh with `F007CClay` (one flat grey, no ramp, rim, emissive, lamps or shadow; lit clay since T648, see C.md section 7 amendment and `c-first-machine/*-clay-lit-t648.png`); `F007CMinerRenderTests` writes the C and clay frames when `IDLEFACTORY_SHOWCASE_SHOTS` is set.

## 3. The shader (brief C section 3)

Ramp texture 4 columns (shade, mid, light, sheen) by 5 rows (steel, copper, concrete, cast iron, glass); a mesh selects its row through UV1.x, the swatch of the albedo atlas through UV0 (one texture, one material, one draw). Thresholds 0.15 and 0.55 with a narrow smoothstep. Step ratios (E-test `TheRampTextureHasOneRowPerMaterial...`, pytest): steel about 1.3:1, copper 1.6:1 light to mid with a sheen window above the light band, concrete about 1.12:1, cast iron about 1.15:1 and the strongest rim. The result never goes below the cool shade floor (Y 0.045). Cool rim (hue 218), emissive mask on the two lamp lenses, state-driven through a per-machine material instance. **2 variants** (`_ADDITIONAL_LIGHTS` on or off); SRP Batcher compatible (E-test). Lamps are read in ground-plane light space: the mesh lies behind the sprite plane at its root depth (S3), so `_RootDepth` is removed from the fragment position before the lamps are read; the floor sprites at z = 0 and the mesh then see a lamp at z = -1.2 with the same distance maths.

Blob (brief C section 4): a soft ellipse sprite at the plate centre on the floor plane, sorted below every mesh, excluded from the silhouette IoU (the renders hide it). It never animates.

## 4. Decisions

### 4.1 N1 against look-profile rule 3

Rule 3 forbids silent fallbacks **between profiles**: a missing key is an error, never another profile's art. N1 asks for a Universal-renderer profile with a missing dev pipeline asset to fail visibly and stay on the 2D renderer. The two do not conflict because the renderer is platform state and not art: `LookProfile.RendererProblem()` returns the coded problem `lookprofile.renderer.missing` (it is deliberately not part of `FirstProblem`, the profile itself is sound); `DevRenderPipelineSwitch.ApplyFor` then logs it (`Debug.LogError`), changes nothing (the shipped 2D URP asset stays), and returns `Missing`; the showcase shows "Direction C: lookprofile.renderer.missing: ..." and **draws nothing**, neither C art nor A or B art. The shipped 2D renderer staying active is the absence of a switch, not a substitute profile. `FirstMachineShowcaseModel.DescribeMesh` reports the same problem as `Invalid`. E-test: `AProfileThatNamesTheUniversalRendererWithoutItsAssetIsInvalid...`, `AProfileWhoseDevPipelineAssetIsMissingLogsTheErrorStaysOnThe2DRendererAndDrawsNothingForC`.

### 4.2 Per-profile sort-order table (F2)

`SortOrderTable` on the profile (data, not constants), bottom to top: floor sprites at order 0 on `WorldBase`/`WorldDeck`, blob (`Default` -100), mesh (`Default`, 8 x row), marker (`Overlay` 1000 + 8 x row), **effect (`Overlay` 2000 + 8 x row, moved off the shipped `Effects` layer that sorts above the frame)**, selection frame (`Overlay` 3000 + 8 x row), state indicator and upgrade marker (`Overlay` 4000 + 8 x row). Row stride 8 leaves free orders between rows; a 2D sprite that must sit between two rows takes `InterleaveOrder`. `FirstProblem` rejects the `Effects` layer, categories that do not rise, and bands that collide. The numbers are the spike's; `TheProfileSortTableOfCIsTheSpikeTableAsProfileData` keeps both copies equal. A, B and F006 have no table and keep the shipped constants (`MachineIndicatorView.SetSortOrders(null)`).

### 4.3 S3 mesh depth

`z = zBase + (plateY - yFrontRow) x cot(e)` with `zBase >= maxMeshHeight x sin(e) + margin`, all profile data (`MeshDepthSettings`): **zBase 4.0, e = 30 degrees (a 2:1 plate, cot = 1.732), maxMeshHeight 3.4 (the tall spike mesh, covering the stage-3 gantry), margin 0.5, minimum zBase 2.2, yaw 45 degrees**. `FirstProblem` rejects a zBase below the minimum. One F006 row pitch (2.25) is 3.9 units of depth. E-test: the formula, the monotone depth over the shipped lattice rows, and the top of the mesh staying at least the margin behind the sprite plane at every row and pose.

### 4.4 Multi-row pieces (G3)

The per-profile data supports the rule: a multi-row piece (the stage-3 gantry) is a mesh with row-consistent depth, i.e. the same `MeshDepthSettings` and `SortOrderTable`, and `maxMeshHeight` 3.4 already covers it. Single-row pieces stay 2D. Only the Miner is built here.

### 4.5 Lamp allocation (Q7)

`LampAllocator`: the depot lamp, the selected machine's lamp (if its state has lights on), then the running machines nearest the camera centre (ties: lower layout sort key, then lower id), at most four. A stopped machine (lights off) is never a real light. `LampPool` owns exactly four point lights, a lamp keeps its slot while it stays chosen, a slot that changes its lamp fades out, moves and fades in (0.25 s in total, instant with reduced motion), intensity is constant. Lamp level per state (`MachineLampLevel`): Running full, Paused 0.4 (dimmed), Waiting, Missing input, Storage full and Inactive off. E-test: 13 candidates, priorities, ties, input order, state changes.

### 4.6 Lit floor chunking and lamp allocation per chunk (G2)

**G2 status: design delivered; whole-world measurement open (an owner device step).** Nothing in this document closes G2; the workstation numbers in section 5 and the synthetic fixture are inputs to the owner's Pixel run, not its result.

The problem the spike left open: the real floor is tilemap chunks, and Forward gives each renderer its **four most important lamps by its own bounds**, so a per-chunk choice could drop a lamp the Q7 priority wants and could differ between neighbouring chunks (a seam). The design:

1. **The cap equals Forward's limit.** The global pool holds at most four real lamps (WB 14), so no chunk can see more than the pool. Forward's per-object importance sort never cuts one, and the Q7 priority is decided once, globally, by the allocator, not per chunk.
2. **Every chunk is lit by the key and the cool ambient** (`F007CLitFloor`, ground normal fixed). A chunk **that a pool lamp reaches** (`LitFloorChunkPlan.LampReaches`: the lamp's sphere cuts the floor in a circle of radius sqrt(range^2 - height^2)) uses the lamp material (`_LampsOn` = 1, the light loop); every other chunk uses the key material (`_LampsOn` = 0, a uniform branch skips the loop; no second shader variant).
3. **No seam.** A lamp beyond its range adds exactly zero, so the lamp variant and the key variant give the same pixels wherever the lamp does not reach; the switch at a chunk edge is invisible. E-test `TheChunkedFloorRendersTheSamePixelsAsTheNaiveFloor...` compares the chunked floor with the naive floor (every chunk reads the loop) and requires the same pixels within one 8-bit level, with controls that the lamps and the key do change the floor.
4. **Cost scales with the lamp-reached area, not the world.** The lamp loop runs on the chunks the pool reaches (about one cell around each lamp), not on the whole world.

Implemented for the showcase plate area: the plate and 25 chunks of 2 x 2 pitches (5.83 x 4.5 world units) around it, the pool from the machine's work lamp (`MeshMachineView.LampLightPosition`).

## 5. Measurements (E-meas, workstation; not the Pixel)

All numbers below are from `F007CLitFloorTests` (raw file `c-first-machine/lit-floor-cost.json`): editor Play Mode on an NVIDIA GeForce RTX 5070 Ti (Direct3D12), the Universal dev pipeline, a 2160 x 4800 render target (the phone frame at 2x), a synchronised render (camera render plus a one pixel GPU readback), 40 warm-up frames and 150 timed renders per variant, mean over the samples. **They are workstation numbers: only the ratios and the lamp-loop share transfer to the phone; the GPU is far faster than the Pixel's and the CPU submit time is part of every sample.**

**Fixture A, the chunk grid** (98 chunk renderers in two layers, the floor design of section 4.6; 18 of the 98 chunks are reached by the four lamps, a lamp-loop share of 18.4 %). This fixture is submit-bound on this host and cannot show fill cost: unlit sprite 5.90 ms, key-only floor 4.52 ms, naive lit floor 4.50 ms, chunked lit floor 4.48 ms (all inside the run-to-run spread; the unlit sprite shader is not cheaper than the lit one here). It is kept because it proves the design at the draw level: the chunked and the naive floor render the same pixels (`TheChunkedFloorRendersTheSamePixelsAsTheNaiveFloor...`, maximum channel delta at most one 8-bit level, with controls), and no chunk reads more than four lamps.

**Fixture B, the overdraw stack** (40 full-screen layers per pixel, alpha blended, so the GPU fill dominates), which is where the shader cost shows:

| Floor shader | Mean ms | Against unlit | Against key-only |
|---|---|---|---|
| Unlit (`Sprite-Unlit-Default`) | 5.67 | 1.00 | |
| Key and ambient only (`_LampsOn` 0) | 5.47 | 0.96 | 1.00 |
| Lit, lamp loop on every pixel (the spike's naive floor, `_LampsOn` 1, four lamps) | 8.37 | 1.47 | 1.53 |
| **Chunked estimate at the chunk-count share** (key-only plus 18.4 % of the lamp loop's extra cost; see the correction below) | 6.00 | 1.06 | 1.10 |

Reading, with the means above and the **p50-based ratios** next to them (the p50 is the steadier statistic on this host: lit over unlit **1.61**, lit over key-only **1.71**, key-only over unlit 0.94; the means give 1.47, 1.53 and 0.96): (1) the key-and-ambient floor costs the same as the unlit floor, so **lighting the floor by the key and the ambient is free in fill terms**. (2) The four-lamp loop is the whole cost: +53 % (mean) to +71 % (p50) of the floor shading on every pixel it runs on, 2.9 ms over 40 layers here. (3) **Correction of the 18.4 %.** It is a **chunk-count share on the 98-renderer fixture, not an area share of the visible floor**: the grid is 7 x 7 chunk positions in two layers (49 positions x 26.25 world units squared = 1,286 wu² per layer, about 2.5 times the 518 wu² that the 2160 x 4800 view shows), so most chunks are off screen and the 18 lamp chunks are 9 positions that cover about 236 wu², i.e. **up to about 45 % of the visible floor**. With 45 % the chunked estimate is about 5.47 + 0.45 x 2.9 = 6.8 ms (1.2x unlit, 0.81x naive), not 6.0 ms. (4) **Granularity.** A 2 x 2 pitch chunk is about 26 wu² (5.83 x 4.5) while a lamp's floor footprint is a circle of radius sqrt(3.2² - 1.2²) = 2.97 wu (27.7 wu²), so each lamp marks 4 to 6 chunks; four lamps mark 16 to 24 chunks of the roughly 20 chunk positions that a fit-all phone view shows, so **at fit-all half or more of the visible floor, quite possibly all of it, is lamp-reached and the chunked floor then costs about what the naive floor costs**. The chunking helps only where lamps are few or far apart or the view is zoomed in. The whole-world number is therefore the Pixel measurement in the capture plan, not an extrapolation from here. (5) **Variant counts:** the four C shaders add 7 variants (toon 2, clay 1, lit floor 2, explicit sprite material 2); an earlier risk line said 9 by mistake; 11 is the dev APK's total over the 356 release baseline (367), which also includes the layer blend and DevTools shaders.

**Proposal for the owner, not a decision: lever order if the Pixel fails the gate.** L1 finer chunks or a per-lamp reach quad (the loop on a quad of the lamp footprint instead of 2 x 2 pitch chunks); L2 lamp range 3.2 to about 2.5 world units; L3 the floor reads at most two lamps (the machines still read the pool); L6 the key-only floor (variant B) as the stop line. L4 (a vertex-lit lamp term on the chunk meshes) and L5 (a baked lamp pool decal) change the look and need an owner decision first.

**Synthetic whole-world fixture (workstation only; `c-first-machine/whole-world-fixture.json` and `whole-world-fixture-lines.txt`).** The checkpoint-2 showcase now carries the fixture of the capture plan: twelve static Miners on the shipped 4 x 3 lattice, the depot lamp plus the Q7 pool (all four lamps on, every machine Running), a chunked floor over the fit-all view and the floor variants A (2D unlit control, no mesh), B (key-only), C (naive lit), D (chunked lit); it is **synthetic, not the real world**. Measured once in editor Play Mode (RTX 5070 Ti, D3D12, 1080 x 2410 target, 30 warm-up and 120 timed synchronised renders per variant):

| Variant | Floor renderers | Lamp-material chunks | Reached share of the visible floor | Mean ms | p50 ms | p95 ms | SetPass |
|---|---|---|---|---|---|---|---|
| A 2D unlit control | 32 | 0 | 0 | 1.62 | 1.14 | 3.45 | 21 |
| B key-only | 32 | 0 | 0 | 1.43 | 1.18 | 2.71 | 63 |
| C naive lit | 32 | 32 | 1.00 | 1.44 | 1.18 | 3.69 | 63 |
| D chunked lit | 32 | 8 | 0.50 | 1.43 | 1.17 | 3.77 | 63 |

Reading: (1) the timings do not separate the variants: at this size the frame is submit-bound on this GPU (about 1.4 ms in every variant), so the fixture's workstation run proves that it builds, switches and logs, not what the lit floor costs; the cost evidence stays the overdraw table above and the Pixel run. (2) **The counts are the result:** at fit-all of the synthetic phone view the four pool lamps reach **8 of 32 chunks, 50 % of the visible floor** (about 1.30 million of 2.60 million pixels), the first real reading of the reached share on a 4 x 3 lattice and consistent with the "half or more" warning above. With the overdraw table's cost per lamp-loop pixel the chunked floor is then about 5.47 + 0.50 x 2.9 = 6.9 ms against 8.4 ms naive on that fixture (an estimate, workstation only). (3) SetPass is 21 for the control and 63 with twelve meshes (each machine owns one material instance), which is the draw-call price of the mesh path that the Pixel run also records. (4) `renderThreadMs` reads -1 in the editor; the recorder is read in a dev build where it is valid.

## 6. C-spike section 7 must-owns

| Item | Result |
|---|---|
| **F2** per-profile sort table, effect on `Overlay` | Done, section 4.2 |
| **S3** depth from the plate position | Done, section 4.3 |
| **S4** fail closed on every dev build path | `F007CSpikeAssets.BuildAndroidSpike` now calls `DevSceneScriptCheck.AssertResolvable` before `BuildPlayer` (it did not); `PlatformBuildCommands.Run` already does for every `IDLEFACTORY_DEV` build. `EveryBuildPlayerCallThatCanCarryTheDevToolsDefineAssertsItsDevScenesFirst` lists all three `BuildPlayer` sites and fails on a new one; the T562 capture build never carries the define. E-test |
| **S5** zero shader and resource errors in the dev player | Verified on the **Windows development player** (D3D12, Mono), not on the phone. `PlatformBuildCommands.BuildWindows64DevelopmentDevTools` built the player; `scripts/f007-c/check-dev-player-log.ps1` started it as `IdleFactory.exe -batchmode -f007-showcase-selftest` (no window, no input) and scanned its log: **0 findings**, 313 log lines, the self-test line `[F007Selftest] pass`, eleven showcase visits with `machineShown=True` (A, C, C with clay, C reduced, B, A, the four fixture floor variants, A), rerun after remediation round 1 with the fixture and the clay fix in the player, C on `pipeline=F007C_UniversalURP`, B and A on `IdleFactoryURP` again after leaving C. The dev pipeline asset is in no quality level, so URP prefilters the player by the shipped asset (finding F5): no shader or resource error followed (the toon, clay, floor and sprite shaders and the dev pipeline's utility shaders all compiled and ran). The log is `c-first-machine/dev-player-selftest.txt` (host paths redacted). The player log also carries the `[F007C] fixture` lines (variant switch and periodic) with `renderThreadMs=-1`: the render thread recorder is not valid in a batchmode player. The dev APK built from the final tree is covered by its build log (section 8); a device run is the owner's. E-build and E-meas |
| **S7** noise check flags DevTools asset GUIDs | `scripts/check-settings-noise.ps1` flags the GUID of any asset under `Assets/IdleFactory/DevTools/` or `Art/F007/Prototype/` in `QualitySettings.asset` or `GraphicsSettings.asset` (signature `devtools-asset-reference`); `SettingsNoiseDevToolsGuidTests` builds a throw-away git repository and runs the real script (flagged, prototype asset flagged, shipped asset and an unchanged reference not flagged). E-test |
| **N1** | Section 4.1 |
| **N7** device runner restores phone settings | `scripts/f007-c1/c1-spike-run.ps1` reads the original values first, sets the protocol settings itself and restores them in a `finally` (deleting a key that had no value), writing `phone-settings-original.txt` and `phone-settings-restored.txt`. Code only; no device run |
| **F7** `WaitForEndOfFrame` hangs in the batch runner | Already in `docs/agents/workstation-pitfalls.md` (T625); no test here uses it |
| **Lit-floor chunking** | Section 4.6 |

## 7. Release isolation

`check-release-build.ps1` flags every asset under `Art/F007/Prototype/` by path or GUID (C's shaders, materials, meshes, prefab and profile all live there), `UniversalRendererData`, and now the dev pipeline asset and renderer and the spike shaders and materials by path (`dev-pipeline-in-release`). `LookProfileIsolationTests` proves the authored scene's closure reaches none of C's assets, with a positive control through the profile's closure, and that no Quality or Graphics settings file references a DevTools or prototype GUID. No C asset or the Universal dev pipeline is packed in a release build; the release build report positive control and variant counts are in section 8.

## 8. Build and release evidence

**Checkpoint-2 development APK with C** (the T647 way: `PlatformBuildCommands.BuildAndroidArm64DevelopmentGles3DevTools -noProfilerAutoconnect`, a temporary `Assets/csc.rsp` with `-define:IDLEFACTORY_DEV` that was deleted afterwards and never committed, a stale `Library/Bee/Android` deleted first):

| Item | Value |
|---|---|
| APK | `test-results/android/f007-c/F007C-dev-gles3-devtools.apk` (not committed: `test-results` is ignored) |
| Size | 47,130,874 bytes (44.9 MiB; rebuilt in remediation round 1) |
| SHA-256 | `7ed2a40693a05ae3572ad6daf9cef79d2195babc4f1d39c9f9991d8694ed85fd` |
| Build | `Succeeded`, 0 errors, 7 warnings (the two pre-existing obsolete-API warnings of `F007FirstMachineShowcaseAssets` and `F007BaselineCapturePlayerTests`, none from this task's code), 1 min 19 s, IL2CPP, ARM64, OpenGL ES 3 only, development, profiler autoconnect off |
| Build log | 0 missing-script lines, 0 shader or resource errors (`DevSceneScriptCheck.AssertResolvable` passed for both dev scenes, with the define compiled into the editor domain) |
| Variants (GLES3x) | 367 variants from 84 shaders in this dev build (the release baseline is 356, the dev build adds the layer, DevTools and C shaders). C: toon 2, clay 1, lit floor 2, the explicit sprite material (`Sprite-Unlit-Default`) 2 |
| BuildReport positive control | `check-release-build.ps1 -ProjectSettingsOnly -BuildReport ... -BuildKind Dev`: the dev build contains the holder scene and the first-machine showcase scene (6 packed items each): PASS, 0 findings |
| Release negative control | The same dev report checked as `-BuildKind Release` (`c-first-machine/release-check-negative-control.txt`): 101 findings, among them C's shader, three materials, the FBX meshes, the prefab, the textures and the `F007-C` profile (by path or GUID), and both dev pipeline assets (`dev-pipeline-in-release`): the check sees every C asset and the Universal dev pipeline, so a release build that packed one would fail |
| ProjectSettings only | `check-release-build.ps1 -ProjectSettingsOnly`: PASS, 0 findings |

No release build was made in this task: nothing under `ProjectSettings/` or `Assets/IdleFactory/Rendering/` changed (`git diff --stat` of both is empty after the run-noise restore), no production or release path references a C asset (`LookProfileIsolationTests`), and the release variant baselines (356 GLES3x, 352 Vulkan, 329 and 329 on Windows) are unchanged by construction. Run-noise cleaned after every Unity run and build: `ProjectSettings/ProjectSettings.asset` and `Assets/IdleFactory/Rendering/UniversalRenderPipelineGlobalSettings.asset` restored with `git checkout`, `Assets/UI Toolkit/` and its `.meta` deleted, the temporary `Assets/csc.rsp` and its `.meta` deleted.

Test runs on the tree of the remediation commit (round 1; every suite ran after the last code change except the DevTools self-test component, which the Windows player build compiled and ran):

| Suite | Result |
|---|---|
| Art pipeline (`scripts/test-art-pipeline.ps1`) | 603 passed |
| Edit Mode | 3,465 of 3,465 passed (new: sprite-look accessors, strict prefab validation, clay queue, 0-byte pool/allocator/chunk-mask loop) |
| Play Mode, full suite | 3,734 of 3,734 passed |
| DevTools (`test-unity.ps1 -DevTools`) | 116 of 116 passed (new: the showcase clay frame has clay-grey mesh pixels inside the machine's screen rect and the toon frames have mesh pixels, a failed C leaves the ambient light, the whole-world fixture A to D, the fixture measurement) |
| Windows dev player self-test | 0 findings, 11 visits, pass |
| Test ids (`compare_test_ids.py`) | PASS |

**Remediation round 1 summary.** F1 root cause: the clay material sat in the geometry queue (2000) while the toon material, the floor chunks and the plate sort in the transparent queue (3000); queue order beats sorting order, so the opaque clay mesh was drawn first and the floor sprites at z = 0 (nearer than the mesh at its root depth) covered it. The isolated render had no floor, so it looked fine. `MeshMachineView` now draws the clay frame with an instance whose queue equals the toon instance's; the new showcase test fails without it. Also done: ambient saved before any failure path; `SortOrders` and `MeshDepth` read as null for sprite looks; strict prefab validation (one material, unique node names, blob needs a sprite renderer); `IsApplied` driven by the applied flag; per-frame writes guarded on change (floor chunk material, lamp light position, intensity and enabled, emissive level); the synthetic whole-world fixture with floor variants A to D and `[F007C]` log lines; data-model and contract updated; T627 entry conditions; G2 stated as open.

Evidence in `c-first-machine/`: `whole-world-fixture.json`, `whole-world-fixture-lines.txt` (the synthetic fixture, workstation), `dirC-Running.png`, `dirC-Waiting.png` (the showcase frames of C, 540 x 1205, the plate and lit floor in view), `dirC-clay.png` (the clay frame, reduced motion), `c-miner-toon.png`, `c-miner-clay.png`, `c-miner-lamp-on.png`, `c-miner-lamp-off.png`, `c-miner-frame0.png`, `c-miner-frame875.png` (the Miner alone on the key colour), `c-sorting-both.png`, `c-sorting-indicator.png` (the neighbour overhang and the indicator over a mesh), `lit-floor-cost.json`, `dev-player-selftest.txt` (host paths redacted), `release-check-negative-control.txt`.

## 9. Open risks

- **Art Director.** (1) The mesh is flat-shaded blocks with swatch colour: it has less surface richness than B's painted textures by design (brief C: "one texture detail per face at most"); whether the toon read, the three bands and the cool rim hold at fit-all on the phone is the owner's call on the capture (capture plan checks 1 to 3). (2) The rim is a fresnel term, so it appears on bevel strips and cylinders, not on every flat silhouette edge of a box; if the owner wants an outline-like rim on boxes it needs a geometric rim (a back-face shell) and a variant, not a threshold change. (3) Edge wear is bevel geometry, not a painted mask. (4) The blob is a generated ellipse; the plate and floor chunks are generated placeholders. (5) Silhouette aliasing with MSAA off is a hard stair-step; the metric is a device measurement. (6) **F2:** the rim is fresnel-only, so it shows on bevels and cylinders, not on the flat silhouette edges of boxes; machine-over-ground separation relies on value contrast and the blob; an outline rim would need a back-face shell plus a shader variant; the owner judges it on the device. (7) **F4:** the warm lamp pool on the floor is faint and the "lamp is the only warm source" mood barely shows; watch it on the device, tune intensity and range later.
- **Software Architect.** (1) `MeshMachineView` finds its parts by node name; a renamed node fails closed with a coded problem, covered by test. (2) The model yaw is 225 degrees (45 plus 180) because the FBX axis conversion of the Blender export puts the drill at the rear; it is documented profile data, and a future export that fixes the axis changes one number. (3) Lamps live in ground-plane light space (`_RootDepth` removed from the mesh fragment position, lamps hover at z = -1.2): a deliberate approximation of the dimetric ground, not a 3D light model. (4) The Universal renderer is switched at run time when C is selected (the spike switched before the first frame); it is verified in the editor and on the Windows player, not on the phone's GLES3. (5) `FirstMachineShowcaseModel.Describe` now branches on a mesh profile; the real world integration (T622, T623) will need the same branch in the world views.
- **QA.** (1) The Play Mode renders run on the editor's D3D12, not ANGLE over Vulkan; the silhouette reference mask was recorded by this task and the Art Director approved it as the regression baseline (self-generated, not a fidelity proof against Direction B). (2) `W001PerformanceTests.W001MeasuresWarmedCoreAdvanceAndZeroManagedAllocations` failed once in a full EditMode run with one allocated byte (a baseline test this task does not touch) and passed in the rerun; treat a repeat as a flake to confirm. (3) SRP Batcher compatibility is asserted in Play Mode after the first render, because the editor reports it only for a compiled shader. (4) The dev-player self-test ran on Windows only.
- **Performance.** (1) The lit-floor cost is measured on the workstation GPU; only the ratios and the lamp-loop share transfer. The whole-world and Pixel numbers are the owner's device steps in the capture plan. (2) Three draws per machine (one material, one SetPass) plus the blob; twelve machines are 36 mesh draws plus 12 blobs, not yet measured. (3) The Universal renderer adds the SetPass and variant deltas of the spike (+1 SetPass, +2 variants per C shader, +7 variants in this scene: toon 2, clay 1, lit floor 2, the explicit sprite material 2; the spike shaders are not in the player).

## 10. T627 entry conditions

T627 (the mesh path in the real world) starts from these, found in the T626 architect review:

1. Wire the marker, effect and selection-frame orders of `SortOrderTable` into `AttentionMarkerView`, `SlotGridView` and the effect path; today only the state indicator consumes the table (`MachineIndicatorView.SetSortOrders`).
2. Replace `MeshSet[0]` and the Miner node contract (`Body`, `Carriage`, `Spinner`, rail and lamp empties, `MinerMotion`) by a per-machine-type mapping (machine definition id to prefab and motion), one entry per Miner, Smelter, Press, Assembler and Depot.
3. Retire the `C1SortTable` copy of the spike (DevTools) or derive it from the profile's `SortOrderTable`, so one table remains.
4. Give the real world views the mesh branch that `FirstMachineShowcaseModel.DescribeMesh` has today, and the whole-world lamp pool the Q7 inputs (depot, selection, camera centre) that the synthetic fixture fakes.
