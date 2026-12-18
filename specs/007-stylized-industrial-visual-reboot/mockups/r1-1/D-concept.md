# Variant D "Living Industrial Diorama": analysis, art concept, feasibility and strategy

Status: **proposal for the owner's T690 decision, 2026-12-16.** Nothing here is approved, and no asset or implementation work starts before the owner decides. The owner page is [variant-d.html](variant-d.html), in German.

## Sources

Four independent read-only reviews were run for this round, each by a separate subagent. None reviewed its own work. The reports are condensed here.

| Lens | Model | Scope |
|---|---|---|
| Art Director | Opus | Mockups, World Bible v0.3, direction C §20, spec FR-020..031, machine build scripts |
| Technical Art | Opus | Renderer, shaders, prefabs, presentation code, tests, `performance-r1.md` |
| Mobile UX | Sonnet | Mockups, layout sidecars, FR-005/011a/022/025/027b/029, SC-004/006/008/010, T692/T693 |
| Game Design | Sonnet | Domain code (`Core/Run`), `iron-factory-content.json`, FR-024/027a/027c/031 |

**Labels used in every image and table:**
- **Paint-over:** Pillow painting on a real R1 Unity capture. It is not a render.
- **Real game model:** a Blender render of the committed game FBX files. Light and ramp are approximated, so it is not a Unity rendering.
- **Concept:** painted additions drawn on top of a real model render.
- No image in this round is a Unity render of D, because nothing of D is built.

## Phase 1: inventory and weaknesses

### Scores, 1 to 5

Each lens scored on its own; the median is reported, and the ranges show the spread. D's scores are **targets for the design, not measurements**. D exists only as paint-overs.

| Criterion | R1 | A | B | C | D (target) |
|---|---|---|---|---|---|
| Visual quality | 2 | 3 | 3 | 3 | 4 |
| Recognisability | 3 | 3 | 4 | 3 | 4 |
| Atmosphere | 3 | 2–3 | 4 | 3 | 4 |
| Machine readability | 3–4 | 4 | 3–4 | 3–4 | 4 |
| Factory character | 2–3 | 2–4 | 3–4 | 3 | 4 |
| Progression display | 1–2 | 1–2 | 1–3 | 2–4 | 4 (needs M5 stages) |
| Honesty to the simulation | 3 | 4 | 2 | 4 | 4 |
| Technical feasibility | 5 | 5 | 3 | 2 | 3 |

### Corrections to the earlier recommendation ("A, with B's loading yard")

The Art Director and Game Design reviews both found problems the first round missed:

- **B's goods wagon on a rail breaks World Bible v0.3 §4.** The site may have no vehicles and no routes that leave it.
- **B's row belts pass several machines on their way to the depot.** That nearly fails the FR-024 trace test, which asks whether a goods path can be traced from machine X to machine Y.
- **C's lit skyline windows break World Bible §11.** The background must stay unlit.
- **"A plus B's loading yard" is too timid for the long-term vision.** It fills the empty lower third and nothing else. The 12 isolated dark squares still read as a game board, the yard never changes with growth, and its signature prop, the wagon, is not allowed.
- **A stays the right base.** Its material and cue fixes are a prerequisite for D.

### Weaknesses by class and priority

Value is high (H), medium (M) or low (L). Effort is small (S), medium (M) or large (L).

| # | Weakness | Class | Value | Effort | Risk |
|---|---|---|---|---|---|
| 1 | Machines stand on 12 isolated square pads with no structural link to each other or to the site | design / composition | H | M (sprites) | Low; the trace test passes when each stub joins one spine to the depot |
| 2 | Growth is visible only through the number of pads. FR-027a/c stages exist in code (`MachineBuildOutStages`, `FacilityFinishTiers`), but nothing outside tests calls `StageFor`/`TierFor`. Only Miner stage 1 and tier 1 exist as models, and tier 1 is a recolour only | missing progression / missing assets | H | L | Med–High: the wiring is new |
| 3 | Silhouettes: the Miner reads as a horizontal crane rather than a drill; the Smelter's pinwheel vent reads as a windmill; the Press reads by its grey colour more than by its open portal | design | H | M | Med: overhang and keep-out (FR-026) |
| 4 | 25–35 % of the portrait height is empty below the plant; tall parts overlap the row above | composition | H | S–M | Low |
| 5 | Saturated cable lines compete with the amber plates; the upgrade chevron reads as scenery | UX | H | S (T692) | Low |
| 6 | Card-open framing leaves about 115 pt of sky above the plant and no room below; PR #910 regression | UX / technical | H | S (T693) | Low |
| 7 | Machines of the same type animate in lockstep; paused machines keep their lamp at 0.4 | technical / honesty | M | S (T695) | Low |
| 8 | Hitch of about 50 ms, 1–2 per minute. A lead: the depot mesh is destroyed and re-instantiated on every change of fill state | technical | H | S–M (T696) | Unattributed until spiked |
| 9 | Foundations, walkways, masts, the depot apron and stages 2–3 for every machine do not exist | missing assets | H | L | Med |

## Phase 2: art concept for D

**Identity.** One continuous concrete-and-steel works floor at dusk, read like a tabletop model. Every location is a purpose-built bay in a shared foundation. Each machine is recognised by its mechanism (drill mast, furnace mouth, press portal, gantry), not its paint. The plant visibly thickens as machines level up and as prestige refines it. Nothing moves between machines; only finished goods arrive at the depot.

### Design rules

These are starting values for Art Bible v2 (T667), reviewed by the Art and Technical Art lenses. HSV gives hue in degrees and saturation S and value V from 0 to 1.

1. **Materials.**
   - Deck concrete: H 20–35, S 0.05–0.10, V 0.55–0.65, varying ±4 % per panel.
   - Foundation: top one step lighter (+0.06 V); sides −20 % V.
   - Steel: H 205–215, S 0.10–0.18, V 0.58–0.70.
   - Iron: V 0.25–0.35.
   - Machine copper: H 22–28, S 0.45–0.55, V 0.70–0.80.
   - Trunk copper: S 0.30–0.42.
   - Teal paint: S 0.40–0.48, with bare steel edges.
   - Hazard stripes: S ≤ 0.5.
   - Background mass: V ≤ 0.20 and unlit.
   - **Only the cue plates reach S ≥ 0.70.**
2. **Foundation system.**
   - The 3×4 block sits on one raised slab with a steel nosing.
   - Each location is a recessed bay inside its own cell, separated by expansion joints of 2–3 pt.
   - The bay states must differ by shape and value, not colour:
     - occupied: a dark recessed inset;
     - build-here: a dashed outline with "+";
     - locked: a hatched inset with a padlock;
     - not reachable: a plain cell.
   - Steps and kerbs never cross a cell.
3. **Trunks.**
   - A covered, grated channel in two row gaps.
   - A short stub drops from each machine to the channel.
   - One spine runs along the depot side.
   - Visible goods only on the last spine segment into the depot (FR-024).
4. **Architecture placement.**
   - Pipe bridge and tank along the back wall only.
   - A maintenance walkway with railing around the left and front slab edges only.
   - At most 4 light masts, at slab corners and beside the depot.
   - Storage only on the depot apron and the lower terrace.
   - **Nothing crosses above the grid interior.**
   - No vehicles, no off-site rails, no gates, no signage, no people.
5. **Plate keep-out.** Each machine has an anchor corner for its cue plates, kept clear by the plate size plus 2 pt. Architecture may be covered by a machine, but architecture never covers a machine, plate, selection frame or hit area.
6. **Salience order.** Problem plates > selection > upgrade plate > machines > architecture > backdrop.
   - Architecture is at least 15 % lower in contrast and saturation than the machines.
   - In a luminance-only view, no architecture pixel is brighter than the darkest problem plate.
7. **Light.**
   - Warm key light from screen-left at 40°; cool fill at hue 218.
   - Shadows fall to the right and down.
   - Contact blob at 0.40 opacity, plus an AO band at −20 % V.
   - Machine work lamps glow only while the machine runs.
   - Site masts use a baked pool sprite, none of the 4 real lights, and stay dimmer than any work lamp.
8. **Depth layers.**
   - L0 sky; L1 unlit skyline; L2 back wall and pipe bridge.
   - L3 the play slab, with the highest contrast.
   - L4 the lower terrace at −25 % V and −30 % S.
   - Depth comes from value and saturation, never from blur.
   - A foreground column at the frame edge is optional (L5, ≤ 6 % of the width). It was left out of the mockup because of the HUD-overlap risk.
9. **Silhouettes.** Each must pass a 64 px flat-black test, and heights must differ by type.
   - **Miner:** an upright drill mast leaning back, so it clears the cue anchor of the location above; a rotating head; a plunging drill string; an engine box.
   - **Smelter:** a squat masonry block; a tapering stack with a hood cap instead of the pinwheel; a glowing mouth band; a tapping spout.
   - **Press:** an open portal, a ram stroke of at least 25 % of its height, and a side flywheel.
   - **Assembler:** the lowest and widest; a bench under an inverted-U gantry and a trolley arm.
10. **Stages** (FR-027a, levels 10/25/50). Footprint, pivot and hit area stay the same; additions only:
    - Miner: mast lamp and canopy; then bracing and hopper; then crown block and catwalk.
    - Smelter: charging hopper; then a second duct and heat shield; then a frame, platform and stair.
    - Press: flywheel guard; then twin cylinders; then guard posts and a walkway.
    - Assembler: a second tool head; then a cable chain and parts racks; then a frame and lamp bar.
11. **Finish tier** (FR-027c, prestige). Materials **and** trim geometry, never colour alone:
    - tier 0: primer and bare concrete;
    - tier 1: paint with bare edges and a painted nosing;
    - tier 2: enamel, brass trim, a plain plaque and tiled walkways;
    - tier 3: clad foundations, upgraded masts and a built-out depot apron.
12. **Motion** (FR-031, honest).
    - Every loop gets a per-slot phase offset of at least 0.25 cycle.
    - Stopped means frozen with the lamp off; Paused also goes to lamp 0, which changes `MachineLampLevel`.
    - Depot intake is driven by real completions.
    - Mast flicker ≤ 2 %; at most one steam puff per running Smelter.
    - Reduced motion stops all of it, and a growth stage must still be recognisable on a still frame.

### Progression ladder

Only existing states are used; there is no gameplay bonus. Sources: `RunState`, `PermanentState`, `MachineStateView`, and `iron-factory-content.json`.

| Rung | Defined by | What the player sees |
|---|---|---|
| Early | Factory level 1 (4 locations), stages 0–1, storage 1–2, prestige 0 | Part of the slab poured, the next row as formwork, bare primer, few lamps, a small depot apron |
| Mid | Factory level 2–3, Press and Assembler present, at least 3 machines at stage 1–2, storage 3 | The full slab, walkways, the pipe bridge, stage additions on many machines, crates on the apron |
| Late | Factory level 4–5, most machines at stage 2–3, storage 4–5, prestige ≥ 1 | Full grid, stage-3 platforms and catwalks, finish-tier trim, tank and masts, a full apron |

**Prestige drops the level-based stages, but the finish tier stays.** A new run therefore reads as "an upgraded works starting over".

The site extent follows the factory level. Stages follow the machine level, the finish follows the prestige count, and crates follow the depot fill. Cash never drives a visual.

## Phase 3: mockups

All files are in `img/`.

| File | What it is | Honesty |
|---|---|---|
| `D-half.png` | Half build-out: 3 rows poured, the 4th as formwork, locked and build-here bays kept | Paint-over of the real `emuP partial` capture |
| `D-full.png` | Full build-out | Paint-over of the real `emuP dense` capture |
| `D-card.png` | Card open, with the selection on location 9 | Paint-over of the `phoneP card` capture |
| `D-detail.png` | Close-up of R1 vs D, plus the real models | R1 crop is a Unity capture; D crop is a paint-over; the bottom row is Blender renders of the game FBX |
| `D-stages.png` | Stages 0–3 and the prestige finish for each machine | Green frame = real model (Miner stage 0, Miner stage 1, Miner tier 1, and stage 0 of every machine); yellow frame = painted concept |
| `compare-full-R1-A-B-C-D.png` | All five variants at full build-out | All are paint-overs of one capture |

**What the stills cannot show:** motion, the phase offsets, the card-open camera move, landscape and 640×360 at 200 % text (D has to be checked there in T697/T698), and performance. Cue plates are pasted back from the real capture, so they are the engine's plates and were not repainted.

## Phase 4: technical feasibility

Labels: **[P]** proven in the repo or measured, **[E]** estimated, **[X]** experimental (needs a spike).

**What exists today:**
- A Forward renderer with no HDR, MSAA, real-time shadows or post-processing [P].
- `F007CToon`: a 4×5 ramp, an albedo swatch atlas, rim and emissive, 2 variants, one material per prefab [P].
- A lit sprite floor [P].
- 4 real lamps, allocated by `LampAllocator` [P].
- Blob sprites under the machines [P].
- 8 sprite atlases, and `SiteArtSet` already has kinds for conduit, walkway, tank, rail, gantry and the T1 patch [P].
- Animation as a pure function of a shared clock, with no per-slot offset [P].
- Stage and tier models in code that are not wired up [P].
- The depot as 4 prefabs, re-instantiated on every swap [P].

**R1 headroom on the Pixel 11 Pro** [P]:
- **GPU 2.97 ms against 3.5 ms, a margin of 0.53 ms; this is the binding limit.**
- SetPass 16 against 50; variants 367 against 490; overdraw 2.13 against 7.0.
- Art 2.3 MB against 8 MB.

| D element | Approach | Cost | Label |
|---|---|---|---|
| Slab, bays, joints, channel, spine | New `SiteElementKind` sprite tiles on the lit floor | +12–24 renderers, overdraw +0.1–0.2 | E |
| Walkway, railing, pipe bridge, tank, masts | Extend the existing Conduit/Walkway/Rail/Gantry kinds; mast glow as a sprite | +10–18 renderers | E |
| Lower terrace | Sprites (T694 scope) | overdraw +0.1–0.15 | E |
| Materials, AO band | Ramp rows and albedo swatches; AO in the swatch or as vertex colour | ~0 ms, variants unchanged | E; S4 spike |
| Warm pools tied to the running state | 4 real lamps plus baked pool sprites whose alpha follows `LampFade` | +12 renderers | E; S5 spike |
| Haze | Baked into the sky and skyline sprites | 0 | P (technique), E (look) |
| Stages 1–3, finish tiers | Pre-instantiated child parts toggled with `SetActive`; ramp or albedo swap per tier | +1–3 draws per machine, 0 SetPass | X; S3 spike |
| Crates following the fill | Children of the depot prefab, toggled | 0 SetPass | X; must not use `Configure` |
| Phase offsets | Per-slot hashed offset in `SlotRenderers.Advance` | 0 | E |

**Overall [E]:**
- About 35–45 new sprites and about 20 mesh parts.
- Renderers about 220–240; SetPass 18–22; overdraw about 2.5–2.7.
- **GPU +0.25 to +0.5 ms, which consumes most or all of the 0.53 ms margin.**
- Art +1–2 MB.

**Not on mobile, with the cheap substitute:**
- Real-time shadows → blob plus baked AO.
- SSAO → AO band.
- Bloom, blur, depth of field → emissive lens plus halo sprite.
- More than 4 real lights → baked pools.
- Normal maps → ramp sheen.
- Depth-based haze → baked haze.

**Hitch rule for D.** No `Configure` rebuild, no runtime `Instantiate` and no `new Material` for any swap of stage, tier, crates or depot fill. Pre-build every child and toggle it, with 0 allocations. T696 runs before any D work.

**Spikes on the Pixel** (dev APK; leases `unity,emulator,gpu`):

| Spike | Pass |
|---|---|
| S1 | T696: at most 1 frame ≥ 50 ms in a 10-minute soak |
| S2 | D density slice at the dense state: GPU mean ≤ 3.3 ms, p99 ≤ 6 ms; SetPass ≤ 24; overdraw ≤ 2.7 at fit and ≤ 5.0 at the cap; PSS ≤ +3 MB; 0 new allocations |
| S3 | Stage, tier and crate swap by toggle: no frame ≥ 33 ms; 0 allocations; variants still 367 |
| S4 | AO and material edit: variants unchanged; GPU ≤ +0.1 ms |
| S5 | Pool sprites: GPU ≤ +0.1 ms |
| S6 | Hit and cue coverage with plinths and masts: 44 pt; `OverhangTapTests` green at 100 % and 200 % text |

## Phase 5: implementation strategy (no new or competing tasks)

**R1.1 (T691–T697, already decided).** If the owner picks D, the T690 pick becomes "A + the D site base". The existing tasks absorb it as follows, with no new IDs:

| Task | What it takes in |
|---|---|
| T691 | A's materials plus the AO band (S4) |
| T692 | Cables become the covered channel with stubs and one spine to the depot; 24 pt upgrade plate |
| T693 | Camera, including the #910 regression |
| T694 | **D's slab, bays, joints, edge walkway and the calm lower terrace with the depot apron, all as sprites.** This replaces B's yard; there is no wagon and no belts along the rows. |
| T695 | Phase offsets, stopped means still, **Paused lamp 0.4 → 0**, which needs a recorded spec note because it changes `LampAllocator` |
| T696 | The hitch, run first; it is spike S1 |
| T697 / T698 | Re-capture and re-evaluation, plus the UX checks listed below; spike S2 is measured inside T698's performance run |

**R1.2 / M5: the existing families take D's rules; no duplicates.**

| Family | Scope |
|---|---|
| T667 Art Bible v2 | Takes the design rules above and the silhouette changes, if the owner agrees |
| T675 | Haze band and background |
| T676 / T677 | Stages 0–3 and finish tiers, including the missing `StageFor`/`TierFor` wiring, done by toggling (S3) |
| T678 | Depot stages, tiers and crates |
| T679 | Pipe bridge, masts, tank, finish-tier site patch |
| T680 | Effects |

Ideas C, D and F from the R1.2 list fall inside these families. Building any of it now in `Prototype/C` would be thrown away at T673, so it is not proposed for R1.1.

**Future features (new mechanics or save data):**
- real conveyors and machine-to-machine logistics (idea A);
- free placement;
- a day/night cycle;
- a growing Office hub;
- a sell or shipping animation tied to a real sell event;
- an industrial UI redesign (idea E);
- a level-100 stage, once level 100 is reachable.

**Additions to T698 if D is picked** (from the Mobile UX review):
1. Blind-name the bay state in grayscale and three colour-vision filters, with at least 6 people; pass at 90 % or better.
2. An overlap test: no architecture over a plate, selection frame or hit rect, for every layout from the sidecar JSON.
3. A luminance salience check.
4. Card toggle ×10 with no drift.
5. Lower-area contrast at least 15 % below the machines, and the Mine button at 4.5:1.
6. A reduced-motion still that still shows the stage.

**Conflicts to settle at the owner decision:**
1. Paused lamp at 0.4 against "stopped is fully still".
2. The 4 depot states against finer crate steps: crates use only EMPTY/LOW/HIGH/FULL.
3. The 12-cell slab against layouts that are not 12 cells (FR-035a): the slab is built from tiles per row, as in the half-build-out mockup.
4. The GPU margin, decided by spike S2.
5. Production D assets wait for Art Bible v2 and its signature (T667, T669).
