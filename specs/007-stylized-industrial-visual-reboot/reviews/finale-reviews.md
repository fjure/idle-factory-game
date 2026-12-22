# Independent reviews of the finalisation (T701-T706, PR 914)

Five separate read-only model agents, 2026-12-22. None of them wrote code, art or documents of this phase. They are not a human acceptance: the owner's visual word is T687, the documents are T669.

| Lens | Rounds and commits | Final verdict |
|---|---|---|
| Unity architecture, code, regressions | 4: `85615d75`, `292884f3`, `65c2f8f2`, `a9f46e08` | PASS for the code |
| Art direction and world against `stufen-D.jpg`, `stufen-D-2.jpg` | 6: up to `525ee0f7` | PASS |
| Mobile UX, touch, readability (also the answering agent of trial round 1) | 6: up to `525ee0f7` | PASS |
| Performance and resources | 2: `85615d75`, `292884f3` | PASS |
| Tests, spec coverage, acceptance criteria | 4: `85615d75`, `292884f3`, `d9dd2970`, `a9f46e08` | PASS |

Round 4 of the architecture and the tests lens also covers the change of the floor test that followed `a9f46e08`. The performance lens stopped at `292884f3`: the later changes concern sign places, framing, yard depth, texture grading, floor tone and the wheel axis; by the producer's account they add no renderer and no material, and the figures in `f007-final-figures.txt` were taken again after them.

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

| Miners seemed to run in step: the wheel tumbled round the upright axis and closed to a line for all of them at once | UX | The wheel turns round its own axle, all four stages; `EveryWheelTurnsRoundItsOwnAxle` failed before and passes now (`6710e5ee`) |
| The right sign reached over the invisible tap area of the neighbour on tablets, unseen because the editor never took the screen size the tests asked for | Producer | `ScreenShape` sets a real size and density, the place depends on the sign size (`e19a6189`, `6710e5ee`) |

## Rubric (anchors 2.0.0), last scores

| Dimension | Art lens (`525ee0f7`) | UX lens (`525ee0f7`) | Mean |
|---|---|---|---|
| D1 silhouettes | 5 | 4 | 4.5 |
| D2 materials | 4 | 4 | 4.0 |
| D3 environment | 4 | 4 | 4.0 |
| D4 composition | 4 | 4 | 4.0 |
| D5 density | 4 | 4 | 4.0 |
| D6 state readability | 4 | 4 | 4.0 |
| D7 animation | 4 | 4, provisional | 4.0 |
| D8 consistency | 4 | 4 | 4.0 |

**SC-002 is not claimed.** Both reviewers had seen earlier rounds and knew the changes, D7 of the UX lens is provisional because no clip shows a stopped machine among running ones, and SC-002 wants separate fresh sessions on the release build. The UX lens gave 3 to D2, D3 and D4 one round before and said itself that part of the rise corrects its own reading of the scale. T684 stays open.

## Owner points of 2026-12-22, worked in after round 6

| Point | Change | Proof |
|---|---|---|
| Calmer upgrade sign | The bright frame is gone: a thin muted rim (`plate_2`), only the arrow is bright. Size, tap area and arrow contrast (5.8:1) unchanged | `test_the_chevron_is_calm_and_as_legible_as_before` |
| Ladle hidden by the warning | The Smelter's signs stand on its left rim; ladle and fire door are free at every stage, phone and tablet | `ASignOpensItsOwnMachineAndCoversNoOther`, part `CheckDistances` |
| Distance of signs | Left signs stand further in and higher; at least 10 pt instead of about 6 on a phone of 411 pt and on a tablet, with the card of a machine open and closed. On the smallest phone (360 pt wide) at least 6 pt, because the whole site is smaller there | `WithTheCardOfAMachineOpenTheSignsKeepTheirDistance` |
| Overlaps at 200 % text | The name of a value stays above it, the corner glyph has its own room, the strip stays one row at 411 pt | `F5_AtLargeTextNoPartOfTheStripLiesOnAnother` |
| Loading bay on tablets | The bay lies left of the depot, clear of the Mine button and the bars in all four screen shapes | `EveryMachineAtLevel50AndTheDepotStandInsideTheViewAtEveryScreenShape` |
| Four missing tests | Signs after a prestige, suspension and return, stop of the depot, lock labels | `AfterAPrestigeNoMachineAndNoSignOfTheOldFactoryStays`, `ASuspendedGameComesBackWithTheSameMachinesWithoutAJump`, `TheDepotComesToRestAndGoesOnFromThere`, `ALockedLocationShowsItsLevelOnThePadUntilItOpens`, `ALockedLocationLosesItsLabelWhenTheFactoryReachesItsLevel` |

## Open findings, none of high severity

- With a warning and an upgrade at once, the chevron of a Smelter lies over part of its side tank. Fire door, ladle and feed tray are free.
- On the smallest phone (360 pt wide) signs of different machines keep 6 pt, not 10.
- Near-white steel grades slightly above full white, so the brightest highlights can clip.
- The Assembler's front legs cover part of its work area at levels 25 and 50. The quarter turn keeps its outline apart from the Press (SC-003 allows 0.70, `stage-iou.txt`). The owner accepted the turn on 2026-12-22.
- The crates of the depot stand mostly behind its hall.
- The superseded look-C machine models stay in the project, because the look profile refers to them. They are not drawn.
- The floor shader's soft wear costs one sine pair per pixel; its price on the phone is not measured.
