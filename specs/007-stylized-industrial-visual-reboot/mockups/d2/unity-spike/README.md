# F007 D2 Unity spike (SPIKE ONLY)

Question: do the D2 "Industrial Diorama Refinement" machines carry over from the Blender concept into the game's Unity renderer, and what do they cost?
Status: re-exported from the refined D2 builders (branch `claude/f007-r1-1-mockups-cc17d3`, commit 615eebd7); material pass done (section 3a: spike atlas with exact D2 swatches, baked contact shading, metal highlight row, D2 sun direction); editor renders and editor numbers done; **Pixel 11 Pro measured** (section 4, 2026-12-17); **review fixes done** (section 3b: emissive hue, visible motion, grid states as runtime overlays, depot fill at phone size). Everything here is DevTools / spike scope: no game scene, production prefab or `Prototype/C` asset was changed.

**Gate A (2026-12-17):** lighting studies A / B / C / D, local light and camera framings, with Pixel numbers: [gate-a/README.md](gate-a/README.md).

Every Unity image in this folder is labelled **Unity-Rendering (Spike)**: rendered by Unity 6000.6.0f1 (editor, batch mode) with the F007C Universal renderer (`F007C_UniversalURP.asset`), the spike toon materials (section 3a) and the game camera (orthographic, 30° elevation). It is not a Blender render and not a paint-over.

## 1. What was built

| Item | Where | How |
|---|---|---|
| Machine meshes, D2 builders unchanged | `Assets/IdleFactory/DevTools/SpikeD2/Mesh/f007-d2spike-{miner,smelter,press,assembler,depot}.fbx`, bay markings `f007-d2spike-bays.fbx` | `art-source/f007/spike-d2/pipeline_d2_spike.py`: imports `mockups/d2/tools/d2_blender.py` through `d2_loader.py` (three load-time replacements, no edit of the file), builds every variant with `d2_spike_build.py` through the existing `export_mesh.py` route |
| Variants per machine | children `S0_T1`..`S3_T1`, `S3_T0`, `S3_T2`, `S3_T3`, `Plinth_T0`..`T3`; depot `Fill_Empty/Low/High/Full` | pre-built children, toggled by `SetActive` |
| Materials | 1 material per machine: `Materials/D2Spike{Base,Smelter,Assembler}Toon.mat`, copies of the R1 materials with the spike shader, the spike atlas (UV0) and the spike ramp (UV1) | every D2 palette key has an exact swatch in the spike atlas; off-axis faces of bevelled boxes take the worn swatch of the pair as a **bevel highlight**; details in section 3a |
| Animation | Miner rotary head and kelly `Spinner_*` (360°/s, plunge 0.28 m every 3 s), Press ram `Carriage_*` (strikes the blank, stroke 0.36 m, 1.2 s), Assembler carriage `Carriage_*` (2.4 s) and robot arms `Swing_*` (±30°, 3 s, the second robot half a cycle behind) | moving parts found by building each variant running and stopped (a part moves only if no stopped part has its geometry); the C Carriage/Spinner pattern plus a swing, transform-only, in `D2SpikeDriver` |
| Environment | `Environment/d2-spike-plate.png` (1080x2400, 120 px/m) | `art-source/f007/spike-d2/d2_spike_plate.py`: the D2 site rendered by Blender from the same camera **without machines, plinths, depot and the free/locked bay markings**, baked AO and shadows in the sprite |
| Grid states | `Bay8 free`, `Bay9-11 locked` under `Bay overlays (grid states, runtime)` | the free (dashed outline, corner cones) and locked (tarp, battens, sandbags) markings of D2's `site()` as overlay meshes, toggled at runtime; locked bays carry the padlock cue |
| Contact shadow | `f007-d2spike-*.blob.png` sprite per machine, vertex AO in every machine mesh | blob decal under every machine, the AO baked in the plate, and **contact shading** baked per face corner (section 3a) |
| Cues | the indicator sprites `missing-input`, `storage-full`; spike copies `Environment/d2spike-cue-upgrade.png` (light outline) and `d2spike-cue-locked.png` (padlock) | as sprites, not the real cue components (those need the game bootstrap); one anchor rule: the bay's front-right plinth corner (depot: its front edge) |
| Scene | `Assets/IdleFactory/DevTools/SpikeD2/F007D2Spike.unity` | built by `Editor/D2SpikeBuilder.Run` (Unity tooling, no hand-edited YAML); Miner, Smelter, Press, Assembler at s0 and s3, depot full |
| Device build | `Builds/apk/F007-d2spike-dev-gles3.apk` (not committed) | `D2SpikeBuilder.BuildAndroid`: IL2CPP ARM64, GLES3, development, `IDLEFACTORY_DEV`, profiler not auto-connected |
| Phone runner | `scripts/f007-d2spike/d2spike-phone-run.ps1` | the T632 / R1 protocol (PERF-7 settings, Perfetto GPU busy, SurfaceFlinger timestats, meminfo, driver result line) |

Export notes for the refined builders: running and stopped builds no longer have the same part list (parts that exist only while running); the export aligns them by material and vertex count and keeps running-only parts static. New palette keys (`soot`, `refractory`, `brick_hot`, `steel_blue`) and emissive keys (`heat`, `ember`) get exact swatches; emissive keys get their own colour pair since section 3b (before: the R1 lens swatch).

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
| `before-review/*.png` | the portrait and its side-by-side before the review fixes of section 3b |
| `unity-depot-fill-phone.png`, `phone-size/depot-*.png` | Unity-Rendering (Spike), depot EMPTY / LOW / HIGH / FULL at phone pixels (120 px/m, the 1080 px portrait) |
| `unity-motion-phases.png`, `phone-size/motion-*.png` | Press, Assembler and Miner (s3) at three phases of their motion, phone pixels |
| `unity-grid-states.png` | the front of the hall: occupied, free and locked bays as runtime overlays |
| `shader-cost/*.glsl.txt` | compiled GLES3 code of the ForwardLit pass, F007CToon and D2SpikeToon, both keyword states (the GLES3 compile returns vertex and fragment in one program, so the `-fragment` files are empty) |
| `clips/clip-static.mp4`, `clip-static-rm.mp4`, `clip-cycle.mp4` | Unity-Rendering (Spike) on the Pixel 11 Pro with the review fixes (section 3b), 8 s, 540 px, `adb screenrecord`: animation running; reduced motion (movers frozen); stage and tier cycling every 2 s by `SetActive`. MP4 only (no converter on the host) |
| `pixel/pixel-screenshot-static.png`, `pixel/pixel-screenshot-plate-only.png` | phone screenshots (1080 x 2410) of the measured build (section 4), the scene and the plate-only control |
| `pixel/pixel-screenshot-review-fixes.png` | phone screenshot of the build with the review fixes |
| `pixel/summary.tsv`, `pixel/driver-results.txt`, `pixel/protocol.txt` | the decoded phone runs (SurfaceFlinger timestats, Perfetto GPU busy, meminfo), the driver's result lines and the run protocol |

## 3. Numbers (editor; proven = measured in Unity, estimated = derived)

| Measure | Value | Status |
|---|---|---|
| Triangles per variant (refined builders, 615eebd7) | equal to the D2 Blender counts: Miner 788 (s0) to 2,312 (s3), 2,496 (s3 T3); Smelter 480 to 1,744; Press 624 to 2,056; Assembler 322 to 1,498; depot (T1) 1,336 empty to 2,292 full; plinth 148 to 684 | proven (Unity mesh) |
| Scene triangles (8 machines + plinths + depot) | 13,468 at the Pixel measurement; 15,024 with the four bay overlays (section 3b) (R1 scene: 15.0 k) | proven |
| Renderers / materials | 37 renderers (24 mesh, 13 sprite), 5 materials (3 toon, sprite, blob); with the bay overlays and padlock cues 46 (30 mesh, 16 sprite), still 5 materials | proven |
| Materials per machine | 1 | proven |
| Overdraw at fit (portrait, 1080x2400) | mean 1.75, p95 6, p99 12, max 34; with the bay overlays 1.82 (p95 6, p99 12, max 34); plate alone 1.00. Target S2 ≤ 2.7; F006 fit 1.64 | proven (proxy, editor) |
| Stage / tier switch by `SetActive` | editor: 2,000 switches, mean 2.2 µs, p99 4.4 µs, max 0.3 ms, 0 bytes. **Pixel: 3,606 switches (one per frame), mean 69 µs, p99 173 µs, max 0.93 ms; no frame over 17.9 ms; GC per frame unchanged against the static runs (163.9 B)**, so the switch allocates nothing | proven (editor and phone) |
| Shader keywords | material keywords unchanged; global keywords 9 before and after the switches; no new keyword | proven |
| Shader variants | `IdleFactory/DevTools/D2SpikeToon` gles3: 2 variants, the same keyword as CToon (section 3a). As a replacement of CToon the game total stays at 367; next to it, +2 | proven (spike build log) / estimated (game total) |
| SetPass (phone) | 5 per frame with machines, 3 plate-only (R1 game scene: 16) | proven (phone, profiler recorder) |
| Draw calls / batches (phone) | not available: the recorders return 0 in this build | not measured |
| GPU busy (phone) | see section 4: **2.42–2.50 ms** mean with machines (R1 2.97, budget 3.5) | proven |

## 3a. Material pass (owner asked for "Materialdarstellung")

Before: `before-material/`. After: every image in this folder.

| Change | How | Cost |
|---|---|---|
| **Exact D2 swatches** | spike atlas `Materials/d2spike-albedo.png`, 8 x 16 cells of 16 px (128 x 256): cells 0-25 = the R1 swatches, byte-identical; then a base/worn pair for **every D2 palette key** (47 keys), value = D2 lit colour (palette x 0.74) / the mean mid-light multiplier of its ramp row. The R1 `Prototype/C` atlas is not touched. | no draw call, no shader change; atlas 128 KB instead of 32 KB uncompressed (estimated) |
| **Neutral rows for them** | spike ramp `d2spike-ramp-<set>.png`, 4 x 7: the five R1 rows byte-identical, plus `metal` and `stone` taken from the base set in every set, so an exact swatch keeps its colour on every machine (the R1 sets tint steel teal on the Miner and concrete brick on the Smelter). Row by D2's own rule: palette keys starting with a D2 `METAL` family take `metal`, all others `stone`. | data only |
| **Metal highlight band** | the `metal` row is the steel row with a brighter sheen window (1.5 x the light band; 1.75 washed whole flat faces out) | data only |
| **Contact shading** | ambient occlusion per face corner, ray-cast at export in Blender (24 rays, 0.30 m, against the variant itself and a ground quad at its base; no render, no GPU), stored as vertex colour; the spike shader `Shaders/D2SpikeToon.shader` (a marked copy of F007CToon) multiplies the lit colour by lerp(1, ao, 0.85) before the shade floor | see the shader row |
| **Shader cost** | compiled GLES3 program (ForwardLit), CToon → D2SpikeToon: 186 → 194 statements without lamps, 296 → 304 with `_ADDITIONAL_LIGHTS`; 10.0 → 10.3 KB; texture samples 6 → 6; vertex attributes 4 → 5 (COLOR); interpolators +1; uniforms +1 (`_AOStrength`). The fragment diff is exactly 3 ALU statements (subtract, multiply-add, multiply). With the emissive lerp of section 3b: 195 / 305 statements | proven (Unity GLES3 compiler output, `shader-cost/`); GPU time on the phone: section 4 |
| **Key light direction** | the spike key keeps the game's DuskKeyLight colour and intensity but takes **D2's sun direction** (Blender Euler 52, 0, -62); with the game's direction the D2 machines turned their shaded side to the camera | finding: a D2 production has to choose its key direction together with the machine yaw |

Remaining difference to Blender (taste, not mapping): the Unity frame is the game's dusk grade (warm key, cool shade floor), so blues read greyer and the whole machine reads darker than the neutral Blender sun; the toon ramp has 3 bands where Blender's toon shows a softer gradient; no grain (the refined D2 grain would be a detail swatch or vertex colour variation, not done).

## 3b. Review fixes (AD / TechArt and UX / GD reviews, 2026-12-17)

Before: `before-review/`. After: every other image in this folder and the clips.

| Gap | Fix | Result | Cost |
|---|---|---|---|
| **Emissive hue clipped to cream** (`_EmissiveColor` added on top of the lit albedo) | `d2spike-emissive.png` now holds the D2 emissive colour (RGB) and a mask (A) per swatch cell; every D2 emissive key (`warmglass`, `glow`, `lamp`, `hot`, `screen`, `beacon`, `lens`, `heat`, `ember`) has its own pair in the atlas (now 16 x 16 cells, 256 x 256). The shader lerps the final colour toward that colour by mask x `_EmissiveIntensity` instead of adding. Mask = 0.55 + 0.25 x D2 strength, at most 1 (heat 0.75, warmglass 0.78, the rest 0.93–1). | molten pour, press window, hot billet and ember read orange; the depot gauge reads **cyan steps and amber at FULL** (`unity-depot-fill-phone.png`) | GLES3 program 194 → 195 statements (no lamps), 304 → 305 (lamps); texture samples 6 → 6; no new keyword, still 2 variants; emissive texture RGBA32 uncompressed, 256 KB (estimated). No new phone run: the cost change is one ALU statement. |
| **Press stroke invisible** (0.10–0.12 m) | the ram and connecting rod are the press's `Carriage_*` mover; it starts on the blank and rises 0.36 m (the rod rides inside the crown) | `unity-motion-phases.png`: the ram covers the glowing blank at phase 0 and clears it at 1/3 and 2/3 | transform only |
| **Robots in step / static** | each Assembler robot arm is its own `Swing_*` child, pivot at its base, ±30° every 3 s; robot 2 runs half a cycle behind robot 1 | visible in the clip and the phase sheet | 2 transforms |
| **Miner only spun** | the rotary head and kelly spin and plunge 0.28 m down the drill string every 3 s | at s3 the head drops behind the deck at the bottom of the stroke, so the plunge reads as head-in / head-out | transform only |
| **Wrong parts moving at s3** (found while fixing) | running and stopped part lists were paired off by one where parts look alike (a lamp post and its strip): static parts counted as moving. Now a part moves only if no stopped part has its geometry | Press: 2 moving parts (ram, rod) at every stage; Miner: 2 (head, kelly) | none |
| **Grid states baked into the plate** | the plate is rendered without the free / locked markings (`d2_spike_plate.py` removes the 29 + 3 x 9 marking parts of D2's `site()`); `f007-d2spike-bays.fbx` (`Bay_Free` 368, `Bay_Locked` 396 triangles) draws them as overlays; locked bays carry a padlock cue (`d2spike-cue-locked.png`, the F007 badge with the F003 UI padlock icon) | `unity-grid-states.png` | 4 renderers, +1,556 triangles, 3 sprites; overdraw mean 1.75 → 1.82 |
| **Depot fill** | rendered at phone pixels: EMPTY / LOW / HIGH / FULL, the storage-full cue only at FULL | `unity-depot-fill-phone.png` | none |
| Cue anchors (optional) | one rule: each cue sits at its bay's front-right plinth corner (depot: its front edge, the right corner is at the screen edge), so no cue covers a neighbouring bay | portrait | none |
| Upgrade-cue contrast (optional) | spike copy of the upgrade badge with a 1 px light outline (`d2spike-cue-upgrade.png`) | portrait | none |

The free bay keeps D2's dashed outline and corner cones; D2's `concrete_pit` slab under it is left out (it lies under the finished floor and never shows in D2). The bay overlays get no baked contact shading (they lie flat on the plate). Tarps and dashes read darker than in Blender under the dusk key: part of the swatch recalibration against the dusk key, left as a plan condition.

Left as plan conditions (not done, by request): landscape plate extension, point lamps, swatch recalibration against the dusk key, AO including the plinth.

## 4. Pixel 11 Pro (measured 2026-12-17)

Setup: Pixel 11 Pro over WiFi adb (`-Serial 192.168.2.181:39215`). APK `F007-d2spike-dev-gles3.apk` (development, IL2CPP ARM64, GLES3, profiler not auto-connected, the material pass of section 3a, sha256 `28463ebf…`).
Protocol `scripts/f007-d2spike/d2spike-phone-run.ps1`, the R1 protocol: PERF-7 phone settings, 60 s cool-down, 20 s warm-up, 60 s capture; SurfaceFlinger timestats, Perfetto `power/gpu_work_period` (decoded by `scripts/f007-t604/pftrace-gpu.py` through `scripts/f007-t632/summarize-run.py`), meminfo, the driver's own recorders. Thermal status 0 and render rate 60 Hz in every run; the phone was charging (battery 18–30 %).
The frame shows the dev build's speed overlay (×1 … Max, from the DevTools assembly) in every run, including the plate-only control, so the machine deltas are fair; the absolute numbers include it.

| Run | Frames (SF) | p50 / p95 / p99 (SF, ms) | ≥ 33 / ≥ 50 ms (SF) | Driver max frame (ms) | GPU busy mean / p95 / p99 (ms), % of frame | SetPass | Triangles | PSS / Graphics (MB) |
|---|---|---|---|---|---|---|---|---|
| static | 3489 | 16 / 16 / 16 | 1 / 1 | 49.96 | 2.46 / 2.92 / 3.89, 14.8 % | 5 | 13,572 | 380.5 / 114.8 |
| plate only | 3494 | 16 / 16 / 16 | 1 / 1 | 49.95 | 2.13 / 2.44 / 2.99, 12.8 % | 3 | 80 | 386.6 / 114.8 |
| static | 3496 | 16 / 16 / 16 | 1 / 0 | 17.50 | 2.42 / 3.02 / 3.92, 14.5 % | 5 | 13,572 | 350.9 / 114.8 |
| plate only | 3492 | 16 / 16 / 16 | 1 / 1 | 49.93 | 2.13 / 2.56 / 3.45, 12.8 % | 3 | 80 | 356.2 / 114.8 |
| static, reduced motion | 3494 | 16 / 16 / 16 | 0 / 0 | 18.74 | 2.48 / 2.96 / 3.77, 14.9 % | 5 | 13,572 | 357.6 / 114.8 |
| switchtest (1 switch per frame) | 3494 | 16 / 16 / 16 | 0 / 0 | 17.86 | 2.50 / 2.94 / 3.87, 15.0 % | 5 | 15,022 | 369.4 / 114.8 |
| rebuildtest (Configure pattern every 30th frame) | 3491 | 16 / 16 / 16 | 1 / 0 | 17.11 | 2.48 / 2.92 / 3.62, 14.9 % | 5 | 13,572 | 378.1 / 114.8 |

Reading (all proven on the phone unless marked):
- **GPU:** the D2 scene (8 machines, plinths, depot, plate, cues) costs **2.42–2.50 ms** GPU busy per frame: **0.5 ms under the R1 baseline of 2.97 ms and 1.0 ms under the 3.5 ms budget**; p99 3.6–3.9 ms (R1 4.7, budget 6). The machines themselves add **about 0.3 ms** over the plate-only control (2.13 ms). Not comparable one to one with R1: R1 is the whole game scene (UI, floor, cues, nine bays); the spike is a representative section without game UI (estimated: a full nine-bay D2 site at s3 would add a few tenths of a millisecond more).
- **Frame pacing:** 60 Hz in every run, p95 and p99 at 16.7 ms (driver p99 16.68–16.78 ms).
- **Hitches:** three single three-vsync frames (about 50 ms) in seven minutes, **two of them in the plate-only runs** that draw no machine at all. So the D2 machines do not cause them; the rate is in the range of R1's 1 to 2 per minute (section 5).
- **SetPass:** 5 with machines, 3 plate-only (the R1 game scene: 16).
- **Memory:** Graphics 114.8 MB with and without machines (delta +0.04 MB); total PSS 351–387 MB varies by ±20 MB between identical runs and shows no machine delta (static minus plate: −6 and −5 MB). The PSS delta of the D2 meshes and spike textures is below the run-to-run noise (budget: ≤ +3 MB).
- **Stage and tier switch:** 3,606 switches on the device, one per frame (two `SetActive` calls each, plinth switches every third frame): mean 69 µs, p99 173 µs, max 0.93 ms. Pacing is unchanged and GC per frame is unchanged (163.9 B, the same as the static runs), so a switch allocates nothing. (The per-call `GC.GetAllocatedBytesForCurrentThread` reads 0 even for the rebuild, so on IL2CPP only the frame recorder is evidence.)
- **Animation cost:** reduced motion (all movers frozen) against motion on: GPU 2.48 against 2.42–2.46 ms, frame times identical. **The Carriage/Spinner animation costs nothing measurable** (a transform write per moving part of the shown variants; 42 movers are pre-built, inactive ones are skipped).
- **Reduced motion:** `motion=0` freezes every mover in its rest pose (`clips/clip-static-rm.mp4`). The scene stays complete; the stage cues remain readable.
- **Managed allocation:** 163.9 B per frame mean (max 2.5 KB) in every mode, plate-only included, so it is engine and dev-build overhead, not the spike's code (the driver's frame loop allocates nothing by inspection). R1 game scene: 5.2 KB per frame.
- **Layout checks:** portrait on the phone (1080 x 2410, the D2 frame fits). Landscape and 640 x 360 come from the editor renders (section 2); the spike APK is portrait-locked like the game, and the spike scene has no text, so "200 % text" does not apply (the cues are sprites at their game size).
- **Phone state after the run:** the phone settings were restored by the runner. The spike APK had replaced the game package (`com.DefaultCompany.idlefactorygame`); the R1 dev APK (`w/904/Builds/apk/F007-r1-dev-gles3.apk`) was reinstalled afterwards.

## 5. Hitches (T696 / D-concept §4)

Code reading confirms the suspicion: in the mesh look a depot fill change runs `DepotLinkView.PresentMeshDepot` → `MeshMachineView.Configure` → `Clear()` (Destroy) + `Instantiate(prefab)` + `GetComponentsInChildren`. `CoreGameFoundationBootstrap.PresentDepotAndDeposit` runs every frame and also allocates about 226 B per frame through `Object.GetName` in `PresentDepot`. The spike's `rebuildtest` mode repeats that pattern on the device next to `switchtest` (SetActive only).
**Measured on the Pixel:** one Configure-style rebuild of the D2 depot (Destroy + Instantiate + GetComponentsInChildren, 2,292 triangles) takes **0.44 ms mean, p99 0.99 ms, max 1.4 ms** and allocates about 190 B (GC per frame 170.2 against 163.9 B at one rebuild per 30 frames); a `SetActive` switch takes 0.07 ms and allocates nothing. Neither caused a frame over 17.9 ms. The 50 ms hitches appeared in the plate-only runs too.
**Conclusion:** the depot Configure rebuild is worth replacing (6 times dearer than a switch, and it allocates), but a single rebuild at D2 mesh size does **not** explain a 33 ms extra frame. The 1–2 hitches per minute are more likely engine or platform events (managed GC of the per-frame allocations, SurfaceFlinger or HWC); the next step is a timeline capture (Perfetto with `sched` and the Unity markers) of a hitch.
**Recommendation** (outside spike scope, not changed here): pre-build the depot fill states (and the D2 stage and tier children) as children and switch them with `SetActive`; cache the depot name string; call `Configure` only when the machine kind changes.

## 6. What does not carry over

- **Colour.** With the shared R1 atlas the D2 colours did not carry over (brown plinths, grey Press, copper brass; see `before-material/`). The spike atlas with exact D2 swatches fixes this at no draw-call cost (section 3a); production needs it as an Art Bible version.
- **Light.** There are no point lamps and no bloom. The emissive parts now keep their hue (section 3b) but do not glow beyond their surface, and the warm pools of the running state are missing.
- **Stopped state.** Only the running pose is exported. The stopped pose is the rest pose of the moving parts.
- **Cues.** The cues are indicator sprites, not the real cue components (those need the game bootstrap). The padlock cue is a spike composite of existing sprites, not a designed cue.
- **Motion amplitudes.** The press stroke, Miner plunge and robot swing are spike values (section 3b), larger than D2's running/stopped pose difference; production needs them as authored animation data.
- **Landscape.** The plate covers 9 m width only. In landscape the frame shows plate edges and empty sides. A landscape layout needs a wider plate or a second plate.
- **Grain.** The refined D2 material's object-space grain is not reproduced (a detail swatch or vertex colour variation would be the route). Contact shading and the metal highlight band are (section 3a).
- **Grade.** The game's dusk key makes D2 darker and greyer than the Blender sun (section 3a).
- **Running-only parts.** The refined Miner's spark, ember and cuttings stay as static geometry in the running variant: no flicker, no particles.

## 7. Risks

- Colour fidelity depends on the exact D2 swatches (section 3a) becoming production data; the dusk grade still reads darker than the concept page.
- The plate is pre-rendered per layout. The free / locked bay states are now runtime overlays (section 3b); the foundations that grow with the factory level (raw pour under locked rows) are still plate pixels and need a re-render or layered plates (memory and authoring cost; estimated).
- Mesh count: s3 machines reach 1,500–2,500 triangles. A full 9-bay s3 site is about 20 k triangles (estimated), above R1's 15 k; the measured 13.6 k section costs 0.3 ms GPU, so the triangle count is not the limiting cost.
- The hitch fix touches game code (`DepotLinkView`, `MeshMachineView`), not spike code.

## 8. Provenance

- **Source.** `specs/007-stylized-industrial-visual-reboot/mockups/d2/tools/d2_blender.py`, unchanged. Its sha256 is recorded in every `art-source/f007/spike-d2/export/<machine>/provenance.json` and `*.nodes.json`.
- **Tools.**
  - Blender export: the existing `tools/art-pipeline/blender/export_mesh.py` route with `rig-v3.blend`, factory startup.
  - Unity import and render: `D2SpikeBuilder` (model importer with no materials, no animation and no mesh compression; sprites at 120 ppu for the plate and 48 ppu for the blobs).
  - Spike material data: `d2_spike_build.py` (`write_spike_textures`, `_bake_ao`), from the D2 palette and `art-source/f007/prototype/C/r1/export/r1-ramps.json`; R1 swatch and ramp bytes reproduced exactly (checked byte for byte against the R1 textures).
  - Side-by-side and phone-size sheets: `art-source/f007/spike-d2/compose_side_by_side.py` (Pillow).
  - Spike cue sprites: `art-source/f007/spike-d2/make_spike_cues.py` (Pillow), from `Prototype/Indicators/f007-ind-upgrade_00.png` and `Art/F004/ui-icons/f003-ui-icon-lock_00.png`, both project-owned.
- **Shared textures.** None used at runtime any more: the spike materials read the spike atlas and ramps in `Assets/IdleFactory/DevTools/SpikeD2/Materials/`. The R1 textures in `Prototype/C` are unchanged.
- **Status and licence.** SPIKE ONLY, not production art. Project-internal and generated procedurally; no third-party content.
