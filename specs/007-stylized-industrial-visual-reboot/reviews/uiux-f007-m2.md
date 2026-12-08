# F007 M2 UI/UX review: the three directions in the real game (T634, Issue #830)

Role: UI/UX Reviewer (read-only, Medium, separate session). Covers FR-011a, FR-025, FR-026, FR-029, FR-036, UX-7, UX-8. It does not choose a direction (T635 and the owner). No product code, scene or setting was edited. I did not read the world-conformance, PO or rubric records.

## Method and build

| Item | Value |
|---|---|
| APK | dev GLES3 DevTools APK, sha256 `0bd6f358685cc480537b35e2f5412a8e3e5381cef0318ce2306ff8a94d9e5088` (built at dda0ad8b; hash verified on the device after install) |
| Device | emulator `IdleFactory_Test_API_36` as `emulator-5554`, 1080x2400, cold boot, host GPU, headless. Input only by `adb shell input tap`, observation by `adb exec-out screencap`. No host input injection |
| Dense state | the committed W005-L fixture (12 locations, all occupied, factory level 5), pushed into `IdleFactory-Dev/IdleFactory/Checkpoints/v2` with the app stopped (the journey script's `W005Push` writes to the non-dev `IdleFactory/` root, which a dev build does not read; I pushed the same two files to the dev root and removed the stray folder afterwards). Machine states change while the sim runs (store fills), so cue types differ between captures |
| Look switch | the dev overlay buttons F006, F007-A, F007-B, F007-C |
| 200 % text | `adb shell settings put system font_scale 2.0` (the game has no own text-scale setting; it follows the system), app relaunched, restored to 1.0 afterwards |
| 640x360, card t200, empty/locked | T629 cells in `reviews/comparison/` (real run camera, commit e0c7b023) |
| UX-8 | `scripts/test-unity.ps1 -TestFile <class>` per named suite, default profile (see section 5) |

Evidence (all in `reviews/uiux-f007-m2/`): `emu-{F006,A,B,C}-select-dense.png` (tiles: back, front, edge, overlap, badge taps; magenta circle = tap point, card shown below the world), `emu-t200-card-F006-A-B-C.png`, `t629-phoneL640-t200-dense.png` (F006, A / B, C), `t629-phoneP-card-t200-dense.png`, `t629-emuP-t100-partial.png`.

## Result table

| Check | F006 | A | B | C |
|---|---|---|---|---|
| 1 UX-7 select front / back / edge, card opens (emulator, dense, 1080x2400) | PASS | PASS with notes (N1, N2) | FAIL (F1, F2) | PASS with notes (N1, N3) |
| 1b no covered cue or selection frame | PASS | FAIL (F3) | FAIL (F2, F3) | PASS with note (N3) |
| 2 FR-011a 640x360, dense, t100 and t200 | PASS (whole factory visible) | FAIL (F4) | FAIL (F4) | FAIL (F4) |
| 3 FR-029 indicators not dominant | PASS | FAIL (F5) | FAIL (F5) | MARGINAL (F5) |
| 4 Card framing at 200 % text (emulator and T629 phoneP-card t200) | PASS | PASS | PASS (F1 applies to the world) | PASS |
| 5 UX-8 named suites under the profile | green (default) | NOT RUNNABLE (F6) | NOT RUNNABLE (F6) | NOT RUNNABLE (F6) |

## 1. UX-7 interaction (emulator, dense, 1080x2400)

In every direction a tap on the back row (row 1), front row (row 4) and an edge machine (right column) selected the tapped machine, drew a selection frame and opened the compact card (name, status, Upgrade, Details; at 200 % also checked). Details opens the full card in C at 200 % and the camera keeps the selected machine visible.

D3 check (front wins is decided by the layout-owned envelope, not the painted silhouette): taps on painted overhang pixels select the machine whose layout cell is under the finger, not the machine whose art is drawn there.
- C: tapping the smelter chimney that is painted over the row-2 pad (262,1105) selected the row-2 Miner (the machine behind), not the row-3 Smelter. Consistent with D3 and FR-026 (art does not change what a tap selects). In B the same probe inside the smelter's own cell (236,1040) selected the Smelter.
- Taps on a badge selected the badge's own machine in A and B.
- N1: because of D3 a player who taps the visible chimney or arm of a front machine can select the back one. This follows the decision, but the research R19 wording ("a tap on an opaque pixel of the front-most machine selects that machine") and D3 disagree. The M3 brief should state which one governs.

Camera note: in A and B the camera shifts by up to a row when the card opens (the world moves between taps), which makes repeated taps miss. The selected machine stays visible.

## 2. FR-011a 640x360 (T629 phoneL640 cells, dense, proposed geometry, 100 % and 200 %)

F006 shows the whole 12-machine factory with small cues. A, B and C do not: the real run camera (integer scale) shows about 6 machines in A, 2 to 4 in B and 2 in C. Cues are then larger than the machine pads, the Mine and Office controls overlap the world, and in B and C a cue is cut by the screen edge. 200 % text changes nothing beyond the HUD (same crop). This is a FAIL for all three prototypes and an M3 brief input: at the minimum-height class the fit-all camera rule (FR-025) is not met, so the selected machine cannot be shown with context, and layout independence from 12 (FR-036) is not shown at this class.

## 3. FR-029 indicator salience (all four looks)

Dense captures (emulator and T629): F006 cues are small glyphs above the pads. In A, B and C the indicator is the F006 badge glyph scaled to the machine art: roughly 0.5 to 0.65 of a machine's height in A and B (twelve identical saturated green, orange and red tiles), about 0.45 in C. They are the highest-chroma, highest-contrast shapes in the frame. A crude saturated-pixel count on T629 dense cells (not a salience measure, it also counts saturated art) gives 45 to 66 k px at emuP for every look while body area is 78 k (F006), 345 k (A), 487 k (B), 248 k (C), so the cues do not dominate by area at fit-all, but they do at phone-card and 640x360 where only 2 to 4 machines are visible (cue to body px ratio 0.93 A, 0.31 B, 0.43 C at phoneP-card t100). FR-028 says the lamp housing must be lower in salience than the F006 badge; the prototypes show badges larger than F006's, so that requirement is not demonstrated. Verdict for the Art Director: F006 pass, C marginal, A and B fail as built.

## 4. Card framing at 200 % text

Emulator (system font scale 2.0): the compact card (about 28 % of the screen) fits without clipping in F006, A, B and C, the HUD wraps (settings drop under the cash row) without overlap, the selected machine and its frame stay visible above the card. C Details at 200 %: card takes about half the screen, scrolls, shows "Press - level 52 of 100", rate and progress; the camera recentres so the selected machine stays visible. T629 phoneP-card t200 cells agree for all four looks. PASS. Not covered: Details at 200 % in A, B and F006 (same component, expected the same).

## 5. UX-8 named suites

How the profile is chosen: only through `DevLookProfileSource` (file `look-profile-dev.txt` in the dev persistence root, `IDLEFACTORY_DEV` define via a temporary `Assets/csc.rsp`) plus the holder scene `F007LookProfiles`, which `LookProfileHolder.LoadAndRegister` loads only when the scene is in the build settings; its own doc comment says "a plain editor run reaches the second branch" (no profiles, silent F006 fallback). None of the five named suites references a look profile; `test-unity.ps1` has no profile parameter; the only code that injects a non-F006 source in Play Mode is the T629 capture driver `F007BaselineCapturePlayerTests` (its own `CaptureLookSource`). There is therefore no supported way to run the named suites under A, B or C without a code change, which I did not make (finding F6).

Run at the default profile (F006), Play Mode, `scripts/test-unity.ps1 -TestFile`, each exit 0, counts above 0:

| Suite | Tests | Result |
|---|---|---|
| `Tests/PlayMode/CardCameraTests.cs` | 48 | 48 passed |
| `Tests/PlayMode/TextScaleLayoutTests.cs` | 26 | 26 passed |
| `Tests/PlayMode/RunHudLayoutTests.cs` | 238 | 238 passed |
| `Tests/PlayMode/F006/LayoutIndependenceTests.cs` | 20 | 20 passed |
| `Tests/PlayMode/F006/ReducedMotionWorldTests.cs` | 3 | 3 passed |
| `Tests/PlayMode/RunKeyboardFocusTests.cs` (focus and keyboard order) | 47 | 47 passed |

## Accessibility, screen classes, empty and error states

- Accessibility: 200 % text holds (section 4); 44 pt controls and keyboard order are covered by the suites above for F006 only. Cue meaning rests on glyph shape plus colour (arrow, bars, down arrow), not colour alone, in all looks. Not covered here: screen reader labels, physical phone, Windows player.
- Screen classes: portrait 1080x2400 on the emulator (all four looks, dense); 640x360, phone card, emuL, tabL from T629 cells (640x360 judged above; emuL and tabL not re-judged).
- Empty and locked locations (T629 emuP partial): locked pads show a lock and level in all looks. Empty pads are a faint dark outline in A (hard to see) and plain dark squares without any "build here" mark in B and C, where F006 shows a cross mark (N4, Medium: discoverability of building in empty locations).
- Error states: no error or persistence dialog appeared in any session; no failure state was provoked (not covered).

## Findings

| ID | Severity | Direction | Finding |
|---|---|---|---|
| F1 | High | B | At 1080x2400 the camera crops the dense factory: right column and top row are cut, edge machines' cues are clipped by the screen edge (same cause as T633 D1). |
| F2 | Medium | B | Selection frame is partly overdrawn by machine art or the machine's own badge (e.g. smelter, row 3) and clipped at the edge. |
| F3 | Medium | A, B | A back-row machine's badge sits on the machine behind it and covers that machine's upgrade chevron, so a cue reads as belonging to the neighbour (FR-026). |
| F4 | High | A, B, C | 640x360 dense: the factory does not fit the real run camera (6, 3, 2 machines visible); M3 brief input (FR-011a, FR-025). |
| F5 | Medium | A, B (C marginal) | Indicators are scaled F006 badges, larger than F006's, and are the most saturated shapes (FR-028, FR-029). |
| F6 | High (process) | A, B, C | UX-8 cannot be run under non-F006 profiles with the present test infrastructure; needs a test-only look-source fixture (as the capture driver already has) or a profile-parameterised run before M3 can claim "green per profile". |
| N1 | Info | all | D3 versus R19 tap wording (section 1). |
| N2 | Low | A, B | Camera shifts when the card opens or closes. |
| N3 | Low | C | A gold diamond cue sits on the pad edge between rows and reads as belonging to either neighbour. |
| N4 | Medium | A, B, C | Empty location affordance weaker than F006. |
| D7 | Info | B, A, C | The dev overlay covers the top rows (dev only), already in T633. |

## Commands and results

- Emulator booted headless from the main checkout, APK hash and fixture hashes verified (W005-L data sha256 prefix 7066eed1..., manifest 8c9d93d1...); `scripts/android-emulator-journey.ps1 -Scenario F005 -Steps Preflight,Launch,W005Push -LeaseOwner issue-830` (its "graphics device" log check failed; irrelevant to this review).
- Six `scripts/test-unity.ps1 -TestFile ...` runs above (art pipeline step ran and passed).
- Cleanup: font scale restored to 1.0, emulator and adb server killed, Unity run noise reverted (see report).

## Verdict

F006: PASS. A: FAIL (F3, F4, F5). B: FAIL (F1, F2, F3, F4, F5). C: CONDITIONAL, FAIL at 640x360 (F4), marginal salience (F5). The UX-8 per-profile requirement is not met for any prototype because it cannot be run (F6). Recommendation to T635: treat F4 and F6 as M3 brief inputs and gates for any chosen direction.
