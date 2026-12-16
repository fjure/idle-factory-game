# F007 D2 Unity spike (SPIKE ONLY)

Question: do the D2 "Industrial Diorama Refinement" machines carry over from the Blender concept into the game's Unity renderer, and what do they cost?
Status: re-exported from the refined D2 builders (branch `claude/f007-r1-1-mockups-cc17d3`, commit 615eebd7); material pass done (section 3a: spike atlas with exact D2 swatches, baked contact shading, metal highlight row, D2 sun direction); editor renders and editor numbers done; **Pixel 11 Pro measurements pending** (section 4). Everything here is DevTools / spike scope: no game scene, production prefab or `Prototype/C` asset was changed.

Every Unity image in this folder is labelled **Unity-Rendering (Spike)**: rendered by Unity 6000.6.0f1 (editor, batch mode) with the F007C Universal renderer (`F007C_UniversalURP.asset`), the spike toon materials (section 3a) and the game camera (orthographic, 30° elevation). It is not a Blender render and not a paint-over.

## 1. What was built

| Item | Where | How |
|---|---|---|
| Machine meshes, D2 builders unchanged | `Assets/IdleFactory/DevTools/SpikeD2/Mesh/f007-d2spike-{miner,smelter,press,assembler,depot}.fbx` | `art-source/f007/spike-d2/pipeline_d2_spike.py`: imports `mockups/d2/tools/d2_blender.py` through `d2_loader.py` (three load-time replacements, no edit of the file), builds every variant with `d2_spike_build.py` through the existing `export_mesh.py` route |
| Variants per machine | children `S0_T1`..`S3_T1`, `S3_T0`, `S3_T2`, `S3_T3`, `Plinth_T0`..`T3`; depot `Fill_Empty/Low/High/Full` | pre-built children, toggled by `SetActive` |
| Materials | 1 material per machine: `Materials/D2Spike{Base,Smelter,Assembler}Toon.mat`, copies of the R1 materials with the spike shader, the spike atlas (UV0) and the spike ramp (UV1) | every D2 palette key has an exact swatch in the spike atlas; off-axis faces of bevelled boxes take the worn swatch of the pair as a **bevel highlight**; details in section 3a |
| Animation | Miner drill wheel `Spinner_*` (360°/s), Press ram `Carriage_*` (1.2 s), Assembler carriage `Carriage_*` (2.4 s) | moving parts found by building each variant running and stopped; the C Carriage/Spinner pattern, transform-only, in `D2SpikeDriver` |
| Environment | `Environment/d2-spike-plate.png` (1080x2400, 120 px/m) | `art-source/f007/spike-d2/d2_spike_plate.py`: the D2 site rendered by Blender from the same camera **without machines, plinths and depot**, baked AO and shadows in the sprite |
| Contact shadow | `f007-d2spike-*.blob.png` sprite per machine, vertex AO in every machine mesh | blob decal under every machine, the AO baked in the plate, and **contact shading** baked per face corner (section 3a) |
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
| `before-material/*.png` | the same views before the material pass (shared R1 atlas, nearest swatch, game key direction, no AO) |
| `shader-cost/*.glsl.txt` | compiled GLES3 code of the ForwardLit pass, F007CToon and D2SpikeToon, both keyword states (the GLES3 compile returns vertex and fragment in one program, so the `-fragment` files are empty) |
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
| Shader keywords | material keywords unchanged; global keywords 9 before and after the switches; no new keyword | proven |
| Shader variants | `IdleFactory/DevTools/D2SpikeToon` gles3: 2 variants, the same keyword as CToon (section 3a). As a replacement of CToon the game total stays at 367; next to it, +2 | proven (spike build log) / estimated (game total) |
| Draw calls / SetPass | phone driver recorder | pending |
| GPU busy, frame p95/p99, ≥ 33 ms, PSS | phone | pending |

## 3a. Material pass (owner asked for "Materialdarstellung")

Before: `before-material/`. After: every image in this folder.

| Change | How | Cost |
|---|---|---|
| **Exact D2 swatches** | spike atlas `Materials/d2spike-albedo.png`, 8 x 16 cells of 16 px (128 x 256): cells 0-25 = the R1 swatches, byte-identical; then a base/worn pair for **every D2 palette key** (47 keys), value = D2 lit colour (palette x 0.74) / the mean mid-light multiplier of its ramp row. The R1 `Prototype/C` atlas is not touched. | no draw call, no shader change; atlas 128 KB instead of 32 KB uncompressed (estimated) |
| **Neutral rows for them** | spike ramp `d2spike-ramp-<set>.png`, 4 x 7: the five R1 rows byte-identical, plus `metal` and `stone` taken from the base set in every set, so an exact swatch keeps its colour on every machine (the R1 sets tint steel teal on the Miner and concrete brick on the Smelter). Row by D2's own rule: palette keys starting with a D2 `METAL` family take `metal`, all others `stone`. | data only |
| **Metal highlight band** | the `metal` row is the steel row with a brighter sheen window (1.5 x the light band; 1.75 washed whole flat faces out) | data only |
| **Contact shading** | ambient occlusion per face corner, ray-cast at export in Blender (24 rays, 0.30 m, against the variant itself and a ground quad at its base; no render, no GPU), stored as vertex colour; the spike shader `Shaders/D2SpikeToon.shader` (a marked copy of F007CToon) multiplies the lit colour by lerp(1, ao, 0.85) before the shade floor | see the shader row |
| **Shader cost** | compiled GLES3 program (ForwardLit), CToon → D2SpikeToon: 186 → 194 statements without lamps, 296 → 304 with `_ADDITIONAL_LIGHTS`; 10.0 → 10.3 KB; texture samples 6 → 6; vertex attributes 4 → 5 (COLOR); interpolators +1; uniforms +1 (`_AOStrength`). The fragment diff is exactly 3 ALU statements (subtract, multiply-add, multiply) | proven (Unity GLES3 compiler output, `shader-cost/`); GPU time on the phone pending |
| **Key light direction** | the spike key keeps the game's DuskKeyLight colour and intensity but takes **D2's sun direction** (Blender Euler 52, 0, -62); with the game's direction the D2 machines turned their shaded side to the camera | finding: a D2 production has to choose its key direction together with the machine yaw |

Remaining difference to Blender (taste, not mapping): the Unity frame is the game's dusk grade (warm key, cool shade floor), so blues read greyer and the whole machine reads darker than the neutral Blender sun; the toon ramp has 3 bands where Blender's toon shows a softer gradient; no grain (the refined D2 grain would be a detail swatch or vertex colour variation, not done).

## 4. Pixel 11 Pro (pending)

Runner: `scripts/f007-d2spike/d2spike-phone-run.ps1 -Serial <ip:port> -OutDir test-results/d2spike/pixel` with runs static, plate (machines hidden), static, plate, static-rm (reduced motion), switchtest (one stage switch per frame), rebuildtest (the depot Configure pattern every 30th frame), then `-Clips`. Comparison: R1 baseline GPU busy 2.97 ms (budget 3.5 ms), p99 4.7 ms, SetPass 16, PSS about 432 MB, 1 to 2 hitches of about 50 ms per minute.
Blocked on the phone's wireless debugging port (mDNS shows no service, 5555 refuses connections).

## 5. Hitches (T696 / D-concept §4)

Code reading confirms the suspicion: in the mesh look a depot fill change runs `DepotLinkView.PresentMeshDepot` → `MeshMachineView.Configure` → `Clear()` (Destroy) + `Instantiate(prefab)` + `GetComponentsInChildren`. `CoreGameFoundationBootstrap.PresentDepotAndDeposit` runs every frame and also allocates about 226 B per frame through `Object.GetName` in `PresentDepot`. The spike's `rebuildtest` mode repeats that pattern on the device next to `switchtest` (SetActive only), to put a number on it.
**Recommendation** (outside spike scope, not changed here): pre-build the depot fill states (and the D2 stage and tier children) as children and switch them with `SetActive`; cache the depot name string; call `Configure` only when the machine kind changes.

## 6. What does not carry over

- **Colour.** With the shared R1 atlas the D2 colours did not carry over (brown plinths, grey Press, copper brass; see `before-material/`). The spike atlas with exact D2 swatches fixes this at no draw-call cost (section 3a); production needs it as an Art Bible version.
- **Light.** There are no point lamps and no bloom. The emissive windows read flatter than in Blender, and the warm pools of the running state are missing.
- **Stopped state.** Only the running pose is exported. The stopped pose is the rest pose of the moving parts.
- **Cues.** The cues are indicator sprites, not the real cue components (those need the game bootstrap).
- **Landscape.** The plate covers 9 m width only. In landscape the frame shows plate edges and empty sides. A landscape layout needs a wider plate or a second plate.
- **Press stroke.** The stroke is short: 0.10–0.12 m from the running pose to the stopped pose. It reads only as a small movement at fit zoom.
- **Grain.** The refined D2 material's object-space grain is not reproduced (a detail swatch or vertex colour variation would be the route). Contact shading and the metal highlight band are (section 3a).
- **Grade.** The game's dusk key makes D2 darker and greyer than the Blender sun (section 3a).
- **Running-only parts.** The refined Miner's spark, ember and cuttings stay as static geometry in the running variant: no flicker, no particles.

## 7. Risks

- Colour fidelity depends on the exact D2 swatches (section 3a) becoming production data; the dusk grade still reads darker than the concept page.
- The plate is pre-rendered per layout. Any site change or unlock state needs a re-render or layered plates (memory and authoring cost; estimated).
- Mesh count: s3 machines reach 2,100–2,300 triangles. A full 9-bay s3 site is about 20 k triangles (estimated), above R1's 15 k.
- The hitch fix touches game code (`DepotLinkView`, `MeshMachineView`), not spike code.

## 8. Provenance

- **Source.** `specs/007-stylized-industrial-visual-reboot/mockups/d2/tools/d2_blender.py`, unchanged. Its sha256 is recorded in every `art-source/f007/spike-d2/export/<machine>/provenance.json` and `*.nodes.json`.
- **Tools.**
  - Blender export: the existing `tools/art-pipeline/blender/export_mesh.py` route with `rig-v3.blend`, factory startup.
  - Unity import and render: `D2SpikeBuilder` (model importer with no materials, no animation and no mesh compression; sprites at 120 ppu for the plate and 48 ppu for the blobs).
  - Spike material data: `d2_spike_build.py` (`write_spike_textures`, `_bake_ao`), from the D2 palette and `art-source/f007/prototype/C/r1/export/r1-ramps.json`; R1 swatch and ramp bytes reproduced exactly (checked byte for byte against the R1 textures).
  - Side-by-side sheets: `art-source/f007/spike-d2/compose_side_by_side.py` (Pillow).
- **Shared textures.** None used at runtime any more: the spike materials read the spike atlas and ramps in `Assets/IdleFactory/DevTools/SpikeD2/Materials/`. The R1 textures in `Prototype/C` are unchanged.
- **Status and licence.** SPIKE ONLY, not production art. Project-internal and generated procedurally; no third-party content.
