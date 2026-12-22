# F007 Art Bible v2

**Status: Draft, not frozen; needs owner sign-off (T669).**

**Version**: `F007-AB v2.0-draft` (major version over `F004-PAB v1.1.2`, FR-033). Author: Art Director author session, T667, 2026-12-22. The author does not approve this document; an independent Technical Art review checks every checker first.
**As-built reference**: commit `89a67a1a`. "As built" means "in the game at that commit". It is never an owner approval.
**Base**: [`F004-art-bible-v1.md`](F004-art-bible-v1.md) ("v1"), left unedited. v1 rules that stay are cited by section, not repeated. v1 governs shipped assets until this version is signed (FR-017).
**World rules**: [World Bible v0.3](../world/world-bible-v0.3.md); its v0.4 draft is signed together with this document.

## 0. How to read this

| Mark | Meaning |
|---|---|
| **[OA]** | Owner-approved. The owner said or picked it; the source follows. |
| **[AD]** | Agent default or as-built agent choice. The owner may veto it. |
| **[P]** | Proposal of this draft. Not binding before T669. |

Numbers are **measured** (method in section 13) or **authored** (read from a file). Every rule names a checker: a test, a script or a named review. "Review: AD" is an Art Director review in a fresh session. "No check yet" is an open defect of this draft (section 12).

Short source names, all under `specs/007-stylized-industrial-visual-reboot/`: *OC* = `reviews/owner-checkpoints.md`; *DD* = `reviews/direction-decision.md`; *spec D-stages* = `spec.md`, "Agent-decided defaults (build-out stages of the 3D machines, 2026-12-22)"; *m5* = `mockups/m5-stages/`. *X* = branch `claude/f007-x-holistic-exploration` (`e499e4a1`), folder `x5/`; X records are not on this branch.

## 1. Direction

| Id | Rule | Mark and source | Checker |
|---|---|---|---|
| DIR-1 | A stylized industrial miniature world: large characteristic machines, warm evening mood, industrial background, stylized shapes | [OA] OC "R1 verdict (T665)" | Review: AD, SC-002 rubric |
| DIR-2 | "Stylized Industrial 3D": chamfered edges, distinct steel, iron, copper and concrete, subtle wear, controlled highlights, contact shadow. No photorealism | [OA] OC "T690 interim 2" | Review: AD |
| DIR-3 | D2 "Industrial Diorama Refinement" is the binding foundation. Its machine geometry is approved; the T690 record leaves presentation, lighting and framing open | [OA] OC "T690 decision" | Review: AD against `mockups/d2/` and *m5* |
| DIR-4 | Strong, saturated colours and a wide palette | [OA] DD "clarification of the reference" | Section 4 |
| DIR-5 | No visual overload, glaring neon, needless particles or permanently blinking hints | [OA] OC T665 | Review: AD, UI/UX |
| DIR-6 | The reference game named by the owner stands for qualities only. Copy no art, layout or branding | [AD] DD parent note; FR-007 | Review: AD |

Visual references, in order of authority: `m5/stufen-D.jpg` (Miner and Smelter stages, [OA] "Ja, so bauen", 2026-12-22), then the D2 images, then the R1 pick (`mockups/r1/R1-chosen-phoneP.png`, "V2 aber die Lichter von v1") for the ground and dusk mood. `m5/stufen-D-2.jpg` (Press, Assembler) is an agent design [AD]. `m5/im-spiel.jpg` is as-built evidence, not a target.

## 2. Projection, camera, screen classes

| Id | Rule | Mark and source | Checker |
|---|---|---|---|
| CAM-1 | The game is portrait only on phone and tablet. No art, framing or evidence is made for landscape | [OA] OC "portrait only", 2026-12-17; FR-011b | Orientation lock in player settings; Review: UI/UX |
| CAM-2 | Classes: emuP 1080 x 2400, tabP 1600 x 2560, phoneP-card 720 x 1280 with the card open (100 % and 200 % text) | [AD] spec, portrait-only defaults | Capture matrix (T682) |
| CAM-3 | Orthographic camera, ground elevation 30 degrees | [AD] as built; spec D2 default | `F007-C.asset` `meshDepth`; `CoreGameFoundation.unity` adapter |
| CAM-4 | The projection stays isometric unless the owner approves a change | FR-015 (requirement) | Review: AD. **Not met as built, see below** |
| CAM-5 | Default view shows the vein, all 12 locations and the depot | [OA] DD Q2 and condition 6 | `F007ShippedLookSceneTests` checks the 12 locations only; the vein and depot have no check yet |
| CAM-6 | Continuous zoom. No whole-number pixel scale; v1 section 4 is retired | [AD] direction brief 4.1 | `ContinuousCameraTests` |
| CAM-7 | A location's tap height is at least 44 pt in the default view | FR-036 (requirement) | `ContinuousCameraEnginePlayTests`; UI/UX review on all three classes |
| CAM-8 | The machine-area factor is at least 2.0 against F006, at half build-out too | [OA] OC T665 question 1 | SC-004 measurement (T682); not yet measured on the current machines |

**Turn of the machines, open decision.** The approved picture shows the machines at 45 degrees. As built they are turned to face the camera (`yawDegrees` 180, on straight pads), while the depot is still drawn at 45 degrees (`yawDegrees` 225). Two views therefore stand side by side, and T690 had already criticised inconsistent perspectives.

- CAM-9 **[P]**: machines, pads and depot share one yaw. Which one is owner question 1 (section 12). Checker: yaw of the adapter equals `meshDepth.yawDegrees` of the profile. No check yet.

**Row spacing, open decision.** As built the pitch is 2.917 x 2.25 world units (authored, `F007-C.asset`). At this pitch, stage-3 machines cover the working parts of the row behind (`m5/im-spiel.jpg`, right). The Gate A default was a wider row [AD]. No value is frozen here; the owner decision is pending (question 2).

## 3. Light and shading

| Id | Rule | Mark and source | Checker |
|---|---|---|---|
| LGT-1 | Warm dusk: "V1's lights", meaning warm key light, lamp glow and dusk sky | [OA] OC T654; dusk kept at T665 | Review: AD |
| LGT-2 | Exactly one directional light, from the screen left at 40 degrees elevation, hue 40, saturation 0.16, intensity 1, no shadows | [AD] `DuskKeyLight` | `F007ShippedLookSceneTests` (one key light); values by review |
| LGT-3 | Machines use one shader, `IdleFactory/F007/Baked`. Relief, ambient occlusion and edge wear are baked into the textures | [AD] shipped; look "R3-blob" recorded as owner-approved in *X* `closure/F007-CLOSURE-REPORT.md` DOD-05 | `F007MachineAssetsTests`; Review: Technical Art |
| LGT-4 | Contact shadow is one soft blob under the ground plate. No real-time shadow | [AD] same record, ADR-002 | Prefab has `BlobShadow`; Review: Technical Art |
| LGT-5 | All machine materials share the shading values below. Only `_TopLight` may differ per family | [P] from the as-built files | Material comparison; no automated check yet |
| LGT-6 | At most four real lamps. Light is constant while on: no pulsing or flicker | [AD] `LampAllocator`, `LampPool`; WB 14 | Review: Technical Art |
| LGT-7 | Glow appears only at hot work, lamps and lit windows of a machine | [P] | Review: AD |
| LGT-8 | A stopped machine is visibly dark: lamps and glow off | [OA] OC "T690 decision" V03 and V05 for distinguishable states and light at running machines; [AD] the exact form | **Not built**: nothing in the game code changes the glow. T676 |

As-built machine material values (authored, `Art/F007/Materials/`, colours 0 to 1):

| Property | Value |
|---|---|
| Wrap / shadow lift / rim / specular | 0.45 / 0.32 / 0.25 / 0.60 |
| Sky and ground fill | (0.66, 0.66, 0.70) and (0.42, 0.36, 0.31) |
| Rim, shadow tint | (1, 0.86, 0.66) and (0.62, 0.56, 0.66) |
| Glow tint, strength | (1, 0.72, 0.36), 1.2; ground plate 0 |
| `_TopLight` | Miner, Smelter, ground plate (0.30, 0.24, 0.16); Press, Assembler, Depot (0.14, 0.12, 0.10) |

The "R3-blob" record also includes painted light pools on the floor. Their textures are in the project, but no scene, prefab or material uses them.

**Outline.** Machines have no drawn outline; shape reads by value, bevel and rim light. v1 6.1 is retired for 3D machines. Reason: an outline was a pixel-art rule and the approved picture has none. [P]. Signs keep their dark outline (section 8). Review: AD.

**Renderer.** The factory camera uses the Universal Renderer (index 1); the 2D Renderer stays the default. Gamma colour space; HDR, MSAA and post-processing off. [AD] plan PD-R1, valid once its review passes. Checker: `RenderPipelineConfigurationTests`.

## 4. Colour

### 4.1 Material palette (machines)

"Base" is authored in the model source (`x4_blender.py`). "In the texture" is the measured median, with the 10th to 90th percentile, over the 17 baked machine textures and the ground plate.

| Material | Base | In the texture | Range | Use |
|---|---|---|---|---|
| Teal paint | `#2f7d76` | `#2c766f` | `#286963` to `#2e7c75` | Lead colour of rebuilt bodies (section 5) |
| Cream paint | `#e4d2aa` | `#d9c7a2` | `#c9b996` to `#e4d2aa` | Roofs, tower legs, caps |
| Brass | `#c99640` | `#b88a3b` | `#a57b35` to `#c89747` | Bands, railings, fittings |
| Steel | `#8d9298` | `#83888d` | `#75797e` to `#969a9e` | Cylinders, tanks, table tops |
| Dark steel paint | `#3e4249` | `#3d4043` | `#33383c` to `#424449` | Bases, skids |
| Iron | `#4b4643` | `#4a4440` | `#423e3a` to `#515050` | Frames, furnace shell |
| Concrete | `#978b7d` | `#9d907d` | `#9a8e7b` to `#9e917e` | Footings |
| Ground plate | `#857a6f` | `#867a6d` | `#83776b` to `#887c70` | Plate under every machine |

Copper (`#b96a3d`), brick (`#a8583d`) and ore (`#7d4b30`) are authored bases only: the measuring method cannot separate them reliably from their neighbours in the texture.

| Id | Rule | Mark and source | Checker |
|---|---|---|---|
| COL-1 | New machine art uses the materials of the model source. A new material needs a new version of this document | [P] | Source diff; Review: AD |
| COL-2 | The texture median of a listed material stays inside its range above | [P] | The method of section 13; no automated check yet |
| COL-3 | Steel is cool grey to slightly bluish; iron darker and rougher; copper warm and muted; concrete lightly textured; teal stays the characteristic paint; bare metal shows at edges | [OA] OC T665, R1.1 section 2 | Review: AD; SC-005 (at least 8 of 10) |
| COL-4 | The 48-colour palette, hard ramps and "no gradient" rules of v1 (5, 6.2, 6.3) do not apply to F007 world art; they stay for kept F004 art | [P]; reason: baked textures are continuous | Review: AD |

**Known gap between picture and game.** Median on screen, measured:

| Surface | Approved picture | Real scene |
|---|---|---|
| Teal door of the Miner house | `#146e6d` | `#17372e` |
| Cream roof of the Miner house | `#cfc6b5` | `#fff8b8` |

The teal turns almost black-green and the cream turns pale yellow, although the textures are right. The view angle differs too, so part of the gap is the turn of the machine. COL-5 **[P]**: at equal pose, the lit teal and cream in the real scene must be recognisably the colours of the approved picture; tolerance to be set at T669 from a corrected capture. Checker: Review: AD, side by side.

### 4.2 Site colours

Measured in the real-scene frame; Y is relative luminance.

| Surface | Colour | Y |
|---|---|---|
| Deck | `#787273` | 0.173 |
| Outer ground | `#3f3343` | 0.038 |
| Sky, upper part | `#382e48` | 0.033 |
| Sky, horizon | `#e28c67` | 0.361 |
| Locked pad | `#423f49` | 0.052 |
| Lines to the depot | `#da912a` | 0.353 |

| Id | Rule | Mark and source | Checker |
|---|---|---|---|
| COL-6 | Warm deck, warm darker outer ground, dusk sky. No black void | [OA] OC T654 for the look; [AD] numbers, `C.md` section 20 | `mood_anchors.py` (T670, not built yet); Review: World Designer |
| COL-7 | Lines to the depot: 2 to 3 visible main runs in muted matte copper, never brighter than a problem sign | [OA] OC T665 question 2 | **Not met as built**: one bright amber line per machine. T692, T678 |
| COL-8 | Starting limits for these lines: saturation at most 0.45, value at most 0.55 | [AD] spec, R1.1 defaults | Pixel sample. As built: 0.81 and 0.85 |
| COL-9 | Saturated amber and red belong to signs. No large world surface uses them | [P], from the R1 salience review | Review: AD, FR-029 |

## 5. Machines and build-out stages

### 5.1 Rules

| Id | Rule | Mark and source | Checker |
|---|---|---|---|
| MCH-1 | Four stages per type: start, level 10, 25, 50. The stage follows the current level and drops back after a prestige | [OA] FR-027a; spec sessions 2026-11-27 and 2026-11-29 | `F007MachineStageTests`, `BuildOutStageTests` |
| MCH-2 | Mix of B and C: the machine gets taller at every stage and has a new main body from level 25 | [OA] 2026-12-22, *m5* README | `F007MachineStageTests` (height grows) |
| MCH-3 | Every speed milestone a later feature makes reachable gets a stage for every type, in that feature | [OA] standing rule 2026-11-29 | Review: Product, AD |
| MCH-4 | Two different types share at most 70 % of their silhouette, over every stage, without the common ground plate and shadow | Limit: SC-003; leaving out the plate [AD] spec D-stages | `F007MachineStageTests`. Worst measured pair: 0.687 (Assembler stage 3 / Press stage 0) |
| MCH-5 | No machine is taller than the reserved height of 4.3 units | [AD] `meshDepth.maxMeshHeight` | `F007MachineStageTests` |
| MCH-6 | A new part must show what the machine does. Four boxes in different colours fail | FR-020, FR-021 | Review: AD; SC-003 blind naming |
| MCH-7 | A stage never closes the view of the work area: drill, fire door, ram, tool arm | [P], from the rework noted in the *m5* README | Review: AD in the real scene |
| MCH-8 | The stage switch is immediate; the existing upgrade effect marks it | [AD] spec D-stages | Review: UI/UX |

### 5.2 Silhouette marks per stage

Heights in world units, from the test log. Miner and Smelter: [OA] `stufen-D.jpg`. Press and Assembler: [AD] `stufen-D-2.jpg`; no owner word is recorded for these two.

| Machine | Never lost | Start | From 10 | From 25 | From 50 |
|---|---|---|---|---|---|
| **Miner** | Tower with a copper wheel on top; house with a round cream roof beside it | Cream four-leg tower, teal house, ore on the ground (2.69) | Taller tower, second copper exhaust, pipe rack (2.99) | Teal A-frame, larger wheel, ore bowl on legs (3.15) | Work deck with railing, second roof, copper winch drum (3.68) |
| **Smelter** | Round furnace, one tall stack, glowing door, ladle | Brick dome, bent stack, hand bellows (2.87) | Charging bowl with ladder (3.17) | Dark cone on a brick base, straight stack, hot-blast stove instead of bellows (3.63) | Gallery with brass railing, taller stack and stove (4.07) |
| **Press** | Open portal, ram in the middle, hot plate | Dark portal, one steel cylinder, side flywheel (3.15) | Taller cylinder, copper bottle, brass plates (3.22) | Four steel columns, teal and cream head, two cylinders (3.31) | Three cylinders, walkway, tank (3.43) |
| **Assembler** | Round arch over a bench, brass tool arm | One dark arch, bench, cabinet (2.26) | Cable reel, parts bins (2.50) | Double teal arch, cream cap (2.68) | Cabin and jib crane with copper reel (2.94) |

The Press grows only 0.07 from start to level 10. Review: AD must confirm that this step is visible at the default view. [P]

### 5.3 Finish tiers (prestige)

- MCH-9: a finish tier follows the prestige count and survives the reset. Materials, trim and some structure change. Tier and stage combine freely. [OA] FR-027c, spec session 2026-11-27 (O-3). Checker: `FacilityFinishTierTests`.
- Thresholds are 1, 3 and 6 prestiges. [AD] `FacilityFinishTierSettings.asset`
- **Not built on the current 3D machines.** Only a site patch follows the tier. The D2 tier pictures are a concept. No tier rule is frozen here; a picture goes to the owner first (question 4).

### 5.4 Depot

- MCH-10: the depot becomes an automated storage plant with depth, material intake, visible pallets, a stacker crane and an exact fill display. [OA] OC "T690 interim 2". Checker: Review: AD; fill states against `DepotLinkGeometry`.
- **Not built.** The game draws the earlier open bin with four fill looks. A separate 3D depot model (`F007_depot.prefab`) is connected but never shown. T678.

## 6. Environment and boundary

| Id | Rule | Mark and source | Checker |
|---|---|---|---|
| ENV-1 | World sprites: 96 pixels per unit, bilinear | [AD] `F007-C.asset` | `F007ImportRulesTests`, `F007CEnvironmentTests` |
| ENV-2 | Each decorative part has a stated industrial purpose and covers no machine, sign or tap area | FR-023, FR-025 | SC-007 review: World Designer |
| ENV-3 | Nothing suggests transport between machines. Floor channels show no rollers or motion | FR-024; [OA] OC "T690 decision" V04 | Trace test; Review: World Designer |
| ENV-4 | Occupied, empty ("build here") and locked locations differ by shape and value, not only by colour | DD condition 5 (parent-set) | Grayscale check; Review: UI/UX |
| ENV-5 | Background stays below the machines in salience: flat skyline, unlit, no vehicles, no signs | WB v0.3 section 11; spec R1.1 defaults [AD] | Review: AD |
| ENV-6 | Environment and machines share one view, light and quality level | [OA] OC "T690 interim" (criticism of D) | Review: AD. **Not met as built** (CAM-9, flat sprites next to 3D machines) |
| ENV-7 | The site grows visibly with existing game states only | [OA] OC "T690 interim 2" | `F007ShippedLookSceneTests` (site stage) |
| ENV-8 | The lower screen area gets varied, asymmetric industrial architecture, no repeated saw-tooth roof | [OA] same | **Not built**; Review: AD |
| ENV-9 | At fit-all with no panel, at most 10 % of the safe area is neither world nor interface | SC-006 | SC-006 measurement (T682); not yet measured on this build |

As built: riveted deck, kerb, wall, buttresses, gantry with lamps, tank, conduit, walkway, rail, drain and dusk skyline as sprites. Workshop buildings, pipe bridges, masts and channels of D2 are not built.

## 7. Motion

| Id | Rule | Mark and source | Checker |
|---|---|---|---|
| MOT-1 | **Reduced motion is a full stop.** Every machine and decoration holds its rest pose; signs stay readable | FR-030, SC-010 | `SiteReducedMotionTests` (sprites and earlier meshes). The current 3D machines need their own case |
| MOT-2 | A stopped machine stands still | [OA] OC T665, R1.1 section 4 | `F007ShippedLookSceneTests` |
| MOT-3 | Calm pace, somewhat slower than before | [OA] DD clarification, T665 | Owner on the Pixel (T699) |
| MOT-4 | Machines of the same type run slightly out of step | [OA] OC T665, R1.1 section 4 | **Not met as built**: all use the same time and phase. No check yet |
| MOT-5 | Motion is rigid: turning, swinging, pumping parts. It never changes production speed or shows production that did not happen | FR-031; [OA] OC T665 | Determinism tests; Review: Product |
| MOT-6 | At most 3 flashes per second (v1 6.4) | v1, kept | Flash check on the motion clip (T680) |
| MOT-7 | Every part moves in the near and the far model | [AD] as built | `F007MachineStageTests` |

At `89a67a1a` reduced motion still ran the main part at half speed. The full stop exists as an uncommitted fix in the PR 914 worktree; MOT-1 is met only when that is merged.

As-built periods (authored, `F007R3BlobPrefabBuilder.cs`), all [AD]:

| Machine | Main part | Second part |
|---|---|---|
| Miner | Wheel, 5.0 s per turn | Drill, 2.0 s per turn |
| Smelter | Ladle, 2.9 s | Door 2.9 s, bellows 1.5 s |
| Press | Ram, 1.8 s | Flywheel, 3.3 s per turn |
| Assembler | Tool arm, 2.5 s | Spindle, 2.3 s per turn |

These differ from the 1.4 times slower loops set for R1 (Press 2.1 s, Assembler 3.36 s). The owner has judged neither on the phone.

## 8. Signs and state

v1 section 8 stays for the state model and precedence. Its 23-pixel badge look and anchors are replaced by:

| Id | Rule | Mark and source | Checker |
|---|---|---|---|
| IND-1 | **Signs, upgrade marks, lock labels, selection frame and effects are always in front of every machine** | [AD] spec default 2026-12-22; purpose FR-025 | A real-scene test with a tall machine in front. The change is in the PR 914 worktree, not in `89a67a1a` |
| IND-2 | A running machine shows no problem sign | FR-027b | `IndicatorAnchorTests` |
| IND-3 | The shape carries the state; colour, light and motion only support it | FR-027b, FR-028 | SC-008 trials in grayscale and three colour-vision filters |
| IND-4 | A problem sign is 24 pt on screen at every zoom | FR-027b floor; [AD] fixed size | `IndicatorGlyphSizeTests` |
| IND-5 | Glyph against its plate at least 3:1. Lowest measured: 3.9 (missing input) | FR-027b | `scripts/test-art-pipeline.ps1`; `art-source/f007/prototype/indicators/check-report.json` |
| IND-6 | The upgrade mark is smaller (0.78, about 18.7 pt) and calmer than a problem sign | Small and calm: [OA] OC T644, DD condition 1; size [AD] | `IndicatorGlyphSizeTests` |
| IND-7 | The upgrade mark is still clearly an offer: light rim, at least 3:1 against pad and steel | [OA] OC T665, R1.1 section 3 for clarity; [AD] rim value | **Failed in the R1 review** (1.6 to 1.8:1 on the pad); T694 or T674 |
| IND-8 | "Storage full" never looks like an upgrade arrow | DD condition 3 (parent-set) | SC-008 trial |
| IND-9 | Problems are the strongest signal on screen, but signs never dominate the composition | [OA] OC T665; FR-029 | FR-029 salience review |
| IND-10 | A tap selects what the player sees: the machine in front where two overlap | [AD] spec default 2026-12-22 | `OverhangTapTests`; the full-row tap height by UI/UX review |

Plate and glyph colours (measured): missing input `#e8573a`, storage full `#f2b134`, waiting `#6ec1ff`, paused `#d9dde6`, inactive `#8b93a5`, upgrade plate `#566070`.

T667 asks for the older D3 rule (a tap always selects by location cell). IND-10 replaces it where 3D machines overlap; the Technical Art and UI/UX reviews must confirm this.

## 9. Models, textures, budgets

| Id | Rule | Mark and source | Checker |
|---|---|---|---|
| BUD-1 | One machine stage has at most 20,000 triangles in the near model, without the ground plate | [AD] spec D-stages | `F007MachineAssetsTests` |
| BUD-2 | The far model has about 40 % of that | [AD] same | `stages-provenance.json`, `tris.json` |
| BUD-3 | One texture pair of 1024 x 1024 per stage (colour, mask); ground plate 512 | [AD] same | Texture size in the import |
| BUD-4 | Mask channels: specular, gloss, glow, occlusion | [AD] shader, provenance | Review: Technical Art |
| BUD-5 | One material per stage, shared shader. Nothing creates materials at runtime | [AD] spec, R1.1 defaults | Review: Technical Art |
| BUD-6 | World sprite pages: at most 512 x 512, ASTC 6x6, no mipmaps, at most 1 MiB | [AD] as built; page rule FR-032 | `F007ImportRulesTests` |
| BUD-7 | Performance limits are those of **budget set v2** (`reviews/budget-set-v2.md`, T672), by reference | FR-032 | **Does not exist yet** |
| BUD-8 | Pivot at the centre of the ground plate; rows sort by depth, back to front; signs on their own depth | [AD] as built | `C1SortingTests`, `F007ShippedLookSceneTests` |

Triangles (near / far model, from the export records):

| | Start | From 10 | From 25 | From 50 |
|---|---|---|---|---|
| Miner | 16,020 / 6,407 | 17,580 / 7,030 | 14,868 / 5,944 | 16,900 / 6,758 |
| Smelter | 14,948 / 5,976 | 16,848 / 6,736 | 12,688 / 5,072 | 17,400 / 6,958 |
| Press | 6,492 / 2,594 | 7,844 / 3,134 | 10,432 / 4,170 | 14,364 / 5,742 |
| Assembler | 4,484 / 1,790 | 5,724 / 2,286 | 7,568 / 3,024 | 9,752 / 3,898 |

The ground plate adds 2,540 triangles to every machine and has no far model in the prefab.

Known limits until T672: at most 3.5 ms GPU on the Pixel [OA, OC T665]. *X* DOD-08 records an owner exception of 4.0 ms for 12 machines on that phone, measured 3.82 ms. That run used stage-0 machines in a test scene. **No measurement exists with stage 1 to 3 machines.**

## 10. Production route

- PRO-1: models come from committed Blender scripts, then bake, then FBX. Generated pictures are never shipped as machine art. [AD] as built. Checker: `art-source/f007/production/machines/stages-provenance.json`.
- PRO-2: every asset records source, licence, tool version, steps, brief and hashes, and cites this version once signed. FR-034; v1 section 15 stays. Checker: provenance tests; release check (T673).
- PRO-3: the producer never approves the asset. Review in the real scene at the default view, not only in Blender. FR-034; second sentence [P]. Checker: review record.
- PRO-4: regeneration tolerance is set by T670. No value yet.
- PRO-5: a new family starts with 2 to 3 pictures for the owner. [OA] AGENTS.md "Mockups before building", 2026-12-11. Checker: *mockups* folder.

## 11. Supersession and migration

### 11.1 v1 sections [P]

| v1 section | In v2 |
|---|---|
| 1 Principles | 1, 4 and 5 kept (glance, checkable, no self-approval); 2 and 3 replaced by sections 1 to 3 |
| 2 Projection and light, 3 Density and canvas, 4 Scale and zoom | Replaced by sections 2, 3, 9. All landscape rules dropped (CAM-1) |
| 5 Palette, 6.1 Outline, 6.2 Ramps, 6.3 Dithering | Replaced for world art by sections 3 and 4; kept for kept F004 art |
| 6.4 Animation | Flash limit kept; frame loops replaced by section 7 |
| 6.5 Noise limits | Silhouette limit kept (MCH-4); pixel limits retired for world art |
| 7 Silhouettes | Replaced by section 5 |
| 8 State cues | State model and precedence kept; look, size and anchor replaced by section 8 |
| 9 Contrast and colour vision | Thresholds kept; the declared surfaces become the deck and pads of 4.2 |
| 10 Crisp rendering | Retired for world art (no pixel grid) |
| 11 UI and fonts | Kept |
| 12 Routes, 14 Tool pins | Section 10 for world art; kept for UI icons and items |
| 13 Anchor sheet | Replaced by the references in section 1 |
| 15 Provenance, 16 Versioning | Kept |
| 17 to 20 (history, open items) | Remain in v1 as history |
| 21 F006 world art | Replaced by section 6; 21.7 depot rules end with T678 |

### 11.2 Asset families [P]

| Family | Decision |
|---|---|
| F004 machine sprites and accents | Replaced (T676 Miner and Smelter, T677 Press and Assembler); retired after T677 |
| F006 floor, foundation, edge, background | Replaced (T675) |
| F004 slot plates, lock labels, selection frame | Replaced (T675) |
| F006 depot and lines to the depot | Replaced (T678) |
| F006 props | Replaced (T679) |
| F006 deposit | Replaced (T675); the F007 vein sprites are already in the look |
| F006 effects | Replaced (T680) |
| F004 badges and upgrade marker | Replaced (T674) |
| F004 boost and Overdrive markers | Kept until T674 decides; no F007 version exists |
| F004 UI icons, item and resource pictures | Kept: interface art; item icons are the next feature ([OA] DD Q3) |
| F007 prototypes A and B, earlier C machine models | Retired (T666) once nothing refers to them; the depot models stay until T678 |

## 12. Open points

Owner questions (plain words; each needs pictures):

1. Should the machines stand at an angle, as in the picture you approved, or face you straight on, as in the game now?
2. Fully built machines hide part of the machine behind them. More space between the rows, or keep it tight?
3. In the game the green is much darker and the cream more yellow than in your picture. We would correct this towards the picture. Agreed?
4. How should a machine look after a prestige? The new machines do not show it yet.
5. When a machine stops, should all its lights and its glow go out?
6. You approved the Miner and Smelter picture. Are the Press and Assembler stages right too?

Already answered but not built: COL-7 (2 to 3 muted copper lines), MOT-4 (out of step), MCH-10 (storage plant), ENV-8 (lower area), COL-3 judged in the real scene.

Defects of this draft: no automated check for CAM-9, LGT-5, COL-2, MOT-4 and MOT-1 on the current machines; T670, T672 and World Bible v0.4 are open; the *X* owner approvals (DOD-05, DOD-08) have no verbatim record in OC.

## 13. How the values were measured

- **Textures.** All 18 `x4_*_baked.png` under `Assets/IdleFactory/Art/F007/` at `89a67a1a`. Each texel was assigned to the nearest base colour in CIELAB (distance below 20); the table gives the channel-wise median and the 10th and 90th percentile in sRGB. Empty texture space and baked shading are included, so texel shares are not screen shares. Similar materials can mix.
- **Real scene.** Median of a hand-placed rectangle in `test-results/f007-shipped/shipped-start.png` of the PR 914 worktree (file of 2026-12-22 16:27, Unity Editor test capture, 1080 x 2400, not a phone; that worktree has uncommitted changes). The test widens the camera, so the frame proves colour, not framing.
- **Approved picture.** Same method on `stufen-D.jpg` (Blender render, JPEG).
- **Signs.** Median opaque colour of each PNG.
- **Heights and silhouettes.** Log and `stage-iou.txt` of `F007MachineStageTests`, latest runs of 2026-12-22 in the same worktree.
- **Not measured here**: phone colours, frame rate, memory, on-screen machine size, dead screen area.
