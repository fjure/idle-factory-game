# D2 "Industrial Diorama Refinement": what changed, and how it would be built

Status: **concept for the owner's judgement, 2026-12-16.** It builds on [../r1-1/D-concept.md](../r1-1/D-concept.md); the rules there still apply unless this file replaces them. No asset production or implementation starts before the owner approves a D2 visual reference (T690).

## 1. Answers to the owner's criticism of D

| Criticism of D | What D2 does | Where to see it |
|---|---|---|
| Still a board with 12 positions | The 3D site carries the plant: aisles with utility channels, a spine into the depot, a back walkway, a pipe bridge, the hall facade, masts, a tank, and the lower hall with its sawtooth roof. Occupied bays have no pad; the machine stands on a light concrete plinth that belongs to the floor. | `d2-full-world-only.png` |
| Dark square bases dominate | No dark pads. Occupied: a light plinth. Free: an open pit with the game's dashed "+" marker. Locked: a blue-grey tarp with sandbags and the game's padlock badge. | `d2-early.png` |
| Environment flatter than the machines | The environment is modelled in 3D with the same camera, toon ramp, light and materials as the machines | all scene images |
| Placeholders | The pipe bridge has portal frames, flanges and four lines; the masts are lattice towers with lamp heads; the depot is a rack hall with a gantry crane | `d2-full.png` |
| Too grey and monotone | Teal-grey epoxy floor, warm concrete plinths and yard, family colours (Miner teal, Press steel blue, Smelter dark iron with brick and copper, Assembler cream with copper robots), warm lamp pools, a dusk sky | all |
| Inconsistent perspectives and quality | One orthographic camera at 30° elevation, as in the game (cell height = half the cell width); machines turned 45° as in the game; one toon ramp for everything | all |
| Lower area lacks character | The lower workshop hall seen from above: sawtooth roof with glazing, some bays lit, vents, AC units, cable drums, a transformer, and a fixed jib crane. No vehicles (World Bible §4). | `d2-full.png` |
| Stages not impressive | Every stage changes the geometry: see section 2 | `d2-stages.png` |

## 2. Machines

Shared rules:
- Each stage keeps the 2 m bay.
- Plinths are 1.62 m and aligned to the grid; machines stand at 45° on them.
- Hit areas stay per bay. In the full-build view the bay is 82 pt wide and 82 pt per row (`render/scene-*-layout.json`), so ≥ 44 pt holds with room to spare.
- Stopped machines turn their work lamps and glow off and keep their tools still (`d2-running-vs-stopped.png`).

| Machine | Stage 0 | Stage 1 (level 10) | Stage 2 (level 25) | Stage 3 (level 50) |
|---|---|---|---|---|
| Miner (drill tower) | Skid with a lattice tower, sheave, drill string, rotary head and engine house | Taller braced tower, twin hydraulic rams, bigger engine with second exhaust | Drill-floor platform with railing, ore hopper with chute, winch drum | Headframe: rear A-legs, big sheave wheel, winding house, work lamp |
| Smelter (furnace) | Brick furnace with buckstays, glowing fire mouth, stack with hood cap, tap pot | Arched roof, charging hopper with skip rails | Banded shaft furnace on a cast-house base; downcomer, dust catcher, glowing tap runner and ladle, bustle ring | Plus hot-blast stove, top platform with railing, work lamp |
| Press (portal) | Portal with crown, ram and side flywheel with belt motor | Twin hydraulic cylinders on the crown, hydraulic line | Heavier columns, tie rods, guard bands, feed rollers | Hydraulic power pack, light-curtain posts, crown walkway with railing |
| Assembler (station) | Bench with one gantry axis, tool head, parts tray | Second axis and a gripper head | Copper robot arm, rotary table with gear workpiece, cable-chain cabinet | Second robot arm, cell frame with light bar, control cabinet with screen |
| Depot (storage plant) | Rack hall with gantry crane, loading apron, and a fill gauge with 4 segments | — | — | — |

**Depot fill.** It shows the game's 4 states, EMPTY, LOW, HIGH and FULL (`DepotLinkGeometry.FillStateOf`), with 0, 4, 10 and 15 visible pallets and 0, 1, 3 and 4 gauge segments. FULL turns the gauge amber, matching the storage-full warning plate.

**Refinement 2026-12-16 (after T690 interim 2).**
- **Depot:** rebuilt as an automated high-bay store with the rack faces turned to the camera: an intake station (roller conveyor from the spine, transfer table, light curtain), a low and a tall rack block, and a stacker crane in the aisle between them.
- **Materials:** contact shading (AO; in Unity, baked vertex AO), object-space grain (in Unity, a detail swatch), one highlight band on metals (a ramp row), larger bevels, soot and heat tints on the Smelter.
- **Press:** stage 2 adds box-section side frames with gussets and tie rods; stage 3 adds a double crown with 4 cylinders, hoses and a die cushion. The hot workpiece sits in the die.
- **Miner:** the drilling reads through a kelly, a cuttings mound, a spark at the bit and a pipe rack.
- **Site growth** is keyed to factory level (phase 0/1/2):
  - foundations go from raw concrete with formwork to an epoxy floor, row by row;
  - channels exist only on finished rows;
  - the hall cladding goes from frame and scaffold to clad, with a band;
  - the pipe bridge grows from 1 line to 4 lines plus a cable tray;
  - masts go from 1 to 2 to 4;
  - a maintenance bay appears beside the depot;
  - the lower works grow from a workshop and materials yard to a boiler house with a stack and a link stair, then a sawtooth bay, a transformer compound and a jib crane.
- **Prestige** refines railings, the tank and the facade band.
- **Lower area:** a second, hazy terrace below adds depth.
- **Sky:** a warmer horizon, a haze band, clouds.

The first D2 round is kept in `img/v1/`; `img/d2-v1-vs-v2.png` compares the two.

**Triangles.** Measured in Blender (`render/tiles/tris.json`), including bevels, the blob excluded:

| Model | Triangles |
|---|---|
| Miner stage 0 → 3 | 716 → 2096 |
| Smelter stage 0 → 3 | 340 → 1304 |
| Press stage 0 → 3 | 580 → 1236 |
| Assembler stage 0 → 3 | 322 → 1338 |
| Depot | 640–1692 |
| Maximum (Miner stage 3, tier 3) | 2280 |

All are under the 3,000-triangle budget.

**Finish tiers** (FR-027c, prestige 1/3/6, `FacilityFinishTiers`):
- Tier 0 is primer.
- Tier 1 is paint, with hazard nosing on the plinth.
- Tier 2 is darker enamel, brass trim and plaque, a clad plinth face and brass corner caps.
- Tier 3 adds a stepped plinth with a brass inlay and two brass lamp posts.

**Self-critique.** Tier 2 → 3 is still subtle on the machine itself. Production should add one more machine-specific geometry change per family for tier 3, for example a clad engine house on the Miner or a polished stove dome on the Smelter.

## 3. Site

- **Slab.** A teal-grey epoxy work floor inside a warm concrete yard, with a steel or brass nosing.
- **Aisles.** Each aisle between rows (1.6 m) carries a grated utility channel with a copper and a steel line, plus painted walking lanes.
- **Connections.**
  - Each occupied bay has a short stub to its aisle.
  - One covered spine runs along the depot side into the depot.
  - Nothing links one machine to another (FR-024).
- **Behind the grid.**
  - A back walkway with railing.
  - A pipe bridge on portal frames.
  - The hall facade with roller doors and door lamps.
  - A low, unlit distant skyline (World Bible §11).
- **Masts.** Two to four lattice masts. Their lens is emissive and their floor pool is a decal, so they use no real light.
- **Real lights.** At most 4 point lights, at running machines.
- **Ore vein.** A rock outcrop with an ore seam at the left edge, with no link to the Miners.
- **Growth with existing state only:**

| State | What it drives |
|---|---|
| Factory level | Unlocked bays (pit vs tarp) |
| Machine level | Stages |
| Prestige | Finish tier on plinths, railings and the tank |
| Depot fill | Pallets and the gauge |
| Site phase | The pipe bridge reaching the depot, the number of masts, cable drums on the yard edge |

The site phase is presentation data keyed to factory level, so it is no new save data. The tarps in the early view say "not yet" without a single extra rule.

## 4. Camera and layout (proposal, needs the camera tests)

- **Row pitch.** It is 1.8 × the column pitch (R1: about 1.54) and gives tall stage-3 machines room.
- **Size.** Cells are 82 pt wide (R1: 80 pt) and rows 82 pt apart (R1: about 62 pt).
- **Fit.** The whole loop (vein edge, 12 bays, depot) fits the emuP portrait view.
- **Card open.** The same scale (no zoom-out) fits all 12 bays above the card, with the selected stage-3 Smelter framed.
- **Still to verify** in T693 and T697: landscape, 640 × 360 at 200 %, SC-004 and SC-006. This is a layout change against R1 and needs `CameraScaleModel` and `ContinuousCameraEnginePlayTests` to pass.

## 5. Feasibility

Labels: **[P]** proven in the repo or measured; **[E]** estimated; **[X]** experimental, needs a spike.

- **Machine meshes [E].** Up to 2,280 triangles [P], with one toon-ramp material [P, `F007CToon`].
  - The concept uses about 25 flat colour materials. In production they become swatches in one albedo atlas plus ramp rows, as the current pipeline already does (`c_machines_build.py`, one material per prefab).
  - Stages and tiers are pre-built child nodes toggled with `SetActive`, never `Configure` (D-concept §4, hitch rule) [X, spike S3].
  - Animated parts: drill head, ram, flywheel, robot arms and gantry carriage map onto the existing `Carriage`/`Spinner` node pattern. The robot arms need a third pivot type [X].
- **Environment as pre-rendered sprites [E].**
  - The site is rendered from Blender with the same camera into the existing sprite atlases. Baked shadows and AO are allowed there, because they are static.
  - Machines keep blob shadows only.
  - **Cost:** more and larger sprites, so higher overdraw and memory. Spike S2 decides: GPU ≤ 3.3 ms, overdraw ≤ 2.7 at fit, PSS ≤ +3 MB.
  - **Risk:** the camera must keep the fixed projection, or the sprites stop matching the 3D machines. A free zoom is fine; rotation is not.
- **Light [P].**
  - The 4 real lamps follow the existing `LampAllocator`.
  - Pools and mast glow are decals.
  - No bloom, blur, SSAO or real-time shadows.
  - The sky is a gradient sprite.
- **Unity proof.** None yet. A limited feasibility study is the next step (section 6).

## 6. Next steps (no new task IDs until the owner decides)

1. **Owner judges D2** (T690).
2. **Limited Unity feasibility study** (the owner asked for one if the rules allow it).
   - Export 2–3 concept machines through the art pipeline onto the shared swatch atlas and `F007CToon`.
   - Show them with one pre-rendered environment sprite in a DevTools spike scene, rendered by the real Unity renderer.
   - Measure triangles, SetPass and the stage toggle.
   - This is a spike, not production; it uses the `unity` and `gpu` leases and changes no game scene.
3. **If D2 is approved:**
   - The R1.1 split from D-concept §5 stays.
   - T694 builds the site base from pre-rendered D2 sprites.
   - T667 (Art Bible v2) records the D2 shapes, palette and stage rules.
   - T676 and T677 build stages and tiers by the D2 designs.
   - T678 builds the depot plant.
   - T679 builds the pipe bridge, masts, tank and the lower hall.
