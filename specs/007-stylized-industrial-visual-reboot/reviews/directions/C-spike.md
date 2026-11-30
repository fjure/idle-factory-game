# Direction C, C1 feasibility spike (T625)

**Status**: spike built and tested in the editor; **the Pixel gate is not yet run** (it needs the owner's approval, section 8). Everything below is labelled **E-test** (an automated test in this commit), **E-build** (a build or check of this commit), **E-source** (read from the URP package source, not run on a device) or **H** (hypothesis, open until the Pixel numbers exist).
**Author**: Technical Artist with Gameplay Developer, Medium tier (high reasoning). **Independent review**: High-tier Software Architect review follows the commit; the author does not review this document.
**Source of intent**: research R06 and its plan-review amendments (ARCH-2, ARCH-3, ARCH-13, PERF-6, OPS-5), look-profile rule 9, brief [C.md](C.md) sections 3 to 5, 8 and 18.1, owner checkpoint 1 (T639, 2026-11-29): **blob contact shadows only, no shadow cascade; also measure a lit-floor variant; lamp priority depot, selected machine, then the running machines nearest the camera centre; gantry and tanks are meshes only where depth interleaving requires it** (this document decides that last point in section 3).
**Result goes to**: the owner at checkpoint 3 (T643), who decides to continue, adjust or stop C. This document makes no part of that decision.

## 1. Verdict in one table

| R06 spike question | Answer | Evidence |
|---|---|---|
| Is a dev-only second URP asset with a Universal Renderer feasible without touching the shipped asset? | **Yes.** `F007C_UniversalURP.asset` is assigned through `QualitySettings.renderPipeline` by `DevRenderPipelineSwitch`; the shipped asset keeps one 2D renderer and `RenderPipelineConfigurationTests` is unchanged and green. | E-test `C1PipelineIsolationTests` (3), `RenderPipelineConfigurationTests` (16, unchanged), `C1SortingTests` setup and tear-down assert the shipped pipeline is back after every run |
| Is the order floor, mesh, shadow, marker, effect, selection frame, indicator, with overhang, correct? | **Yes, on both routes, with one rule each.** Route (b), transparent-queue meshes with sorting layer and order, is the decision (section 3). | E-test `C1SortingTests` (18 tests, all green) |
| Are the cue overlay and hit-testing unchanged? | **Yes.** Tap resolution and the camera projection are plain CPU maths over the layout and give identical results under the shipped 2D renderer and the Universal renderer for 48 sample points. The F006 deck sprite renders with the same pixels under both renderers. | E-test `TapResolutionAndTheOrthographicProjection...`, `TheUnlitF006FloorSprite...` |
| Are the shader variants reported? | **Yes, and bounded.** C1 adds 6 variants (2 per shader). Release builds are unchanged. | E-build, section 5 |
| Is the frame time on the phone within 2x the F006 baseline, p95 at most 16.7 ms and GPU at most 8 ms at 60 Hz? | **Not measured yet.** The APK is built; the run waits for the owner's approval of the device steps. | section 6 and 8 |

If the Pixel numbers pass, nothing in the spike stops C. If they fail, the owner is told before T626 starts (R06).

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
| Pixel runner | `scripts/f007-c1/c1-spike-run.ps1` | The T604 device protocol for the spike APK (not run yet) |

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
| Prefiltering flags (`m_Prefilter*`) | defaults (0) | see finding F6 |

## 3. Sorting decision (ARCH-3): route (b), meshes in the transparent queue

**Decision.** Meshes are drawn in the transparent queue (render queue 3000, still opaque: no blending, ZWrite on) and take their place among the sprites through `Renderer.sortingLayerName` and `sortingOrder`. Sprites keep z = 0. The meshes' depth range lies **behind** the sprite plane, and the root depth of a mesh follows its row, so depth and sorting agree. The mesh order is the layout sort key, the same key `WorldTapResolver` and `TryHitByDepth` use (look-profile rule 7).

**Order table** (`C1SortTable`, mirrored in `C1SortingTests` and kept in step by `C1SpikeDevToolsTests`). Category-major, row-minor:

| Layer (bottom to top) | Sorting layer | Order |
|---|---|---|
| Floor | `WorldBase`, `WorldDeck`, `WorldLinks` | 0 |
| Contact-shadow blob | `Default` | -100 |
| Mesh | `Default` | row sort key (0 to 11) |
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
- **Row-consistent mesh depth.** Between two meshes the depth test and the sort order must agree: the root of the back mesh lies one pitch times cot(elevation) farther (2.25 x 1.732 = 3.9 units per row at the 30 degree ground elevation of a 2:1 plate).

**Order tests (E-test, `C1SortingTests`, 18 tests, run in the editor under the dev pipeline).** Flat-coloured stand-ins for every layer are rendered into a RenderTexture and pixels are read where exactly two layers overlap.

| Test | Covers |
|---|---|
| `EveryLayerDrawsOverEveryLowerLayerInTheRequiredOrder` (both routes) | all 21 pairs of floor, blob, mesh, marker, effect, frame, indicator: the higher layer shows at the overlap and the lower stays visible beside it |
| `TheFrontMeshCoversTheBackNeighboursBlobAndOverlapsItsBodyByRow` (both routes) | a tall front mesh over the back neighbour's blob and body (overhang, real lattice geometry); the back mesh shows above the front mesh's top |
| `TheBackNeighboursIndicatorFrameMarkerAndEffectStayVisibleOverTheFrontMeshOverhang` (both routes) | **indicator with overhang**: the back location's indicator, frame, marker and effect stay over the front mesh, in the order marker, effect, frame, indicator |
| `Control_TheOverhangPixelIsReallyCovered...` (both routes) | the same pixels are mesh colour when no overlay is drawn, so the overhang test is not vacuous |
| Three further controls | a mesh sorted below the floor is covered; route (a) at z = 0; route (b) with the mesh in front of the sprite plane |

**Where the shipped sorting constants disagree with brief section 8 (finding F2).** The shipped numbers are: selection frame at `Overlay` 150 + row, markers and badges at `Overlay` 300 + 4 x row, effects on the **`Effects` layer, which sorts above `Overlay`**. The brief asks for marker below effect below frame below indicator, with all of them over every mesh. In F006 an effect therefore covers the selection frame and the indicators, and a marker covers the frame. T626 needs a per-profile order table (data of the look profile, not new constants) that moves the effect onto the `Overlay` layer between marker and frame; the table above is the proposal.

**Gantry and tall tanks (owner question 3).** A 2D environment sprite never has to interleave *between* two meshes in the required order, because every overlay sits above every mesh and the floor below. A tall sprite in front of a back machine is handled by the same rule as an overhang: give it a sorting order between the two meshes' orders (route b allows an order between two rows, which route a only allows through a z between them). **Recommendation: keep all environment 2D; a mesh is needed only when a tall object must be intersected by another object's geometry**, which the lattice never does. The owner can overrule this at T643.

## 4. Lit floor (owner question 4) and the key light

- **Unlit floor (default).** The F006 deck sprite renders with the same pixels under the Universal renderer as under the shipped 2D renderer (nine sample points, sum of channel differences at most 6; `TheUnlitF006FloorSprite...`). E-test.
- **Lit floor.** `F007CSpikeLitSprite` takes the key light and the lamps with a ground normal. `TheLitFloorVariantTakesTheKeyLightAndTheLampsWhileTheUnlitOneDoesNot` shows the floor brighter next to a lamp and the unlit floor exactly the sprite colour. The lit floor has one more cost: a per-pixel light loop over the whole screen-covering floor, which is what the Pixel run measures (`uni-b-lit` against `uni-b-unlit`). The lit floor also changes the mood anchors (WB 14): the ambient and the key now multiply the floor art, so the floor's measured value is no longer the art's value. Cost and mood are for the owner at T643. Not decided here.
- **Key geometry (brief section 5).** With the ground-plane azimuth and elevation of the brief, N dot L is **top 0.643, screen-left face 0.439, screen-right face 0** (`TheDuskKeyLightsTheTopFace...`), which falls into the light, mid and shade bands at thresholds 0.15 and 0.55 with no face at a band edge. The brief's table is confirmed; no Art Director adjustment is needed on this evidence.

## 5. Isolation, variants and the URP and quality diff

### 5.1 Release isolation (T615 check, E-build)

`scripts/check-release-build.ps1 -BuildReport ... -BuildKind Release -RequireVariantCount` on release builds of this commit's tree:

| Build | Result | Variants (per API, budget 490) | `UniversalRendererData` / prototype or spike assets packed |
|---|---|---|---|
| Windows player (`BuildWindows64`) | **PASS, 0 findings** | D3D11 329, D3D12 329 (658 from 79 shaders): **equal to the T615 baseline** | none |
| Android APK (`BuildAndroidArm64Release`) | **PASS, 0 findings** | GLES3x 356, Vulkan 352 (708 from 80 shaders): **equal to the T615 baseline** | none |

The dev URP asset, its renderer, both shaders and the materials are reachable only from `F007CSpike.unity`, which no release build contains. Release APK 34.5 MB.

### 5.2 Variant and SetPass deltas

- **Variants added by C1 (E-build, Android GLES3 development build of the spike scene):** `IdleFactory/F007/C1SpikeToon` 2, `IdleFactory/F007/C1SpikeLitSprite` 2, `Universal Render Pipeline/2D/Sprite-Unlit-Default` 2 (the explicit sprite material, which the F006 renderer path does not use) = **+6**, so each C shader has the 2 variants the brief allows. The spike APK compiles 353 GLES3 variants from 78 shaders because its one scene is smaller than the game's (the release APK is 356); the universal renderer's own blit and utility shaders add no counted variant. The budget of 490 holds. The spike APK is 46.6 MB (development build, scene only).
- **SetPass (E-test, editor proxy, Windows host, not the phone):** shipped 2D renderer, floor plus overlays: 1; Universal, unlit floor plus overlays: 1; with the mesh and 4 lamps: 3 (unlit and lit floor alike). The Draw Calls and Batches recorders read 0 in the batch-mode runner, so only SetPass and triangles are usable, and these numbers are a proxy. The player logs the same counters every 10 s (`[F007C]` lines) for the Pixel run. H until then.
- **SRP Batcher:** both spike shaders are SRP Batcher compatible (`TheSpikeShadersAreSrpBatcherCompatible`, `ShaderUtil` compatibility code 0). The sprite shader (`Sprite-Unlit-Default`) keeps its single `UnityPerMaterial` buffer. E-test.

### 5.3 Hand review of the URP and quality diff (OPS-5)

`git diff origin/main -- ProjectSettings/ Assets/IdleFactory/Rendering/` of this commit is **empty**: `GraphicsSettings.asset`, `QualitySettings.asset`, the shipped `IdleFactoryURP.asset`, its 2D renderer and `UniversalRenderPipelineGlobalSettings.asset` are untouched (a Unity run changed the global settings asset once, dropping one `RenderingDebuggerRuntimeResources` entry from the runtime list, and `ProjectSettings.asset` as usual; both were restored with `git checkout` and are not in the commit). `C1PipelineIsolationTests` proves that no quality level, Graphics settings, `EditorBuildSettings` or any other `ProjectSettings` file references the dev asset.

The only new pipeline content is the dev asset pair. Its YAML differs from the shipped asset in the keys listed in section 2 (shadows, cookies, adaptive performance, the prefiltering flags) and in the renderer type; a reviewer can reproduce the comparison with:

```
diff <(grep -v 'm_Script\|m_Name\|m_EditorClassIdentifier\|m_RendererDataList\|^  - {fileID' Assets/IdleFactory/Rendering/IdleFactoryURP.asset) \
     <(grep -v 'm_Script\|m_Name\|m_EditorClassIdentifier\|m_RendererDataList\|^  - {fileID' Assets/IdleFactory/DevTools/Rendering/F007C_UniversalURP.asset)
```

## 6. Pixel gate (W007-D one-machine conditions)

**Not run.** It needs the owner's approval of the device steps; the runner and the APK are ready.

| Item | Value |
|---|---|
| APK | `test-results/android/f007-c1/F007CSpike-gles3-dev.apk` (development, IL2CPP, ARM64, OpenGL ES 3 only, no profiler autoconnect, application id `com.DefaultCompany.idlefactorygame.c1spike` so the installed game is not replaced; SHA-256 recorded by the runner in `setup-protocol.txt`) |
| Variants | `2d-unlit` (shipped 2D renderer, floor and overlays, no mesh: the control), `uni-b-unlit`, `uni-b-lit`, `uni-a-unlit` (route comparison) |
| Protocol | the T604 device protocol, A B C D A B C D, 120 s cool-down, 30 s warm-up, 60 s sample, SurfaceFlinger TimeStats and Perfetto `gpu_work_period` |
| Thresholds (H, the owner can adjust) | frame p95 at most 16.7 ms; GPU at most 8 ms at 60 Hz; frame time within 2x the F006 baseline (GPU 1.73 ms mean and 2.5 to 2.6 ms p95, so 3.5 ms mean and 5.0 to 5.2 ms p95); variant and SetPass deltas reported |

Results table, to be filled after the run:

| Variant | Frames | p50 / p95 / p99 (ms) | Intervals at or above 33 ms | GPU mean / p95 / p99 (ms) | SetPass / batches (in app) | Gate |
|---|---|---|---|---|---|---|
| `2d-unlit` | | | | | | |
| `uni-b-unlit` | | | | | | |
| `uni-b-lit` | | | | | | |
| `uni-a-unlit` | | | | | | |

**Silhouette aliasing and texture sampling (brief section 5, H).** Not part of this spike's automated evidence. With MSAA off the spike mesh edges show a hard stair-step (see `c-spike/editor-universal-b-unlit.png`, an editor render at the editor's scale, not a device capture); the toon shader's `smoothstep` bands do not soften the silhouette, which needs the shader's edge fade (T626). The stair-step and crawl metric on a still and a 2 s idle capture on the Pixel is not measured here and stays an open item for T626 and the M2 build report. Mesh textures are not used in the spike (vertex colours), so the trilinear and anisotropy policy is untested.

## 7. Findings for T626 and the architect review

- **F1. The default sprite material is editor-only (E-source).** `UniversalRenderPipelineAsset.default2DMaterial` returns the material only under `UNITY_EDITOR` (and null in a player), and `UniversalRendererData` does not supply one. The 2D renderer serializes its default materials into the asset. Under the Universal renderer every sprite renderer must therefore get `Sprite-Unlit-Default` (or the lit sprite) explicitly; the spike does, through a serialized material. Not verified on a device: the spike never relies on the default.
- **F2.** Shipped sorting constants disagree with brief section 8 (section 3).
- **F3.** Route (a) would need a depth value in seven view classes (section 3).
- **F4.** Route (b) rules: mesh depth behind the sprite plane, row-consistent mesh depth (section 3).
- **F5. Prefiltering uses the shipped asset.** URP strips shader variants by the features of the assets in `GraphicsSettings` and the quality levels; the dev asset is in neither (by design), so a dev build prefilters by the shipped asset (per-pixel additional lights and main light shadows are kept; soft shadows, additional light shadows, Forward+, deferred and SSAO variants are stripped). Anything C wants beyond the feature set of the shipped asset, for example soft shadows on the selected machine or additional-light shadows, would be silently stripped in a dev player unless the build assigns the dev asset to a quality level for that build only. The spike's variants (`_ADDITIONAL_LIGHTS`) survived, 2 per shader. Owner question 1 is answered the cheap way (blob only), which avoids this.
- **F6. The 2D renderer's transparency sort stays equal.** The shipped 2D renderer uses sort mode Default with the axis (0, 1, 0) unused; the Universal renderer sorts by camera distance for the same default. Verified only for non-overlapping equal-order sprites in the floor parity test; a world with many equal-order overlapping sprites is not compared pixel by pixel (that is T626 integration).
- **F7. Tooling.** `yield return new WaitForEndOfFrame()` never resumes in the batch-mode Play Mode runner of this project (the first spike run hung for 15 minutes with a busy main thread and no log output); `C1SortingTests` reads the RenderTexture one frame after the render instead. Worth a line in `docs/agents/workstation-pitfalls.md` by the parent.
- **F8. Noise.** A Unity run dropped one `RenderingDebuggerRuntimeResources` entry from `UniversalRenderPipelineGlobalSettings.asset`'s runtime list (not the stripping settings) during the Windows build or the full Play Mode run. `BuildAndroidSpike` also leaves the usual `ProjectSettings.asset` noise plus an `applicationIdentifier` override entry (the spike id is set for the build and set back, but Unity keeps `overrideDefaultApplicationIdentifier: 1`). Restore both with `git checkout` after every Unity run or build; neither is in the commit.
- **Limits of the evidence.** The order tests use flat-coloured stand-ins on the editor's D3D12 renderer, not art and not the phone's ANGLE-over-Vulkan GLES path. The scene and the lighting are one machine; twelve machines with twelve lamps allocated by the priority rule are T626 and M2 work.

## 8. How to reproduce and what the Pixel run needs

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
# spike APK
Unity -batchmode -quit -projectPath . -buildTarget Android -executeMethod IdleFactory.F007CSpike.Editor.F007CSpikeAssets.BuildAndroidSpike -buildOutput test-results/android/f007-c1/F007CSpike-gles3-dev.apk
# Pixel gate (after the owner's approval; leases unity,emulator,gpu)
powershell -NoProfile -File scripts/f007-c1/c1-spike-run.ps1 -Serial <phone serial> -OutDir test-results/android/f007-c1/pixel
```

The Pixel run changes only the spike package `com.DefaultCompany.idlefactorygame.c1spike` on the phone (installed with `adb install -r -d`, uninstalled first) and the settings of the T604 protocol, which it records and the owner's existing procedure restores. It pushes one options file into that package's own files folder. Evidence images: `c-spike/editor-2d-control.png`, `c-spike/editor-universal-b-unlit.png`, `c-spike/editor-universal-b-lit.png` (editor renders of the spike scene, not device captures).
