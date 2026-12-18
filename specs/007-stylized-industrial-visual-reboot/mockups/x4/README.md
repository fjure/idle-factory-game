# F007-X4: Premium Soft Stylized Industrial (art-quality slice)

Exploration work unit F007-X4 (spike, not production). Owner complaint about X3: the assets look "excessively angular, geometrically
constructed, artificial and unnatural". This folder holds the evidence for why, the redesigned Miner and Smelter with a building
section, floor, foundation, pipes and pendant lighting, and a three-way render-style comparison. The comparison runs first in Blender
(stage A) and then in Unity URP (stage B, see the section at the end). Every image here is a real Blender (EEVEE) or Unity render.
No AI image generation was used anywhere.

## 1. Diagnosis: what makes X3 look artificial

Method: two isolating experiments with identical camera, framing and machine footprint.

* `renders/matrix-full.webp`: a 4 x 4 matrix. Rows are {X3 geometry, X4 geometry} x {X3 light, new light}. Columns are
  {X3 toon as shipped, refined toon, soft stylized, stylized PBR}.
* `renders/ladder.webp`: two ladders from X3 to X4 that change one factor per step: light, then shading, then geometry; and
  geometry, then light, then shading.

| Factor | Evidence | Weight |
|---|---|---|
| **Geometry and proportions** | In the matrix, the X3 rows stay boxy and toy-like in every shading column. In the ladder, "+ X4 geometry" is the only step that changes the read from "primitive kit" to "made object", whichever path it is on. `phone-crosscheck.webp`: X4 geometry under the old X3 light and toon already beats X3 geometry under the new light and soft shading. | **dominant** |
| Lighting (cast and contact shadows, soft warm key, AgX tone mapping, hemispheric ambient) | The second clear step in both ladders. X3 machines cast no shadows and sit on blob decals, so they float. The new light grounds them and adds warmth. On X3 geometry it mostly makes the faceting more visible. | strong, second |
| Shading style (toon, soft, PBR) | Columns 2 to 4 of the matrix differ far less than the rows. Each of the three styles works on X4 geometry. Stylized PBR on X3 geometry looks darker and harsher. | third |
| Materials (texture, variation, wear) | X3 uses flat swatches. X4 uses baked brick, concrete mottling, per-pixel edge wear, cavity dirt and per-object tint variation. This matters at close range and barely shows at phone scale. | supporting |
| Environment composition | X3 uses a checker floor, flat window boxes and straight pipe drops. X4 uses tiled slab floor, arched brick bay, truss, filleted pipes and pendants. The crosscheck shows it doubles the "real place" read at phone scale. | supporting |

What exactly reads as artificial in X3:

1. Every part is an unbevelled primitive: box, n-gon cylinder, cone. Silhouettes are polygonal (8-12 sided "round" parts) and every
   edge is a razor line with no highlight.
2. Parts intersect without joints: no fillets, flanges, collars, welds or bolts, so nothing looks assembled.
3. Everything is symmetric with uniform proportions. Stacked same-size rings on the smelter and a box-on-box miner read as
   procedurally generated.
4. There is no contact. Machines cast no shadows and float on blob decals. This is lighting, but it reinforces the "toy" read.
5. Flat single-colour materials with no wear or variation, so scale cues are missing.

## 2. Techniques used for X4 (`tools/x4_blender.py`)

All geometry is redesigned, not decorated. The part count per machine is similar to X3, but every part is shaped:

* **Bevel plus harden normals on every hard part** (`finish`: Bevel modifier, angle-limited, 2-3 segments, hardened normals). Edges
  catch light and silhouettes are soft.
* **Lathe profiles** (`lathe`) for round parts: kiln dome, chimney collars, crucible, shade, wheel rim, gauge. Real profiles with lips,
  fillets and tapers instead of extruded n-gons. 24-48 segments where the part is large on screen.
* **Curve pipes with fillets** (`tube` with a rotation-minimising frame sweep, `fillet_path`): bent exhaust, hoses, air pipe, the
  hall's pipe runs with flanges, brackets and a valve.
* **Tapers and asymmetry** (`rbox` with taper): engine house with a vault roof, a jogged smelter chimney, mast legs splayed onto filleted
  feet, an off-centre door and spout.
* **Lumpy organic forms** (`lumpy`) for ore rocks and coal. They are the only non-manufactured shapes and break up the hard-surface read.
* **Materials** (`albedo_graph`): procedural brick (wall and cylinder mapping with mortar and yellow-brick arches), concrete mottling,
  grain, per-object random tint (ObjectInfo), per-pixel edge wear from the angle between bevelled shading normal and true normal,
  scaled per object (box parts 1.0, tubes 0.35, rocks 0), cavity dirt, floor dust. In PBR the wear shows the metal underneath painted metal.
* **Baked to maps** (export mode): Smart UV pack per asset, then Cycles bakes albedo (no AO in it), tangent normal, AO (32
  samples), roughness and metallic (emit swap), and emission. These are packed to `x4_<asset>_albedo/normal/orm(/emission).png` with
  R = AO, G = roughness, B = metallic. One material per asset. All meshes are triangulated before baking, so Blender and Unity share
  one tangent basis.
* **Moving parts stay separate objects with their own pivots**: Miner `Wheel` (spin about X) and `DrillHead` (spin about Z); Smelter
  `Door` (hinge), `Crucible` (tilt), `Bellows` (pump).
* **LOD1** per part by collapse-decimate to 40 %, with the same UVs and maps.

## 3. Triangle counts

Close-up scene counts (machine plus plinth, before export, `renders/close-tris.json`):

| | X3 | X4 |
|---|---:|---:|
| Miner | 1,824 | 18,560 |
| Smelter | 1,188 | 17,488 |

Exported assets (`export/tris.json`, triangles after triangulation):

| Asset | LOD0 | LOD1 | Maps |
|---|---:|---:|---|
| miner (body plus Wheel plus DrillHead) | 16,020 | 6,407 | 1024² albedo, normal, ORM, emission |
| smelter (body plus Door plus Crucible plus Bellows) | 14,948 | 5,976 | 1024² albedo, normal, ORM, emission |
| plinth | 2,540 | 1,016 | 512² |
| building (brick bay, 10 m, 3 arched windows, truss, roof) | 13,708 | 5,482 | 2048² with emission |
| wallreturn (4.2 m bay) | 8,404 | 3,360 | 1024² with emission |
| pipes (whole slice set) | 11,740 | 4,696 | 1024² |
| floortile (2 m, instanced 49 times) | 108 | 42 | 512² |
| foundation (slab edge, footing, yard) | 228 | 90 | 512² |
| lamp (pendant) | 596 | 238 | 256² with emission |

Both machines are inside the 8-20k budget. The whole slice is about 84k triangles at LOD0, all instances included (49 tiles, 3 plinths,
3 lamps), so it fits a phone easily. Section 6 has the measured numbers.

## 4. Key images

| What | File |
|---|---|
| Isolation matrix (geometry x light x shading) | `renders/matrix-full.webp` |
| One factor per step, two orders | `renders/ladder.webp` |
| Phone scale 1080x2400 at the X3.1 default camera, X3 vs X4 in 3 styles | `renders/phone-styles.webp` |
| Phone scale crosscheck: which change carries it | `renders/phone-crosscheck.webp` |
| Close-ups 1080x1350, X3 vs X4 in 3 styles | `renders/close-miner-styles.webp`, `renders/close-smelter-styles.webp` |
| Slice close-up (hall corner) X3 vs X4 | `renders/slice-close-styles.webp` |

Every single frame is also there as its own `.webp` (`phone-*`, `close-*`, `slice-close-*`). Phone camera: the X3.1 language, a 46° /
11° perspective telephoto 40 m away, 9.4 m visible width. The miner covers 356 px of 1080 (33 %) in both X3 and X4.

## 5. Agent-decided defaults (owner may veto)

* The X3 comparison uses X3 stage 2, era 1 at X3 machine scale 1.55. It is the X3.1 slice's default look.
* "New light" uses AgX Medium High Contrast with exposure +0.35, a 9° soft warm sun, a gradient sky, a warm fill, and shadows on
  everything (no blob decals). Reason: the closest Blender match to a warm, soft, grounded mobile look that URP can approximate.
* Texture sizes: 1024² for machines, 2048² for the building, 512² for small props, 256² for the lamp. Reason: about 1.5-2 texels per
  screen pixel at the close-up, which is enough at phone scale, and ASTC on device keeps memory small.
* ORM packing is R AO, G roughness, B metallic, the common glTF/URP-style convention, so it needs one sampler for three maps.
* LOD1 is collapse-decimate at 0.4. Reason: cheap and automatic. A hand-made LOD would come later in production.
* Wear is per pixel from the normal difference rather than vertex convexity. Reason: vertex convexity painted whole flat faces.
* All work is procedural. There are no downloaded assets, textures or HDRIs, so licensing is clean. A production pipeline could
  speed up with CC0 material scans (for example ambientCG or Poly Haven). That is an owner and licensing decision and was not used here.

## 6. Unity URP results (stage B)

Branch `claude/f007-x4-art` (worktree `w/slice`), commit `0ccd63de`. The DevTools scene `Assets/IdleFactory/DevTools/SpikeX4/F007X4Slice.unity` is built
by `D2SpikeBuilder.BuildX4Slice` (`scripts/f007-x4/x4slice-unity.ps1`); no scene YAML was edited by hand. It contains:

* The baked exports above. Camera, light and geometry are identical in every style; only the material swaps.
* Styles switch at runtime (keys 1, 2, 3): refined toon `X4Toon.shader`, soft stylized `X4Soft.shader` and stylized PBR `X4Pbr.shader`
  (URP BRDF), all custom HLSL with shadow caster and depth passes.
* Light: a warm directional sun with soft shadows, trilight ambient and three pendant point lights. A shadowed copy of the dev URP asset is
  assigned only at runtime through `QualitySettings.renderPipeline`. The game's pipeline asset and ProjectSettings are unchanged.
* X3 machines can stand in the X4 machines' place or next to them on the free bays (key X).
* Moving parts are animated: wheel, drill, door, crucible and bellows. LOD1 groups are set up.
* Both cameras use the X3.1 camera language: the phone view and the close-up.

Play Mode tests (`-DevTools -Category "X4Slice;X4Capture"`) pass 6/6: the scene loads with the shadowed pipeline, every renderer swaps
style while the meshes stay the same, compare modes work, all 5 movers animate, and the evidence capture runs. The slice has about 82k
LOD0 triangles across 134 renderers. The settings-noise check is OK. Reimport noise in unrelated F007 `.meta` files and in
ProjectSettings was reverted.

| What | File |
|---|---|
| Phone 1080x2400, X3 vs X4 in 3 styles | `unity/unity-phone-styles.webp` |
| Close-up 1080x1350, X3 vs X4 in 3 styles | `unity/unity-close-styles.webp` |
| X3 and X4 side by side | `unity/unity-side-by-side.webp` |
| 6 s clips per style (540x1200) | `unity/clip-x4-toon.mp4`, `clip-x4-soft.mp4`, `clip-x4-pbr.mp4` |

Two bake bugs were found and fixed in Unity, and the X4 assets were re-exported:
* A Cycles DIFFUSE bake returns black for metals. Albedo is now baked as an emission swap of Base Color.
* An AO of 0 with full roughness packs to the project's reserved chroma key (0, 255, 0). The AO floor is now 2/255.
The stage A Blender renders use live materials, so these bugs do not affect them.

Unity verdict:
* **Soft stylized** reads best: warm, soft and grounded, closest to the Blender target.
* **Stylized PBR** is a close second: slightly darker, with more metal read.
* **Refined toon** comes out too bright and yellow under this light (the band tuning needs another pass).
* In the same hall and light, the X3 machines still read as boxy kits, which confirms the diagnosis in the engine.

**Pixel 11 Pro measurement** (2026-12-18, `unity/device/`). The X3 protocol: GLES3 IL2CPP development APK with the profiler not
auto-connected, 60 Hz fixed, brightness 128, 20 s warm-up, 60 s capture, 60 s cool-down. GPU time is decoded from the Perfetto
gpu_work_period trace with `pftrace-gpu.py --uid 10358`. Phone view at the X3.1 default zoom, 2 X4 machines plus the hall.

| Style | GPU ms/frame mean (p99) | Frame ms p50 / p95 / p99 / max | SetPass | GC B/frame | Tris rendered | Thermal |
|---|---|---|---|---|---|---|
| X3 baseline (dense Full, 12 machines) | 2.60 (4.29) | 16.65 / 16.77 / 16.95 / 18.8 | 5.00 | 64.5 | – | – |
| X4 refined toon | 5.52 (7.30) | 16.64 / 16.69 / 16.72 / 18.5 | 3.00 | 48.7 | 143k | 0 |
| X4 soft stylized | 6.09 (7.85) | 16.64 / 16.69 / 16.74 / 17.7 | 3.00 | 48.7 | 143k | 0 |
| X4 stylized PBR | 6.29 (8.21) | 16.64 / 16.69 / 16.74 / 49.9 | 3.00 | 48.7 | 143k | 0 |

* **60 FPS holds in every style** (frame p99 ≤ 16.74 ms). The single 49.9 ms frame in PBR is the platform hitch the X3 runs also saw.
* **GPU is 2.1-2.4 times X3** and above X3's 3.5 ms budget. Most of the extra cost is the new light, not the style: a 2048
  main-light shadow pass (the 143k triangles include the shadow-caster pass), 3 per-pixel point lights, and normal plus ORM sampling at full
  1080x2410. The styles differ by only 0.6-0.8 ms: soft costs +0.57 ms over toon, PBR +0.77 ms.
* Levers before production, not yet tried: a 1024 shadow map or a shadow distance fitted to the camera, lamps as baked or
  vertex light, LOD1 at phone zoom, half-resolution or blob contact shadows for small props, and a pass on the material count (SetPass is already 3).
* The SetPass and draw-call recorders read 3 and 0 in this build, which is not a full count; use the GPU trace as the authority.
* GC 48.7 B/frame comes from outside the slice code (the driver allocates nothing per frame).

## Provenance

`provenance.json` records the sha256 of the LF-normalised sources (`tools/x4_blender.py`, `tools/make_x4_sheets.py` and the X3 builder
chain they exec: `../x3/tools/x3_blender.py`, `../x2/tools/x2_blender.py`, `../d2/tools/d2_blender.py`), Blender 5.2.1 LTS (EEVEE for
renders, Cycles CPU for bakes), Pillow for sheets, and "no AI generation". Reproduce from the worktree root:

```
blender -b --factory-startup -P specs/007-stylized-industrial-visual-reboot/mockups/x4/tools/x4_blender.py -- matrix|close|phone <abs out dir>
blender -b --factory-startup -P .../x4_blender.py -- export specs/007-stylized-industrial-visual-reboot/mockups/x4/export
python specs/.../mockups/x4/tools/make_x4_sheets.py <raw dir> specs/.../mockups/x4/renders
```

`X4_ONLY=<names>` narrows any mode. Raw PNGs are intermediates and are not committed.
