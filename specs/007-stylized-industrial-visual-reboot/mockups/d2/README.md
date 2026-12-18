# F007 D2 "Industrial Diorama Refinement" (T690 follow-up)

Owner request 2026-12-16 (`reviews/owner-checkpoints.md`, "T690 interim"): direction D is accepted, but its visuals are not. D2 refines D: new machine shapes, four real stages per machine, prestige finishes by material and geometry, and a coherent 3D site. This is a **concept round**: nothing here is a game asset, and no Unity rendering of D2 exists yet.

Owner page: [index.html](index.html) (German). Technical concept, feasibility and the open points: [D2-concept.md](D2-concept.md).

## What every image is

| Label on the image | Meaning |
|---|---|
| Blender-Rendering | Rendered in Blender 5.2 from the procedural concept models in `tools/d2_blender.py` |
| Blender-Konzept · HUD … aus dem echten Spiel | The world is the Blender concept render. The HUD, the warning plates and the build/lock markers are pasted from the committed R1 Unity captures in `reviews/comparison-r1/`. The upgrade plate is drawn as in the R1.1 round (24 pt). |
| bisher (echtes Spielmodell) | The committed game FBX of look C, rendered in Blender with the same camera and light. It is not Unity. |

The D2 round has no paint-overs. The R1.1 round's images live in `../r1-1/`.

## Files

| File | Content |
|---|---|
| `img/d2-machines-old-vs-new.png` | Old game models vs new stage 0 and stage 3 (same scale) |
| `img/d2-stages.png` | Stages 0–3 for each machine, plus the depot at EMPTY/LOW/HIGH/FULL; triangle count per model |
| `img/d2-stages-phone-size.png` | All stages at the real on-screen size of the full-build view |
| `img/d2-prestige.png` | Finish tiers 0–3 on stage 3, and the depot at tier 1 vs 3 |
| `img/d2-running-vs-stopped.png` | Running vs stopped (lamps, glow and tool positions) |
| `img/d2-early.png`, `d2-mid.png`, `d2-full.png` | Phone portrait (1080 × 2400, emuP) at factory level 1, factory level 3 and full build-out |
| `img/d2-growth.png` | The three views side by side |
| `img/d2-card.png` | Card open (720 × 1280, phoneP); the selected Smelter is level 54, so it shows stage 3 |
| `img/d2-full-world-only.png` | Full build-out without HUD and cues |
| `img/d2-v1-vs-v2.png`, `img/v1/` | First D2 round vs the refinement (2026-12-16) |
| `render/env-*.png` | Environment-only plates (no machines, plinths, depot) per growth phase, for the Unity spike |
| `render/` | Raw Blender output: `tiles/*.png`, `tiles/tris.json`, `scene-*.png`, and `scene-*-layout.json` (projected bays, plate anchors, depot, vein) |

## Provenance

- **Tools.** `tools/d2_blender.py` runs Blender 5.2 headless (`-b --factory-startup`) in the modes `tiles`, `oldtiles` and `scenes`. Then `tools/make_d2_sheets.py` runs (Pillow only).
- **Determinism.** Everything is procedural from committed code, with no random numbers, no network, no generative model and no external asset.
- **Inputs.**
  - The old models are the committed FBX files and albedo atlas under `Assets/IdleFactory/Art/F007/Prototype/C/Mesh/`.
  - The HUD, plates and markers are crops of the committed captures `C-proposed-emuP-t100-dense`, `C-proposed-emuP-t100-partial` and `C-proposed-phoneP-card-t100-dense`.
- **Reproducibility.** Running the sheet script twice gave byte-identical PNGs.
- **Lease.** The renders ran under the `gpu` lease, owner `f007-d2-concepts`, released after use.
- **Commands** (repository root, Git Bash):
  ```
  B="C:/Program Files/Blender Foundation/Blender 5.2/blender.exe"; D=specs/007-stylized-industrial-visual-reboot/mockups/d2; A="$(pwd -W)/$D"
  "$B" -b --factory-startup -P $D/tools/d2_blender.py -- tiles "$A/render/tiles"
  "$B" -b --factory-startup -P $D/tools/d2_blender.py -- oldtiles "$A/render/tiles"
  "$B" -b --factory-startup -P $D/tools/d2_blender.py -- scenes "$A/render"
  "$B" -b --factory-startup -P $D/tools/d2_blender.py -- envplates "$A/render"
  python $D/tools/make_d2_sheets.py
  python $D/tools/make_d2_compare.py
  ```
  Output paths must be absolute, because Blender resolves relative render paths against its own location.
- **Licence.** Authored in this repository; no third-party content.

## Owner choice

Pending: the owner judges the D2 shapes, stages and site (T690 stays open).
