# F007 D2 Gate A: Unity lighting and camera studies (SPIKE ONLY)

Gate A of the owner's conditional D2 approval (`reviews/owner-checkpoints.md`, section "T690 decision"): comparable Unity studies for V01 lighting,
V05 local light and V02 camera composition, for the owner to choose from before anything is locked. Nothing here is a production asset; the scene,
materials and APK live under `Assets/IdleFactory/DevTools/SpikeD2/` (DevTools assembly, `IDLEFACTORY_DEV` only). No game scene, production prefab or
`Prototype/C` asset was changed; no shader was changed; no scene YAML was hand-edited (the Gate A scene is built by `D2SpikeBuilder.GateA`).

Every Unity image is a real render: Unity 6000.6.0f1 editor (batch mode) with the F007C Universal renderer and the spike toon shader
(`D2SpikeToon`, unchanged since the review fixes), or a Pixel 11 Pro screenshot of the Gate A APK. The plates under the machines are pre-rendered D2
sites from `d2_blender.py` (V04 utility trenches, merge 23ef550c) with the same light variant (`D2_LIGHT`), camera (`D2_CAM`) and row pitch (`D2_ROW`)
as the Unity camera and key light of the same study.

## Sheets (open these)

| Sheet | Shows |
|---|---|
| [sheet-light-ABCD.png](sheet-light-ABCD.png) | V01: A Industrial Daylight, B Warm Industrial, C Refined Dusk, D current dusk (reference); identical framing F1, layout and stages |
| [sheet-pixel-ABCD.png](sheet-pixel-ABCD.png) | The same four on the Pixel 11 Pro (one APK, variant chosen at run time) |
| [sheet-framings-portrait.png](sheet-framings-portrait.png) | V02: current framing F0 against F1 / F2 / F3, light B, with the real R1 HUD strips; cyan = HUD-free area, amber = measured factory rect |
| [sheet-landscape.png](sheet-landscape.png) | V02: landscape F1L with the wider plate and the real R1 landscape HUD |
| [sheet-local-light.png](sheet-local-light.png), [sheet-pixel-local-light.png](sheet-pixel-local-light.png) | V05, light B: none, 4 point lights, decal pools, both (editor and Pixel) |
| [sheet-blender-vs-unity.png](sheet-blender-vs-unity.png) | Plate consistency: the Blender reference of each light next to the Unity render, same camera |

The single images are in `renders/` (Unity editor, JPEG 90 of the 1080 x 2400 / 2400 x 1080 PNGs) and `pixel/` (Pixel screenshots, 1080 x 2410).
The `×1 ×10 ×60 ×600 Max` bar in the Pixel screenshots is the DevTools time-scale overlay of every `IDLEFACTORY_DEV` build, not part of the study.

## 1. V01 lighting studies

One palette source: [`art-source/f007/spike-d2/gate_a_variants.json`](../../../../../../art-source/f007/spike-d2/gate_a_variants.json).
`gate_a_textures.py` generates from it (no hand edits) a swatch atlas and the three ramps per variant; `D2SpikeBuilder.GateA` builds one material
set per variant from them. Levers used, and only these: key light colour and intensity, the shade floor (fill / ambient term) and rim of the
material, the metal and stone ramp rows (shade band, sheen), and the swatch recalibration. The key direction is D2's sun, locked with machine
yaw 135 for every variant. Emissive is unchanged (shared texture). No geometry change, no bloom, no post-processing, no shader change.

Swatch recalibration: `albedo = saturate(D2 colour, s) x 0.74 x tint / (key colour x key intensity x mean mid/light ramp multiplier)`, so a lit
face shows the D2 colour under the variant's own key, graded by the variant's tint and saturation. The shade band is
`lit mean x shadeRatio x shadeTint`. Clamped channels (albedo above 1): A 0, B 1 (one cell, 3.7 % over), C 0 (`export/gate-a/gate-a-textures.json`).

| Variant | Key (colour, intensity) | Grade (tint, saturation) | Shade band (ratio, tint), floor | Rim, metal sheen | Blender plate (D2_LIGHT) |
|---|---|---|---|---|---|
| A Industrial Daylight | `#fff6ea`, 1.0 | 1.10 neutral, 0.96 | 0.80 (0.96, 0.98, 1.03), floor 0.26-0.29 | cool, x0.4; 1.45 | sun `#fff6ea` 4.4, world `#b9c3d4` 0.85 |
| B Warm Industrial | `#ffe4c4`, 1.0 | (1.10, 1.00, 0.86), 1.15 | 0.64 (0.94, 0.86, 0.86), floor 0.18-0.21 | warm, x0.7; 1.75 | sun `#ffe4c4` 4.0, world `#a8a6b4` 0.75 |
| C Refined Dusk | `#ffd8b4`, 1.0 | (0.95, 0.86, 0.84), 1.22 | 0.52 (0.70, 0.72, 1.00), floor 0.16-0.24 | blue, x1.2; 1.50 | sun `#ffd8b4` 3.8, world `#8a90b8` 0.72 |
| D current (reference) | DuskKeyLight colour and intensity | current spike materials | current | current | sun `#ffe2c0` 3.4, world `#7a7ca8` 0.55 |

Reading: A is light, neutral and low in contrast; B is warm (amber plinth tops and metal, warm-neutral shadows); C is deep with blue shadows and a
cool rim; D is the review-fix look. The D2 toon ramp in Blender maps light to fixed band colours, so the Blender plates differ mainly in the sky and
world tone; the machine look of each variant comes from the Unity side.

Cost of a variant: none at run time (same shader, same texture sizes; a variant is a material swap). On the Pixel, A, B and C measured 2.42-2.47 ms
GPU busy (section 4). In the APK, the four variants add 3 x (256 x 256 atlas + 3 ramps) and one plate each; production keeps one.

## 2. V05 local light (light B, hot running machines: Smelter and Press at slots 0, 1, 4, 5)

| Mode | What | Editor pixels changed | Pixel GPU busy mean / p95 / p99 (ms) | Delta to none |
|---|---|---|---|---|
| none | | | 2.42 / 2.86 / 3.69 | |
| lights | 4 real point lights (`#ff9a50`, 1.1, range 2.6 m, per pixel, no shadows), 1.3 m above the floor in front of the machine | 105,671 | 2.57 / 3.05 / 3.96 | +0.15 mean, +0.27 p99 |
| pools | 4 warm decal pools (`d2spike-pool.png`, 3 x 3 m, alpha 0.75) flat on the ground plane at plinth-top height | 44,093 | 2.52 / 3.02 / 3.69 | +0.10 mean, 0 p99 |
| both | lights and pools | | 2.62 / 3.05 / 3.86 | +0.20 mean, +0.17 p99 |

The real lights reach only the machine meshes: the floor is the pre-rendered plate, so they cannot warm the floor. The pools do exactly that and
nothing else. They need no shader keyword and stay alpha-blended sprites (4 sprites, +8 triangles, no extra SetPass). With 4 lamps, the stepped
`Lift()` of the toon shader blows out the press front at intensity 1.6, and at 1.1 too (the steps quantise). A production lamp therefore needs
a lower intensity or a softer lift. All modes stay at 60 Hz with frame time p99 16.7 ms and no frame ≥ 33 ms.

## 3. V02 camera studies

Editor numbers from `metrics-editor.json` (`D2SpikeBuilder.GateA`). Points use the R1 capture class: 2.6309 px per pt (420 dpi). The HUD-free area
is the R1 unobstructed world rect (portrait y 129-2089, landscape x 197-1925). "Factory" is the screen rect of all 12 bays (1.7 m plinths), the
depot and every visible machine (light B, layout and stages as in the spike).

| Framing | Ortho width, target, ROW | Px per m | Factory share of HUD-free area / of screen | Fully inside HUD-free area | Bay cell (pt) | Plinth (pt) |
|---|---|---|---|---|---|---|
| F0 current | 9.0, (0.62, 5.0), 3.6 | 120.0 | 44.5 % / 36.4 % | no: depot 4 px off the right edge | 91 x 82 | 78 x 39 |
| **F1 width fit (proposed)** | 8.2, (1.10, 5.40), 3.6 | 131.7 | **53.8 % / 44.0 %** | yes | 100 x 90 | 85 x 43 |
| F2 width fit, ROW 3.2 | 8.2, (1.10, 4.87), 3.2 | 131.7 | 49.8 % / 40.7 % | yes | 100 x 80 | 85 x 43 |
| F3 bays first | 7.6, (0.85, 5.40), 3.6 | 142.1 | 58.4 % / 47.7 % | no: silo 8 px left, depot 72 px right cropped | 108 x 97 | 92 x 46 |
| **F1L landscape (proposed)** | 19.0, (2.20, 6.98), 3.6 | 126.3 | **56.2 % / 40.5 %** | yes | 96 x 86 | 82 x 41 |

- **Machines** are 9.7 % larger in F1 than in F0 (131.7 against 120 px per m); the HUD-free area shows the whole factory, which F0 does not.
- **Hit size**: the bay cell (2.0 m x half the row pitch) is the tap target and is ≥ 80 pt in every framing; the plinth alone is 39-46 pt high, so
  a production hit area should be the cell or plinth plus machine body, not the plinth (R1 used 51 pt).
- **The 65 % target is out of reach in portrait without cropping.** The factory is about as tall as it is wide (8.2 m x 8.1 m on screen at ROW 3.6),
  while the HUD-free portrait area is 1 : 1.81. A width fit therefore covers at most about 55 % of it (F1 53.8 %). 65 % needs an ortho width of
  about 6.8 m, which crops about 1.4 m: the depot or an outer bay column. A taller-than-wide layout (for example the depot below or above the
  bays) is a layout and game-design decision, outside Gate A's levers. Landscape is height-limited and reaches 56 %.
- **Static foreground**: F1 leaves 477 px of floor between the factory and the HUD bottom edge (F0 538 px); above the factory the hall and sky
  take 422 px (F0 456 px).
- **S3 overlap into the row behind** (top of the tallest S3 variant above its bay centre, against the front edge of the plinth behind; the tallest
  parts are narrow stacks, masts and silos):

| Family (S3, T3) | Top above bay | ROW 3.6 (F0, F1, F3, F1L) | ROW 3.2 (F2) |
|---|---|---|---|
| Smelter | 2.23 m | 0.85 m into the row behind = the whole plinth depth behind (39-46 pt) | 1.05 m: past the plinth into the machine behind (53 pt) |
| Press | 2.22 m | 0.84 m (99 % of the plinth behind) | 1.04 m (100 %) |
| Miner | 2.24 m | 0.86 m (100 %) | 1.06 m (100 %) |
| Assembler | 1.59 m | 0.22 m (26 %) | 0.42 m (49 %) |

ROW 3.2 makes S3 overlap worse and lowers coverage (the factory gets shorter, the width stays), so it brings nothing in portrait; F1 keeps 3.6.
- **Plate memory**: each plate is 1080 x 2400 (portrait) or 2400 x 1080 (landscape), Android format from the importer `ETC_RGB4`: 1.24 MB on
  the GPU (9.9 MB if it were RGBA32). Landscape needs its own wider plate (+1.24 MB while both are resident, or swap on rotation). The wider landscape plate
  (ortho 19.0 instead of the portrait's 8.2 width) shows the site around the factory instead of side extensions.

## 4. Pixel 11 Pro (Gate A APK, proposed framing F1)

APK `Builds/apk/F007-d2spike-gatea-dev-gles3.apk` (scene `GateA/F007D2SpikeGateA.unity`, built by `D2SpikeBuilder.BuildAndroidGateA`). One APK; the
command file chooses `light=A|B|C|D` and `local=none|lights|pools|both` (`scripts/f007-d2spike/d2spike-phone-run.ps1 -Runs static+B+lights,...`).
Shortened R1 protocol: warm-up 15 s, capture 30 s, cool-down 30 s; 60 Hz fixed, brightness 128, battery saver off; thermal status 0 throughout.
Full table: [`pixel/runs.txt`](pixel/runs.txt).

| Run | Frames (dropped) | Frame p50 / p95 / p99 | GPU busy mean / p95 / p99 (ms) | GPU busy % | SetPass | Triangles | PSS (MB) |
|---|---|---|---|---|---|---|---|
| B, none | 1696 (0) | 16 / 16 / 16 | 2.42 / 2.86 / 3.69 | 14.5 | 5 | 15,134 | 418 |
| B, lights | 1694 (0) | 16 / 16 / 16 | 2.57 / 3.05 / 3.96 | 15.4 | 5 | 15,134 | 422 |
| B, pools | 1693 (0) | 16 / 16 / 16 | 2.52 / 3.02 / 3.69 | 15.2 | 5 | 15,142 | 411 |
| B, both | 1708 (0) | 16 / 16 / 16 | 2.62 / 3.05 / 3.86 | 15.7 | 5 | 15,142 | 411 |
| A, none | 1703 (0) | 16 / 16 / 16 | 2.47 / 2.90 / 3.51 | 14.8 | 5 | 15,134 | 409 |
| C, none | 1696 (0) | 16 / 16 / 16 | 2.47 / 2.92 / 3.68 | 14.8 | 5 | 15,134 | 412 |
| D, none | 1698 (0) | 16 / 16 / 16 | 2.90 / 3.39 / 4.14 | 17.4 | 5 | 15,134 | 408 |

D runs the same shader, geometry and texture sizes as A to C, and the review-fix build measured 2.42-2.50 ms for it. Its 2.90 ms is one 30 s run,
the last of the batch, and needs a repeat before it is read as a cost. The driver's FrameTimingManager GPU field is not usable on this device
(5-14 ms); the Perfetto `gpu_work_period` busy time above is the measure, as in R1.

## 5. Recommendation for the owner page (the owner decides)

- **Light**: show A / B / C side by side (sheet-light-ABCD, sheet-pixel-ABCD). B is the preferred direction and reads warm without new shader cost.
- **Local light**: decal pools under hot running machines are the cheapest (+0.10 ms) and the only option that warms the floor; 4 real lamps
  (+0.15 ms) light the machines but over-brighten at the current toon steps. Both together cost +0.20 ms of a 16.7 ms frame.
- **Camera**: F1 (width fit, ROW 3.6) in portrait and F1L in landscape: about 10 % larger machines, the whole factory inside the HUD-free area,
  54 % / 56 % coverage. 65 % needs a layout decision (section 3) or a crop (F3).

## 6. Reproduce

```
blender -b --factory-startup -P art-source/f007/spike-d2/gate_a_textures.py -- art-source/f007/spike-d2/export/gate-a
python art-source/f007/spike-d2/make_spike_cues.py                      # pool decal
D2_LIGHT=B D2_CAM=1.10,5.40,8.2 D2_ROW=3.6 D2_RES=1080x2400 blender -b --factory-startup -P art-source/f007/spike-d2/d2_spike_plate.py -- art-source/f007/spike-d2/export/gate-a/plates/F1-B
#   (one plate per study, see gate_a_variants.json framings; D2_SPIKE_REF=0 skips the Blender reference)
Unity -batchmode -executeMethod IdleFactory.DevTools.SpikeD2.Editor.D2SpikeBuilder.GateA          # needs Assets/csc.rsp with -define:IDLEFACTORY_DEV
python art-source/f007/spike-d2/compose_gate_a.py --jpeg
Unity -batchmode -executeMethod IdleFactory.DevTools.SpikeD2.Editor.D2SpikeBuilder.BuildAndroidGateA
```

Provenance: the plates record the D2 source hash, light, camera and row in `export/gate-a/plates/<study>/d2-spike-plate.json`; the variant
textures record generator, inputs (sha256 of LF bytes), license and transformation in `export/gate-a/gate-a-textures.json`. The plate PNGs and
Blender references are not duplicated under `art-source` (see its `.gitignore`); the plates are committed as their Unity copies in
`Assets/IdleFactory/DevTools/SpikeD2/GateA/Plates/`. Logs: `test-results/d2spike/gatea4.log`, `build-gatea.log` and `pixel-gatea/` (local, not committed).
