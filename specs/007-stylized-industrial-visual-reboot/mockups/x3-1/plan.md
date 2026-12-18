# F007-X3.1 — plan (2026-12-18)

Owner brief "Weiterentwicklung von F007-X3" (2026-12-18), §1–§6. X3 is the preferred direction but not approved; nothing is fixed. No final art-direction approval and no full asset production until the owner accepts the Unity vertical slice. AI target images remain allowed but are never implementation evidence.

## 1. Owner decisions in this brief

| § | Decision |
|---|---|
| 1 | Production first: the factory and its machines carry the image; machines larger, more characteristic, functionally readable. Less empty ground, fewer uniform sites, less environment dominance. V03 and V08 may be reused as inspiration. |
| 2 | Camera = K-C's spatial view with K-B's machine size. Adaptive framing, zoom and scrolling. Showing every machine at once is not required. Portrait only, including portrait tablets. **T700/WU70 completed in full.** |
| 3 | Factory size, machine build stage and prestige era must each be recognisable on their own. The last visual era must not block further prestige cycles. Gameplay rules unchanged. |
| 4 | D2 animation results carried into the new direction: real moving parts and readable production processes, not only light, particles or scale. Full, Reduced and Off. Performance and accessibility. Readability checked in the real default camera. |
| 5 | Review findings X3-01..X3-09 fixed. Machine states, built machines and their visuals stay consistent. Touch targets ≥ 44 pt. Full information access at 200 % text. |
| 6 | A playable Unity vertical slice with a small and a dense factory state. Evidence: screenshots, MP4, automated tests, Pixel 11 Pro measurements, traceability. |

Owner answers in this session (2026-12-18): the findings come from the owner (pasted below); the Unity animation is done in **this** session, not in the D2 animation session.

## 2. Review findings (owner, on commit 39c153e4, source review of the X3 mockup)

| ID | Sev. | Finding | Fix | Where fixed |
|---|---|---|---|---|
| X3-01 | high | Prestige disabled after the last visual era | Unlimited prestige cycles; the visual era caps at the last look, the cycle counter keeps counting | U4 v3 mockup; Unity slice (era = min(cycle, 3)) |
| X3-02 | high | Pre-rendered images can show machines that are not built | Machine visuals derive only from the built state | U4 v3: machines drawn per slot as layers over an empty-hall plate; Unity slice: per-slot instances |
| X3-03 | high | Machine hit areas ≈ 37 × 32 px | ≥ 44 × 44 pt on all supported portrait classes | min hit box 44 pt around each machine, enlarged invisibly, with overlap resolution; asserted in tests |
| X3-04 | medium | Dock fixed at the bottom | Selected machine never covered by the dock | dock docks top or bottom, away from the selection, plus auto-scroll; asserted in tests |
| X3-05 | medium | Hold-to-buy inconsistent with ×10/×25/Max | One defined purchase model incl. cancel and keyboard | hold repeats the selected quantity step; release ends; leaving or Esc cancels without buying; Enter/Space = one step |
| X3-06 | medium | Information lost at 200 % text | Everything reachable via adaptive layout or alternative presentation | no `display:none` on content; a two-row layout and an "Details" disclosure instead |
| X3-07 | medium | Build-stage upgrades do not change the machine | Visible structural change per build stage | per-family stage parts (machine geometry changes at Lv 10/25/50/100) in the renders and in Unity |
| X3-08 | medium | Machine states static, ignore stock | States recomputed from stock every tick, visuals update | simulation: input missing → stopped, storage full → full, recovers automatically |
| X3-09 | medium | Research applies only partly | Every research effect applied to its parameter | effect table per research id, used by rate, cost and sell price |

## 3. Workstreams

| # | Workstream | Branch | Resources |
|---|---|---|---|
| S1 | X3.1 design round: production-first cutaway, adaptive K-C/K-B camera, three independent progression axes, per-slot machine layers, U4 v3 with X3-01..09 fixed | `claude/f007-x-holistic-exploration` | gpu |
| S2 | T700/WU70 portrait only: ProjectSettings orientation, 11 classes, landscape tests, test map; full Edit/Play Mode + Windows player | `claude/f007-t700-portrait` from `claude/f007-r1-1-mockups-cc17d3` (4447a688) | unity, emulator |
| S3 | Unity vertical slice: D2 animated machines (D2AnimPart/motion.json) in the X3.1 direction, adaptive portrait camera, real Core economy, small and dense factory states, dock UI with ≥ 44 pt targets, Full/Reduced/Off | `claude/f007-x3-slice` from `claude/f007-d2-animation-5f9202` + T700 | unity, emulator, gpu |
| S4 | Evidence: editor and Pixel screenshots, MP4s, automated tests, Pixel GPU/FPS runs, traceability | S3 branch | unity, emulator, gpu |

Order: S1 and S2 in parallel (different resources). S3 starts code in parallel and takes the Unity slot after S2's runs. S4 after S3.

## 4. Traceability seeds

- Brief §2 → T700 (FR-011b), §4 → D2 proposal A01–A08 (`d2-animation-proposal.md` on the D2 branch), §5 → X3-01..09 above, §6 → Gate S evidence (X2 plan Phase 4/5).
- Superseded here: X3 U4 v2 "prestige ends at the last era" (X3-01); X3's whole-hall pre-rendered machine images (X3-02).
