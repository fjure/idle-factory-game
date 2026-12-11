# F007 R1 mockups (T653)

**These are mockups, not engine output.** They are still paint-overs of a committed C capture, made to choose a colour direction for R1 ("C shapes and light, A colours", `reviews/direction-decision.md`). The game does not look exactly like this yet. T655 to T661 build the chosen variant in the engine.

## The three variants

| Variant | Idea | Files |
|---|---|---|
| V1 "closest to A" | A's colours as they are: copper miners, brick-red smelters, steel presses, teal assemblers; warm dusk; lamps on; mid-grey warm floor | `R1-V1-phoneP.png`, `R1-V1-640x360.png` |
| V2 "saturated" | The same colours pushed stronger (the owner's "strong, saturated, wide palette"); a lighter, warmer floor; a stronger sunset | `R1-V2-phoneP.png`, `R1-V2-640x360.png` |
| V3 "calm" | V1's machine colours on a dark floor, so the machines carry the colour and the floor steps back | `R1-V3-phoneP.png`, `R1-V3-640x360.png` |

`R1-overview.png` shows all three side by side, phone portrait on top and 640 × 360 below.

## What every variant shows (painted over)

- **The whole loop in view.** The ore vein (left), all 12 locations and the depot (right) in the default view, on phone portrait and on 640 × 360 (decision condition 6).
- **Smaller, calmer indicators** (brief §6.2):
  - each indicator is 24 pt, which is 63 px on phone portrait and 24 px at 640 × 360, and sits on a plate;
  - problems use strong plates: missing input is red, storage full is amber, paused is light;
  - the upgrade chevron is smaller and sits on a muted plate;
  - running machines show nothing.
- **A new storage-full glyph.** It shows a crate filled to the lid, with no arrow (decision condition 3).
- **One trunk per machine to the depot.** The trunks are thin dark lines with an amber core, under the machines (decision condition 4).
- **"Build here" marks** on the three empty locations. Each is a dashed outline with a plus sign (decision condition 5).
- **Iron.** It has its own warm, dark ramp (the ore pile and the depot load).

## What the stills cannot show

- **Animation pace.** The owner asked for lively, rewarding, but somewhat slower animation. A still cannot show pace, so the owner judges it on the Pixel at T665.
- **Exact sizes.** The site is placed so the whole loop fits. That leaves empty sky and ground above and below on the phone; the M5 environment fills that space (SC-006). Machine edges come from a colour heuristic and are approximate in places.
- **The menus.** The HUD is today's F006 interface. Icons instead of text come in the next feature (owner Q3).

## Question to the owner

Which of the three looks do you like best: V1, V2 or V3? Or what should change, for example "V3, but with the colours of V2"?

## Owner choice

**Approved 2026-12-11 (T654):** "V2 aber die Lichter von v1" [V2, but with V1's lights]. That means V2's colours for the machines, floor, pads and ground, and V1's light: key light, lamp glow and dusk sky.

The approved frames are `R1-chosen-phoneP.png` and `R1-chosen-640x360.png`. They come from the same script, as variant `R1`. The full record is in `reviews/owner-checkpoints.md`, section "R1 mockup pick (T654)", and `spec.md` references the frames under Clarifications, session 2026-12-11.

## Provenance

- **Sources** (committed, commit `e0c7b023` capture set):
  - `reviews/comparison/context/C-whole-site-context-stage2-dense.png` (the site);
  - `reviews/comparison/C-proposed-emuP-t100-dense.png` (the phone HUD);
  - `reviews/comparison/C-proposed-phoneL640-t100-dense.png` (the 640 × 360 HUD);
  - colours from `art-source/f007/prototype/A/palette-f007-a.json`.
- **Transformation**: `tools/make_r1_mockups.py`, which uses Pillow 12.3 and Python only. There is no generative model, no download and no GPU. The steps:
  - find the machine pixels by colour and edges;
  - map them by brightness onto A's per-material ramps (each machine type keeps its fixed material);
  - recolour the floor, pads, ground and sky;
  - add the lamp glow;
  - draw the trunks under the machines;
  - draw the build-here marks and the plated indicators;
  - frame the result in today's HUD.
- **Reproducibility**: running the script twice from the repository root gives byte-identical PNGs (checked 2026-12-11).
- **Licence**: the project's own captures and palette; no third-party material.
- **Producer**: the parent (T653). The read-only UI/UX check is recorded below.

## UI/UX check (read-only, separate session)

Done 2026-12-11 by a separate read-only UI/UX session (Medium tier) that produced nothing here. **Verdict: PASS WITH NOTES.**

| Item | Verdict | Evidence |
|---|---|---|
| Glyph 24 pt on a plate; chevron smaller and calmer | PASS | 63 px phone (2.63 px/pt) and 24 px at 640 × 360. Chevron at 0.78 size; plate saturation 0.27 against 0.75 to 0.79 for the problem plates. |
| Contrast ≥ 3:1 | PASS | Missing input 5.17:1, storage full 9.81:1, paused 13.62:1, upgrade chevron 7.14:1 (WCAG). |
| Storage-full glyph has no arrow and differs from the chevron | PASS | Lidded crate with a filled core; it differs in shape, plate colour and value. |
| Running machines show nothing; salience | PASS | 5 of 9 machines carry a small plate. Problems are the strongest elements, and none dominates the machinery. |
| Whole loop; build-here marks | PASS | Vein, 9 machines, 3 empty locations and the depot are in every frame. The build-here marks differ by outline and plus sign. |
| One trunk per machine, under the machines | PASS with note | The machines overlap the trunks. |

Notes, carried into T655 to T658 and not owner questions:

- The trunks read as three column buses with short stubs, not as nine separate trunks. The engine version (T658) must show one trunk per machine.
- There are recolour artefacts: a teal and orange smear behind the bottom-middle assembler and the middle miner, and machine edges overlapping their neighbours. These come from the heuristic, not from the design.
- In the engine, the indicators must not overlap their neighbours at 640 × 360 (T656).
- The V3 floor is very dark, which gives the build-here marks and the trunks the weakest contrast there.
- The Overdrive button text is cropped in today's HUD source capture. That is an existing F006 HUD detail and is outside R1 scope.
- Hit-area size (44 pt) cannot be shown in stills; T659 tests it.
