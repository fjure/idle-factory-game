# D2 Unity prototype: independent reviews (2026-12-17)

The owner asked for these reviews (T690 interim 2): Art Direction, Technical Art, Mobile UX and Game Design, each judging the rendered results.

| Lens | Reviewer |
|---|---|
| Art Direction + Technical Art | Opus |
| Mobile UX + Game Design | Sonnet |

Both reviewers were read-only and independent of the implementer.

**Inputs:**
- `unity-spike/`: editor renders, the Pixel capture, tiles, side-by-side sheets, README, shader source;
- the Blender D2 sheets in `img/`;
- the spec.

The reviewers could not view the MP4 clips; the README describes them.

## Verdicts

| Lens | Verdict |
|---|---|
| Art Direction | PASS WITH CONDITIONS |
| Technical Art | PASS WITH CONDITIONS |
| Mobile UX | PASS WITH CONDITIONS |
| Game Design | PASS WITH CONDITIONS |

## Already at target in Unity (AD/TA)

- Silhouettes carry over one to one, and the stages read on the Pixel: Miner s0 vs s3, Smelter brick box vs banded shaft furnace, Press s3 with the massive frame.
- Prestige shows through geometry, not just colour: plinth trim, brass rails and lamp posts.
- Chamfer highlights and vertex-AO contact shading ground the machines.
- The red warning cue dominates. The free bay reads, and the work floor recedes.
- The environment plate matches Blender almost pixel for pixel.
- **Cost:**
  - Pixel GPU: 2.42–2.50 ms against the 2.97 ms baseline and the 3.5 ms budget.
  - 5 SetPass.
  - 2 shader variants.
  - Stage and tier switch: 69 µs, no allocation.

## Gaps and conditions (merged, deduplicated)

| # | Gap | Source | Where it is handled |
|---|---|---|---|
| 1 | Emissives clip to near white: the heat reads cream and the depot gauge loses its hue | AD/TA | Spike follow-up (requested) |
| 2 | The Press stroke is invisible at fit; Assembler robot phasing and the Miner plunge are unverified | AD/TA | Spike follow-up (requested) |
| 3 | Locked bay and all four depot fill states not shown in Unity | UX/GD, AD/TA | Spike follow-up (requested) |
| 4 | The dusk grade darkens D2 colours (teal to olive, blue to slate); materials differentiate less than in Blender | AD/TA, UX | Plan: recalibrate the swatches and ramps against the final key; generate the palette and atlas as an Art Bible version |
| 5 | Landscape: the 9 m plate leaves about 60 % empty side bars, so SC-006 fails | UX, TA | Plan: plate extension or side plates under the ASTC cap; verify at 2400×1080 and 640×360 |
| 6 | No warm light pools or running lamps | AD | Plan: at most 4 point lamps on running machines, then re-measure (target ≤ 3.0 ms on a full s3 site) |
| 7 | Cue placement inconsistent; upgrade cue weaker than the warnings; cue hit areas at 640×360 | UX | Plan: one anchor per bay, padded hit areas, a stronger upgrade cue (with the real cue components) |
| 8 | Tall s3 machines cross into the row above at 1.8× pitch | UX | Plan: bay-based hit and selection; camera tests SC-004/SC-006 |
| 9 | Aisle utility channels could read as machine-to-machine conveyors (FR-024) | GD | Plan: make channels visibly utilities (covered grating, no rollers), distinct from the depot spine |
| 10 | Shader: a copy of CToon; queue tag vs material queue fragile; local overdraw hotspots | TA | Plan: fold AO into the one production toon shader (2 variants, SRP Batcher), settle the queue explicitly |
| 11 | Atlas: 16 px swatch cells bleed under ASTC, mips and bilinear | TA | Plan: point filter, no mips, padding, exact-preserving compression |
| 12 | AO bake excludes the plinth and is baked in the rest pose for moving parts | TA | Plan: bake moving parts separately, include the plinth |
| 13 | The plate is locked to camera, yaw 135°, key direction and px/m | TA | Plan: lock all four together; scripted re-render; grid states as runtime overlays, never baked |
| 14 | Depot `Configure` rebuild: 0.44 ms and about 190 B per change (not the 50 ms hitch) | TA, spike | Plan: pre-built `SetActive` children, cached name, an Edit Mode fill-state test; a Perfetto capture for the remaining hitches (T696) |
| 15 | Prestige tiers 2→3 are subtle at phone size | GD, D2-concept | Plan: one family-specific geometry change at tier 3 |

**Drop or defer (UX/GD):**
- per-machine grain;
- bloom;
- particles for running parts;
- a stopped-pose export (unless stopped proves unreadable).

## Wiki pages the reviewers consulted

- `wiki/pages/f007-batch-10-m3-direction-decision.md`
- `visual-identity-art-direction.md`
- `urp-rendering-foundation.md`
- `f007-batch-4-pixel-baseline-and-astc-cap.md`
- `f007-batch-1-look-profile-and-layout.md`
- `f004-s3-s4-cue-and-lighting-decision.md`
- `pixel-camera-scale.md`
- `f006-batch-5-shell-card-and-stages.md`
