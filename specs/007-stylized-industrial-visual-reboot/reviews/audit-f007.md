# F007 current-state visual audit (T605)

Art Director (author lens), Medium tier, 2026-11-29. Issue #802. Covers FR-006 and US1 scenarios 1 to 3 (`spec.md`). Method: `research.md` R03. This is an audit, not a decision: it recommends no winning direction. Hypotheses are labelled "hypothesis"; a figure without a label is measured in a cited record or read from a cited file.

Directions (from `research.md`):

- **A** Enhanced Pixel Art (R04): D48, palette up to 96 colours with 5 to 6 tone ramps, render-derived highlights and AO, selective outlines, ordered dithering on large flat surfaces only, L2 Light2D accents.
- **B** Stylized 3D-to-2D (R05): `rig-v3` Cycles renders at 128 px per world unit, bilinear and mipmaps, soft shadow sprite, emissive mask sprite, stylized PBR, 12 to 16 frame loops, ASTC.
- **C** Hybrid 2.5D (R06): floor and environment as 2D sprites in the B style; machines and depot as real-time meshes with a 3-band ramp or toon shader, contact-shadow blob, at most 4 warm lamp lights and a directional key; Universal Renderer through a dev-only second URP asset.

Disposition codes: **P** preserve, **X** relax, **R** replace, **D** remove.

Co-sign tags: `[TA]` rows the Technical Artist checks, `[UX]` rows the UI/UX Reviewer checks. The author does not approve this document (see Co-signatures).

## 1. Index of baseline evidence

Map of this file to FR-006 and US1 (`spec.md`): scenario 1 (baseline captured from real builds, with metrics) is sections 1, 1.1, 1.1a and 1.2; scenario 2 (render and asset inventory) is sections 2 and 3, with the reusable seams in section 4; scenario 3 (constraints and problems stated with evidence) is section 5 (dispositions) and section 6 (problem register). The T603 captures are editor Play Mode captures (L-E4 in section 6.1), so scenario 1's "from real builds" is met only partially: the device numbers come from T604 (dev build on the Pixel 11 Pro), and the pixel captures are not device screenshots.

| Item | Path | What it holds |
|---|---|---|
| F006 baseline captures (T603) | [`comparison/F006/`](comparison/F006/) | 14 cells, each with PNG, body-mask PNG, layout JSON and metrics JSON: classes `emuP` (1080x2400, 420 dpi), `emuL` (2400x1080), `phoneP-card` (720x1280), `phoneL640` (640x360, text scale 100 % and 200 %), `tabL` (2560x1600), two factory states |
| Fixtures | [`comparison/fixtures.json`](comparison/fixtures.json) | partial = seed 6060 (stage 1, 5 occupied, 8 unlocked), dense = seed 6040 (stage 2, 12 occupied); capture commit `83812cac` |
| Baseline metrics | [`comparison/F006/baseline-metrics.json`](comparison/F006/baseline-metrics.json) | script hashes, determinism repeat (identical hashes per cell), metrics version 1.0.0 |
| Pixel and emulator baseline (T604) | [`baseline-device.md`](baseline-device.md), [`baseline-device/`](baseline-device/) | frame pacing, GPU time, overdraw proxy, PSS, cold load, 10-minute sustained run, emulator control |
| Device record (T601) | [`devices-f007.md`](devices-f007.md), [`devices-f007/pixel-launch-main-9f9ab331.png`](devices-f007/pixel-launch-main-9f9ab331.png) | Pixel 11 Pro, Android 17, PowerVR on ANGLE over Vulkan, ASTC LDR supported |
| ASTC page-cap sweep (T614) | [`page-cap-astc.md`](page-cap-astc.md), [`page-cap-astc/`](page-cap-astc/) | both ASTC sizes loaded without a hang; probe not hang-sensitive |
| Plan reviews | [`plan-reviews.md`](plan-reviews.md) | PR-AD-1 to PR-AD-10 of the F007 plan review |
| F006 acceptance and captures cited by the spec | [`../../006-world-first-factory-experience/reviews/final-acceptance.md`](../../006-world-first-factory-experience/reviews/final-acceptance.md), [`f01-grid12-p100.png`](../../006-world-first-factory-experience/reviews/uiux-f006-final/f01-grid12-p100.png), [`j-tablet-G12.png`](../../006-world-first-factory-experience/reviews/uiux-f006-final/j-tablet-G12.png) | F006 carries F006-AD-1, F006-AD-4, F006-AD-7 |

### 1.1 Baseline metrics (T603, F006 look, editor Play Mode capture, `metricsVersion` 1.0.0)

Source: the `*.json` next to each PNG in [`comparison/F006/`](comparison/F006/). Dead-area share is the share of the safe area that is neither world art nor UI (SC-006 method, R18). Machine area is the median count of non-key body pixels inside each machine's body bounds (SC-004 method, `tools/art-pipeline/metrics/machine_area.py`); shadow, plate, deck and cues are excluded by construction.

| Class (px) | Text scale | Dead-area share | Median machine body area, dense (px) | Median, partial (px) |
|---|---|---|---|---|
| `emuP` 1080x2400 | 100 % | 0.4236 | 4,111.5 | 7,164 |
| `emuL` 2400x1080 | 100 % | 0.1400 | 8,448.0 | 9,488 |
| `phoneP-card` 720x1280 | 100 % | 0.1530 | 1,852.0 | 3,184 |
| `phoneP-card` 720x1280 | 200 % | 0.1169 | 1,852.0 | 3,184 |
| `phoneL640` 640x360 | 100 % | 0.1376 | 509.5 | 593 |
| `phoneL640` 640x360 | 200 % | 0.0436 | 509.5 | 593 |
| `tabL` 2560x1600 | 100 % | 0.1443 | 8,448.0 | 9,488 |

Reading notes:

- Dead-area share is a property of the framing, so it is the same for the dense and partial cells of one class. The portrait emulator class is the outlier (0.4236).
- Body area on `emuP` dense is 4,111.5 px of 2,592,000 px, 0.16 % of the screen. The spec's "roughly 2 to 3 %" (problem 2) is not this metric: it matches the 80 x 64 art-px canvas at n = 3 (240 x 192 = 46,080 px = 1.8 % of the `emuP` screen, derived), not the drawn body. The two figures measure different things and both are kept; the SC-004 baseline is the body-mask figure.
- `tabL` is an editor capture at 2560x1600, not a Windows player capture (the capture record states the deviation; owner confirmation is open in the capture record's `route` field).

### 1.1a F006 cell and body size in points (derived from the layout JSON)

Source: `machines[0]` (slot 0) `cell` and `body` rectangles and `pixelsPerPoint` in each `*-layout.json` of the dense cells ([`comparison/F006/`](comparison/F006/)). The effective scale n is body width / 80 art px. The cell is the 70 x 35 plate diamond rectangle; the body rectangle is the 80 x 64 art-px canvas times n. Text scale does not change the cell (same n at 100 % and 200 %). The badge size is **derived** (23 art px x n / px per pt, bible 3.2), not measured: markersHidden is true in every capture, so no badge is drawn in them.

| Class | px per pt | n | Cell (pt) | Body canvas (pt) | Badge, derived (pt) |
|---|---|---|---|---|---|
| `emuP` 1080x2400 | 2.6309 | 3 | 79.8 x 39.9 | 91.2 x 73.0 | 26.2 |
| `emuL` 2400x1080 | 2.6309 | 4 | 106.4 x 53.2 | 121.6 x 97.3 | 35.0 |
| `phoneP-card` 720x1280 (text 100 % and 200 %) | 2.0045 | 2 | 69.8 x 34.9 | 79.8 x 63.9 | 22.95 |
| `phoneL640` 640x360 (text 100 % and 200 %) | 1.0022 | 1 | 69.8 x 34.9 | 79.8 x 63.9 | 22.95 |
| `tabL` 2560x1600 | 2.1111 | 4 | 132.6 x 66.3 | 151.6 x 121.3 | 43.6 |

Reading: the plate cell is 35 to 66 pt high and a phone-landscape machine canvas is 64 pt high at n = 1. The `phoneP-card` cell (320 dpi, n = 2, 22.95 pt) is the bible's named deviation DEV-2 (4.3). The `phoneL640` cell (160 dpi, n = 1) also derives 22.95 pt, but bible 4.3 has no named deviation for that class; it is an open gap to be settled before M6 (FR-011a).

### 1.2 Baseline device metrics (T604, Pixel 11 Pro, dev build, one session; none is an SC-011 number)

| Metric | Value | Source section of `baseline-device.md` |
|---|---|---|
| Present-interval pacing, 4 ABAB runs (2 W005-L, 2 empty-factory control) | p95 16 ms bucket (1 ms histogram buckets), 0 intervals >= 50 ms | 3.1 |
| GPU busy, W005-L | 10.3 to 10.4 % of window, mean 1.72 to 1.73 ms per bin, p95 2.50 to 2.63 ms | 3.2 |
| Overdraw (Editor proxy, not device) | mean 1.65 per screen pixel, 3.68 per covered pixel, max 15; 45.0 % of pixels covered (rest is the void and the area under the HUD); factory floor reads 6 to 9 layers | 3.3.1 |
| TOTAL PSS, W005-L | 403,705 to 405,104 kB (dumpsys, KiB) = 394.2 to 395.6 MiB; graphics 112,944 to 113,968 kB = 110.3 to 111.3 MiB (dev build, includes the development player) | 3.4 |
| TOTAL PSS, sustained end (after 10 min) | 427,288 kB = 417.3 MiB, about 22 MiB above the ABAB runs; dev build, on battery, degraded run; growth not diagnosed (hypothesis only) | 3.4 |
| Cold load to playable frame | median 3.62 s (5 starts; a process start with a warm page cache, not a reboot) | 3.5 |
| GPU baseline vs the direction-C spike gate (p95 <= 16.7 ms, GPU <= 8 ms, R06) | GPU 1.73 ms mean, 2.5 to 2.6 ms p95 per bin; the 1 ms pacing buckets cannot show headroom against that gate | 3.1, 3.2 |
| Sustained 10 min | 32,014 frames of about 35,000; minutes 2, 3, 5 and 9 degraded (about 8 % of frames missing), owner decision 2026-11-29: caveat only, no re-run; phone not charging | 3.6 |
| ASTC 6x6, 1448x1448 and 2048x2048 | max cold load 2.72 s and 2.71 s on the phone, no hang; probe has no positive control; cap stays at 1 MiB | `page-cap-astc.md` verdict |

Known limits carried with these figures: overdraw is an editor proxy; per T604 3.3.1 blended sprites are still shaded in full on a tile-based GPU, so device cost lies between the visible-layer count and the proxy; the phone ran at 1080 x 2410, below its native 1280 x 2856 (`devices-f007.md`); cold load is a process start with a warm page cache; ABAB pacing uses 1 ms buckets, so p95 "16 ms" is a bucket bound, not headroom; the APK size 46.8 MB is decimal; the T614 probe ran without mipmaps (ASTC 1448 with mips is about 1.19 MiB, above the 1 MiB cap); the sustained run is degraded as listed.

## 2. Render inventory

Every claim is read from the repository at this worktree (`main` at `ff51ea4b`).

| Claim | Verified from | Finding |
|---|---|---|
| URP version 17.6.0 | `Packages/manifest.json` line 8 | confirmed |
| One URP asset, one 2D renderer | `Assets/IdleFactory/Rendering/IdleFactoryURP.asset`: `m_RendererType: 1`, `m_RendererDataList` holds one entry, `m_DefaultRendererIndex: 0`; `IdleFactory2DRenderer.asset` | confirmed |
| URP assigned for all quality levels | `ProjectSettings/GraphicsSettings.asset` line 49 and `QualitySettings.asset` (`customRenderPipeline` on each level) | confirmed |
| Gamma colour space | `ProjectSettings/ProjectSettings.asset` line 49, `m_ActiveColorSpace: 0` | confirmed (0 = Gamma) |
| HDR off | `IdleFactoryURP.asset` `m_SupportsHDR: 0` | confirmed. The scene camera still carries `m_AllowHDROutput: 1` (`Assets/IdleFactory/Scenes/CoreGameFoundation.unity` line 368), which has no effect while the asset has HDR off (hypothesis: no effect; not verified on device) |
| Post-processing off | `IdleFactory2DRenderer.asset` `m_PostProcessData: {fileID: 0}`; camera `m_RenderPostProcessing: 0`, `m_Antialiasing: 0` (`CoreGameFoundation.unity` lines 361-362) | confirmed |
| MSAA off, render scale 1 | `IdleFactoryURP.asset` `m_MSAA: 1`, `m_RenderScale: 1` | confirmed (1 = disabled) |
| No depth or opaque texture | `IdleFactoryURP.asset` `m_RequireDepthTexture: 0`, `m_RequireOpaqueTexture: 0` | confirmed |
| 2D lights present but stripped from the build | `IdleFactory2DRenderer.asset`: four light blend styles, `m_LightRenderTextureScale: 0.5`; `UniversalRenderPipelineGlobalSettings.asset` line 176 `m_Strip2DUnusedVariants: 1` in the managed `URPShaderStrippingSetting` block (asserted by `RenderPipelineConfigurationTests.cs` lines 251-283); the 0 at line 25 is an ignored legacy remnant | the 2D light shader variants are stripped from the build, so Light2D does not render on device until the managed value is set to 0. Direction A needs that deliberate flip plus the written variant-budget explanation of bible 2.2 item 11 (H: effect of the flip on variants not measured). The Art Bible states 0 Light2D objects (section 2.1) |
| Unlit default sprite material | `IdleFactory2DRenderer.asset` `m_DefaultMaterialType: 1`, `m_DefaultCustomMaterial` guid `a97c1056...` (the URP package's Sprite-Unlit-Default material, a package asset not in `Assets/`); `UniversalRenderPipelineGlobalSettings.asset` line 207 `m_DefaultUnlitMaterial` | confirmed for the type; guid identity per the TA co-sign |
| Depth-stencil buffer on | `IdleFactory2DRenderer.asset` `m_UseDepthStencilBuffer: 1` | observed, not used by any F007 claim |
| Transparency sort by y | `IdleFactory2DRenderer.asset` `m_TransparencySortMode: 0`, `m_TransparencySortAxis` (0, 1, 0) | observed; the sorting layers below carry the order |
| Orthographic camera, integer scale | `FactoryCameraController.cs` (single writer, line 8): `orthographic = true`; `CameraScaleModel.cs` rule 1 `orthographicSize = pixelHeight / (2 * n * D)`, rule 2 `n_min = ceil(readableCellPoints * pxPerPoint / D - 0.01)`, `SnapCoordinate` snaps the camera to the device pixel grid | confirmed |
| Sorting layers | `ProjectSettings/TagManager.asset`: WorldBase, WorldDeck, WorldLinks, Default, Overlay, Effects | confirmed |
| Atlases point filtered, no mipmaps, PPU 24 | the six `Assets/IdleFactory/Art/{F004,F006}/Atlases/*.spriteatlasv2.meta` files: padding 2, no rotation, no tight packing, no alpha dilation, point filter, no mipmaps, sRGB, anisotropic 0; one packable folder each except `world` (7); sprite importer meta of an F004 machine frame (`filterMode: 0`, `enableMipMap: 0`, `spritePixelsToUnits: 24`) | confirmed; matches the bible 6.5 Atlas row |
| Camera clear colour | `CoreGameFoundation.unity` lines 296-297: `m_ClearFlags: 2` (solid), background (0.035, 0.047, 0.055) = about `#090C0E` | **differs from the Art Bible**, which states the camera clears to `ui_bg` `#1b1f2a` (section 5 "World background", section 11). A grep of non-test C# for `backgroundColor` finds no runtime writer of the world camera colour, so the scene value is what the captures show. See PROB-08 |
| Look-profile seam exists | `Assets/IdleFactory/Unity/Presentation/Look/` (`LookProfile`, `LookProfileResolver`, `ILookProfileSource`, `LookProfileRequirementTable`) and `Assets/IdleFactory/Art/F007/Profiles/F006.asset` | confirmed: the F006 look is already a profile on `main` |

### 2.1 Scene composition (F006 look, real scene `CoreGameFoundation`)

- **Layers.** Ground tilemaps (base, deck, links; at most 3 Tilemap renderers, Art Bible 2.2a), plates and foundations, machines with accent sprites, edge railing or wall, depot and deposit, props, FX pool, overlay (badges, markers, selection). Source: `FactoryDeckView.cs` (`BaseSortingLayer`, `DeckSortingLayer`), Art Bible 2.2a, [`baseline-device.md`](baseline-device.md) 3.3.1.
- **Counts.** 65 world renderers on W005-L (62 SpriteRenderer, 3 TilemapRenderer; T604 3.3.1). Player census 63 to 82 depending on state (F006 `performance-b4.md`).
- **Shader variants** 356 (F006 B4b, `performance-b4.md` row 11; frozen limit 490). SetPass per world-camera render 42.1 to 48.7 with forced visuals in the Windows player (F006 B4b row 8; not a device number).
- **Framing.** Fit-all by whole-number scale, HUD-aware rectangle; 12 locations in 3 x 4 portrait. Extent of the lattice plus badge band is 210 x 216 art px portrait (Art Bible 3.5).
- **Void.** The deck is an axis-aligned rectangle with a hard edge against the near-black clear colour ([`F006-same-emuP-t100-dense.png`](comparison/F006/F006-same-emuP-t100-dense.png): the capture replaces the void with a key green, which makes the dead area visible).

`[TA]` all rows of this section.

## 3. Asset inventory

Texture memory comes from the Unity Android build report of the F006 final QA build (T542), `Build Report` block at lines 4878-4898 of [`apk-build.log`](../../006-world-first-factory-experience/reviews/final-test-evidence/apk-build.log) (Development player build: IL2CPP, ARM64, GLES3 only; the log's "Release" is the editor binary, and the player came from `BuildAndroidArm64DevelopmentGles3`, see `performance-b4.md` lines 26 and 131). The report lists uncompressed size per used asset, in 1024-based units (the "mb" and "kb" of the log are MiB and KiB). The 3.54 figure (F004 pages 2.23, F006 world and FX 1.31) is the `performance-b4.md` row 6 number, whose unit that row does not state, and is not printed in the log; it comes from [`performance-b4.md`](../../006-world-first-factory-experience/reviews/performance-b4.md) row 6. It is the F006 look on `main` before F007; `main` at `ff51ea4b` adds no world art (`Assets/IdleFactory/Art/F007/` holds only profile and settings assets), so the figures stand for the current state. No F007 build report exists yet.

| Family | Source files (png count in `Assets/IdleFactory/Art/...`) | Atlas and pages | Texture memory (build report) | Notes |
|---|---|---|---|---|
| F004 machines (4 machines, run frames and accents) | 48 (`F004/machines`) | `machines` atlas, 2 pages | 1.3 MB (build report prints one decimal) | largest single atlas |
| F004 slots (plates, frame, hatch) | 11 (`F004/slots`) | `slots`, 1 page | 517.6 kB | |
| F004 cues (badges) | 5 (`F004/cues`) | `cues`, 1 page | 258.6 kB | |
| F004 markers (boosted, Overdrive) | 2 (`F004/markers`) | `markers`, 1 page | 129.2 kB | |
| F006 world (ground, foundation, edge, depot, link, prop, deposit) | 3 + 2 + 11 + 12 + 4 + 4 + 4 = 40 | `world`, 1 page | 1.0 MB | planned 512 x 512 page, 1 MiB (Art Bible 21.4) |
| F006 FX | 43 (`F006/fx`) | `fx`, 1 page | 279.7 kB | planned 256 x 256 page |
| F004 resources, items, UI icons | 4 + 6 + 50 | unatlased | listed file sizes 14.5 kB, 21.7 kB and 146.0 kB (sums of the per-file lines of the same report) | the report does not say whether the listed size is texture bytes; for a 24 x 24 icon the listed 2.9 to 3.0 kB is close to 24 x 24 x 4 B = 2.3 kB (derived), so texture bytes are plausible (hypothesis) |
| F006 UI (`f006-ui-office`) | 1 | unatlased | 2.9 kB listed | |
| F003 upgrade icon used as world marker | 1 (`F004/ui-icons/f003-ui-icon-upgrade_00.png`, 24 x 24) | unatlased | 2.9 kB listed (`apk-build.log` line 5002), already counted inside the 50 F004 UI-icon files (146.0 kB), not additional; its own texture per F006 B4b | adds +4.4 to +4.7 SetPass with markers forced on (`performance-b4.md` line 46) |
| Splash and Development/F001 | Unity logo 2.7 MB; 21 F001 dev PNGs 508.6 kB | | not world art | included in the 7.2 MB "Textures" total of the report |

Aggregates:

- The six printed atlas lines (4892-4898) sum to about 3.49 MiB, give or take 0.1 because two of them carry one decimal. F004 atlases 1.3 MB + 517.6 kB + 258.6 kB + 129.2 kB = about 2.2 MiB; F006 atlases 1.0 MB + 279.7 kB = about 1.3 MiB. The 3.54 MB total against the 8 MB budget is the `performance-b4.md` row 6 figure (F004 2.23 + F006 1.31), not a line of the log.
- Seven atlas pages in total (log lines 3511-3516 count them: markers 1, machines 2, cues 1, slots 1, fx 1, world 1). The 512 x 512 RGBA32 cap on every page is a setting, not a per-page measurement: the six `Assets/IdleFactory/Art/{F004,F006}/Atlases/*.spriteatlasv2.meta` files override `maxTextureSize` 512 and `textureFormat` 4 (RGBA32, uncompressed) for Default, Standalone and Android. The machines atlas is one 1.0 MiB page plus one 0.25 MiB page (wiki `f006-android-load-hang-atlas-page-cap`).
- The per-PNG lines of packed sprites (for example 48 machine frames at 27.5 kB in total) are source-asset entries, not additional memory (hypothesis: they are far below one RGBA32 frame of 80 x 64 = 20.5 kB each).
- Not available: a build-report figure per sprite family inside an atlas (for example depot versus edge). The Art Bible 21.4 gives a derived upper bound only: world atlas 190,956 padded px = 0.73 MiB of 1.00 MiB page, FX 57,144 padded px of a 0.25 MiB page. Family bytes inside a page are not reported by Unity and none is invented here.

Runtime on the phone (not a build report): graphics 112,944 to 113,968 kB (110.3 to 111.3 MiB) and TOTAL PSS 403,705 to 405,104 kB (394.2 to 395.6 MiB) in the dev-build dumpsys, which reports KiB (T604 3.4). Player runtime of the pages in use 3.01 to 3.26 MiB (F006 B4b row 6).

`[TA]` all rows of this section.

## 4. Reusable seams

Per `plan.md` "Dependencies" and `spec.md` "What exists and is reused". Status was checked in the tree.

| Seam | Where | Status on `main` | Use by F007 |
|---|---|---|---|
| `PresentationSpriteCatalog` registry | `Assets/IdleFactory/Unity/Presentation/PresentationSpriteCatalog.cs` | exists; static F006 table (ARCH-5: per-profile requirement tables instead) | per-profile keys behind the look profile |
| `FactoryWorldLayout`, `LatticeLayoutBuilder`, `DeckPlan`, `BuildingLocationId` | `.../Presentation/World/` | exist; pitch was a compile-time constant (ARCH-4: instance data) | pitch and densification (R09), location identity unchanged |
| `WorldTapResolver` | referenced by plan; hit shape in `CameraScaleModel` | exists | hit shape per look (ARCH-10) |
| `EffectPool`, `PresentationAnimationClock` | `.../World/EffectPool.cs`, `.../Presentation/PresentationAnimationClock.cs` | exist | shared clock, 8 pooled FX renderers |
| Machine presentation model, `AttentionModel`, `DepotLinkModel`, `DevelopmentStage` | `.../World/` | exist | read models stay unchanged |
| `MachineBuildOutStages`, `MachineIndicatorView`, `FacilityFinishTiers`, `CueAnchors` | `.../World/`, `.../Look/CueAnchors.cs` | already merged (T611 and related) | indicator and stage seams |
| Look profile (`LookProfile`, `LookProfileResolver`, `ILookProfileSource`) | `.../Presentation/Look/` | exists with the shipped F006 profile (`Art/F007/Profiles/F006.asset`) | switch for A, B, C prototypes |
| `FactoryCameraController` and `CameraScaleModel` | `.../Presentation/` | exist; single camera writer, panel-aware framing | per-look scale policy (R15) |
| UI Toolkit shell, machine card, hub, display-preferences store with reduced motion | `Assets/IdleFactory/Unity/UI/` | exist | unchanged |
| `IdleFactory.DevTools` (`IDLEFACTORY_DEV`) | `Assets/IdleFactory/DevTools/` | exists | hosts the profile switch (R07) |
| `tools/art-pipeline`, `rig-v2.blend`, `F004ArtIntegration`, `F006SpriteImportPostprocessor`, `AtlasPageBudgetTests` | repo | exist; T613 (`41fa0fda`, `0633eb26`) already added `rig-v3.blend`, the `render-hd` route, `F007SpriteImportPostprocessor` and the F007 atlas entry point; `AtlasPageBudgetTests` lines 44-45 assert `MaxPageBytes` = 1 MiB for F004 and F007 `[TA]` | extended (R14) |
| `scripts/test-unity.ps1` and the hook gate art-path triggers | repo | exist; the triggers already cover the F004, F006 and F007 art paths (`test-unity.ps1` lines 30-31, `check-after-implement-hooks.ps1` line 157) `[TA]` | not audited further here |
| Blender, ComfyUI, Unity MCP | `docs/integrations/mcp-readiness.md` | no real tool call verified at plan time; Unity MCP refused the connection (ECONNREFUSED) | per-assignment verification `[TA]` |

`[TA]` rows 2, 3, 8, 11, 12 and 13.

## 5. Constraint dispositions

Every table row and every explicit rule id of `docs/art/F004-art-bible-v1.md` sections 2, 3, 5, 6, 7, 8, 10, 14 and 16 appears below. The first column quotes the bible's own row label or rule id (L-1 to L-5 and P1 to P3 are its explicit ids; the other rows are labelled by section and the row's first cell). Section 4 and section 9 are outside the T605 list and are not dispositioned here; where a section 4 or 9 rule changes the reading of a row it is named in the reason.

Evidence basis in the reason column: `E-def:` is specified in research, a contract, the plan or the bible (a definition or derived arithmetic, not a measurement); `E-meas:` is measured in a record or read from a repository file; `H:` is a hypothesis (no measurement exists yet).

Dispositions are coded per direction as in the reason text; where an A cell differs from B and C only by carrier or overlay geometry, the reason says so. The three section 16 rows record the version class of a change, not a preserve or replace decision of the art.

### 5.1 Section 2: projection and light

| Rule (bible) | A | B | C | Reason and basis | Tag |
|---|---|---|---|---|---|
| 2 Projection | P | P | P | A and B keep the 2:1 isometric orthographic camera (`rig-v3` derived from `rig-v2`, same camera; E-def: R05). C keeps the 2:1 camera with no mesh rotation in the prototype (R06); the sprite-versus-mesh sorting risk is carried by the sorting-layers row (H: R06 ARCH-3 spike) | |
| 2 Rendering | X | R | R | A re-parameterises the existing pixel pass (E-def: R04). B moves to `rig-v3` with AO, contact shadows and more light; Standard view transform kept (E-def: R05, PR-AD-9). C renders machines in real time, no Cycles frame for them (E-def: R06) | [TA] |
| 2 Light direction | P | X | X | A keeps ramp order top-left, lightest on top. B adds warm key, cool fill and rim; key direction not stated in R05 (H: stays upper left). C uses a real directional key "in the dusk direction" (E-def: R06) | |
| 2 Machine slot lattice | X | X | X | Pitch densifies for FR-005 and the 70 x 54 lattice becomes instance data (E-def: R09, ARCH-4); spec problem 3 | |
| 2.1 L1 limit (accent sprite model) | X | R | R | A keeps accents but adds a Light2D accent (E-def: R04). B replaces the accent sprite by an emissive mask sprite (E-def: R05). C replaces it by lit materials and lamp lights (E-def: R06) | |
| 2.1 Accent sprites on screen | P | X | D | A keeps at most 12 (E-def: R04 PR-AD-3 cap 12). B: one emissive mask per machine, state-driven, count stays at 12 or fewer (H). C has no accent sprite | |
| 2.1 Blend | X | R | R | Alpha 0 or 255 ends for B (bilinear, soft shadow sprite; E-def: R05) and C. A adds an additive Light2D accent (E-def: R04) | [TA] |
| 2.1 Light2D objects | R | P | P | A adopts L2 (at most 12 Point Light2D; E-def: R04). B uses none (emissive by mask, no bloom; E-def: R05). C uses real-time lights in the Universal Renderer, where Light2D does not apply (E-def: R06) | [TA] |
| 2.1 Frames | X | R | R | 6 frames at 8 fps is a limit of the baseline (spec problem 6). B uses 12 to 16 frames (E-def: R05); C animates meshes continuously on the shared clock (H); A frame count not fixed in R04 (H) | |
| 2.1 Flash metric | P | X | X | Photosensitivity rule stays (constitution, FR-020). B and C must measure the composite including emissive or lights, a new measurement (H) | [UX] |
| 2.1 L-1 | X | R | R | Lit tones leave the palette-id form: A has the extended palette; B uses an emissive mask; C uses lamp lights | |
| 2.1 L-2 | P | X | X | Frame 0 lights-on stays for A. B and C must define the reduced-motion still; with state-driven emissive a stopped machine's lights go off (E-def: R10); lights-off is a secondary carrier only, the glyph is the normative carrier (UX-2, FR-027b) | [UX] |
| 2.1 L-3 | R | R | R | "Lit lamp on a stalled machine is accepted" conflicts with FR-027 (state built into the machine); R10 (look-independent) turns lights off when stopped and dims them when paused (E-def: R10); lights-off is a secondary carrier only, the glyph is the normative carrier (UX-2, FR-027b) | [UX] |
| 2.1 L-4 | P | X | D | Accent subset of body mask keeps for A; B applies it to the emissive mask; C has no accent | |
| 2.1 L-5 | P | P | X | Floor never lit: A and B keep it (E-def: R04, R05). C: floor sprites sit in the Universal Renderer; their lighting is an open spike item (H: R06 ARCH-3) | |
| 2.1 L2 limit per screen (all 12 slots in view) | P | P | R | The reserved envelope becomes active for A (E-def: R04) and stays unused for B. C lights are real-time (E-def: R06) | |
| 2.1 Point Light2D | P | P | R | At most 12 for A; none for B; C: at most 4 warm point lights (E-def: R06 PR-AD-1) | |
| 2.1 Blend style | P | P | R | A keeps the single Additive style; B none; C leaves the 2D light blend styles | |
| 2.1 Shadows, normal maps, volumetrics | P | X | X | A keeps them off. B adds a baked soft-alpha shadow sprite (E-def: R05), which the bible forbids today (6.2, 6.3 and section 7: no baked cast shadow) and so relaxes. C allows a contact-shadow blob and at most 1 cascade or blob shadows only (E-def: R06 PERF-6) | |
| 2.1 Outer radius | P | P | X | At most one cell for A. C lamp radius not specified (H) | |
| 2.1 Intensity | P | P | X | Constant, no flicker (flash rule). C: intensity of real lights not specified (H) | [UX] |
| 2.1 Target sorting layers | P | P | R | Machine layer only for A; B has no light target. C needs a new order model (E-def: R06 ARCH-3) | |
| 2.1 Colour | X | R | R | `lit_0` and `lit_1` only is a palette rule (see 5.3) | |
| 2.1 Light render textures | P | P | R | A keeps one Additive texture at scale 0.5 (E-meas: asset line 35 of `IdleFactory2DRenderer.asset`); C leaves the 2D renderer (E-def: R06 ARCH-2) | [TA] |
| 2.1 Darkest lighting | P | X | R | Full-light contrast values (`darkest_light` 1.0) hold for A. B bakes dusk light, so contrast must be re-run on the baked result (H). C darkens by real lighting: any contrast claim needs re-run at the actual light | [UX] |
| 2.2 Frozen budget (number) | P | P | P | Section header: budgets are carried into R17 (E-def: R17) | |
| 2.2 1 to 3: average FPS at least 60, p95 at most 19 ms, 0 intervals of 50 ms or more | P | P | P | Phone baseline is inside: p95 16 ms bucket, 0 intervals >= 50 ms (E-meas: `baseline-device.md` 3.1). Emulator is exploratory | [TA] |
| 2.2 4: Windows host frame ms | P | P | P | Unchanged (F006 B4b row 4: 0.016 to 0.040 ms on W003) | |
| 2.2 5: 0 steady-state GC allocations | P | P | P | Defined paths allocate 0; the whole real-scene frame is about 15 to 21 allocations per steady frame (F006 B4b.3, C-68 open); not measured on the device (T604 section 5) | [TA] |
| 2.2 6 and 7: world-art texture 8 MB, atlas pages 512 x 512 | X | R | X | Page cap stays 1 MiB for every look (E-meas: `page-cap-astc.md`: probe not hang-sensitive, cap not relaxed). The 8 MB budget: A at a uniform 4 x RGBA32 point is about 14 MiB (derived: about 3.49 MiB x 4), over the budget; it fits only if just machines scale (the machines atlas is 1.25 MiB, 5 MiB at 4 x, about 7.2 MiB overall, derived) or the format is indexed or compressed; budget decision at M2. B cannot fit 8 MB and sets budget v2 (E-def: R05, derived about 10.4 MiB for stage 0 of four machines, of which the full-resolution R8 shadow and the emissive mask are about 3.6 MB each, rising to 25 to 30 MB at M5). C is relaxed by mesh textures (H) | [TA] |
| 2.2 8: SetPass per world-camera render on W004-V at most 0.86 (B2 0.78 + 10 %) | X | X | R | The bible figure was restated in F006 as F006 delta at most +12 over 34 (E-meas: `performance-b4.md` row 8, measured 42.1 to 48.7). A adds an L2 pass; C adds a renderer | [TA] |
| 2.2 9: guest CPU regression at most max(10 %, 2 points) | P | P | P | Not measured in F006 (gap, `performance-b4.md` row 9) | |
| 2.2 10: APK file size at most 150 MB (owner decision 2026-11-04) | P | P | P | Baseline 46.8 MB (decimal, 46,768,774 B dev APK) (E-meas: `baseline-device.md` section 5, F006 B4b row 10) | |
| 2.2 11: shader variants not above 490 | X | X | X | Baseline 356. A: L2 needs the managed `m_Strip2DUnusedVariants` set to 0 and a written explanation (E-def: bible 2.1). B: same material family expected, not measured (H). C: second URP asset; release asserts 490 unchanged (E-def: R06) | [TA] |
| 2.2 worst-case renderer count (cap 61) | X | X | R | Shadow, emissive and indicator parts add renderers per machine (E-def: R05, R10). C draws meshes in another path (H: not measured; the C1 spike of R06 / ARCH-3 decides) | [TA] |
| 2.2a Item | P | P | P | Section header | |
| 2.2a Tilemap renderers | P | X | X | At most 3 for A. B and C add per-profile environment art (E-def: R15; count not set, H) | [TA] |
| 2.2a Visible tiles at fit-all | X | X | X | Formula depends on columns, rows and margin; pitch and margin change (E-def: R09) | |
| 2.2a World sprite renderers | X | X | X | Densified props and the authored boundary (E-def: R15) | |
| 2.2a Renderers in the world camera | X | X | X | Follows the two rows above; baseline census 63 to 82 (F006 B4b) | [TA] |
| 2.2a SetPass | X | X | X | World atlas and environment change; baseline +7 to +9.4 world atlas delta (F006 B4b) | [TA] |
| 2.2a Texture | X | R | X | Planned 1.25 MiB; A at 4 x texels is about 14 MiB uniform or about 7.2 MiB with only machines scaled (derived, see the 6 and 7 row), a budget decision at M2; B budget v2 (E-def: R05) | [TA] |

### 5.2 Section 3: density, canvas, footprint, pivot

In the overlay, badge and marker rows the A cell differs from B and C by geometry only: A may keep the overlay layer anchored to the footprint, while B and C place the indicator at the machine's `indicatorAnchor` on an HD or mesh body. The indicator concept itself (R10) is look-independent.

| Rule (bible) | A | B | C | Reason and basis | Tag |
|---|---|---|---|---|---|
| 3.1 Density (D = 24, one cell = one world unit) | R | R | R | A uses D48 (E-def: R04). B uses 128 px per world unit, one world unit = 24 F006 art px (E-def: R05, ARCH-8). C has no texel density for meshes; its floor sprites follow B. Spec problem 2 | |
| 3.2 Asset class | P | P | P | Header | |
| 3.2 Slot plates, machine bodies and accents, selection frame, overlay layers (80 x 64) | R | R | R | A: 160 x 128 (E-def: R04). B: about 427 x 341 px (E-def: R05, derived). C: meshes, canvas not applicable | |
| 3.2 Resource sprites (Ore, Bar, Plate, Gear) | P | P | P | UI list sprites at 32 x 24 pt, outside the world art problem (FR scope: UI unchanged, E-def: R06) | [UX] |
| 3.2 Floor tile | R | R | R | Period follows the new lattice pitch (E-def: R09) | |
| 3.2 Item icons (UI) | P | P | P | UI Toolkit unchanged (E-def: spec "What exists") | [UX] |
| 3.2 Tier chips (UI) | P | P | P | Same | [UX] |
| 3.2 UI glyph icons | P | P | P | Same | [UX] |
| 3.2 Overlay (cue geometry table) | X | R | R | Indicator is built in at the machine's `indicatorAnchor` (E-def: R10); A may keep the overlay anchor (H) | [UX] |
| 3.2 Badge, 23 x 23 | X | R | R | The 24 pt floor at `n_min` stays for the glyph; carrier becomes the plated glyph on the machine (E-def: R10, UX-1) | [UX] |
| 3.2 Marker 1, 11 x 11 | X | R | R | Upgrade marker becomes an outlined glyph in the indicator family (E-def: R10 upgrade marker, F006-AD-1); 11 px is below 24 pt (DEV-3, bible 4.3) | [UX] |
| 3.2 Marker 2, 11 x 11 | X | R | R | Same | [UX] |
| 3.2a Name | P | P | P | Header | |
| 3.2a Footprint box | X | X | X | Rendered at the new density and pitch; still not a drawn shape | |
| 3.2a Plate diamond | X | X | X | 70 x 35 changes with pitch and density (E-def: R09) | |
| 3.2a Hit-test shape (T456) | X | X | X | Hit-size formula becomes profile-aware, single writer kept (E-def: R15 ARCH-10); touch target of 44 pt stays; overhang selection resolves by depth (front row wins) via the profile flag `LayoutPitch.DepthSelectsOverlap` (`FactoryWorldLayout.cs` line 509), with registered hit shapes disjoint and at least 44 pt, `contracts/look-profile.md` rules 6-7, UX-4 | [UX] |
| 3.2a OD-3 (plates flat, no wall) | X | R | R | Flat plates are part of spec problem 3; B and C may model depth (registered hit shapes stay disjoint and at least 44 pt; in an overlap the front-most body envelope selects, look-profile rule 7) | |
| 3.3 P1 (even canvas, footprint) | P | X | D | Whole-pixel pivots remain meaningful for A. B at 128 px per unit and bilinear: no art-pixel grid (H). C: no sprite for machines | |
| 3.3 P2 (overlay pivot floor(w/2)) | P | X | D | Same reason | |
| 3.3 Integer scaling and camera (n_min rule, single camera writer; cited by P3 and section 10) | P | P | P | M2 keeps the integer camera model for all looks; n maps to an equivalent world scale through the look's PPU for B and C (E-def: R15). M4 decides the production policy | [TA] |
| 3.3 P3 (placement on whole art pixels) | P | X | X | B and C may use continuous zoom with bounds (E-def: R15 M4 decides); M2 keeps the integer camera for all looks | [TA] |
| 3.4 Rule | P | P | P | Header | |
| 3.4 Machine body overhang above the footprint top (0 px) | X | R | R | Taller bodies are the purpose of FR-022; the indicator keep-out has to be re-derived per look (E-def: R10 keep-out per look, PR-AD-7) | [UX] |
| 3.4 Plate and selection-frame overhang | X | X | X | At most 12 px; changes with pitch (H) | |
| 3.4 Overlay keep-out | X | R | R | The rows 0..33 keep-out assumes overhang 0 (E-def: R10 "Keep-out per look") | [UX] |
| 3.4 Badge height above the footprint top | X | R | R | Indicator sits on the machine, off its top silhouette (E-def: R10) | [UX] |
| 3.5 Lattice constraints (T456 result: 70 x 54 pitch) | R | R | R | Pitch is replaced for FR-005; spec problem 3 and the dead area (PROB-01) | |

### 5.3 Section 5: palette v1

| Rule (bible) | A | B | C | Reason and basis | Tag |
|---|---|---|---|---|---|
| 5 Group (budget) | P | P | P | Header | |
| 5 ink (2) | X | R | R | A uses selective outlines (E-def: R04). B and C: no pixel outline policy is stated in R05 or R06 (H: edges by AO and lighting) | |
| 5 machine (14) | R | R | R | A: ramps of 5 to 6 tones (E-def: R04). B: stylized PBR (E-def: R05). C: ramp or toon shader (E-def: R06). Spec problem 4 (flat materials) | |
| 5 floor (6) | R | R | R | Same | |
| 5 resources (8) | P | P | P | Pictograms on UI surfaces stay (UI unchanged) | [UX] |
| 5 ui (5) | P | P | P | UI chrome unchanged | [UX] |
| 5 state_cues (6, reserved) | P | P | P | Warm, cool and neutral semantics of the cue fills were blind-tested (E-meas: bible 8.2: 9/9 in grayscale and three CVD filters); new carriers must reuse them until re-tested | [UX] |
| 5 cvd_safe (7) | P | P | P | Marker fills; blind naming is blocking (E-def: bible 8.6) | [UX] |
| 5 Cap 48 and palette versioning | R | D | D | A: up to 96 colours (E-def: R04). B and C: no palette quantisation (H); needs the Art Bible v2 (E-def: R22) | |
| 5 Licence (authored) | P | P | P | Provenance rule, tool pins (see 5.8) | |
| 5 Family allowances | R | D | D | Per-family palette checks apply only to A (H) | |
| 5 World background (camera clears to `ui_bg`; amended for F006) | R | R | R | The black void goes for authored boundary art (E-def: R15). Note: the scene does not clear to `ui_bg` today (PROB-08) | |

### 5.4 Section 6: rendering rules

| Rule (bible) | A | B | C | Reason and basis | Tag |
|---|---|---|---|---|---|
| 6.1 Outline (1 art px `ink_0`) | X | R | R | A: selective outlines (E-def: R04). B and C: H, see 5 ink | |
| 6.1 Outline exemptions (floor tile, UI glyphs) | P | D | D | Exemptions only matter where the outline rule stays | |
| 6.2 Shading ramps (hard-edged, no dithering) | R | R | R | Spec problem 4: one tone per face is a cause of flat materials (E-def: spec; R04 5 to 6 tones, R05 PBR, R06 3 bands plus rim) | |
| 6.3 Dithering and anti-aliasing (none) | X | R | R | A: ordered dithering on large flat surfaces only (E-def: R04). B and C: bilinear and mips (E-def: R05) | [TA] |
| 6.4 Rule | P | P | P | Header | |
| 6.4 Running machine (6 frames at 8 fps) | X | R | R | Spec problem 6 (little sense of process). B 12 to 16 frames plus overlay parts (E-def: R05) | |
| 6.4 Other machine states | R | R | R | Stopped: lights off by mask; paused: dimmed (E-def: R10); lights-off is a secondary carrier only, the glyph is the normative carrier (UX-2, FR-027b); a static and reduced-motion naming check is required (UX-2) | [UX] |
| 6.4 Frame 0 | P | X | X | Lights-on still for A; B and C define the still (H) | |
| 6.4 Flash rule (at most 3 per second) | P | P | P | Safety rule; applies to composite incl. emissive and lights | [UX] |
| 6.4 Measured at D24 | P | P | P | Evidence row: Assembler at 3 per second, requirement 2 or fewer for composites | |
| 6.4 Loop resume (shared clock) | P | P | P | Shared `PresentationAnimationClock` stays (E-def: R12, spec "reused") | |
| 6.4 Animated art | X | X | X | Spec problem 6: parts move in a way that explains the job (E-def: R05 overlay parts; R06 mesh animation) | |
| 6.4 Reduced motion (frame 0) | P | P | P | FR-020; no look may lose the reduced-motion form | [UX] |
| 6.4 amendment (FX on the shared clock) | P | P | P | `EffectPool` reused | |
| 6.5 Limit | P | P | P | Header | |
| 6.5 Outline | X | R | R | As 6.1 | |
| 6.5 Smallest feature | X | D | D | 1 art px at D24 is 0.5 px at D48 (derived); not meaningful for HD | |
| 6.5 Colours per sprite | R | D | D | Follows the palette cap row | |
| 6.5 Palette cap | R | D | D | Follows the palette cap row | |
| 6.5 Silhouette IoU, machine bodies, any pair | P | P | P | Distinguishability of the four machines is a readability rule (E-def: bible 6.5 measured 0.651 and 0.672 at D24; new bodies re-measured, H) | [UX] |
| 6.5 Cue icon | X | X | X | At least 12 x 12 art px becomes an absolute pt floor (E-def: R10 UX-1, plan review PR-AD-7) | [UX] |
| 6.5 Sprite layers per slot | X | X | R | At most 5 plus 1 selection; shadow, emissive and indicator parts added (E-def: R05, R10); the C count is a hypothesis pending the R06 / ARCH-3 C1 spike | [TA] |
| 6.5 Text in art | P | X | X | Authored bitmap digits; HD looks need a new digit form (H) | [UX] |
| 6.5 Atlas (RGBA32, point, no mips, pages at most 512 x 512) | X | R | R | Page cap stays 1 MiB for all (E-meas: `page-cap-astc.md`). A keeps RGBA32 point and packs 9 frames per page (E-def: R04). B and C use ASTC, bilinear and mips (E-def: R13); ASTC 1448 with mips about 1.19 MiB (derived, `page-cap-astc.md`) | [TA] |
| 6.5 F006 caps: Limit | P | P | P | Header | |
| 6.5 FX renderers | P | P | P | Pool of 8 reused (E-def: spec "reused") | |
| 6.5 FX per location | P | P | P | 250 ms coalescing | |
| 6.5 Per-family pace cap | P | P | P | Assembler at 8 fps or below | [UX] |
| 6.5 Prop height | X | R | R | At most 24 art px at D24; props gain size with density (E-def: R09 densification, H) | |
| 6.5 Atlas (F006 world and FX atlases, one page each) | X | R | R | New page plans per direction (E-def: R04 nine frames per page; R05 budget v2) | [TA] |
| 6.5 Colours per sprite (at most 12 incl. `ink_0`) | R | D | D | Follows the palette cap row | |

### 5.5 Section 7: machine silhouettes

| Rule (bible) | A | B | C | Reason and basis | Tag |
|---|---|---|---|---|---|
| 7 Machine | P | P | P | Header | |
| 7 Miner (wedge body, conveyor stripes) | P | P | P | Dominant feature carries over as a concept; richer geometry is the aim (spec problem 2) | |
| 7 Assembler (gear-like, teal, teeth) | P | P | P | Same | |
| 7 Smelter (wide furnace block, chimney) | P | P | P | Same | |
| 7 Press (H-beam press) | P | P | P | Same | |
| 7 Uniqueness (IoU on bodies, no cast shadow baked) | P | X | X | B bakes a separate shadow sprite and C has a shadow blob; both are excluded from the IoU input like badges (H) | [UX] |

### 5.6 Section 8: state-cue model

R10 (indicator at the machine, glyph normative) is look-independent, so where R10 is the only reason the three directions are coded identically.

| Rule (bible) | A | B | C | Reason and basis | Tag |
|---|---|---|---|---|---|
| 8.1 `BadgeFor` key | P | P | P | Header; the precedence of `SlotGridModel.BadgeFor` stays, no second precedence (E-def: R10) | [UX] |
| 8.1 `F003-BADGE-RUNNING` | P | P | P | Read by absence of an indicator stays (hypothesis: R10 keeps running = animated, lights on) | [UX] |
| 8.1 `F003-BADGE-WAITING` | R | R | R | Same state, new carrier (plated glyph at the indicator anchor; E-def: R10); hourglass shape carried over | [UX] |
| 8.1 `F003-BADGE-MISSING-INPUT` | R | R | R | Same | [UX] |
| 8.1 `F003-BADGE-STORAGE-FULL` | R | R | R | Per-machine state shown by the indicator; the depot carries store-full (E-def: R10 store-full marker, F006-AD-7) | [UX] |
| 8.1 `F003-BADGE-PAUSED` | R | R | R | Lights dimmed plus indicator (E-def: R10) | [UX] |
| 8.1 `F003-BADGE-INACTIVE` | R | R | R | Same carrier change | [UX] |
| 8.1 Running badge (owner decision R8, `intentionallyEmpty`) | P | P | P | No renderer for running stays | |
| 8.2 Check | P | P | P | Header | |
| 8.2 Grayscale luma of the fills | P | P | P | Shape is the primary carrier, colour supplemental (FR-010, FR-028) | [UX] |
| 8.2 Smallest pairwise CIELAB distance between the five fills | P | P | P | Fills kept (see `state_cues`) | [UX] |
| 8.2 Blind naming of the S3 winner | P | P | P | Re-run on M2 dense captures for each look (E-def: R10 Evaluation) | [UX] |
| 8.3 Salience rule (carried by the badge, not the body) | R | R | R | Direct cause of spec problem 5: indicators outweigh machinery (F006-AD-1). Salience moves toward the machine with a plated indicator at about 60 % of the badge area (H: R10, to measure in M2) | [UX] |
| 8.4 Item | P | P | P | Header | |
| 8.4 Badge | R | R | R | 24 pt glyph floor stays (E-def: R10 UX-1); carrier changes | [UX] |
| 8.4 Marker | R | R | R | Outlined and in the indicator family (E-def: R10 upgrade marker, F006-AD-1) | [UX] |
| 8.4 Label threshold (research R06): 12 pt cap height | P | P | P | Readability rule | [UX] |
| 8.4 Locked-plate digit (cap 15 art px) | X | X | X | Authored 3 x 5 bitmap font at D24 scale 3; density change (H); the frame and digit stay fully visible under overhang (UX-4, look-profile rule 7) | [UX] |
| 8.5 Slot condition | P | P | P | Header; a bare plate is never a state | [UX] |
| 8.5 Empty (buildable) | P | P | P | Condition must remain legible (E-def: bible 8.5, S3 sets named it 9/9) | [UX] |
| 8.5 Locked (level n) | P | P | P | Padlock and digit overlay stay | [UX] |
| 8.5 Occupied | P | P | P | No bare occupied plate | [UX] |
| 8.5 Selected | P | P | P | Selection frame stays; frame band check re-run (H); the frame stays fully visible under overhang (UX-4, look-profile rule 7) | [UX] |
| 8.6 Markers (boosted, Overdrive) | R | R | R | Markers join the indicator family; blind naming blocking (E-def: bible 8.6) | [UX] |

### 5.7 Section 10: crisp rendering and shimmer

| Rule (bible) | A | B | C | Reason and basis | Tag |
|---|---|---|---|---|---|
| 10 Check | P | P | P | Header | |
| 10 Horizontal runs | P | D | D | Run-length test is for whole-pixel art. B and C use bilinear (E-def: R05); replace by a sharpness metric (H) | [TA] |
| 10 Vertical edges on the grid | P | D | D | Same | [TA] |
| 10 Shimmer under pan | P | X | X | Still required, defined differently for HD and meshes (H); F006 left it unmeasured on the device (F006-AD-7) | [TA] |
| 10 Fallback frames | P | P | P | FR-024 fails closed; no fallback frames | |

### 5.8 Sections 14 and 16: tool pins and versioning

| Rule (bible) | A | B | C | Reason and basis | Tag |
|---|---|---|---|---|---|
| 14 Tool | P | P | P | Header | |
| 14 Blender (5.2.1 LTS) | P | P | P | Pin carried by the plan (E-def: plan "Primary Dependencies") | [TA] |
| 14 Rig (`rig-v2.blend`) | X | R | X | B derives `rig-v3` (E-def: R05); `rig-v3.blend` is already in the repo from T613 (`41fa0fda`, `0633eb26`). A re-parameterises (E-def: R04). C reuses B's models (E-def: R06) | [TA] |
| 14 Python | P | P | P | `tools/art-pipeline/pyproject.toml` | |
| 14 Pillow | P | P | P | Same | |
| 14 pytest | P | P | P | Same | |
| 14 `uv` | P | P | P | Same | |
| 14 ComfyUI core | P | P | P | ComfyUI for concepts and material textures only (E-def: plan) | [TA] |
| 14 Comfy Desktop, comfy-mcp, comfy-cli | P | P | P | Same | |
| 14 Z-Image-Turbo | P | P | P | Same | |
| 14 LoRA (pixel art style) | P | R | R | The pixel-art LoRA applies to A only; B and C need other generation inputs under R14 provenance (H) | [TA] |
| 14 Palette (`F004-palette` 1.0.0) | R | D | D | See the palette cap row | |
| 14 No silent substitution | P | P | P | Any new tool or version needs a brief revision and independent Art Director approval | |
| 16 Change | P | P | P | Header | |
| 16 Projection, density, palette removal, hue change, any growth beyond the 48 cap | R | R | R | Each direction changes density or palette: a major version, Art Bible v2 and a migration decision (E-def: R22) | |
| 16 Additive colours inside the cap, new families or states, adopting L2, a new marker | X | P | P | A adopts L2 (a minor change, so X: a version-class record); B and C add families, which are minor on their own | |
| 16 Wording, corrected arithmetic, added checks | P | P | P | Patch rules stay | |
| 16 Frozen at v1.0 (projection B, D = 24, 48 colours, S3 = b, lighting B level L1) | R | R | R | Every freeze item is changed by at least one direction; unfreezing needs the owner decision at M3 (E-def: R22) | |

### 5.9 Cross-cutting UX floors

These floors are not relaxed by any direction. Re-checked by the UI/UX Reviewer (see Co-signatures).

| Floor | A | B | C | Reason and basis | Tag |
|---|---|---|---|---|---|
| 44 pt touch target and disjoint hit shapes | P | P | P | FR-036; look-profile rules 6 and 7 (E-def) | [UX] |
| 24 pt glyph floor at `n_min` on every class | P | P | P | R10 UX-1 (E-def); the derived 22.95 pt badge at 320 dpi, n = 2 is the standing DEV-2 deviation; 640 x 360 at n = 1 (22.95 pt) has no named deviation (see section 1.1a) | [UX] |
| 3:1 glyph-to-plate contrast | P | P | P | R10 UX-3 (E-def) | [UX] |
| 12 pt cap-height label floor | P | P | P | bible 8.4 label threshold | [UX] |
| 100 to 200 % text without loss of world framing | P | P | P | FR-036; see PROB-10 for the 640 x 360 case | [UX] |
| Reduced motion: every state nameable in a static frame; no colour-only state, shape or glyph first | P | P | P | FR-028, R10 UX-2 (E-def) | [UX] |
| Keyboard and pointer input | P | P | P | FR-036 (E-def) | [UX] |

## 6. Problem register

Ranking keys, in order: the gap to FR-005, SC-004 and SC-006 first (denser pitch, larger machines, dead area); then readability; then strength of evidence. The ranking is the Art Director's opinion; every entry's evidence is a capture, a measurement or a record. Process and evidence risks (a document mismatch and the plan-review findings) are in a separate sub-table, still part of the register.

Two ID families are used. `F006-AD-n` is the F006 final-acceptance carry named in `spec.md` problems 1 and 5 ([`final-acceptance.md`](../../006-world-first-factory-experience/reviews/final-acceptance.md) lines 339-347). `PR-AD-n` is the F007 plan review finding of the same number ([`plan-reviews.md`](plan-reviews.md) lines 52-58), which concerns the comparison method, not the F006 look. Both families are requested by R03; they have different meanings and are kept apart. Every AD-n in this file is prefixed `F006-AD-n` or `PR-AD-n`, and the problem ranks `PROB-nn` are unrelated to `PR-AD-n`.

| Rank | ID | Problem | Evidence | Tag |
|---|---|---|---|---|
| 1 | PROB-01 (spec problem 1, `F006-AD-4`) | Large unused screen areas and a hard deck edge against the void. Portrait emulator: dead-area share 0.4236 (`deadAreaShare` in the JSON; `framingRect` 1080 x 1960 at y 129); the deck spans about 47 % of the screen height, with near-black bands of about 22 % above and about 20 % below (spec: 22 % / 18 %; read from the capture, not metered). The deck is also horizontally asymmetric: it runs to x = 0 on the left and ends at about x = 858 of the 900-px preview (a key-green strip of roughly 43 to 50 px on the right, by eye), and the depot overhangs that edge. Other classes 0.044 to 0.153. Owner decision in F006: art task after P4 | [`F006-same-emuP-t100-dense.png`](comparison/F006/F006-same-emuP-t100-dense.png) (void shown in key green), [`F006-same-emuP-t100-dense.json`](comparison/F006/F006-same-emuP-t100-dense.json), [`f01-grid12-p100.png`](../../006-world-first-factory-experience/reviews/uiux-f006-final/f01-grid12-p100.png), [`j-tablet-G12.png`](../../006-world-first-factory-experience/reviews/uiux-f006-final/j-tablet-G12.png), [`final-acceptance.md`](../../006-world-first-factory-experience/reviews/final-acceptance.md) row F006-AD-4, [`baseline-metrics.json`](comparison/F006/baseline-metrics.json) | |
| 2 | PROB-02 (spec problem 2) | Machines read as small icons: median body area 4,111.5 px on `emuP` dense (0.16 % of the screen), 1,852 px on 720x1280, 509.5 px on 640x360. All four machines share one plate, one height band and a three-tone ramp | [`F006-same-emuP-t100-dense-bodymask.png`](comparison/F006/F006-same-emuP-t100-dense-bodymask.png), [`F006-same-phoneP-card-t100-dense-bodymask.png`](comparison/F006/F006-same-phoneP-card-t100-dense-bodymask.png), [`F006-same-phoneL640-t100-dense-bodymask.png`](comparison/F006/F006-same-phoneL640-t100-dense-bodymask.png), per-cell JSON `medianMachineAreaPx`; bible 3.2 | [UX] |
| 3 | PROB-10 (new, from the T603 captures) | At 640 x 360 with 200 % text the HUD shrinks the world framing rect to 376 x 263 px, about 59 % of the width (`framingRect` of the `phoneL640` t200 cells); dead-area share 0.0436 and median body area 509.5 px. This is the binding M6 class (FR-011a): any larger-machine direction must keep all 12 locations at n >= n_min, or reach the rest by panning as AR-4 allows for the depot (bible line ~223); M2/M6 state which. The 22.95 pt derived badge at n = 1 on this class has no named DEV in bible 4.3 (open gap, section 1.1a). The low dead-area share here reflects UI occupancy, not good world art | [`F006-same-phoneL640-t200-dense.json`](comparison/F006/F006-same-phoneL640-t200-dense.json), [`F006-same-phoneL640-t200-dense.png`](comparison/F006/F006-same-phoneL640-t200-dense.png), [`F006-same-phoneL640-t100-dense.json`](comparison/F006/F006-same-phoneL640-t100-dense.json) | [UX] |
| 4 | PROB-03 (spec problem 5, `F006-AD-1`) | Indicators outweigh machinery. Every indicator carrier competes with the bodies: in the dense capture red, amber and white badges are dominant at 5 of 12 locations; the white upgrade chevrons above all 12 locations of the f01-grid12 worst case are the highest-contrast shapes there. The reused `F003-UI-ICON-UPGRADE` glyph has no `ink_0` outline and no Art Bible entry; its contrast against `plate_2`, `steel_2`, `copper_2` and `steel_3` is 2.6, 2.8, 2.6 and 1.55 (the F006 record, `final-acceptance.md` line 341; `plate_1` at 4.1 passes), against 3:1 required, and whether those tones lie under it is unproven | [`f01-grid12-p100.png`](../../006-world-first-factory-experience/reviews/uiux-f006-final/f01-grid12-p100.png), [`F006-same-emuP-t100-dense.png`](comparison/F006/F006-same-emuP-t100-dense.png) (2 chevrons, 1 white pause badge, 2 red and 2 amber badges; chevrons per location are only in `f01-grid12`). The F006 captures are frozen and reduced-motion (JSON notes `markersHidden=true`, `reducedMotion=on`, `timeScale=0`), so they cannot show running or stopped motion or lights-off; this bounds the FR-027 readability evidence, [`final-acceptance.md`](../../006-world-first-factory-experience/reviews/final-acceptance.md) row F006-AD-1 | [UX] |
| 5 | PROB-04 (spec problem 3) | A grid of identical diamond plates in a rectangular lattice with straight dashed trunks to one depot; few props; no height or depth. The deck reads as a table, the wall below the lattice as a separate object | [`F006-same-emuP-t100-dense.png`](comparison/F006/F006-same-emuP-t100-dense.png), [`F006-same-tabL-t100-dense.png`](comparison/F006/F006-same-tabL-t100-dense.png), [`final-acceptance.md`](../../006-world-first-factory-experience/reviews/final-acceptance.md) rows F006-AD-3 and F006-AD-4, bible 3.5 and 21.4 | |
| 6 | PROB-05 (spec problem 4) | Flat materials and flat light: one tone per face, no gradients, no AO, no cast shadows, palette cap 48; steel, copper and concrete barely differ | [`F006-same-emuP-t100-dense.png`](comparison/F006/F006-same-emuP-t100-dense.png) (compare the steel plates and the grey floor), bible 2.1, 6.2, 6.3, 6.5, 5 | |
| 7 | PROB-06 (spec problem 6) | Little sense of process: 6-frame loops at 8 fps inside the body silhouette; no part moves in a way that explains the machine's job | bible 6.4 (loop rule), [`F006-same-emuP-t100-dense.png`](comparison/F006/F006-same-emuP-t100-dense.png) (frame 0 stills; motion not visible in a still, so the claim rests on the rule and on the spec) | |
| 8 | PROB-07 (`F006-AD-7`) | The store-full marker draws the 24 px storage icon at 22 px (0.917x, not an integer): shimmer on pan or zoom was not testable by adb and is unmeasured; the crispness metric excludes the marker band | [`final-acceptance.md`](../../006-world-first-factory-experience/reviews/final-acceptance.md) row F006-AD-7, [`c04-shortage-marker-tap.png`](../../006-world-first-factory-experience/reviews/uiux-f006-final/c04-shortage-marker-tap.png) | [UX] |
| 9 | PROB-09 (T604) | Layered flat sprites cost overdraw: factory floor reads 6 to 9 layers, mean 1.65 per screen pixel, max 15 (Editor proxy only; blended sprites are still shaded in full on the tile-based GPU, so device cost lies between the visible-layer count and the proxy, per T604 3.3.1; not measured on the device). Not a visual defect now, but a constraint that new art with more layers per location must be measured against | [`baseline-device/overdraw/overdraw-falsecolour.png`](baseline-device/overdraw/overdraw-falsecolour.png), [`baseline-device/overdraw/world-plain.png`](baseline-device/overdraw/world-plain.png), [`baseline-device.md`](baseline-device.md) 3.3 | [TA] |

#### Process and evidence risks

| Rank | ID | Problem | Evidence | Tag |
|---|---|---|---|---|
| P1 | PROB-08 (new observation of this audit) | The world camera clears to about `#090C0E` in the scene, not to `ui_bg` `#1b1f2a` as the Art Bible states; the void is therefore darker than the documented backing. No runtime writer of the colour was found by grep, so this is a scene-versus-document mismatch, not a rendering defect | `Assets/IdleFactory/Scenes/CoreGameFoundation.unity` lines 296-297, bible section 5 "World background" and section 11 background seam note, [`f01-grid12-p100.png`](../../006-world-first-factory-experience/reviews/uiux-f006-final/f01-grid12-p100.png) | [TA] |
| P2 | PR-AD-7 (plan review PR-AD-7) | Risk to the indicator design: the F004 overlay keep-out assumes zero machine overhang; taller bodies break it, and the relative-size rule needs an absolute pt floor. Addressed by R10 (UX-1, per-look keep-out, dense-cluster test); open until M2 measures it | [`plan-reviews.md`](plan-reviews.md) line 58, `research.md` R10, [`F006-same-emuP-t100-dense.png`](comparison/F006/F006-same-emuP-t100-dense.png) (badge band over the trunk lane between rows today) | [UX] |
| P3 | PR-AD-1 (plan review PR-AD-1) | Risk to the comparison: direction C is under-defined and weaker than B by construction; amended with a fair C brief (toon ramp, contact-shadow blob, capped lamp lights) and a rule to separate model flaws from rendering flaws. The audit dispositions for C therefore rest on hypotheses (R06) | [`plan-reviews.md`](plan-reviews.md) line 52, `research.md` R06 | |
| P4 | PR-AD-4 (plan review PR-AD-4) | Risk to the rubric: an anchor of "F006-like" would be circular. Amended: anchors are per-dimension reference criteria and F006 is scored, not used as an anchor. The T603 captures are scored, not used as anchors | [`plan-reviews.md`](plan-reviews.md) line 55, `research.md` R18, [`comparison/F006/`](comparison/F006/) | |

### 6.1 Evidence limits of the baseline (not visual problems)

| ID | Limit | Evidence |
|---|---|---|
| L-E1 | Overdraw is an Editor proxy; AGI validation passed 0 of 62 checks; no `gpu.counters` or render-stages data source exists on the Pixel (only `android.gpu.memory` and `gpu_work_period`) | [`baseline-device.md`](baseline-device.md) 3.3.2 and 3.3.3 |
| L-E2 | Sustained 10 min: minutes 2, 3, 5 and 9 degraded (about 8 % of frames missing, likely screen timeout); phone not charging; owner accepted a caveat, no re-run | [`baseline-device.md`](baseline-device.md) 3.6 |
| L-E3 | T614 ASTC probe has no positive control and ran without mipmaps; 1 MiB page cap not relaxed | [`page-cap-astc.md`](page-cap-astc.md) |
| L-E4 | `tabL` and every class above the host display are editor captures, not Windows-player captures | `route` field of the capture JSON, e.g. [`F006-same-tabL-t100-dense.json`](comparison/F006/F006-same-tabL-t100-dense.json) |
| L-E5 | No per-family texture figure inside an atlas page; only atlas totals are in the build report | section 3 |
| L-E6 | `cardOpen` is "no" in most cells; only `phoneP-card` has a machine card open. The baseline therefore has no selection frame, overhang case or locked-digit state | `cardOpen` in the capture JSON, e.g. [`F006-same-emuP-t100-dense.json`](comparison/F006/F006-same-emuP-t100-dense.json) |
| L-E7 | `markersHidden=true` in every cell: no badge, marker or chevron is drawn in the T603 captures | `notes` field of the capture JSON |
| L-E8 | 200 % text is captured only for `phoneP-card` and `phoneL640`; `emuP`, `emuL` and `tabL` are 100 % only | [`comparison/F006/`](comparison/F006/) file names |
| L-E9 | The clear colour in the captures is key green, not the real near-black void; the clock is frozen (`timeScale=0`), so there is no flash or animation evidence | `notes` field (`clear=key(0,255,0)`, `timeScale=0`) |

## 7. Self-check

Run before the commit (the commands are in the commit report). Result recorded at the time of writing:

- A script parsed the 143 table lines of bible sections 2, 3, 5, 6, 7, 8, 10, 14 and 16 (header lines included) and checked that the first 25 characters of each first cell appear in section 5 of this file. Result: 142 of 143 found; the one not found is the header cell `ID` of the L-1 to L-5 table, which is a column title, not a rule. The explicit ids L-1 to L-5 and P1 to P3 all appear.
- A third pass parsed every disposition table of section 5 (5.1 to 5.9): 172 rows, 0 without a valid single-letter P, X, R or D in each of the A, B and C cells.
- A second pass checked that every relative link in this file resolves to an existing path: 0 broken.
- Every problem in section 6 carries at least one relative link to a capture or a record.


## Co-signatures

The author (Art Director) does not approve this document. Each co-signer reviews only the rows tagged for them and returns findings in a separate session.

| Role | Rows to check | Verdict | Session and date |
|---|---|---|---|
| Technical Artist | Section 2 (render inventory), section 3 (asset inventory), the `[TA]` rows of sections 4 and 5 (budgets 6 to 8 and 11, texture and atlas rules, shading and filtering, crispness, tool pins), PROB-08, PROB-09, L-E5 | Signed with corrections C1 to C6, 2026-11-29 | Technical Artist session, 2026-11-29 |
| UI/UX Reviewer | The `[UX]` rows of section 5 (state readability, section 8 cue model, markers, flash and reduced motion, hit shape, resource and UI rows), PROB-02, PROB-03, PROB-07, PR-AD-7, touch and readability dispositions | Signed with corrections U1 to U10 and R1 to R3, including section 1.1a, section 5.9 and PROB-10, 2026-11-29 | UI/UX Reviewer session, 2026-11-29 |

The T606 review findings (`reviews/audit-review.md`, written by the parent) were applied in the commit following `f6d11b41`. The UI/UX co-sign covers the new section 5.9 block and was re-checked (R1 to R3 applied).
