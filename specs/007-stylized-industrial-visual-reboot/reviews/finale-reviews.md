# Independent reviews of the finalisation (T701-T711, PR 914)

Five separate read-only model agents, 2026-12-22 and 23. None of them wrote code, art or documents of this phase. They are not a human acceptance: the owner's visual word is T687, the documents are T669.

| Lens | Rounds and commits | Final verdict |
|---|---|---|
| Unity architecture, code, regressions | 6: `85615d75`, `292884f3`, `65c2f8f2`, `a9f46e08`, `2e343edb`, `6def855f` | PASS for the code |
| Art direction and world against `stufen-D.jpg`, `stufen-D-2.jpg` | 8: up to `525ee0f7`, then `2e343edb`, `6def855f` | PASS |
| Mobile UX, touch, readability (also the answering agent of trial round 1) | 8: up to `525ee0f7`, then `2e343edb`, `6def855f` | PASS |
| Performance and resources | 4: `85615d75`, `292884f3`, `2e343edb` (FAIL for the phone procedure), `6def855f` | PASS for code and documents; the dry run of the phone procedure it asked for ran on the emulator on 2026-12-23 (`finale-evidence.md`) |
| Tests, spec coverage, acceptance criteria | 6: `85615d75`, `292884f3`, `d9dd2970`, `a9f46e08`, `2e343edb` (FAIL, one serious finding), `6def855f` | PASS |

The minor findings of the last rounds changed three things after `6def855f`: the gap between the two signs of a Smelter grew from 0.12 to 0.18 units (it was calculated as 2.75 points on the smallest phone, 3 are asked for), the card test now demands a Smelter and three other machines with both signs, and the phone script checks the build, the reading of the folder and the return of the saves.

## Round of 2026-12-23 on the five additions (`dfbb798d`) and the check of the repairs (`c4e77980`)

| Lens | Verdict on `dfbb798d` | What was found | Repair | Verdict on `c4e77980` |
|---|---|---|---|---|
| Architecture | FAIL, 2 serious | The last steam stayed over another look after a switch; the promise that each addition is one commit was not true. Minor: steam and glow ignored the dimming of the build mode | `ReleaseSlots` clears the mesh; the promise is corrected; both follow the tint of the machine. Test: `SteamAndGlowStepBackWithAMutedSmelterAndVanishWithTheLook` | PASS |
| Art | PASS, keep all five | Minor: puffs over the machine behind, glow coloured the iron, crates of the bay larger than those of the depot | Lower and shorter plume, smaller glow, crate sizes closer together | PASS |
| Mobile UX | FAIL, 1 serious, older than the additions | The upgrade sign blinked beside a steady warning when a machine waited for a moment in every cycle | No upgrade sign while a problem sign is held; `AProblemSignStaysForAMomentSoItNeverBlinks` covers it | PASS |
| Performance | PASS | The hash check of the phone script failed open with a wrong path; figures in two documents were old | Both repaired | PASS |
| Tests, spec | FAIL, 2 serious | The proof of "allocates nothing" used a counter that always gives 0 in the editor; the new shader baseline had no report behind it yet. Minor: weaker count in the card test, warnings not tied to one main line, no check of signs against the edge of the world view | `GcAllocationCounter` with a positive control; the release build measured 374 and 370, exactly the baseline; three stricter checks | PASS |

## Findings of high severity and what became of them

| Finding | Lens | Fix |
|---|---|---|
| The view was the mirror image of the approved picture | Art | View of 152 degrees (`292884f3`) |
| Signs covered the machine of the next row, or the fire door of their own | Art, UX | Fixed place on the pad rim, test over 12 locations, 4 stages, 2 screen shapes (`65c2f8f2`) |
| A tap on a sign opened the machine below it | Architecture | `MachineIndicatorView.TryHitSign`, tested (`65c2f8f2`) |
| Signs looked like they flickered | UX, art | The strip was recorded at a wrong speed. A hold was added, and `AProblemSignStaysForAMomentSoItNeverBlinks` proves it; the clips contain no machine that changes its state. The hold counts from the end of the problem after the architecture lens found that short repeated waits could still blink (`eead5012`) |
| Pictures for 200 % text did not show 200 % | UX | Capture fixed, taken again |
| The test for the distance with an open card opened only the build card | Tests, round 5 | `WithTheCardOfAMachineOpenTheSignsKeepTheirDistance` opens the card of real machines on three screens (`6def855f`) |
| Several machines share one main line, against the letter of FR-024; the old trace test was replaced | Tests | FR-024 amended after the owner's order of bundled lines. **Pending** until the owner signs T669 |
| An upright grid on the floor against turned pads | UX | Floor without joints |
| Steel and dark iron alike, wide empty yard | UX | Cooler steel, warmer iron, shorter yard, group nearer the middle (`eead5012`) |

| Miners seemed to run in step: the wheel tumbled round the upright axis and closed to a line for all of them at once | UX | The wheel turns round its own axle, all four stages; `EveryWheelTurnsRoundItsOwnAxle` failed before and passes now (`6710e5ee`) |
| The right sign reached over the invisible tap area of the neighbour on tablets, unseen because the editor never took the screen size the tests asked for | Producer | `ScreenShape` sets a real size and density, the place depends on the sign size (`e19a6189`, `6710e5ee`) |

## Rubric (anchors 2.0.0), last scores

| Dimension | Art lens (`c4e77980`) | UX lens (`c4e77980`) | Mean |
|---|---|---|---|
| D1 silhouettes | 5 | 4 | 4.5 |
| D2 materials | 4 | 4 | 4.0 |
| D3 environment | 4 | 4 | 4.0 |
| D4 composition | 4 | 4 | 4.0 |
| D5 density | 4 | 4 | 4.0 |
| D6 state readability | 4 | 4 | 4.0 |
| D7 animation | 4 | 4 | 4.0 |
| D8 consistency | 5 | 4 | 4.5 |

**SC-002 is not claimed.** Both reviewers had seen earlier rounds and knew the changes, and SC-002 wants separate fresh sessions on the release build. The art lens raised D1 and D8 to 5 because the signs no longer hide the level 10 parts of a Press; its table for D7 notes that it could not confirm the phases of every machine loop. The UX lens gave 3 to D2, D3 and D4 one round before `6def855f` and said itself that part of the rise corrects its own earlier reading.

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

- The glow of a working Smelter colours its fire door and ladle: the dark iron looks brown.
- At 200 % text the open card of a machine hides the loading bay. The steps "much" and "full" of the depot differ by one crate on the bay.
- `check-release-build.ps1` still compares the Windows player with the shader figures of T615; that check will differ until the player is measured again. The APK figures are measured.
- The upper sign of a Press stands over the gap behind its pad and can look loose there.
- The parts of the Press that the sign test protects are rectangles measured from a picture; a changed Press model needs them measured again.
- With a warning and an upgrade at once, the chevron of a Smelter lies over part of its side tank. Fire door, ladle (both tested) and feed tray (judged on pictures) are free.
- On the smallest phone (360 pt wide) signs of different machines keep 6 pt, not 10.
- Near-white steel grades slightly above full white, so the brightest highlights can clip.
- The Assembler's front legs cover part of its work area at levels 25 and 50. The quarter turn keeps its outline apart from the Press (SC-003 allows 0.70, `stage-iou.txt`). The owner accepted the turn on 2026-12-22.
- The superseded look-C machine models stay in the project, because the look profile refers to them. They are not drawn.
- With a card open and 200 % text, all twelve machines offer slightly less than an unbroken 44 pt square on a phone at first, and on the smallest phone the card covers part of the last row. Dragging and zooming, which work with an open card, give every machine the full square (`WithACardOpenAndTheLargestTextEveryMachineAndEveryButtonAnswersATouch`). Measured, first view and after one zoom step: 411 pt phone 40 to 44 pt, then 51 to 59; 360 pt phone 18 to 38 pt, then 46 to 50; tablet 47 to 55 pt at once.
- "FULL" beside a shortage at 200 % text moves the gear to a second row on a phone of 411 pt; on smaller phones other values do so too. Nothing overlaps. Left to F008.
- The slowest percent of the GPU time is over 6 ms by the R1 method in two of three runs; the per-frame method needs the owner's consent (`performance-final.md`, section 3).
- The process memory on the phone is 51 MB above F006: above the goal of 40 MB, inside the tolerable 60 MB of the owner's provisional budget; about 18 MB are unexplained and weaker phones are not measured (`performance-final.md`, section 10).
- A machine in short supply looks like a stopped one (`finale-evidence.md`, "Can players tell which machines produce?").

## Round on the owner's seven points (`a203ff7a`, 2026-12-23)

Two fresh agents, read-only. Their verdicts are agent evidence and replace no human rating.

| Lens | Verdict | What was found | What was done |
|---|---|---|---|
| Test/QA and Architecture | FAIL (documents and two tests; no defect in the shipped code) | p99 of the ten-minute run by the R1 method (6.003 ms) not reported; touch test up to 2 pt too lenient, zoomed on covered points, did not check the controls beside the card; header test used "100%", the game shows "FULL"; wrong power state, heat figures, workload and unexplained memory | Recomputed and corrected in `performance-final.md` and `budget-set-v2.md`; both tests made stricter; the "FULL" case turned out to be a real limit and is listed above |
| UI/UX | Game: PASS. Human test page: FAIL | Regions of the material test no longer matched the picture, no concrete; only 3 instead of 10 three-second pictures and no cause asked; outlines far larger than on a phone; no anchors for the ratings; fixed order; no way back | Page rebuilt: ten regions checked by eye, ten new scenes shown for three seconds with the cause asked afterwards, outlines at phone size, a text for 1, 3 and 5 points, order mixed per person, one step back. The second check found three scenes whose store filled up between key and picture; the capture test now compares both, and all scenes were taken again. Nobody has taken the test yet |

Second check on `aa76581d`: Test/QA and Architecture **PASS**, UI/UX (test page) **PASS**. The shipped code is the same as in `a203ff7a`; only three test files changed.

**After that check** a red test run led to a real fault: jagged patches in the floor with the shaders of the Android target, caused by the half-precision wave of `a203ff7a`. Fixed in `ffa4286c` and `8202e3b6` with a new test (`finale-evidence.md`). Test/QA and Architecture on the fix: **PASS**; its three medium points (phone figures need a caveat, the test needs its own Android limit, the exact cause is not proven) are done. It found no similar calculation in the other shipped F007 shaders (by reading), and no patches in the phone pictures.

Known limits of the page: the signs are visible in the films, so part 1 measures sign and motion together. In part 2 the answer is given after the three seconds, not within them. The reason of a standstill (material, full, off) is read from the sign the game shows; working or standing comes from the game's own state. The result table shows the states over all colours together; the copied text has every single answer, two pictures per state and filter. No scene of part 2 has a full store, because then nearly every machine stops; that sign is asked in part 4. The rates of F006 for SC-008 are compared by hand.

Closed on 2026-12-23: the run with 12 Smelters (steam and glow cost about 0.03 ms), the store that read 0 % with crates on the bay (now "<1%"), and the cost of the floor shader (measured and lowered).
