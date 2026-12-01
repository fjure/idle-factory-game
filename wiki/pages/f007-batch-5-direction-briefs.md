---
title: F007 batch B5 direction briefs A, B and C
type: decision
sources: [S069, S070]
updated: 2026-12-01
---

# F007 B5: prototype direction briefs (T616, T620, T624)

Each brief is under `reviews/directions/`. All memory figures are derived (H) until the M2 build report; none is a measurement. They feed owner checkpoint 1 (T639). (S069)

| Brief | Task, PR, commit | Core choice | Memory (derived) |
|---|---|---|---|
| A Enhanced Pixel Art | T616 #812, PR #857, 03fdf2c3 | Light2D Route 1: relax the strip in the prototype build, baked accents as fallback. 9 frames per 512 x 512 page (160 x 128 frames, 2 px padding) | about 10 MiB unlevered, about 6.7 MiB levered (H) |
| B Stylized 3D-to-2D | T620 #813, PR #858, 5bc782e0 | Key light is neutral-cool; warm hue only from lamps and emissive. Standard view transform. 192 px test on the Miner | 11.0 MB down to 4.17 MB with memory levers (H) |
| C Hybrid 2.5D | T624 #814, PR #859, 5c641188 (QA PASS; merge pending on a GitHub rate limit, content final) | Fair brief (AD-1): key light at -100 deg azimuth, 40 deg elevation relative to the camera; per-material ramp rows; contact-shadow blob; C1 spike route | 3.90 down to 2.84 MB (H) |

(S069)

## Points specific to each brief
- **A.** Page arithmetic: a 3 x 3 grid of 160 x 128 frames needs 488 x 392 px; a fourth row needs 522 px, so 9 per page is the limit. Six loop frames save no page. Content-sized pages are unverified against Sprite Atlas rules. The audit's comparison figures are about 14 MiB at 4x texels and about 7.2 MiB if only machines scale. (S069)
- **B.** Memory levers L1-L7: half-resolution emissive, emissive as stills, moving parts as overlay sprites, half-resolution R8 shadow, ASTC 8x8 for calm surfaces, mips only if needed, tight sprite meshes. A one-asset AgX comparison is part of the plan. (S069)
- **C.** The clay-frame "model flaw versus render flaw" tag is diagnostic only and does not change scores. The 2D floor atlas still obeys the 1 MiB page cap. The brief does not claim free rotation; it is potential only. The first QA failed because the memory table was not on the shared scope. (S069)

## Process lessons
- **Shared memory-table format (X-2).** Without one scope (four machines at stage 0, depot, environment, one stage-1 machine, finish tier 1, selection, effects) and one declared format and mip policy, the three totals are not comparable. Declare unlevered and levered columns and label every cell H. (S069)
- Reviewing all three briefs in one session caught parity gaps that one-brief reviews missed. (S069)
- GitHub's GraphQL secondary rate limit hit during closeout; REST `gh api` still worked. (S069)

See [directions and measurement plan](./f007-directions-and-measurement-plan.md), [mood and rubric](./f007-batch-5-mood-and-rubric.md), [audit](./f007-batch-5-audit-and-review.md), [ASTC page cap](./f007-batch-4-pixel-baseline-and-astc-cap.md).

Owner answers to the open questions (Q1-Q10) and the checkpoint 3 gate (G1-G3) are in [batch 6 first machines](./f007-batch-6-first-machines.md). (S070)
