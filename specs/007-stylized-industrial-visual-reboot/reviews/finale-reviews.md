# Independent reviews of the finalisation (T701-T706, PR 914)

Five separate read-only model agents, 2026-12-22. None of them wrote code, art or documents of this phase. They are not a human acceptance: the owner's visual word is T687, the documents are T669.

| Lens | Rounds and commits | Final verdict |
|---|---|---|
| Unity architecture, code, regressions | 3: `85615d75`, `292884f3`, `65c2f8f2` | PASS |
| Art direction and world against `stufen-D.jpg`, `stufen-D-2.jpg` | 3: the same | PASS |
| Mobile UX, touch, readability (also the answering agent of trial round 1) | 4: the same and `eead5012` | PASS |
| Performance and resources | 2: `85615d75`, `292884f3` | PASS |
| Tests, spec coverage, acceptance criteria | 2: `85615d75`, `292884f3` | PASS |

Only the UX lens has read `eead5012` in full; the tests lens read its tests (round 3, `d9dd2970`), the performance lens stopped at `292884f3`. Those change sign places and hold time, camera framing, yard depth, texture grading and floor shading; by the producer's account they add no renderer and no material; the architecture lens found no per-frame allocation in the sign code of `65c2f8f2`.

## Findings of high severity and what became of them

| Finding | Lens | Fix |
|---|---|---|
| The view was the mirror image of the approved picture | Art | View of 152 degrees (`292884f3`) |
| Signs covered the machine of the next row, or the fire door of their own | Art, UX | Fixed place on the pad rim, test over 12 locations, 4 stages, 2 screen shapes (`65c2f8f2`) |
| A tap on a sign opened the machine below it | Architecture | `MachineIndicatorView.TryHitSign`, tested (`65c2f8f2`) |
| Signs looked like they flickered | UX, art | The strip was recorded at a wrong speed. A hold was added, and `AProblemSignStaysForAMomentSoItNeverBlinks` proves it; the clips contain no machine that changes its state. The hold counts from the end of the problem after the architecture lens found that short repeated waits could still blink (`eead5012`) |
| Pictures for 200 % text did not show 200 % | UX | Capture fixed, taken again |
| Several machines share one main line, against the letter of FR-024; the old trace test was replaced | Tests | FR-024 amended after the owner's order of bundled lines. **Pending** until the owner signs T669 |
| An upright grid on the floor against turned pads | UX | Floor without joints |
| Steel and dark iron alike, wide empty yard | UX | Cooler steel, warmer iron, shorter yard, group nearer the middle (`eead5012`) |

## Rubric (anchors 2.0.0), last scores

| Dimension | Art lens (`65c2f8f2`) | UX lens (`eead5012`) | Mean |
|---|---|---|---|
| D1 silhouettes | 5 | 4 | 4.5 |
| D2 materials | 4 | 4 | 4.0 |
| D3 environment | 4 | 4 | 4.0 |
| D4 composition | 4 | 4 | 4.0 |
| D5 density | 4 | 4 | 4.0 |
| D6 state readability | 4 | 4 | 4.0 |
| D7 animation | 4 | not scored | open |
| D8 consistency | 4 | 4, provisional | 4.0 |

**SC-002 is not claimed.** The two reviewers saw different commits, both had reviewed earlier rounds and knew the changes, D7 has one score, and SC-002 wants separate fresh sessions on the release build. The UX lens gave 3 to D2, D3 and D4 one round before and said itself that part of the rise corrects its own reading of the scale. T684 stays open.

## Open findings, none of high severity

- The Assembler's front legs cover part of its work area at levels 25 and 50. The quarter turn keeps its outline apart from the Press (SC-003 allows 0.70, `stage-iou.txt`). The owner decides.
- With the machine card open, a red sign and the neighbour's chevron stand about 6 points apart.
- The crates of the depot stand mostly behind its hall.
- The loading bay is cut by the Mine button on tablets.
- The superseded look-C machine models stay in the project, because the look profile refers to them. They are not drawn.
- The floor shader's soft wear costs one sine pair per pixel; its price on the phone is not measured.
