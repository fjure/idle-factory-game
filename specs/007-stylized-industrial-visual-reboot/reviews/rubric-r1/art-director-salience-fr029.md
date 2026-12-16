# FR-029 salience review, R1 (T662)

Reviewer: Art Director, fresh session `t662-ad-fresh-01`, 2026-12-16. Read-only review of `reviews/comparison-r1/` at capture commit `1dd9b809`. Method: the captures viewed in colour, a Rec. 709 grayscale, and the blur test from anchors section 2 (Gaussian blur, radius 1 % of the short side). Dominant colours were sampled from the PNGs, and sizes come from the layout JSON and `pixelsPerPoint`.

**Verdict: FR-029 passes on the dense captures, with competition to fix.** The state and upgrade indicators are not the dominant shapes of the composition when all locations are occupied. Two other elements (the trunks and the dark location pads) are louder than they should be.

## Indicators against machinery

- On `C-proposed-emuP-t100-dense` the red and amber plates are 63 px (23.9 pt including the outline) and the grey upgrade plate is 49 px (18.6 pt). The median machine body is 11,218 px, so a plate covers about 0.37 of a body. In the blur test the plates nearly vanish. The machines, pads and the sky band carry the composition.
- On `C-proposed-tabL-t100-dense` (47 px plates, median body 22,663 px) and `C-proposed-emuL-t100-dense` the indicators are clearly secondary.
- On `C-proposed-phoneP-card-t100-dense` and `-t200-dense` (44 px plates, median body 4,984 px, ratio about 0.39) the indicators are still secondary. They are relatively larger here.
- Saturation is what draws the eye. The red missing-input plate (232,87,58) and the amber output-full plate (242,177,52) are the most saturated small shapes and are the first thing read in colour. That is acceptable for problem states. They do not outweigh the machinery in value or mass.
- The grey upgrade plate (86,96,112) is low in salience, which suits FR-029. But it misses the 3:1 boundary against the dark pad (about 1.8:1) and against press steel (D6 3(c), scored in the rubric). Fix it with a lighter rim, not with more saturation.

## What competes

1. **Trunks (the strongest competitor).** The fanned bundles are amber (239,166,52), with HSV saturation 0.78. That is the same hue as the amber output-full cue and more saturated than the red cue (0.75). The 6 to 7 parallel lines between column 3 and the depot form the largest saturated mass in `C-proposed-emuP-t100-dense`, `C-proposed-tabL-t100-dense` and `C-proposed-phoneP-card-t100-dense`. They make the amber cue harder to pick out and fail D2 3(c). Recommendation: desaturate and darken the trunks toward a copper-brown, or narrow the bundle. Keep amber for cues only.
2. **Dark location pads.** In the blur test of `C-proposed-emuP-t100-dense` the 12 near-black pads on the light floor are the highest-contrast masses, ahead of the machine bodies. Recommendation: lift the pad value toward the floor, or give the pads an edge instead of a fill.
3. **Sky and girder band (emuP, phoneP-card).** The orange horizon behind the black girder silhouette is a high-contrast horizontal stripe in the blur test (`C-proposed-emuP-t100-dense`, `C-proposed-phoneP-card-t100-dense`). It is background and should sit lower. Recommendation: soften the horizon and lower the girder contrast.
4. **Miner orange paint (252,144,60).** It shares a hue family with the red and amber cues. It is acceptable because the cues carry dark outlines and glyphs, but it adds to the warm noise around the cues.
5. **Floor.** It does not compete: the floor is neutral and low in contrast. Its problem is repetition (D5), not salience.

## phoneL640 (reported, not scored)

On `C-proposed-phoneL640-t200-dense` the plates keep their point size (about 24 pt) while the median body falls to 977 px. A plate is then about 0.6 of a body, so the indicators approach the dominant shapes. This is the FR-029 risk class for M6.
