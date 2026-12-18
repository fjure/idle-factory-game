# F007-X3.1 mockups — provenance and rebuild

- `index.html`: the owner review page. `u4.html`: the playable U4 v3 mockup. It includes a self-test: the "Selbsttest" button runs 3 devices × 3 text sizes.
- Renders: Blender 5.2.1 EEVEE, `D2_LIGHT=B`. Machines and buildings come from the committed D2/X2/X3 builders. No external assets. No AI images in this round.
- Rebuild, from the repo root, holding the `gpu` lease:
  0. Layers are packed into one webp atlas per era (`img/atlas-E<e>.webp`, `atlas-pits.webp`); `meta.json` holds the tile rectangles.
  1. `blender -b --factory-startup -P specs/.../mockups/x3-1/tools/x31_blender.py -- E<0..3> <raw>`, once per era. Each run writes 5 plates, 48 machine layers, 12 pits (era 0 only) and `meta-E<e>.json`.
  2. `X31_FIX=<slots>` re-renders only those slots' layers and merges them into the existing meta.
  3. `python specs/.../mockups/x3-1/tools/make_x31_pages.py <raw>` converts the images, writes the strips, `u4.html`, `meta.json` and `provenance.json` (sha256 of the sources, LF-normalised).
- Self-test result on 2026-12-18 (Chromium, mid scenario, 8 machines): every device and text size passes. Smallest machine tap area 44 px (phones) and 71 px (tablet). No button under 44. The dock covered the selected machine in 0 of 8 cases. No truncated information. At 150 and 200 % text (and on 16:9 at 100 %), the HUD shrinks to money + "Mehr" while a machine is open.
- Function check, same day: a building appears only after it is built (X3-02). Hold ×10 repeats until money runs out (X3-05). The stage image changes at Lv 10/25/50 (X3-07). The assembler goes stopped → running → full → running as plates and gears change (X3-08). Prestige works 6 times in a row, and the image stays in Präzision from cycle 4 on (X3-01).
