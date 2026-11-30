# Direction C, C1 feasibility spike (T625)

**Status**: spike built, tested in the editor and **run on the Pixel 11 Pro** (owner approval 2026-11-30). Everything below is labelled **E-test** (an automated test in this commit), **E-build** (a build or check of this commit), **E-device** (measured on the Pixel, one device, one session, development build, exploratory), **E-source** (read from the URP package source, not run on a device) or **H** (hypothesis).
**Author**: Technical Artist with Gameplay Developer, Medium tier (high reasoning). **Independent review**: High-tier Software Architect review follows the commit; the author does not review this document.
**Source of intent**: research R06 and its plan-review amendments (ARCH-2, ARCH-3, ARCH-13, PERF-6, OPS-5), look-profile rule 9, brief [C.md](C.md) sections 3 to 5, 8 and 18.1, owner checkpoint 1 (T639, 2026-11-29): **blob contact shadows only, no shadow cascade; also measure a lit-floor variant; lamp priority depot, selected machine, then the running machines nearest the camera centre; gantry and tanks are meshes only where depth interleaving requires it** (this document decides that last point in section 3).
**Result goes to**: the owner at checkpoint 3 (T643), who decides to continue, adjust or stop C. This document makes no part of that decision.

## 1. Verdict in one table

| R06 spike question | Answer | Evidence |
|---|---|---|
| Is a dev-only second URP asset with a Universal Renderer feasible without touching the shipped asset? | **Yes.** `F007C_UniversalURP.asset` is assigned through `QualitySettings.renderPipeline` by `DevRenderPipelineSwitch`; the shipped asset keeps one 2D renderer and `RenderPipelineConfigurationTests` is unchanged and green. | E-test `C1PipelineIsolationTests` (3), `RenderPipelineConfigurationTests` (16, unchanged), `C1SortingTests` setup and tear-down assert the shipped pipeline is back after every run |
| Is the order floor, mesh, shadow, marker, effect, selection frame, indicator, with overhang, correct? | **Yes, on both routes, with one rule each.** Route (b), transparent-queue meshes with sorting layer and order, is the decision (section 3). | E-test `C1SortingTests` (20 tests, all green) |
| Are the cue overlay and hit-testing unchanged? | **Yes.** Tap resolution and the camera projection are plain CPU maths over the layout and give identical results under the shipped 2D renderer and the Universal renderer for 48 sample points. The F006 deck sprite renders with the same pixels under both renderers. | E-test `TapResolutionAndTheOrthographicProjection...`, `TheUnlitF006FloorSprite...` |
| Are the shader variants reported? | **Yes, and bounded.** C1 adds 6 variants (2 per shader). Release builds are unchanged. | E-build, section 5 |
| Is the frame time on the phone within 2x the F006 baseline, p95 at most 16.7 ms and GPU at most 8 ms at 60 Hz? | **Yes, with wide margin, unlit and lit floor.** Present interval p95 16 ms bucket (flat 60 Hz) in every run; GPU mean 1.55 ms unlit and 2.17 ms lit, p95 about 1.7 to 1.9 ms and 2.6 ms, against the 8 ms threshold and a 2x-baseline limit of 3.5 ms mean and 5.0 to 5.2 ms p95. The lit floor costs +0.62 ms mean over the unlit one. One-machine scene, see the limits in section 6. | section 6 (E-device) |

**Nothing in the spike stops C.** All four R06 questions come out in favour of continuing, with the limits stated in sections 6 and 7 (one machine, not twelve; the spike floor is a smaller fill than the F006 world; aliasing, texture sampling and twelve-lamp allocation are not measured). The continue, adjust or stop decision is the owner's at T643.

## 2. What was built

All of it is dev-only and sits under `Assets/IdleFactory/DevTools/` (plus the tests). Nothing in `Assets/IdleFactory/Rendering/`, `ProjectSettings/` or any gameplay or economy code changed.

| Item | Path | Role |
|---|---|---|
| Dev URP asset and its Universal Renderer data | `DevTools/Rendering/F007C_UniversalURP.asset`, `F007C_UniversalRenderer.asset` | Created by `F007CSpikeAssets.CreateAssets` (editor API, no hand-edited YAML) |
| Spike toon shader | `DevTools/Rendering/F007CSpikeToon.shader` | 3 bands, cool rim, main light plus up to 4 per-pixel lamps through the same ramp; **not** the production C shader (T626 owns the ramp texture, material rows and emissive mask) |
| Lit sprite shader | `DevTools/Rendering/F007CSpikeLitSprite.shader` | The lit-floor variant: a sprite shader that takes the key light and the lamps with a fixed ground normal |
| Three materials | `DevTools/Rendering/F007CSpike*.mat` | toon, lit sprite, `Sprite-Unlit-Default` (explicit, see finding F1) |
| Pipeline switch | `DevTools/DevRenderPipelineSwitch.cs` | `Apply`, `Restore`, `IsApplied`; a run-time override of the current quality level, never saved to `QualitySettings.asset` |
| Spike rig, sort table, options, machine mesh | `DevTools/F007CSpikeRig.cs` | Builds the one-machine scene in code from a few serialized references |
| Spike scene | `DevTools/Scenes/F007CSpike.unity` | One GameObject with the rig; created by `F007CSpikeAssets.CreateScene` (Unity tooling) |
| Editor tooling and spike build | `DevTools/Editor/F007CSpikeAssets.cs` (+ asmdef, editor only) | Asset and scene creation, `BuildAndroidSpike` (restores Graphics API list and application id in a `finally`) |
| Tests | `Tests/PlayMode/F007/C1SortingTests.cs`; `Tests/EditMode/F007/C1PipelineIsolationTests.cs`; `Tests/DevTools/C1SpikeDevToolsTests.cs` | order and parity proofs; asset guards; switch, sort table and the four Pixel variants in the editor |
| Pixel runner | `scripts/f007-c1/c1-spike-run.ps1` | The T604 device protocol for the spike APK (run, section 6) |

**Scene (the one-machine scene, section 8 of the brief).** The F006 deck and base tiles on a 5 by 9 lattice (about the 45 % screen coverage of the W005-L baseline, two layers), one machine mesh (5 boxes, **60 triangles**, vertex colours, one material, one draw; the brief allows 3,000) on the plate of location 5 of the shipped lattice, its contact-shadow blob (a generated soft ellipse sprite), a selection frame, an attention marker, a state indicator and an effect sprite (real F004 and F006 art), the dusk key light and 0 to 4 warm lamps. Camera: orthographic, integer model, 3 screen pixels per art pixel.

**Dev URP asset, as listed by the brief (PERF-6) and by the owner at checkpoint 1.** Guarded by `C1PipelineIsolationTests`:

| Setting | Value | Differs from the shipped asset |
|---|---|---|
| Renderer | one Universal Renderer, **Forward** (not Forward+), no depth priming, no `PostProcessData` | the shipped asset has one 2D renderer |
| Depth texture, opaque texture | off, off | same |
| MSAA, HDR | off (1), off | same |
| Post-processing | none (no `PostProcessData`) | same |
| Shadows | main light off, additional lights off, cascade count 1, `AnyShadowsSupported` 0 (**blob shadows only**, owner checkpoint 1) | shipped: main light shadows on |
| Additional lights | per pixel, 4 per object (the lamp cap) | same |
| SRP Batcher | on | same |
| Light cookies, adaptive performance | off, off | shipped: on, on |
| Prefiltering fields (`m_PrefilteringMode*`, `m_Prefilter*`) | the `m_PrefilteringMode*` enums sit at 1 and the `m_Prefilter*` booleans at 0: URP computes them for the assets in `GraphicsSettings` and the quality levels at build time, and this asset is in neither, so they are never recomputed | see finding F5 |

## 3. Sorting decision (ARCH-3): route (b), meshes in the transparent queue

**Decision.** Meshes are drawn in the transparent queue (render queue 3000, still opaque: no blending, ZWrite on) and take their place among the sprites through `Renderer.sortingLayerName` and `sortingOrder`. Sprites keep z = 0. The meshes' depth range lies **behind** the sprite plane, and the root depth of a mesh follows its row, so depth and sorting agree. The mesh order is the layout sort key times a row stride of 8, so there are free orders between two rows. The sort key is the one `WorldTapResolver` and `TryHitByDepth` use (look-profile rule 7); it runs 0 to `RowCount - 1` (0 to 3 for the 4 x 3 portrait lattice) and locations in the same row share an order.

**Order table** (`C1SortTable`, mirrored in `C1SortingTests`; `C1SpikeDevToolsTests.TheSortTableMatchesTheCopyInC1SortingTests` compares the two). Category-major, row-minor:

| Layer (bottom to top) | Sorting layer | Order |
|---|---|---|
| Floor | `WorldBase`, `WorldDeck`, `WorldLinks` | 0 |
| Contact-shadow blob | `Default` | -100 |
| Mesh | `Default` | 8 x key (key 0 to `RowCount - 1`); a 2D sprite between row k and the row in front takes 8 x k + 4 |
| Attention marker | `Overlay` | 1000 + 8 x key |
| Effect | `Overlay` | 2000 + 8 x key |
| Selection frame | `Overlay` | 3000 + 8 x key |
| State indicator and upgrade marker | `Overlay` | 4000 + 8 x key |

**Why not route (a), depth-placed sprites and opaque meshes.** Both routes pass every order test (below), so the decision rests on cost and on what each route requires of the shipped code:

1. **The shipped views write z = 0 for every sprite.** Route (a) needs floor sprites far and overlays near, which means a depth value in each of the seven view classes that own a sorting layer (`FactoryDeckView`, `DepotLinkView`, `DepositView`, `SlotGridView` with `SlotRenderers`, `AttentionMarkerView`, `MachineIndicatorView`, `EffectPoolView`) and in the tilemaps. The negative control `Control_RouteA_SpritesAtTheShippedZeroDepthHideTheMeshBehindTheFloor` shows what happens otherwise: with the shipped z = 0 the floor is nearer than the mesh and covers it. Route (b) needs no change to any view's z.
2. **Route (b) reuses the existing sorting layers** (`WorldBase`, `WorldDeck`, `WorldLinks`, `Default`, `Overlay`) and the sort key, so what draws in front is also what a tap selects, by construction.
3. **Route (b) costs back-to-front drawing of opaque meshes** (no early-Z from the queue order). With one to twelve machines and no overdraw between meshes beyond the overhang, this is small; it is the one thing the Pixel run measures against route (a) (variant `uni-a-unlit`).

**The two rules route (b) needs** (both have a negative control that fails without it):

- **Mesh depth behind the sprite plane.** Sprites test depth against the mesh's depth. A mesh nearer than z = 0 writes depth in front of the overlay sprites, which then fail their own depth test although they sort above it (`Control_RouteB_AMeshNearerThanTheSpritePlane...`).
- **Row-consistent mesh depth is the load-bearing rule between meshes.** In route (b) **mesh against mesh is decided by the depth buffer (ZWrite on), not by sorting order**: the sort order only fixes which mesh is drawn first, and a mesh drawn later is still rejected where its fragment is farther. The root of the back mesh lies one pitch times cot(elevation) farther (2.25 x 1.732 = 3.9 units per row at the 30 degree ground elevation of a 2:1 plate). `Control_RouteB_MeshAgainstMeshIsDecidedByTheDepthBufferSoEqualRootDepthRejectsTheFrontMesh` shows it: with both roots at the same depth, 241 of 2,928 overlap samples of the two tall meshes (a ray cast of the two boxes) have the front mesh's fragment behind the back mesh's, and at the widest-margin interior pixel the render shows the back mesh although the front mesh sorts later. With row-consistent depth the same pixel is front-coloured (asserted in the overhang tests on both routes).

**Order tests (E-test, `C1SortingTests`, 20 tests, run in the editor under the dev pipeline).** Flat-coloured stand-ins for every layer are rendered into a RenderTexture and pixels are read where exactly two layers overlap.

| Test | Covers |
|---|---|
| `EveryLayerDrawsOverEveryLowerLayerInTheRequiredOrder` (both routes) | all 21 pairs of floor, blob, mesh, marker, effect, frame, indicator: the higher layer shows at the overlap and the lower stays visible beside it |
| `TheFrontMeshCoversTheBackNeighboursBlobAndOverlapsItsBodyByRow` (both routes) | a tall front mesh over the back neighbour's blob and body (overhang, real lattice geometry); the back mesh shows above the front mesh's top |
| `TheBackNeighboursIndicatorFrameMarkerAndEffectStayVisibleOverTheFrontMeshOverhang` (both routes) | **indicator with overhang**: the back location's indicator, frame, marker and effect stay over the front mesh, in the order marker, effect, frame, indicator |
| `Control_TheOverhangPixelIsReallyCovered...` (both routes) | the same pixels are mesh colour when no overlay is drawn, so the overhang test is not vacuous |
| `ATwoDSpriteInterleavesBetweenTwoMeshesBecauseSpritesDoNotWriteDepth` (route b) | a 2D sprite with `InterleaveOrder` between two rows is over the back mesh and under the front mesh; the same sprite ordered above the front mesh covers it (control) |
| `Control_RouteB_MeshAgainstMeshIsDecidedByTheDepthBufferSo...` | equal root depth: the front mesh is depth-rejected where it should win |
| Three further controls | a mesh sorted below the floor is covered; route (a) at z = 0; route (b) with the mesh in front of the sprite plane |

**Where the shipped sorting constants disagree with brief section 8 (finding F2).** The shipped numbers are: selection frame at `Overlay` 150 + row, markers and badges at `Overlay` 300 + 4 x row, effects on the **`Effects` layer, which sorts above `Overlay`**. The brief asks for marker below effect below frame below indicator, with all of them over every mesh. In F006 an effect therefore covers the selection frame and the indicators, and a marker covers the frame. T626 needs a per-profile order table (data of the look profile, not new constants) that moves the effect onto the `Overlay` layer between marker and frame; the table above is the proposal.

**Gantry and tall tanks (owner question 3).** The order table puts every overlay above every mesh and the floor below, so those categories never interleave with a mesh. A 2D environment element that must pass between two machines, such as the stage-3 gantry (brief I9, which spans rows and carries the lamp row above the yard), does need to sit over a back mesh and under a front mesh. Route (b) can do that for a sprite: it takes `InterleaveOrder(k)`, a free order between the meshes of row k and row k + 1. `ATwoDSpriteInterleavesBetweenTwoMeshesBecauseSpritesDoNotWriteDepth` proves it, and it works **only because a sprite writes no depth**: drawn after the back mesh it passes the depth test against it (the mesh lies behind the sprite plane) and leaves the depth buffer alone, so the front mesh, drawn after it, still wins by depth. A sprite cannot be both behind one machine and in front of another with one order, so **the environment stays 2D only if a multi-row element is sliced into per-row sprite pieces; otherwise it is a mesh**. The slicing is art and pipeline work for T626 and the stage-3 build (one piece per row it crosses, each at its row's interleave order); a mesh gantry needs the same row-consistent depth as a machine and costs a mesh. This replaces the earlier "keep all environment 2D" recommendation, which assumed the lattice never interleaves. The owner decides at T643.

## 4. Lit floor (owner question 4) and the key light

- **Unlit floor (default).** The F006 deck sprite renders with the same pixels under the Universal renderer as under the shipped 2D renderer (nine sample points, sum of channel differences at most 6; `TheUnlitF006FloorSprite...`). E-test.
- **Lit floor.** `F007CSpikeLitSprite` takes the key light and the lamps with a ground normal. `TheLitFloorVariantTakesTheKeyLightAndTheLampsWhileTheUnlitOneDoesNot` shows the floor brighter next to a lamp and the unlit floor exactly the sprite colour. The lit floor has one more cost: a per-pixel light loop over the whole screen-covering floor, which is what the Pixel run measures (`uni-b-lit` against `uni-b-unlit`). **Forward allows 4 lights per renderer**, and the real world draws its floor in tilemap chunks (several tiles per renderer), so each chunk would get only the 4 most important lamps in its range and the lamp priority of the brief (depot, selected machine, running machines nearest the centre) does not translate directly to floor lighting: the spike floor is one sprite per renderer and reads all 4 lamps everywhere. How the floor is chunked, and which lamps each chunk sees, is for T626 to design; the +0.62 ms below is for four lamps on every floor pixel. The lit floor also changes the mood anchors (WB 14): the ambient and the key now multiply the floor art, so the floor's measured value is no longer the art's value. Cost and mood are for the owner at T643. Not decided here.
- **Key geometry (brief section 5).** With the ground-plane azimuth and elevation of the brief, N dot L is **top 0.643, screen-left face 0.439, screen-right face 0** (`TheDuskKeyLightsTheTopFace...`), which falls into the light, mid and shade bands at thresholds 0.15 and 0.55 with no face at a band edge. The brief's table is confirmed; no Art Director adjustment is needed on this evidence.

## 5. Isolation, variants and the URP and quality diff

### 5.1 Release isolation (T615 check, E-build)

`scripts/check-release-build.ps1 -BuildReport ... -BuildKind Release -RequireVariantCount` on release builds of this commit's tree:

| Build | Result | Variants (per API, budget 490) | `UniversalRendererData` / prototype or spike assets packed |
|---|---|---|---|
| Windows player (`BuildWindows64`) | **PASS, 0 findings** | D3D11 329, D3D12 329 (658 from 79 shaders): **equal to the T615 baseline** | none |
| Android APK (`BuildAndroidArm64Release`) | **PASS, 0 findings** | GLES3x 356, Vulkan 352 (708 from 80 shaders): **equal to the T615 baseline** | none |

The dev URP asset, its renderer, both shaders and the materials are reachable only from `F007CSpike.unity`, which no release build contains. Release APK 34.5 MB. The reports behind the table are committed under `c-spike/release-check/` (`report-win-release.json`, `report-android-release.json`: every packed asset by path, GUID and type, plus the variant counts; `check-win-release.txt` and `check-android-release.txt`: the output of `check-release-build.ps1` on them). They were produced from the tree of the first spike commit `fb0ea3df`; every later commit changes only DevTools code, tests, the runner script and documents (`git diff fb0ea3df HEAD --stat` shows no production, `Assets/IdleFactory/Rendering/` or `ProjectSettings/` path), none of which a release build contains.

### 5.2 Variant and SetPass deltas

- **Variants added by C1 (E-build, Android GLES3 development build of the spike scene):** `IdleFactory/F007/C1SpikeToon` 2, `IdleFactory/F007/C1SpikeLitSprite` 2, `Universal Render Pipeline/2D/Sprite-Unlit-Default` 2 (the explicit sprite material, which the F006 renderer path does not use) = **+6**, so each C shader has the 2 variants the brief allows. The spike APK compiles 353 GLES3 variants from 78 shaders because its one scene is smaller than the game's (the release APK is 356); the universal renderer's own blit and utility shaders add no counted variant. The budget of 490 holds. The spike APK is 46.6 MB (development build, scene only).
- **SetPass (E-test, editor proxy, Windows host, not the phone):** shipped 2D renderer, floor plus overlays: 1; Universal, unlit floor plus overlays: 1; with the mesh and 4 lamps: 3 (unlit and lit floor alike). The Draw Calls and Batches recorders read 0 in the batch-mode runner, so only SetPass and triangles are usable, and these numbers are a proxy. The player logs the same counters every 10 s (`[F007C]` lines); on the Pixel (E-device) **SetPass is 8 for the 2D control and 9 for the Universal renderer with the mesh and 4 lamps (unlit and lit floor, route a and b alike), +1**; triangles 268 against 328 (the mesh is 60); the Draw Calls and Batches recorders read 0 in the player as well, so they are unusable.
- **SRP Batcher:** both spike shaders are SRP Batcher compatible (`TheSpikeShadersAreSrpBatcherCompatible`, `ShaderUtil` compatibility code 0). The sprite shader (`Sprite-Unlit-Default`) keeps its single `UnityPerMaterial` buffer. E-test.

### 5.3 Hand review of the URP and quality diff (OPS-5)

`git diff origin/main -- ProjectSettings/ Assets/IdleFactory/Rendering/` of this commit is **empty**: `GraphicsSettings.asset`, `QualitySettings.asset`, the shipped `IdleFactoryURP.asset`, its 2D renderer and `UniversalRenderPipelineGlobalSettings.asset` are untouched (a Unity run changed the global settings asset once, dropping one `RenderingDebuggerRuntimeResources` entry from the runtime list, and `ProjectSettings.asset` as usual; both were restored with `git checkout` and are not in the commit). `C1PipelineIsolationTests` proves that no quality level, Graphics settings, `EditorBuildSettings` or any other `ProjectSettings` file references the dev asset.

The only new pipeline content is the dev asset pair. Its YAML differs from the shipped asset in the keys listed in section 2 (shadows, cookies, adaptive performance, the prefiltering flags) and in the renderer type; a reviewer can reproduce the comparison with:

```
diff <(grep -v 'm_Script\|m_Name\|m_EditorClassIdentifier\|m_RendererDataList\|^  - {fileID' Assets/IdleFactory/Rendering/IdleFactoryURP.asset) \
     <(grep -v 'm_Script\|m_Name\|m_EditorClassIdentifier\|m_RendererDataList\|^  - {fileID' Assets/IdleFactory/DevTools/Rendering/F007C_UniversalURP.asset)
```

## 6. Pixel gate (W007-D one-machine conditions), E-device

**One device, one session, development build, exploratory (FR-027); none of this is an SC-011 number.** Google Pixel 11 Pro (Android 17, Tensor G6, PowerVR CXTP-48-1536 MC1, 1080 x 2410), GLES3 on ANGLE over Vulkan, as in T604.

| Item | Value |
|---|---|
| APK | development, IL2CPP, ARM64, OpenGL ES 3 only, profiler autoconnect off, only the `F007CSpike` scene, 46,593,355 B, SHA-256 `bc3382aacf63f67875a5b05670c0af500e8746940283721e9873ed5958af7ec8`, package `com.DefaultCompany.idlefactorygame.c1spike` (the installed game was not touched; the package was uninstalled afterwards and verified gone). The DevTools time-scale overlay is on screen in every variant, so it is in the control too |
| Protocol | `scripts/f007-c1/c1-spike-run.ps1`: the T604 protocol. Battery saver off, brightness mode 0 and 128, render rate fixed at 60 Hz (`mActiveRenderFrameRate` 60.0 in every run), thermal status 0 at every start and end, 120 s screen-off cool-down with the app stopped before every run, order A B C D A B C D, 30 s warm-up, 58 s sample (SurfaceFlinger TimeStats, Perfetto `power/gpu_work_period` of the app uid 10459), PSS after the window, adb over WiFi, no host input. Raw files: `c-spike/pixel/` |
| Deviations, recorded not corrected | the phone was **not charging** (battery 49 to 46 %, skin 26 to 30 C, GPU 460 MHz throughout) unlike the AC-powered T604 ABAB series; **run 4 (`uni-a-unlit`, first round) lost about 1,100 frames** (2,393 against about 3,490) with the in-app counter showing a dip around t = 72 to 80 s, cause not identified, so run 4 is degraded evidence and run 8 is the route (a) value (`run04-uni-a-unlit-inapp.txt` shows SetPass 18 and 656 triangles at t = 72 s, double the normal 9 and 328, which suggests a second render or a surface or activity recreation in that window); the first install ran an APK whose scene script was missing (finding F9) and was discarded unread; Unity runs killed the adb server once before the runs (reconnected on the same port); the cool-down is a fixed 120 s, not a temperature target |
| Variants | A `2d-unlit` the shipped 2D renderer with the floor and overlays and no mesh (control); B `uni-b-unlit` Universal renderer, route (b), unlit floor; C `uni-b-lit` route (b), lit floor; D `uni-a-unlit` route (a), unlit floor. B, C and D had 4 lamps, the machine, blob, frame, marker, indicator and effect |
| Thresholds (H, owner can adjust) | frame p95 at most 16.7 ms; GPU at most 8 ms at 60 Hz; within 2x the F006 baseline (GPU 1.73 ms mean, 2.5 to 2.6 ms p95, so 3.5 ms mean and 5.0 to 5.2 ms p95) |

**Frame pacing** (present-to-present histogram of the game's SurfaceView layer, 1 ms buckets, percentiles are bucket lower bounds, so the 16 ms bucket is a 16.67 ms interval):

| Run | Variant | Frames | Dropped | p50 / p95 / p99 | Intervals at or above 33 ms | At or above 50 ms |
|---|---|---|---|---|---|---|
| 1 | A 2d-unlit | 3489 | 0 | 16 / 16 / 16 | 0 | 0 |
| 2 | B uni-b-unlit | 3499 | 0 | 16 / 16 / 16 | 1 | 0 |
| 3 | C uni-b-lit | 3491 | 0 | 16 / 16 / 16 | 1 | 0 |
| 4 | D uni-a-unlit | 2393 (degraded) | 2 | 16 / 16 / 16 | 0 | 0 |
| 5 | A 2d-unlit | 3489 | 1 | 16 / 16 / 16 | 1 | 0 |
| 6 | B uni-b-unlit | 3489 | 0 | 16 / 16 / 17 | 0 | 0 |
| 7 | C uni-b-lit | 3491 | 0 | 16 / 16 / 16 | 0 | 0 |
| 8 | D uni-a-unlit | 3499 | 0 | 16 / 16 / 16 | 0 | 0 |

The pacing is a flat 60 Hz in every variant; the p95 of 16.7 ms holds (**gate met for unlit and lit**). The in-app CPU frame time reads p50 16.65 ms and p95 16.67 to 16.80 ms in the runs.

**GPU time** (Perfetto `gpu_work_period` busy time of the app, binned into 16.667 ms wall-clock bins; driver-attributed busy time, not a per-pass trace; milliseconds):

| Run | Variant | GPU busy | Mean | p50 | p95 | p99 | Max |
|---|---|---|---|---|---|---|---|
| 1 | A 2d-unlit | 9.06 % | 1.51 | 1.51 | 1.73 | 2.42 | 3.04 |
| 5 | A 2d-unlit | 9.05 % | 1.51 | 1.52 | 1.98 | 2.71 | 3.36 |
| 2 | B uni-b-unlit | 9.28 % | 1.55 | 1.55 | 1.70 | 2.73 | 3.24 |
| 6 | B uni-b-unlit | 9.27 % | 1.55 | 1.56 | 1.85 | 2.50 | 3.15 |
| 3 | C uni-b-lit | 13.04 % | 2.17 | 2.18 | 2.66 | 3.49 | 4.45 |
| 7 | C uni-b-lit | 13.05 % | 2.17 | 2.18 | 2.64 | 3.56 | 4.38 |
| 8 | D uni-a-unlit | 9.75 % | 1.63 | 1.64 | 1.90 | 2.70 | 3.28 |
| 4 | D uni-a-unlit (degraded) | 7.99 % | 1.33 | 1.50 | 1.67 | 2.33 | 3.02 |

The two rounds agree to within 0.01 ms on the mean for A, B and C.

**Reading.**

- **GPU at most 8 ms is met by a wide margin** (worst p99 3.56 ms, worst bin 4.45 ms, in the lit floor). **The 2x-F006-baseline check is met** too (mean 1.55 and 2.17 ms against 3.5 ms; p95 1.7 to 2.7 ms against 5.0 to 5.2 ms).
- **Cost of the C1 renderer against the 2D control:** unlit floor with the mesh and 4 lamps **+0.04 ms mean (+2.5 %)**, +1 SetPass, +60 triangles, Graphics memory unchanged (104.3 MB in all variants but run 4). Forward, no depth or opaque texture, MSAA off, no post and no shadows costs almost nothing in this scene.
- **Cost of the lit floor against the unlit floor:** **+0.62 ms mean, about +0.9 ms p95** (+40 % of this scene's GPU time). It scales with the floor fill. The spike floor is two tile layers over about a third of the screen (about 0.66 layers per screen pixel); the W005-L baseline measured 1.65 layers per screen pixel (T604 section 3.3, an Editor proxy), so a lit floor over the whole world would cost about 2.5 times as much, roughly +1.6 ms mean (H, a linear extrapolation, not measured), still far below 8 ms and inside the 2x limit.
- **Route (b) against route (a):** run 8 (route a) reads 1.63 ms mean, +0.08 ms over route (b), with identical pacing. That is inside the noise of this session (0.25 ms p95 spread between the control rounds), so the **decision for route (b) rests on the cost to the shipped code (section 3), not on a measured performance gap**. Run 4 is degraded and not used.
- **Thermal and power:** thermal status 0 in every run, GPU frequency 460 MHz, skin 26.3 to 29.9 C, battery 49 to 46 %.

**Limits.** One machine and one lamp set, not twelve (W007-D proper is 12 machines running with effects, three zoom stops and a camera path; this is the one-machine reduction the task names); the DevTools overlay is in every variant; no AC power; one device and one session; GPU numbers are driver busy time per wall-clock bin, not frame times; no GPU counters exist on this phone (T604), so overdraw and fill rate are not measured. The cost of C1 at twelve machines is an M2 measurement (T632), not a result of this spike.

**Silhouette aliasing and texture sampling (brief section 5, H).** Not measured. With MSAA off the mesh edges show a hard stair-step in the Pixel screenshot as in the editor renders (`c-spike/pixel/run02-uni-b-unlit.png`, `c-spike/editor-universal-b-unlit.png`); the toon shader's `smoothstep` bands do not soften the silhouette, which needs the shader's edge fade (T626). The stair-step and crawl metric on a still and a 2 s idle capture is not taken here and stays an open item for T626 and the M2 build report. Mesh textures are not used in the spike (vertex colours), so the trilinear and anisotropy policy is untested.

**Phone settings.** Originals read first (`phone-settings-original.txt`): `low_power` 0, brightness 3, brightness mode 1, peak and min refresh rate unset, screen timeout 120,000 ms. Set for the runs: brightness mode 0 and 128, refresh 60.0, `low_power` 0. Restored afterwards and read back (`phone-settings-restored.txt`): all seven values identical to the originals, the two refresh keys deleted; no other setting was changed. The spike package was uninstalled and is gone from the package list.

## 7. Findings for T626 and the architect review

- **F1. The default sprite material is editor-only (E-source).** `UniversalRenderPipelineAsset.default2DMaterial` returns the material only under `UNITY_EDITOR` (and null in a player), and `UniversalRendererData` does not supply one. The 2D renderer serializes its default materials into the asset. Under the Universal renderer every sprite renderer must therefore get `Sprite-Unlit-Default` (or the lit sprite) explicitly; the spike does, through a serialized material. Not verified on a device: the spike never relies on the default.
- **F2.** Shipped sorting constants disagree with brief section 8 (section 3).
- **F3.** Route (a) would need a depth value in seven view classes (section 3).
- **F4.** Route (b) rules: mesh depth behind the sprite plane, row-consistent mesh depth (section 3).
- **F5. Prefiltering uses the shipped asset.** URP strips shader variants by the features of the assets in `GraphicsSettings` and the quality levels; the dev asset is in neither (by design), so a dev build prefilters by the shipped asset (per-pixel additional lights and main light shadows are kept; soft shadows, additional light shadows, Forward+, deferred and SSAO variants are stripped). Anything C wants beyond the feature set of the shipped asset, for example soft shadows on the selected machine or additional-light shadows, would be silently stripped in a dev player unless the build assigns the dev asset to a quality level for that build only. The spike's variants (`_ADDITIONAL_LIGHTS`) survived, 2 per shader. Owner question 1 is answered the cheap way (blob only), which avoids this.
- **F6. The 2D renderer's transparency sort stays equal.** The shipped 2D renderer uses sort mode Default with the axis (0, 1, 0) unused; the Universal renderer sorts by camera distance for the same default. Verified only for non-overlapping equal-order sprites in the floor parity test; a world with many equal-order overlapping sprites is not compared pixel by pixel (that is T626 integration).
- **F7. Tooling.** `yield return new WaitForEndOfFrame()` never resumes in the batch-mode Play Mode runner of this project (the first spike run hung for 15 minutes with a busy main thread and no log output); `C1SortingTests` reads the RenderTexture one frame after the render instead. Worth a line in `docs/agents/workstation-pitfalls.md` by the parent.
- **F8. Noise.** A Unity run dropped one `RenderingDebuggerRuntimeResources` entry from `UniversalRenderPipelineGlobalSettings.asset`'s runtime list (not the stripping settings) during the Windows build or the full Play Mode run. `BuildAndroidSpike` also leaves the usual `ProjectSettings.asset` noise plus an `applicationIdentifier` override entry (the spike id is set for the build and set back, but Unity keeps `overrideDefaultApplicationIdentifier: 1`). Restore both with `git checkout` after every Unity run or build; neither is in the commit.
- **F9. A scene with a DevTools component must be built with the define in the editor domain too (found on the device).** `extraScriptingDefines` compiles the DevTools assembly for the player, but the scene is serialized from the editor, where `F007CSpikeRig` did not exist (no `Assets/csc.rsp`), so the player scene held a missing script (`The referenced script on this Behaviour (Game Object 'F007CSpike') is missing!`) and showed only the DevTools overlay. The first device APK was discarded for this. Build the spike APK with the temporary, never committed `Assets/csc.rsp` (`-define:IDLEFACTORY_DEV`) present, as for `CreateScene`. The existing holder scene `F007LookProfiles` has the same exposure and should be checked by whoever first runs a prototype profile on a device (T626).
- **Limits of the evidence.** The order tests use flat-coloured stand-ins on the editor's D3D12 renderer, not art and not the phone's ANGLE-over-Vulkan GLES path. The scene and the lighting are one machine; twelve machines with twelve lamps allocated by the priority rule are T626 and M2 work.

### T626 must own (hand-over from the architect review)

These are open items that this spike does not solve; each needs an owner in T626 or in the dev tooling before a prototype profile runs the Universal renderer in the real game.

- **Per-profile sort order table (F2).** The shipped constants cannot give marker < effect < frame < indicator over every mesh; the table of section 3 becomes data of the `F007-C` look profile, with the effect moved from the `Effects` layer onto `Overlay`.
- **S3. Mesh depth from the plate position.** Derive the mesh root depth, not a hand-set constant: `z = zBase + (plateY - yFrontRow) x cot(e)`, and enforce `zBase >= maxMeshHeight x sin(e) + margin` so that no mesh pokes in front of the sprite plane. Both values (`zBase`, the elevation `e`) belong to the per-profile data. The rule of section 3 holds only with this derivation.
- **S4. F9 must fail closed.** Both dev build paths (the spike build and `PlatformBuildCommands` with the DevTools define) assert that the DevTools type of the scene's component resolves in the editor domain, instead of relying on a hand-placed `Assets/csc.rsp`.
- **S5. Prefiltering and resource stripping see only the quality-level assets.** Verify the real-game dev player on a device with zero shader and resource errors in the log, or assign the dev asset to a dev-only quality level for the build and restore it in a `finally` (finding F5).
- **S7. Noise check for the isolation.** `check-settings-noise.ps1` should flag DevTools asset GUIDs in `QualitySettings.asset` or `GraphicsSettings.asset`; today only `C1PipelineIsolationTests` guards it.
- **N1. A missing dev asset fails to the 2D profile.** A profile that names the Universal renderer but whose dev pipeline asset is missing or null must fall back to the 2D profile and log an error; `DevRenderPipelineSwitch.Apply(null)` only returns false today.
- **N7. The device runner restores phone settings in a `finally`.** `c1-spike-run.ps1` does not set the settings; the operator did, and restored them by hand. Whoever automates it restores in a `finally`.
- **Lit-floor chunking** and lamp allocation per chunk (section 4).

## 8. How to reproduce

```
# assets and scene (Unity tooling; the scene step needs a temporary Assets/csc.rsp with -define:IDLEFACTORY_DEV, never committed)
Unity -batchmode -quit -projectPath . -executeMethod IdleFactory.F007CSpike.Editor.F007CSpikeAssets.CreateAssets
Unity -batchmode -quit -projectPath . -executeMethod IdleFactory.F007CSpike.Editor.F007CSpikeAssets.CreateScene
# tests
powershell -NoProfile -File scripts/test-unity.ps1 -Suite EditMode
powershell -NoProfile -File scripts/test-unity.ps1 -Suite PlayMode
powershell -NoProfile -File scripts/test-unity.ps1 -DevTools
# release isolation (per platform), as in scripts/check-release-build.ps1
Unity -batchmode -quit -projectPath . -buildTarget Android -executeMethod IdleFactory.Editor.PlatformBuildCommands.BuildAndroidArm64Release -buildOutput Builds/Android/release.apk
Unity -batchmode -quit -projectPath . -executeMethod IdleFactory.Editor.F007BuildReportExport.DumpLatest     # with F007_SHADER_LOG and F007_REPORT_OUT set for both runs
powershell -NoProfile -File scripts/check-release-build.ps1 -BuildPath Builds/Android/release.apk -BuildReport <report.json> -BuildKind Release -RequireVariantCount
# spike APK (with the temporary Assets/csc.rsp -define:IDLEFACTORY_DEV present, finding F9; delete it afterwards)
Unity -batchmode -quit -projectPath . -buildTarget Android -executeMethod IdleFactory.F007CSpike.Editor.F007CSpikeAssets.BuildAndroidSpike -buildOutput test-results/android/f007-c1/F007CSpike-gles3-dev.apk
# Pixel gate (after the owner's approval; leases unity,emulator,gpu)
powershell -NoProfile -File scripts/f007-c1/c1-spike-run.ps1 -Serial <phone serial> -OutDir test-results/android/f007-c1/pixel
python -I scripts/f007-t604/summarize-timestats.py <OutDir>/run*-timestats.txt
python -I scripts/f007-t604/pftrace-gpu.py <OutDir>/<run>.pftrace --uid <uid from: adb shell pm list packages -U>
```

The Pixel run changed only the spike package `com.DefaultCompany.idlefactorygame.c1spike` on the phone (installed with `adb install -r -d`, uninstalled first) and the settings of the T604 protocol, which it records and the owner's existing procedure restores. It pushes one options file into that package's own files folder. Raw device evidence: `c-spike/pixel/` (TimeStats dumps, GPU summaries, in-app counter lines, PSS, screenshots, protocol and phone settings; the Perfetto traces are not committed). Editor evidence images: `c-spike/editor-2d-control.png`, `c-spike/editor-universal-b-unlit.png`, `c-spike/editor-universal-b-lit.png` (editor renders of the spike scene, not device captures).
