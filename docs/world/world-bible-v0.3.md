# World Bible v0.3

**Version**: `F006-WB v0.3` (draft for owner approval; see section 15)
**Status**: Draft v0.3 for Feature 007. It supersedes `F006-WB v0.2` sections 1, 3 and 5 and extends sections 4 and 7. Everything else in v0.2 carries over unchanged. It is not frozen until the Art Director renderability note (section 14) is filled and the owner approves it (OD7-10, section 15), both before the M2 captures are scored.
**Owner**: World Designer. Visual style, palette, shape language and readability rules stay with the Art Director ([F004 Art Bible](../art/F004-art-bible-v1.md)); UI flows and string fit stay with UI/UX; numbers (yields, pacing) stay with Game Systems/Economy. This document fixes intent, names and rules. It sets no gameplay number.
**Scope**: Feature 007 ([spec](../../specs/007-stylized-industrial-visual-reboot/spec.md) FR-007a, FR-023, FR-024, SC-007, A-6, A-7; [research](../../specs/007-stylized-industrial-visual-reboot/research.md) R21, R15, R09; [plan](../../specs/007-stylized-industrial-visual-reboot/plan.md) OD7-4, OD7-10; [plan reviews](../../specs/007-stylized-industrial-visual-reboot/reviews/plan-reviews.md) WD-1 to WD-8, AD-2; [audit](../../specs/007-stylized-industrial-visual-reboot/reviews/audit-f007.md) PROB-01, PROB-02, PROB-04, PROB-08). Base document: [World Bible v0.2](world-bible-v0.2.md), left unchanged under its freeze.
**Unchanged by this version** (wording condensed in places, meaning unchanged; naming rule 3 and section 6 are restored from v0.2): the site name, the tagline, every player-facing string, the naming rules, the tone vocabulary, the stage names, the hub label, the depot/trunk/no-machine-link rule (OD-2) and the Store/Depot wording. No string, asset or mechanic is renamed.

## 1. Site concept

The player runs one **neutral starter industrial platform**: a flat working deck where machines sit at their locations and feed one central **depot**. It is a place of work, not a story. v0.1, v0.2 and this version name no company, no planet, no people and no history. Nothing here may be read as a promise about later regions, power, expeditions or lore.

- The platform grows with the factory: open deck, then walled yard, then gantry line (the three development stages, R15). Section 13 fixes how each stays legible.
- Machines send output to the depot along **trunks** (static lanes, R07). Machines do not link to each other (OD-2). The depot holds the factory's **Store**; when the Store is full, the depot shows full.
- One **ore vein** marks the mining spot (R23, OD-16). It is scenery plus mining feedback, not an input.
- The platform stands on **ground** at a dusk hour (section 3). The ground is not a "dark base": it is a cool, mid-value surface that the work lights sit against (section 9).

*Change from v0.2 section 1: the phrases "on a dark base" and "built out on dark ground" are removed. Nothing else in section 1 changes.*

## 2. Site name and tagline

| | Text | Note |
|---|---|---|
| Site name | **Meridian Works** | Two words, 14 characters. Neutral and industrial. **Unchanged.** |
| Tagline | **Build the line. Feed the depot.** | Two short imperatives. Title surface and store copy only, never a persistent HUD label. **Unchanged.** |

## 3. Mood words

**Quiet. Methodical. Steady. Industrious. Warm-lit.** A calm late-afternoon shift at dusk: the work lights are coming on against a cool, mid-value surrounding. Not a disaster, not a joke, not a showroom, and not a black night. Moods to avoid: grim, apocalyptic, cute, corporate-glossy, and also "dim", "gloomy" and "pitch-dark".

This mood is **shared by directions A, B and C** in the F007 prototype (FR-007a), so the comparison judges style and not lighting. It replaces "Dim-lit" and the "calm night shift" reading of v0.2. Section 9 makes it measurable.

## 4. Naming and copy rules

**Tone.** Plain, short, present tense, active voice. Say what the thing is or does. Sentence case on every label. No exclamation marks, no jargon, no sarcasm.

**Tone vocabulary (prefer).** works, deck, location, depot, store, trunk, line, stage, level, output, stock, vein, ore, crew, yard, gantry. *(Unchanged.)*

**Naming rules.** *(Unchanged from v0.2.)*
1. World nouns are singular, concrete and physical: Depot, Ore vein, Deck.
2. Existing game terms stay unchanged: Factory Sale, Contracts, Market, Research, Overdrive, Items, Mining, Store. v0.3 renames no mechanic.
3. One thing, one word. The central structure on the deck is always the **Depot**, never "warehouse", "store" or "hub" for that structure. Its capacity is the **Store**: the HUD pill, "Store is full", "Store full" and "Store 9% full" name the capacity, and the Depot is where the Store is shown in the world. The Depot's fill is the Store's fill. A string that names the structure says "Depot"; a string that names the capacity says "Store". ("Hub" stays an internal term for the menu entry.)
4. Stages are named by what the deck looks like, not by rank or praise.
5. A banner states what changed and what it unlocks. It carries no numbers beyond the level and unlock count.
6. "Plate" is an item word ("Iron Plate") and is never used for a machine location; a machine stands on a **location**.

**Forbidden terms.** The v0.2 list, plus the v0.3 additions (WD-6) marked **new**.
- **"Systems"** as the hub label (OD-1). Also bare "Menu" and "More", which say nothing.
- Lore proper names, company or planet names, any fiction not in this document.
- Rank or hype words: epic, legendary, mega, ultimate, boss, empire, tycoon.
- Real brands and real places.
- Marketing exclamations ("Awesome!", "Level up!").
- Terms for features that do not exist yet: power, grid, expedition, region names.
- **New: pylons**, power lines, cooling towers and any grid hardware, in text and in world art (they would imply the forbidden "power" and "grid" features).
- **New: signage**: signs, lettering, logos and any text drawn into the world.
- **New: roads**, gates, exits and any route that leaves the site.
- **New: vehicles**, people and landmarks.

The additions apply to world-facing text, briefs and art. No shipped string is renamed or removed by them.

## 5. Swappable-ground rule

Ground, deck and base art is a **family keyed by region id**. Exactly one region exists today, `starter-platform`, whose ground is a **cool, mid-value dusk surface** (section 9 anchors). A future region supplies its own ground family under a new id and does not edit this one. Machines, depot, trunks, vein and UI are region-neutral and must read on any ground. Changing the starter ground, or adding the first second region, needs a new World Bible version and an explicit migration decision for existing assets.

*Change from v0.2 section 5: "on a dark base" is replaced by the cool mid-value dusk ground. The key `starter-platform` and the swappable-ground rule are unchanged.*

**Migration table for the existing ground family (`starter-platform`).** Hex values are the frozen `F004-palette` 1.0.0 values; only roles change. This version introduces no new palette id; the Art Director decides any new id in `F007-AB v2.0`.

| Existing ground element | v0.2 role | v0.3 decision | Reason |
|---|---|---|---|
| Field tone `floor_0` #2a2f3a | Field | **Retired as a field tone.** Allowed only as a seam or shadow tone inside the ground, never as a region larger than a plate | Y 0.028 sits at the void floor (section 9); a field at this value reads as the black void |
| Field tone `floor_1` #363c4a | Field | **Kept**, lower edge of the ground band, for seams and the area under shadows | Y 0.045 is in the band |
| `floor_2` #444b5a | 1 px tile highlight | **Promoted to the field swatch** | Y 0.070 is the centre of the ground band. Re-run F004 rule C1 on the new field in the F007 captures. Until F007-AB v2.0 re-derives the allowed backdrop set, `cue_alert` and `cue_dim` do not lie over `floor_2` (2.44 and 2.84, below 3:1) |
| `plate_0` #566070 | Unused in F006 | **Role: unused in F006; upper band edge.** Y 0.115. Plate base over the field is only about 1.4:1 | In the band |
| `plate_1` #6c788a, `plate_2` #8d9aae | Plate top, rim | **Unchanged** | Plates stay brighter than the ground so machines keep their seat |
| `ui_bg` #1b1f2a | Camera clear (Art Bible section 5) | **Not a world colour.** UI backing only. The camera clear is replaced by authored boundary and background art (section 11) | The scene clears to about #090C0E (PROB-08), not `ui_bg`; both are below the void floor |
| Wall below the lattice (stage 2), trunks, depot, vein, machines | Region-neutral | **Unchanged in form.** Rechecked for readability on the new ground in the F007 captures | Region-neutral rule above |
| Ground family key | `starter-platform` | **Unchanged** | Region identity does not change |

Existing F006 assets stay valid as shipped until `F007-AB v2.0` migrates each family (R22). The migration is recorded there, not here.

## 6. Deposit notes for later regions

*(Unchanged from v0.2, verbatim.)* Later regions own real deposit placement. v0.1 fixes only this: in F006 deposits are margin-ring or empty-cell scenery, never a hit target and never a pacing change. Yields, sizes and any placement that affects progression need Game Systems/Economy review. Vein dressing varies by stage only. A deposit kind (ore today) is a ground-independent sprite family; a region may restyle it through its ground family but may not rename it without a new version.

## 7. Version and semver rules

- Format: `F006-WB vMAJOR.MINOR`, with a patch digit only for typo fixes.
- **MAJOR**: the setting or site identity changes (new site name, new concept). Existing assets and strings need a migration decision.
- **MINOR**: additive. A new region id, a new approved term, a new deposit kind.
- **Patch**: wording or typo fixes that change no conformance result.
- Only the owner approves a version; the World Designer authors it. Assets, briefs and strings cite the version they were checked against and are rechecked on a MAJOR or MINOR bump.
- Conformance is checked by the World Designer checklist (`reviews/world-bible-conformance.md`) and, for F007, the SC-007 review.
- **v0.3 clarification (WD-5).** A change of **mood or of the ground family's look**, made with a migration table for the existing family and with the site identity (name, tagline, strings, naming rules, depot/trunk rule) unchanged, counts as **MINOR with migration**, even though it is not additive. The migration table (section 5) is then mandatory. A change of site name, concept, or the depot/trunk rule stays MAJOR.

## 8. Changes from v0.2

**Version change.** `F006-WB v0.2` to `F006-WB v0.3`: **MINOR with migration** under section 7 (WD-5, WD-7).

**Reason (WD-7).** The setting and the site identity do not change: same neutral starter industrial platform, same site name, tagline, naming rules, stage names and depot/trunk/no-machine-link rule, and no string is renamed. What changes is the lighting mood and the look of the ground. That is a presentation change of one region's art, not a new setting, so MAJOR (which section 7 reserves for a new site name or concept) does not apply. It is not additive: it replaces v0.2 sections 1, 3 and 5 in wording. A strict reading of "MINOR is additive" would therefore forbid MINOR, which is why the section 7 clarification is added and the migration table in section 5 is carried. The owner approves this reading together with the version (section 15). If the owner rejects the clarification, the fallback is to number this MAJOR (`v1.0`); the content is unaffected.

**What changed.**
1. Section 1: "dark base" removed. Section 5: dark base replaced by the cool mid-value dusk ground; migration table added.
2. Section 3: new mood words (replacing "Dim-lit" and "night shift"), the shared dusk mood.
3. Section 4: forbidden terms extended (pylons, signage, roads, vehicles).
4. Section 7: clarification of MINOR with migration.
5. New sections 9 to 13: measurable mood anchors, infrastructure rules (FR-024), background rules, grouping rules, stage legibility.
6. New sections 14 to 16: Art Director renderability note, owner approval, traceability.

**Unchanged.** Site name, tagline, every string, naming rules 1 to 6, the tone vocabulary, stage names, the depot/trunk/no-machine-link rule, Store/Depot wording, section 6. v0.2 section 8 (the v0.1 to v0.2 record) is history and stays in the v0.2 file.

**Recheck consequence (section 7, MINOR).** Strings: none changes, so none is rechecked beyond the forbidden-term additions in section 4. Assets: the ground family and the camera clear migrate per the section 5 table; machines, depot, trunks and vein are rechecked for readability on the new ground in the M2 captures.

## 9. Mood anchors (AD-2, FR-007a)

The shared dusk mood is measured, not only described. The anchors below apply to **every M2 capture of A, B and C** and to shipped captures after M3. Directions may render the swatches in their own style (flat, baked, lit); the anchors constrain the result.

**Luminance formula (stated once).** **Y = WCAG 2.x relative luminance** of the sRGB colour (`0.2126 R + 0.7152 G + 0.0722 B` on linearised channels, as `art_pipeline.color` computes it for the contrast checks in Art Bible section 9), range 0 to 1. All "Y" figures in this document use it. Hue is HSL hue in degrees.

**Swatches.** Hex is the target colour at flat, unlit sampling. A direction's rendered mean over the named region must be within the stated Y band and hue tolerance.

| Anchor | Swatch (id, hex) | Y | Hue | Rule |
|---|---|---|---|---|
| Ground field | `floor_2` #444b5a | 0.070 | 221 | Field of the ground |
| Ground band | `floor_1` #363c4a to `plate_0` #566070 | **0.045 to 0.115** | 215 to 225 | Mean Y of ground pixels (not plates, machines or shadows) lies in the band |
| Sky zenith (mood band) | `dusk_sky_0` #4f6483 | 0.124 | 216 | Cool, mid-value |
| Sky horizon haze (mood band) | `dusk_sky_1` #a08a98 | 0.279 | 322 | Muted warm-mauve haze: hue 300 to 340, HSL saturation at most 0.15, Y at most 0.30 (the sky is never brighter), exempt from the fill tolerance; hue is taken from the mean RGB of the region |
| Background silhouette | `dusk_far_0` #3a4358 | 0.056 | 222 | Flat silhouette fill; Y stays within 0.04 to 0.09 |
| Lamp (key) | `lit_0` #ffd36b | 0.689 | 42 | Work lamps only; palette emissive. `lit_1` #fff0b0 (Y 0.867) for the lamp core |
| Key hue | warm amber | | **42 deg, tolerance 12** (30 to 54) | Hue of the work-light key and its glow |
| Fill hue | cool steel blue | | **218 deg, tolerance 12** (206 to 230) | Hue of ambient fill, ground and sky zenith |
| Lamp separation | lamp over ground field | contrast ratio **at least 6:1** | | Lamp-core mean over mean ground field, sampled outside the lamp glow radius, on the final frame, is at least 6:1 (`lit_0` over `floor_2` is 6.2 flat) |
| Void floor | | **at least 99.5 % of pixels at Y 0.028 or more** | | See rule below |

`dusk_sky_0`, `dusk_sky_1` and `dusk_far_0` are **mood swatches of this version**, not `F004-palette` ids. They stay outside the 48-colour palette until `F007-AB v2.0` assigns them ids or replaces them within the anchor bands. `dusk_far_0` #3a4358 is nearly `steel_0` #3c4256 (Y 0.056 vs about 0.057) and could alias it. `floor_*`, `plate_*` and `lit_*` are existing palette ids with unchanged hex values. The sky haze hue (322) is deliberately outside the fill tolerance: it is the one warm-leaning tone of the sky and is bounded by its Y cap.

**Void floor (minimum void luminance).** In every capture, **at least 99.5 % of pixels in each of the ground, boundary, background and sky regions have Y of at least 0.028** (the value of `floor_0` #2a2f3a). Pixels within 1 px of an excluded outline or shadow are ignored. This removes the black void. Evidence: PROB-01 and PROB-08 of the F007 audit record the world camera clearing to about #090C0E (Y 0.004) behind a hard deck edge, with a dead-area share of 0.4236 on the portrait emulator capture, against a documented `ui_bg` #1b1f2a (Y 0.014) that is also below this floor. The floor is not applied to:
- ink outlines (`ink_0`, `ink_1`) and contact or drop shadows of objects, which have their own rules;
- pixels covered by the HUD (the dead-area metric of R18 counts only pixels that are neither world art nor UI).

**Shared-mood rules.**
- Warm lights are **few and local**: lamps on machines, the depot and a small number of frames. They carry the key hue. Cool fill carries everything else. Depot and frame lamps are new emissive uses that need an F007-AB v2.0 rule; Art Bible rule L-1 stands until then.
- In ground, sky, haze, boundary and background regions no mean Y exceeds 0.30. Of the world light sources only lamps and emissives are bright. Machine tones, plate rims and UI are not subject.
- A directional key light must not push ground hue outside 206 to 230; warm key hue comes from lamps.
- No sun, moon, stars or day cycle (section 11). No bloom or lens flare as a mood device (AD-9: emissive via the mask).
- A capture that fails a numeric anchor fails the mood gate for its direction. The finding is on the render, not on the swatch, unless the same anchor fails in all three directions.

**How it is checked.** Checker named in section 14. At minimum, one masked mean-Y, hue and min-Y measurement per capture over the region masks above, reported in the capture's evidence file. The anchors are stated so a script can implement them; this version does not specify the script.

## 10. Infrastructure rules (FR-023, FR-024, A-6)

Infrastructure that organizes the site is allowed: pipes, conduits, walkways, frames and **utility runs serving the site** (A-6, WD-2). It is governed by these rules. The depot/trunk/no-machine-link rule (OD-2) is unchanged: machines link only to the depot.

**Two vocabularies, never mixed.**

| | Trunk (functional) | Cosmetic run (decoration) |
|---|---|---|
| Meaning | A static lane from one machine to the depot (R07) | Site infrastructure with an industrial purpose; carries nothing the simulation moves |
| Ends | At the depot, **one machine per trunk** | At ground, wall, support, tank, boundary or depot housing. **Only trunks end at the depot lane**; a cosmetic run may touch the depot housing as a support, never as its input |
| Look | The existing trunk lane look | Its **own vocabulary**: thinner, a different material and tone from the trunk, **no flow marks, no arrows, no chevrons, no motion**, no animation |
| Placement | Between a location and the depot | **Mounted on walls and frames, never lying flat between locations.** Never joins two machines |
| Parallel | | **Nothing runs parallel to a trunk.** A crossing is allowed only as a clearly higher overhead run with visible clearance |

**Rules (each element is checked against all).**
1. **Only trunks end at the depot.** No cosmetic element ends at, enters or implies an input of the depot.
2. **A cosmetic run never connects two machines.** It has at most one end at a machine, as a support or housing contact, and the other end at ground, wall, support, tank or boundary.
3. **Own vocabulary, no motion, no flow.** No arrow, flow mark, animated pulse or direction cue on any cosmetic run. Motion and direction belong to trunk and machine cues only.
4. **Wall and frame mounted.** No cosmetic run lies flat between two locations.
5. **No parallel run along a trunk; crossings overhead and clearly higher.**
6. **One purpose line per element.** Every decorative element in a brief or asset list carries one line saying what it does for the site (for example "holds the walkway above the yard", "stores process water for the whole site"). An element with no purpose line is cut. It must not cover a machine, cue, marker or hit area (FR-026).
7. **Trace test (SC-007).** For each element ask: **"Can this be traced from machine X to machine Y?"** The answer must be **no**, for every pair of machines, in every direction's capture, on every screen class in the review set. A "yes" or "maybe" fails the element.

Allowed purposes (a guide, not exhaustive): walkway support, tank and container storage, wall bracing, frame and gantry structure, ground drainage, site boundary, depot housing detail.

## 11. Background rules (WD-3, R15)

The world boundary is authored art that replaces the black void (FR-023, FR-007a). It must not imply a wider world, a second site or a promise of later regions.

- **Anonymous and silhouette only.** Flat silhouettes at `dusk_far_0` (section 9). Distant plant and yard shapes read as generic industrial mass. **Unlit**: no lit windows and no lamps (lamps belong to the site).
- **Forbidden in the background**: signage or text, named or recognisable buildings, **power lines, pylons, cooling towers and grid hardware**, **vehicles, people, landmarks**, anything that reads as a second depot, and **roads, gates or exits** beyond the site. The background is **unreachable**: nothing on it can be selected and nothing implies travel.
- **The sky is a mood band only.** Zenith and horizon haze per section 9. No sun, moon, stars, weather or day cycle.
- **Ground** beyond the deck is the same `starter-platform` ground family (section 5), not a new region.
- It never covers a machine, cue, marker or hit area, and fit-all framing keeps the HUD-aware rectangle (F006 C1).

## 12. Grouping rules (WD-4, R09, FR-024)

A direction may place locations closer together and arrange them in bays or on shared slabs (R09). **Grouping never follows the production chain.**

- No placement, bay, slab or shared housing pairs machines by what feeds what. A Miner and a Smelter, or any producer and its consumer, are not grouped because of that relation, and no group order implies a chain.
- Group by **neutral site logic only**: unlock order, a shared structural frame, or even distribution on the lattice. State the logic in one line in the brief.
- A shared slab or housing carries no line, trunk or run between its machines.
- Each location keeps its id, its unlock order, a non-overlapping 44 pt hit area and an unambiguous cue anchor (R09).
- The trace test (section 10, rule 7) applies to every group: the group must not read as a chain.

## 13. Stage legibility (WD-8)

The three development stages (R15) must stay legible in the dusk look, in every direction brief and capture. Stages are named by what the deck looks like (naming rule 4); the dusk mood must not erase that difference.

| Stage | Must read as | Dusk legibility rule |
|---|---|---|
| 1 Open deck | A flat working deck, no walls | Deck edge and ground are distinguishable by the ground band (section 9): `plate_1` tops (Y 0.185) read against the field (Y 0.070); `plate_2` rim (Y 0.318) permitted |
| 2 Walled yard | The deck enclosed by a wall | The wall reads as a separate structure from ground and sky: its top edge is distinguishable from the sky band and its face from the ground, by a measurable step, not by outline alone: contrast of at least 1.3:1 between wall top and sky, and between wall face and ground (the Art Director's provisional value) |
| 3 Gantry line | A gantry frame above the yard | The frame reads against the sky band (cool zenith) and does not merge with the background silhouette; it carries its purpose lines (section 10, rule 6) |

Each direction brief states how it renders the three stages at dusk. The World Designer checks them in the SC-007 review against the stage names, not against a count of elements. A stage that cannot be told from another in the captures is a finding.

## 14. Art Director renderability note

**Status: CONFIRMED WITH CONDITIONS, 2026-11-29.** Reviewer: Art Director session (independent, read-only; did not author this document). Checked against research R04, R05, R06, R21 and the F004 palette. The conditions apply to the section 9 text as corrected by the review findings.

| Direction | Renderable | Anchors measurable | Blocker / adjustment |
|---|---|---|---|
| A | Yes, with conditions | Yes | Ground, sky and silhouette are unlit palette sprites in Gamma; Global Light2D stays 1.0. Colour count including the 3 mood swatches stays within 96. The Light2D accent is at most 12 and additive. The build strips 2D-light variants (m_Strip2DUnusedVariants = 1), so Light2D glow needs the strip relaxed (AD-3 variant delta in performance-m2.md) or baked lit_0/lit_1 accent sprites. |
| B | Yes, with conditions | Yes | Emissive lamps without bloom; Standard view transform (no AgX, Filmic or ACES) so lit_0 keeps its Y and hue; ambient fill keeps ground pixels at or above Y 0.028 outside contact shadows. |
| C | Yes, with conditions | Yes | The toon ramp's darkest ground step is at or above Y 0.045. At most 4 lamp point lights, the other lamps emissive-only. The dusk key light is neutral or cool and must not warm the ground (hue 206 to 230); warm hue comes from lamps only. |

- **Measurement.** All Y and hue values are measured in sRGB on the final frame, after the view transform and any grade, never on swatches or linear buffers. Regions are masked per capture: ground, sky, haze, background silhouette, lamp core.
- **Checker.** A new `tools/art-pipeline/metrics/mood_anchors.py`, built on `art_pipeline.color.relative_luminance` and the `metrics/common.py` masks, reports masked mean Y, circular mean hue and 0.5th-percentile minimum Y. The T6xx task that builds it must be named by the Art Director. It exists in no tool today.
- **Palette.** `dusk_sky_0`, `dusk_sky_1` and `dusk_far_0` stay mood swatches outside the 48 ids; `F007-AB v2.0` assigns ids before M3. The haze (hue 322, saturation about 0.10) is exempt from the 218 +/- 12 fill tolerance and bounded by hue 300 to 340, saturation at most 0.15, Y at most 0.30.

## 15. Owner approval (OD7-10)

**Status: APPROVED, 2026-11-29.** The owner approves `F006-WB v0.3` before the T631 M2 captures are scored (OD7-10, FR-007a). The approval covers:
- the shared dusk mood and the anchors (sections 3 and 9);
- the version decision: **MINOR with migration** and the section 7 clarification (section 8); the fallback is MAJOR `v1.0`;
- the migration table (section 5).

| Field | Value |
|---|---|
| Decision | "Approve, MINOR": v0.3 as merged in PR #856 (commit `910ef589`), MINOR with the section 7 clarification. The three mood swatches stay outside the 48 palette ids until `F007-AB v2.0` assigns them. |
| Owner | Project owner (answered in the parent session) |
| Date | 2026-11-29 |
| Notes | Recorded by the parent. Section 14 (Art Director renderability) is confirmed with conditions. v0.3 is frozen for M2 scoring. |

v0.3 was not frozen, and captures were not to be scored against it, while this section or section 14 was PENDING. Both were resolved on 2026-11-29.

## 16. Traceability (review items to sections)

| Id | Requirement | Where covered |
|---|---|---|
| WD-1 | v0.3 scope complete: mood, "dark base" removal and migration, no string, name or tagline change, background rules, grouping rules, stage legibility, infrastructure rules, forbidden terms, mood anchors, version | Header "Unchanged", sections 1, 3, 5, 8, 9, 10, 11, 12, 13 |
| WD-2 | A-6 wording "utility runs serving the site" | Section 10 (opening paragraph) |
| WD-3 | Background rules: anonymous, silhouette, no signage, power hardware, vehicles, people, roads or exits; sky a mood band only | Section 11 |
| WD-4 | Grouping never by production chain | Section 12 (and section 10 rule 7) |
| WD-5 | MINOR with migration table and section 7 clarification | Section 5 (migration table), section 7 (v0.3 clarification), section 8 |
| WD-6 | Forbidden terms extended (pylons, signage, roads, vehicles) | Section 4 |
| WD-7 | MINOR/MAJOR decided in the version, with reason | Section 8 (Reason), section 15 |
| WD-8 | Stage legibility in the dusk look | Section 13 |
| AD-2 | Measurable mood anchors: swatches, key and fill hues, ground luminance band, minimum void luminance, formula stated once | Section 9 |

| Spec item | Where covered |
|---|---|
| FR-007a | Sections 3, 9, 14, 15 |
| FR-023 | Sections 10, 11 |
| FR-024 | Sections 10, 12 |
| SC-007 | Section 10 rule 7 and section 13 |
| A-6, A-7 | Section 10; sections 7 and 8 |
