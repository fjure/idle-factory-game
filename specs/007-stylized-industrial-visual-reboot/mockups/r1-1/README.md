# F007 R1.1 mockups (T689)

**These are mockups, not engine output.** They are still paint-overs of committed R1 engine captures, made so the owner can pick the direction for R1.1 (T690) before anything is built. The owner's decision page is `index.html` in this folder (German, opens locally in a browser).

## The three variants

| Variant | Idea | What it adds to R1 |
|---|---|---|
| A "Verfeinertes R1" (refined R1) | R1's look with the R1.1 fixes only | Cool steel, dark rough iron, muted copper, teal paint with bare steel edges, contact shadows and edge light; 2 main cable runs in matte copper with short stubs; the upgrade plate at full 24 pt with a light rim; the beige area as subtle hatch markings; camera zoomed in (half build-out ×1.12, full ×1.05) with the ore vein moved 42 px nearer; the floor continues below the grid with walkway markings |
| B "Lebendige Industriewelt" (living industrial world) | A, plus visible production paths and a working environment | The 2 main runs become slim belts carrying ore, bars and parts **into the depot only** (the one transport the simulation does, FR-024); a loading yard in the lower screen area (brick deck face with lamps, rail with a goods wagon, loading dock with crates, pipe rack) |
| C "Hochwertige Miniaturwelt" (high-quality miniature) | A with stronger materials, depth, warm light, visible growth and UI styled like the world | Stronger material and shadow pass; cables in a floor channel with clamps; warm light pools at running machines; haze on the backdrop; more lit windows as the factory grows (5 at half, 16 at full); crates at the depot that follow the store fill; brass plaques on fully built machines; an out-of-focus foreground beam; HUD and card as dark metal with brass trim |

Every variant keeps R1's machines, the dusk backdrop, the plated problem cues and the HUD layout. The problem plates are unchanged in all three, so the comparison is about the world.

## Files (`img/`)

| Scene | Before (R1) | A | B | C | Source capture |
|---|---|---|---|---|---|
| Half build-out, phone portrait | `R1-half.png` | `A-half.png` | `B-half.png` | `C-half.png` | `C-proposed-emuP-t100-partial` |
| Full build-out, phone portrait | `R1-full.png` | `A-full.png` | `B-full.png` | `C-full.png` | `C-proposed-emuP-t100-dense` |
| Machine card open | `R1-card.png` | `A-card.png` | `B-card.png` | `C-card.png` | `C-proposed-phoneP-card-t100-dense` (card UI) + emuP dense (world) |

`detail-R1-vs-A.png`: three close-ups at full resolution, R1 left and A right (cables against the warning plate, the upgrade plate, materials).

Portrait frames are 720 × 1600 (the 1080 × 2400 emuP captures at 2/3); card frames are 720 × 1280 like the phoneP-card class.

## What the stills cannot show

- **Motion**: phase offsets, production-driven motion and a fully still stopped machine (owner section 4) need the engine; T695 builds them and the owner judges them on the Pixel at T699.
- **Performance**: no number here is measured. The page gives estimates per variant; T696 and T698 measure.
- **640 × 360 at 200 % text**: not repainted. The owner's exception (taste question 4, option A) keeps today's behaviour; T693 tests it.
- **Exact sizes**: the camera change is a resampled capture, so the zoomed frames are slightly softer than engine output.

## Provenance

- **Sources** (committed, `reviews/comparison-r1/`, captured by T661 at commit `1dd9b809`): `C-proposed-emuP-t100-partial.png`, `C-proposed-emuP-t100-dense.png` and `C-proposed-phoneP-card-t100-dense.png`, each with its `-layout.json` (machine cells and bodies, UI rects) and `-bodymask.png` (flat-albedo machine mask, used to classify materials).
- **Transformation**: `tools/make_r1_1_mockups.py`, Python with Pillow 12.3 only. There is no generative model, no download and no GPU, so no `gpu` lease was needed. Steps: beige area to deck tone; R1's trunk lines detected (thin saturated orange outside the body mask) and filled from the surrounding floor; ore vein moved; contact shadows; material recolour per machine type from the body-mask class; cables, belts or channels drawn under the machines; markings; variant environment art (floor extension, loading yard, storage yard, backdrop haze, windows, foreground beam); upgrade plates; camera scale and offset; HUD pasted back from the capture; C's UI recolour.
- **Reproducibility**: running the script twice from the repository root gives byte-identical PNGs (checked 2026-12-16).
- **Licence**: the project's own captures; no third-party material.
- **Producer**: the parent (T689). The critical analysis comes from three read-only reviewers, recorded in `reviews.md`.

## Question to the owner (T690)

Which variant should R1.1 be built towards: A, B or C? Or a combination, for example "A, but with the loading yard from B"?

## Owner choice

*Pending (T690).*
