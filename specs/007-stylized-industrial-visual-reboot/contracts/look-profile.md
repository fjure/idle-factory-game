# Contract: Look profile (presentation seam)

**Scope**: FR-001, FR-009, FR-035a; research R07, R09 and R15.

**Status**: planned. The Software Architect reviews it at the High tier before the first M2 implementation task.

## Purpose

A look profile selects which art set, environment, indicator family, layout pitch and camera policy the world presentation uses. The world views draw the same authoritative state under every profile. Only the appearance and the on-screen geometry differ.

## Rules

1. **Presentation only.** A profile MUST NOT change simulation inputs, outputs, timing, save data or content. The parity test is specified in research R19:
   - per-tick hashes of the full authoritative state;
   - scripted inputs, with taps through `WorldTapResolver`;
   - a fixed time source;
   - a mid-run switch case;
   - identical save bytes;
   - a negative control.
2. **Single source of state.** Machine state, cue precedence, attention, development stage, depot fill and effects come from the existing read models (F006 `contracts/presentation-model.md`). A profile changes only how they are drawn.
3. **Fail closed.** Every profile declares its own requirement table (keys, sizes and pivots; ARCH-5), and resolution validates it at start-up, as with the F004 catalog registry. A missing key is a start-up error in development builds and a build-time error for the shipped profile. There are no silent fallbacks between profiles.
4. **Isolation.**
   - Prototype profiles (`isPrototype = true`) and their assets are referenced only by a dev-only scene with a DevTools holder. `PlatformBuildCommands.Run` adds that scene only for `IDLEFACTORY_DEV` builds. There are no `Resources/` paths (ARCH-1). The release check inspects `BuildReport.packedAssets`, with a positive control on the dev build (QA-3).
   - A release build MUST contain no prototype asset. This is verified by the build report in M2.
   - The shipped default is named in the shipped presentation settings and is never a prototype.
5. **Switching.** The bootstrap owns a single `LookProfileResolver`. It hands the resolved catalog (`ActiveCatalog`) to the views and the effect pool through their existing `Configure(catalog)` calls, and the camera reads the profile's scale through `ZoomFor()` on its single writer (T609, architect review 2026-11-27). DevTools only injects an `ILookProfileSource` at `BeforeSceneLoad` (ARCH-6). In a development build, switching a profile triggers the existing world rebuild path (layout change). An unknown persisted id falls back to the shipped default with a log entry, and release builds ignore the key (ARCH-11). The selection, card state and camera follow the F006 rules: selection identity comes from the location id, never from the screen position. A switch while the card is open keeps the card and re-frames the camera.
6. **Layout.**
   - The location ids and unlock order come from content. The shipped count is the constant 12 in `SlotGridLayout` (ARCH-9).
   - A profile may set the pitch and arrangement (`LayoutPitchSettings`). Hit areas MUST NOT overlap and MUST be at least 44 pt.
   - The layout-independence tests (6, 12, 20 and L layouts) run for every profile.
7. **Overhang.** Selection of overlapping art resolves by depth, front row first (owner decision 2026-11-27, option b "depth decides"; implemented in T645). The registered hit shapes stay disjoint and at least 44 pt (rule 6). Art may exceed the location cell. A tap resolves through `WorldTapResolver` on location hit shapes and markers. These are the requirements:
   - A tap inside the front-most machine's body envelope (`FactoryWorldLayout.MachineRectOf`, layout-owned and independent of the art) selects that machine; art outside the envelope is not hit-tested. Where envelopes overlap, the front row (the envelope with the highest `SortKeyOf`) wins. A visible attention-marker icon still beats the machine (the F006 priority order is unchanged).
   - Inside an overlap, the selection no longer equals the registered hit shape of the machine behind. Rule 6 still holds for the registered hit shapes: they stay disjoint and at least 44 pt.
   - The rule is gated per profile by `LayoutPitch.DepthSelectsOverlap` (`LayoutPitchSettings.depthSelectsOverlap`, default off). A pitch without the flag, including F006, resolves taps through the hit shapes exactly as before. A profile whose pitch is tighter than the envelope height (54 art px) MUST set the flag.
   - Preconditions of the closed form, validated fail-closed by `LayoutPitch.Problems` for a flagged pitch only: the pitch width is at least the plate width (70 art px), and the pitch height is at least 35 art px (twice the reach of the envelope below the plate centre, `LayoutPitch.DepthMinPitchHeightPixels`).
   - The resolution is a closed form over at most 3 rows of one column with 0 allocations (`FactoryWorldLayout.TryHitByDepth`). A point outside every envelope falls back to the hit shape.
   - For a pitch height up to the 54 px envelope height, and under the preconditions above, every machine keeps at least one pitch of vertical hit extent, and that extent is at least 44 pt at `n_min`.
   - The selection frame stays fully visible.
   - Hit shapes are separated in pt at `n_min` (UX-4).
   - Indicators anchor to their own machine and do not overlap a neighbour's indicator.

   All of this is checked on the dense layout for every class and at both text scales.
8. **Camera.** `Continuous` is allowed only for a profile that draws meshes, from R1 (T659, R15); every sprite look, F006 included, keeps the integer camera model through its PPU. A continuous profile zooms between the whole-loop fit and a capped maximum (`continuousZoom`: `maxZoom`, `stepFactor`, `fitMarginWorld`), and its default view is always the whole loop (vein, all locations, depot). The camera keeps a single writer (F004): `FactoryCameraController` applies what `CameraScaleModel` decides, and the hit-size formula is profile-aware (ARCH-10).
9. **Renderer.** A profile may name the `Universal` world renderer (C1) only as a prototype in M2. It does so through a **dev-only second URP asset** that DevTools assigns before the first frame. The shipped URP asset keeps exactly one 2D renderer (ARCH-2). The shipped default renderer changes only after the M3/M4 decision, with DevOps and Technical Art review of the variants and the parity tests. **Missing dev pipeline asset (N1, T626).** A profile that names `Universal` but whose dev pipeline asset is missing is refused visibly: `LookProfile.RendererProblem()` returns `lookprofile.renderer.missing`, the caller logs it as an error, the shipped 2D renderer stays active and nothing is drawn for the profile. This is not a fallback between profiles (rule 3): the renderer is platform state, not art, and no other profile's art is shown instead.
10. **Reduced motion and allocations.** Every profile honours reduced motion (frame 0, no decorative motion, static readable cues). On the steady path, every profile has 0 allocations per frame, measured by the tagged player test with the profile as a parameter. The steady state starts after the warm-up and excludes a profile switch (PERF-10, QA-11).

## Required keys per profile (minimum)

| Group | Required keys |
|---|---|
| Machines | Miner, Smelter, Press, Assembler: stage 0 body plus the run loop. M2 also requires stage 1 for one type, and finish tiers 0 and 1 for one type plus a site patch (FR-027c). |
| Machine passes | Shadow, plus an emissive mask (B, C) |
| Depot | Depot, plus the fill states EMPTY, LOW, HIGH, FULL |
| Environment | Floor, foundations, infrastructure set, world boundary |
| Indicators | Indicator glyphs for the five non-running states (every `MachineVisualState` except Running), plus the upgrade-available glyph: six sprites (corrected 2026-11-28, T611 QA) |
| Selection | The selection frame and the build preview (ghost) |
| Effects | The completion effect, plus one process effect per machine type |
| Mesh data (C only: a profile with a `meshSet`) | `meshSet` (the machine prefabs), `worldRendererAsset` (the dev-only Universal pipeline asset when `worldRenderer` is `Universal`; N1), `sortOrders` (the per-profile sort-order table, F2) and `meshDepth` (the S3 depth data). A profile with a mesh set and no valid table or depth data fails `FirstProblem`; a missing pipeline asset is `lookprofile.renderer.missing`. The table's marker, effect, frame and indicator orders are consumed by the real world views (T628). |

## T619 notes (2026-12-02)

- **Look-independent keys by reference.** A profile lists the resource, item and UI icon keys (`F003-RES-*`, `F003-ITEM-*`, `F003-UI-ICON-*`, the settings gear and the hub glyph) by reference to the shipped scene catalog, key by key, with the registry row they have under every look. The resolver still supplies nothing (rule 3 stands: a missing key is an error). World art, badges and markers are never listed this way.
- **D1 (pitch rule).** `LayoutPitch.Problems` reports a pitch whose height is below the 54 px body envelope when `depthSelectsOverlap` is not set, so every dense pitch sets the flag (F007-A: 70 x 46 art px, flagged).
- **Site environment.** A look whose `environmentFamily` is `f007-a-site` owns its floor, boundary and background (`SiteEnvironmentView`); the F006 deck and the trunk drawing stay off and no `world.layout.pitch.f006only` error is logged. No trunks or branches are drawn at the dense pitch (known gap, owner question for M3).

## T623 notes (2026-12-03)

- **Site environment, second family.** `environmentFamily` `f007-b-site` is the B site; `ownsSiteEnvironment` must be true exactly when the family is a site family (`f007-a-site` or `f007-b-site`), otherwise `FirstProblem` fails the profile closed. `SiteArtSet` (A at 48 PPU, B at 128 PPU) is data only; `SiteEnvironmentPlan` and `SiteEnvironmentView` are shared.
- **Layered machines.** A profile may carry `layeredMachines` (`LayeredMachineSet`): one `LayeredMachineLayout` per catalog key the world asks for (machine body keys and the depot keys per stage and fill) and the two blend materials. A bound key is drawn from its layers; every other key, and every other look, draws the plain sprite. A bound key whose layer is missing draws nothing (rule 3), never a plain body. The materials are referenced only by the prototype B profile, so the release closure is unchanged.
- **Pitch.** F007-B: 72 x 48 art px, `depthSelectsOverlap`.

## T628 notes (2026-12-03)

- **Site environment, third family.** `environmentFamily` `f007-c-site` is the C site (`SiteArtSet.C`, 96 PPU, plus the wall corner); `ownsSiteEnvironment` must still equal `IsSiteFamily(family)`. A look that owns its site and names no art set throws in `LookProfileWorldViews.Apply`.
- **One store for the mesh set.** `meshSet` is derived from `meshMachines`; the legacy array is used only when there are no bindings. `DrawsMeshes` is true for either. The profile also carries the explicit sprite material and the two floor materials of the lit floor (`spriteMaterial`, `floorKeyMaterial`, `floorLampMaterial`).
- **Renderer seam.** `LookProfileWorldViews.Apply(profile, catalog)` asks `LookRendererHook.TryApply` before it builds the mesh world. The DevTools assembly registers the applier (`DevRenderPipelineSwitch`); a build without it logs `lookprofile.renderer.unavailable` and draws no meshes (no fallback between profiles, rule 3).
- **Sort-order table consumers.** The marker, effect, frame and indicator orders of the table are now consumed by the real views (they were defined but unused after T626).
- **Pitch.** F007-C: 70 x 54 F006 art px, equal to the F006 pitch.

## Tests that own this contract

| Test | Mode |
|---|---|
| `LookProfileResolutionTests` | Edit Mode |
| `LookProfileDeterminismParityTests` | Play Mode |
| `LookProfileLayoutIndependenceTests` | Edit Mode and Play Mode |
| `OverhangTapTests` | Play Mode |
| `LookProfileAllocationTests` | Play Mode, `[Category("StandalonePlayer")]` |
| `ReleaseBuildExcludesPrototypeAssets` | Build-report check script |
