# World Bible v0.4

**Version**: `F006-WB v0.4`
**Status**: Draft, needs owner sign-off (T669)
**Owner**: World Designer. The boundaries of v0.3 stay: look and readability rules belong to the Art Director, UI flows to UI/UX, numbers to Game Systems/Economy. This document sets no gameplay number.
**Scope**: Feature 007 ([spec](../../specs/007-stylized-industrial-visual-reboot/spec.md) FR-017, FR-023, FR-024, FR-027a, FR-027c, SC-007; T668; [direction brief](../../specs/007-stylized-industrial-visual-reboot/reviews/direction-brief.md) §4.2). Base: [World Bible v0.3](world-bible-v0.3.md), left unchanged.
**As-built reference**: commit `89a67a1a` (branch state of 2026-12-22). "As built" describes that commit. It is not an owner acceptance: R1.1 (T699) and the final F007 acceptance (T687) are open.

**Marks used**
- **[OA]** owner-approved: the owner said or picked it. The source follows.
- **[AD]** agent default or as-built agent choice; the owner may veto it.
- **[P]** proposal of this draft; not binding until signed (T669).

## 0. What carries over

v0.4 supersedes only what is named here. All other v0.3 text applies unchanged, including what v0.3 itself carries from v0.2. [AD: v0.3 convention]

| v0.3 section | In v0.4 |
|---|---|
| 1 Site concept | Extended by sections 1 to 3 below |
| 2 Name and tagline, 3 Mood, 4 Naming and forbidden terms, 6 Deposit notes, 7 Versions, 12 Grouping | Unchanged. Section 4 below adds three terms |
| 5 Ground, 9 Mood anchors | Partly replaced by section 5 below |
| 10 Infrastructure | Rules stay; trunk depiction and one open conflict in section 6 |
| 11 Background | Exclusions stay; section 7 |
| 13 Stage legibility | Stays; renamed "development stage" (section 3) |
| 14 to 16 (renderability, approval, traceability of v0.3) | History of v0.3; replaced by sections 9 to 11 |

## 1. The site as built

- One neutral starter industrial platform; machines send output to one central depot. No company, planet, people or history. [OA: v0.3 section 15, 2026-11-29]
- The site is a flat paved deck with a kerb, standing on outer ground under a dusk sky with a flat factory skyline. From development stage 1 a yard wall with buttresses, conduit and walkway encloses it; stage 2 adds a gantry with lamps. A tank stands at the back edge. A rail and a drain run along the front. [AD: as built, `SiteEnvironmentPlan`]
- Machines stand on light pads in rows and columns. The depot is an open bin to the lower right that shows empty, low, high or full. Each machine has its own thin line to the depot. [AD: as built]
- The ore vein stays scenery and mining feedback. [OA: v0.3 section 1]
- The game is portrait only; tablets are a wider portrait. No world composition is authored for landscape. [OA: 2026-12-17, FR-011b]
- The default view shows the vein, all 12 locations and the depot (W-03). [OA: direction decision Q2, "1", option "Immer ganze Schleife"]. Not verified as built: T693 is open.
- Warm, credible, lively industrial miniature world that visibly grows with progress; no clutter, no glaring neon, no needless particles, no permanent blinking. [OA: T665 vision, 2026-12-16]
- D2 "Industrial Diorama Refinement" is the binding visual foundation, with conditions (utility channels, environment detail, prestige identity). Lighting and framing are not locked. Most of the D2 environment (workshop architecture, pipe bridge, masts, channels, storage-plant depot) is **not built**. [OA: T690 decision, 2026-12-17]
- Item icons and "cosy" details are out of F007. A cosy detail that is later added still needs an industrial purpose; people, vehicles and signage stay excluded. [OA for the deferral: direction decision Q3; AD for the purpose rule: direction brief 4.2]

## 2. Why machines grow (build-out stages)

- Each machine type has four looks: start, from level 10, from level 25, from level 50. The levels are the speed milestones a player can reach. [OA: 2026-11-29, FR-027a]
- The look follows the current level, so it drops back after a prestige. [OA: O-3]
- A feature that makes a new milestone reachable must add a matching stage for every machine type. [OA: standing rule, 2026-11-29]
- A stage is presentation only: no new reward, value or save data. [OA: FR-027a]
- The switch is immediate; the existing upgrade effect marks the moment. [AD: spec, 2026-12-22]
- World reading: a faster machine is the same machine, visibly built out by the works. Level 10 adds equipment, level 25 rebuilds the main body, level 50 completes it. No narrator, crew or text explains it. [P]

| Machine | Start | From 10 | From 25 | From 50 (fully built) | What it says |
|---|---|---|---|---|---|
| Miner | Light drill tower, engine house, ore on the ground | Second exhaust, spare drill pipe rack | Heavy teal headframe, large wheel, ore bowl on legs | Work platform with railing, raised engine house, winch drum | From a test rig to a permanent shaft head |
| Smelter | Brick kiln, bent chimney, hand bellows, ladle | Charging bowl with ladder | Dark steel shaft on the brick base, hot-blast stove in place of the bellows | Railed gallery, taller stack and stove | From a hand-fed kiln to a furnace plant |
| Press | Single-cylinder portal press | Pressure bottle, stacked plates | Four-column frame, two cylinders | Three cylinders, service walkway, tank | From one stroke to heavy hydraulics |
| Assembler | Bench, one arm under one arch | Cable reel, parts bins | Double arch cell | Cabin and jib crane | From a workbench to an assembly cell |

- Miner and Smelter pictures: [OA: `mockups/m5-stages/stufen-D.jpg`, "Ja, so bauen", 2026-12-22].
- Press and Assembler pictures (`stufen-D-2.jpg`): [AD: agent design after the approval; the owner named both pictures as the binding reference on 2026-12-22].
- "What it says" column: [P]. It is art intent, never player-facing text.
- Every stage keeps the machine recognisable by silhouette and keeps its tap area. [OA: FR-027a] It must not hide another machine's cue or change what a tap selects. [AD: FR-026]

## 3. Three kinds of growth

One thing, one word, for briefs and reviews (not player-facing). [P: applies v0.3 naming rule 3]

| Term | Driven by | Scope | Resets on prestige |
|---|---|---|---|
| **Development stage** (Open deck, Walled yard, Gantry line) | Share of unlocked locations | Site boundary, vein dressing, depot surroundings | Follows the unlocked locations [AD: as built] |
| **Build-out stage** (0 to 3) | Machine level | One machine | Yes [OA] |
| **Finish tier** (up to 4 steps) | Persisted prestige count | Materials, trim, structure on machines, site and depot | No [OA: FR-027c] |

- As built, the finish tier shows only as a site patch beside the depot; machine finishes are open (T676, T677). [AD]
- The site grows only from existing game state: no gameplay bonus, no new save field, no pretended production. [OA: T690 interim 2, "Growth"]

## 4. Exclusions

- All v0.3 forbidden terms and world-art bans stay: lore names, company or planet names, rank and hype words, real brands and places, power, grid, expedition and region words, pylons, power lines, cooling towers, grid hardware, signage and any text in the world, roads, gates, exits, vehicles, people, landmarks. [OA: v0.3 sections 4 and 11]
- Background stays anonymous, unlit, unreachable; the sky is a mood band without sun, moon, stars, weather or day cycle. [OA: v0.3 section 11]
- No photorealism. [OA: T690 interim 2, "Materials"]
- Also excluded from world art and briefs: goods wagons and rail traffic, lit windows in the skyline, and conveyors or rollers on utility channels. [OA for channels: V04; AD for wagon and windows: T689]

## 5. Ground, light and dusk

The dusk mood stays. [OA: 2026-11-27; kept at T665] The owner picked "V2 aber die Lichter von v1": warm saturated floor and pads, warm key light, lamp glow and an orange-to-mauve sky. [OA: T654, 2026-12-11] This leaves several v0.3 anchors. The measured values below come from [C.md section 20](../../specs/007-stylized-industrial-visual-reboot/reviews/directions/C.md). [AD]

| v0.3 anchor | v0.4 | As built |
|---|---|---|
| Ground band Y 0.045 to 0.115, hue 215 to 225 | The **deck field counts as ground** (W-04) [AD: direction brief 4.2]. The band and cool hue are replaced for `starter-platform` by a warm grey-tan deck and a darker warm mauve outer ground [OA: the pick; AD: the numbers] | Deck Y 0.167; outer ground Y 0.038, hue 286 |
| Cool directional key; warm only from lamps | Warm key from the left, cool fill and shadows [OA: V1 light; AD: values] | Key hue 40, fill hue 218 |
| Lamp over ground at least 6:1 | Read against the outer ground; lamp pools carry the deck [AD] | 8.3:1 over outer ground |
| Sky anchors (cool zenith, muted haze Y at most 0.30) | Replaced by the V1 dusk sky; the sky region mean stays at most 0.30 [OA: the pick; AD: the cap] | Band mean 0.21; horizon strip 0.425 |
| Background silhouette Y 0.04 to 0.09 | **Open**, see O-3 | Mean 0.019, foot 0.0115 |
| Void floor Y at least 0.028 | Stays for ground, boundary and sky [AD]; skyline see O-3 | Holds on deck and ground |

- **Lamps (W-05)**: running machines and the gantry show lit warm lamps; a stopped machine is dark. [AD: direction brief 4.2] The lamp is never the only state cue; the indicator glyph carries the state. [OA: FR-027b] As built on the current 3D machines, lamp states are open (T676).
- Lighting studies (daylight, warm industrial, refined dusk) are not decided; a different pick revises this section. [OA: V01, not locked]
- **Ground migration (`starter-platform`)**: deck, outer ground, walls, sky and skyline move from the v0.3 values to the table above; machines, depot, lines and vein are rechecked for readability; the key and the swappable-ground rule are unchanged. [P]

## 6. Lines to the depot and site infrastructure

- Machines link only to the depot; nothing links machine to machine. Grouping never follows the production chain. [OA: v0.3 sections 10 and 12; FR-024]
- **Trunk depiction (W-01)**: static lines to the depot, drawn under the machines, never parallel to a cosmetic run, visible in the default view. [AD: direction brief 4.2; direction decision condition 4]
- **Bundled lines.** Two main runs of three thin copper pipes each, one run per two rows, muted and matte, never brighter than a problem plate. [OA: T665 taste question 2; finalisation brief 2026-12-22 "2-3 bundled copper lines"] Built 2026-12-22.
- **Trace rule for bundled lines**: machines may share a main run that ends at the depot. Every machine has its own branch; no branch joins two machines; no flow, arrow or direction is shown. For branches and every other element the trace test (v0.3 section 10 rule 7) stays "no". [P: wording, owner signs at T669; FR-024 amended to match]
- D2 puts utility channels in the aisles between rows. [OA: D2 with V04: covered trenches, grating, ducts; no rollers or motion] v0.3 rule 4 says a cosmetic run never lies flat between locations. Proposed wording: "A covered floor channel may lie in an aisle if it is flush, shows no flow or motion, does not touch two machines, and reads apart from the depot lines. Otherwise cosmetic runs are wall or frame mounted." [P]
- Every decorative element keeps one purpose line and covers no machine, cue, marker or tap area. [OA: v0.3 section 10 rule 6]
- The beige loading area gives way to subtle industrial floor markings without lettering or arrows: one worn loading bay before the depot and a covered drain across the yard. [OA for the change: T665 taste question 3; AD for the form] Built 2026-12-22.

## 7. Depot and surroundings

- The one central structure is the **Depot**; its capacity is the **Store**; its fill is the Store's fill. [OA: v0.3 naming rule 3]
- Form: a small 3D depot hall with a silo; crates beside it show the fill in three steps. [OA: finalisation brief 2026-12-22, "new 3D depot"; AD for the crates] The stacker crane and pallets of the D2 idea are not built.
- The crane and pallets move only as the Store really changes; nothing suggests production or delivery that the game does not perform. [P]
- Surroundings: tank (stores process water for the whole site), gantry (carries the work lamps), wall and buttresses (enclose the yard), conduit and walkway (service the wall), rail (guards the front edge), drain (takes surface water off the deck). [P: purpose lines; rule OA]
- Gantry, masts and pipe bridges must read as site structure, never as transmission hardware: no insulators or spanning lines. [AD: W-08]
- The lower area may carry varied, asymmetric industrial architecture linked to the depot, lower in salience than the machines, with no large unrelated surfaces. [OA: T690 interim 2, "Lower area"]

## 8. Version and checks

- **MINOR with migration** under v0.3 section 7: site name, concept, strings, naming rules and the depot/trunk rule are unchanged; the look of one region's ground and light changes. [AD: World Designer call; owner signs at T669] If the line bundling or the channel wording is rejected, it is removed without changing the version class.
- **Mood checker (W-14)**: `mood_anchors.py` does not exist yet. T670 builds it (pipeline v2); it must use the v0.4 values once signed. Until then numeric results are manual samples. [AD: tasks.md T670]
- Conformance: World Designer checklist and the SC-007 trace test. [AD: v0.3 section 7]

## 9. Open for owner sign-off (T669)

| Id | Question in plain words |
|---|---|
| O-1 | Answered: bundled copper runs (2026-12-22). Please confirm the wording "machines may share a main line that ends at the depot". |
| O-2 | May flat, covered channels run between the machine rows, or do pipes stay on walls and frames only? |
| O-3 | The distant factory skyline is darker than the "no black areas" rule allows. Keep it this dark, or lighten it? Needs a picture. |
| O-4 | Answered: both approved pictures are binding (2026-12-22). |
| O-5 | Answered: rows farther apart, variant C (2026-12-22). |

## 10. Art Director renderability note

**Status: PENDING.** Needed for the section 5 values before sign-off (same step as v0.3 section 14). [P]

## 11. Approval record

| Field | Value |
|---|---|
| Decision | PENDING (T669) |
| Owner | |
| Date | |
| Notes | |
