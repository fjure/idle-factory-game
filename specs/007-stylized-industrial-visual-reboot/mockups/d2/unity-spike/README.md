# F007 D2 Unity spike (SPIKE ONLY)

Question: do the D2 "Industrial Diorama Refinement" machines carry over from the Blender concept into the game's Unity renderer, and what do they cost?
Status: re-exported from the refined D2 builders (branch `claude/f007-r1-1-mockups-cc17d3`, commit 615eebd7); editor renders and editor numbers done; **Pixel 11 Pro measurements pending** (section 4). Everything here is DevTools / spike scope: no game scene, production prefab or `Prototype/C` asset was changed.

Every Unity image in this folder is labelled **Unity-Rendering (Spike)**: rendered by Unity 6000.6.0f1 (editor, batch mode) with the F007C Universal renderer (`F007C_UniversalURP.asset`), the R1 toon materials and the game camera (orthographic, 30° elevation). It is not a Blender render and not a paint-over.

## 1. What was built

| Item | Where | How |
|---|---|---|
| Machine meshes, D2 builders unchanged | `Assets/IdleFactory/DevTools/SpikeD2/Mesh/f007-d2spike-{miner,smelter,press,assembler,depot}.fbx` | `art-source/f007/spike-d2/pipeline_d2_spike.py`: imports `mockups/d2/tools/d2_blender.py` through `d2_loader.py` (three load-time replacements, no edit of the file), builds every variant with `d2_spike_build.py` through the existing `export_mesh.py` route |
| Variants per machine | children `S0_T1`..`S3_T1`, `S3_T0`, `S3_T2`, `S3_T3`, `Plinth_T0`..`T3`; depot `Fill_Empty/Low/High/Full` | pre-built children, toggled by `SetActive` |
| Materials | 1 material per machine, the shared 8x4 swatch atlas (UV0) and ramp rows (UV1) | the R1 materials (`F007CBaseToon`, `F007CSmelterToon`, `F007CAssemblerToon`); D2 colours mapped to the nearest swatch (Lab ΔE, lightness at half weight); off-axis faces of bevelled boxes take the worn swatch as a **bevel highlight** |
| Animation | Miner drill wheel `Spinner_*` (360°/s), Press ram `Carriage_*` (1.2 s), Assembler carriage `Carriage_*` (2.4 s) | moving parts found by building each variant running and stopped; the C Carriage/Spinner pattern, transform-only, in `D2SpikeDriver` |
| Environment | `Environment/d2-spike-plate.png` (1080x2400, 120 px/m) | `art-source/f007/spike-d2/d2_spike_plate.py`: the D2 site rendered by Blender from the same camera **without machines, plinths and depot**, baked AO and shadows in the sprite |
| Contact shadow | `f007-d2spike-*.blob.png` sprite per machine | blob decal under every machine plus the AO baked in the plate |
| Cues | the existing indicator sprites `f007-ind-upgrade`, `missing-input`, `storage-full` | as sprites, not the real cue components (those need the game bootstrap) |
| Scene | `Assets/IdleFactory/DevTools/SpikeD2/F007D2Spike.unity` | built by `Editor/D2SpikeBuilder.Run` (Unity tooling, no hand-edited YAML); Miner, Smelter, Press, Assembler at s0 and s3, depot full |
| Device build | `Builds/apk/F007-d2spike-dev-gles3.apk` (not committed) | `D2SpikeBuilder.BuildAndroid`: IL2CPP ARM64, GLES3, development, `IDLEFACTORY_DEV`, profiler not auto-connected |
| Phone runner | `scripts/f007-d2spike/d2spike-phone-run.ps1` | the T632 / R1 protocol (PERF-7 settings, Perfetto GPU busy, SurfaceFlinger timestats, meminfo, driver result line) |

Export notes for the refined builders: running and stopped builds no longer have the same part list (parts that exist only while running); the export aligns them by material and vertex count and keeps running-only parts static. New palette keys (`soot`, `refractory`, `brick_hot`, `steel_blue`) and emissive keys (`heat`, `ember`) map through the same nearest-swatch rule (emissive to the lens swatch).

Orientation: D2 sets machines at Blender yaw +45° on axis-aligned plinths. In Unity that is yaw 135° for machines and 180° for plinths and depot. The game's current mesh yaw (225°, for the C machines) would show the D2 machines turned by 90°, with the wrong face to the camera. **A D2 production must take the D2 yaw, not the C yaw** (finding).

## 2. Images

| File | Content |
|---|---|
| `side-by-side-scene-portrait.png` | D2 Blender reference (same layout, same camera) beside the Unity scene |
| `side-by-side-miner-smelter.png`, `side-by-side-press-assembler.png`, `side-by-side-tiers-depot.png` | per-variant tiles, D2 Blender tile beside the Unity tile in the same frame |
| `unity-scene-portrait-1080x2400.png` | Unity-Rendering (Spike), portrait at the D2 world frame |
| `unity-scene-landscape-2400x1080.png`, `unity-scene-landscape-640x360.png` | landscape and the small landscape class |
| `tiles/*.png` | all 32 variants, Unity-Rendering (Spike), transparent background |
| `overdraw-portrait-falsecolour.png`, `overdraw-portrait-plate-only-falsecolour.png` | overdraw proxy (T632 method) |
| `clips/*.mp4` | animation clips from the phone (pending, section 4) |

## 3. Numbers (editor; proven = measured in Unity, estimated = derived)

| Measure | Value | Status |
|---|---|---|
| Triangles per variant (refined builders, 615eebd7) | equal to the D2 Blender counts: Miner 788 (s0) to 2,312 (s3), 2,496 (s3 T3); Smelter 480 to 1,744; Press 624 to 2,056; Assembler 322 to 1,498; depot (T1) 1,336 empty to 2,292 full; plinth 148 to 684 | proven (Unity mesh) |
| Scene triangles (8 machines + plinths + depot) | 13,468 (R1 scene: 15.0 k) | proven |
| Renderers / materials | 37 renderers (24 mesh, 13 sprite), 5 materials (3 toon, sprite, blob) | proven |
| Materials per machine | 1 | proven |
| Overdraw at fit (portrait, 1080x2400) | mean 1.75, p95 6, p99 12, max 34; plate alone 1.00. Target S2 ≤ 2.7; F006 fit 1.64 | proven (proxy, editor) |
| Stage / tier switch by `SetActive` | 2,000 switches: mean 2.8 µs, p99 20 µs, max 0.3 ms (editor, upper bound), **0 bytes allocated** | proven (editor); phone pending |
| Shader keywords | material keywords unchanged; global keywords 9 before and after the switches; no new shader | proven |
| Shader variants | `IdleFactory/F007/CToon` gles3: 2 variants in the spike build, the same shader as R1; no new keyword, so the game total stays at 367 | proven (spike build log) / estimated (game total) |
| Draw calls / SetPass | phone driver recorder | pending |
| GPU busy, frame p95/p99, ≥ 33 ms, PSS | phone | pending |

## 4. Pixel 11 Pro (pending)

Runner: `scripts/f007-d2spike/d2spike-phone-run.ps1 -Serial <ip:port> -OutDir test-results/d2spike/pixel` with runs static, plate (machines hidden), static, plate, static-rm (reduced motion), switchtest (one stage switch per frame), rebuildtest (the depot Configure pattern every 30th frame), then `-Clips`. Comparison: R1 baseline GPU busy 2.97 ms (budget 3.5 ms), p99 4.7 ms, SetPass 16, PSS about 432 MB, 1 to 2 hitches of about 50 ms per minute.
Blocked on the phone's wireless debugging port (mDNS shows no service, 5555 refuses connections).

## 5. Hitches (T696 / D-concept §4)

Code reading confirms the suspicion: in the mesh look a depot fill change runs `DepotLinkView.PresentMeshDepot` → `MeshMachineView.Configure` → `Clear()` (Destroy) + `Instantiate(prefab)` + `GetComponentsInChildren`. `CoreGameFoundationBootstrap.PresentDepotAndDeposit` runs every frame and also allocates about 226 B per frame through `Object.GetName` in `PresentDepot`. The spike's `rebuildtest` mode repeats that pattern on the device next to `switchtest` (SetActive only), to put a number on it.
**Recommendation** (outside spike scope, not changed here): pre-build the depot fill states (and the D2 stage and tier children) as children and switch them with `SetActive`; cache the depot name string; call `Configure` only when the machine kind changes.

## 6. What does not carry over

- **Colour.** The shared R1 atlas has no light concrete, no steel-blue and no brass. D2 concrete plinths become brown cast iron, the steel-blue Press becomes dark grey, brass rails become copper, and the Assembler's teal rail becomes brown. Shapes, proportions and silhouettes carry over one to one. Fix: add the D2 palette as swatches to the atlas. That costs no draw call, but it needs an Art Bible version.
- **Light.** There are no point lamps and no bloom. The emissive windows read flatter than in Blender, and the warm pools of the running state are missing.
- **Stopped state.** Only the running pose is exported. The stopped pose is the rest pose of the moving parts.
- **Cues.** The cues are indicator sprites, not the real cue components (those need the game bootstrap).
- **Landscape.** The plate covers 9 m width only. In landscape the frame shows plate edges and empty sides. A landscape layout needs a wider plate or a second plate.
- **Press stroke.** The stroke is short: 0.10–0.12 m from the running pose to the stopped pose. It reads only as a small movement at fit zoom.
- **Swatch mapping.** The swatch mapping is automatic (nearest ΔE), not curated.
- **Refined material features.** The refined D2 toon material adds AO contact shading, object-space grain and a metal highlight band. These exist only in the Blender shader. In Unity they would need vertex AO baked at export (no runtime cost, estimated), a detail swatch or vertex colour variation, and an extra ramp row. None of this is in the spike; the Unity images use the R1 toon shading.
- **Running-only parts.** The refined Miner's spark, ember and cuttings stay as static geometry in the running variant: no flicker, no particles.

## 7. Risks

- Colour fidelity needs atlas work (above). Without it the owner sees a darker, browner D2 than the concept page.
- The plate is pre-rendered per layout. Any site change or unlock state needs a re-render or layered plates (memory and authoring cost; estimated).
- Mesh count: s3 machines reach 2,100–2,300 triangles. A full 9-bay s3 site is about 20 k triangles (estimated), above R1's 15 k.
- The hitch fix touches game code (`DepotLinkView`, `MeshMachineView`), not spike code.

## 8. Provenance

- **Source.** `specs/007-stylized-industrial-visual-reboot/mockups/d2/tools/d2_blender.py`, unchanged. Its sha256 is recorded in every `art-source/f007/spike-d2/export/<machine>/provenance.json` and `*.nodes.json`.
- **Tools.**
  - Blender export: the existing `tools/art-pipeline/blender/export_mesh.py` route with `rig-v3.blend`, factory startup.
  - Unity import and render: `D2SpikeBuilder` (model importer with no materials, no animation and no mesh compression; sprites at 120 ppu for the plate and 48 ppu for the blobs).
  - Side-by-side sheets: `art-source/f007/spike-d2/compose_side_by_side.py` (Pillow).
- **Shared textures.** The R1 swatch atlas and ramp: `f007-c-miner.albedo.png` and `r1-ramps.json`, unchanged.
- **Status and licence.** SPIKE ONLY, not production art. Project-internal and generated procedurally; no third-party content.
