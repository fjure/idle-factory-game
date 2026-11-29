---
title: F007 batch B5 current-state audit and its independent review
type: decision
sources: [S069]
updated: 2026-11-29
---

# F007 B5: current-state visual audit (T605) and independent review (T606)

Docs-only batch. T605 is Issue #802, PR #854, merge feddd61b; the record is `reviews/audit-f007.md`. T606 is a parent task; the record is `reviews/audit-review.md` on the batch branch. Follows the [B4 baselines](./f007-batch-4-pixel-baseline-and-astc-cap.md) and feeds the [direction briefs](./f007-batch-5-direction-briefs.md). (S069)

## What the audit established (T605)
Co-signed by the Technical Artist (C1-C6) and UI/UX (U1-U10, R1-R3). Facts a later batch should not re-derive: (S069)
- The governing `m_Strip2DUnusedVariants` is 1 (managed URPShaderStrippingSetting), so Light2D variants are stripped from the build. A direction that needs 2D lights must relax the strip in its prototype build. (S069)
- The camera clears to about #090C0E, not to `ui_bg` #1b1f2a as the Art Bible says (PROB-08). It is a scene-versus-document mismatch, not a rendering defect. (S069)
- F006 world-art atlases total about 3.49 MiB in the build log (3.54 MB per performance-b4): 7 pages, each 512 RGBA32 uncompressed by setting. (S069)
- The "Release" in the APK build log is the editor binary; the player is a development build. (S069)
- Dead area is 0.42 in portrait. At 640x360 with 200 % text the world framing shrinks to 376x263 (about 59 % of the width): the binding M6 class (PROB-10). (S069)
- Two id families coexist: `F006-AD-n` (F006 final-acceptance carry) and `PR-AD-n` (F007 plan-review finding). Problems carry `PROB-nn`; process and evidence risks sit in a separate sub-table, evidence limits as `L-E1..L-E9`. (S069)
- Evidence limits worth remembering: overdraw is an Editor proxy; captures use key-green clear and a frozen clock; `markersHidden` is true in every cell; 200 % text exists only on two classes. (S069)

## T606 independent review
Four fresh read-only reviewers (second Art Director, UI/UX, Technical Artist combined with Performance in one session), none an author or co-signer. All 25 findings were fixed by the author (5b9508f3); the Art Director's five major findings had to be fixed before sign-off. (S069)

## Lessons
- **Direction fairness check.** The review caught A's 4x texel cost being called "inside the budget" (about 14 MiB against the 8 MB budget) while B got the same arithmetic with the opposite verdict, and B coded "P" for a baked soft shadow that the bible forbids while C's blob was "X". Compare the same arithmetic and the same rule across A, B and C before accepting any disposition table. (S069)
- A self-check that proves only that ids are present is weak; extend it to the per-direction cells. (S069)
- Separate research definitions (E-def) from measurements (E-meas) in evidence legends. (S069)
- Add a requirement map and state deviations (the captures are editor Play Mode, so the first scenario of the baseline user story is met only partly). (S069)
