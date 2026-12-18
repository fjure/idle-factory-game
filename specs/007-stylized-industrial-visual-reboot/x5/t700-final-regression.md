# T700 final regression (X5 Gate A, G-A2)

Status 2026-12-18: run 1 is complete on the old branch composition. Run 2 on the clean integration branch is pending; it runs after Pixel segment 1, because of the Unity lease.

## Run 1: `claude/f007-t700-portrait` at 34785680

Composition: main 1790da6c, plus the 26-commit R1.1/D2 decision chain (including `DevTools/SpikeD2` and `art-source/f007/spike-d2`), plus the T700 commits and the gap fixes:
- UiIcon portrait strip;
- 640×360 leftovers;
- 41 test-id rows;
- the restored `SettingsSheetTests` case;
- a new portrait size-change test.

Unity 6000.6.0f1, `scripts/test-unity.ps1`, worktree `w/t700`, under the `unity,emulator` leases (owner `x5-t700-regression`).

| Suite | Result dir | Total | Passed | Failed |
|---|---|---|---|---|
| Edit Mode | `test-results/unity/20261218T173539000Z` | 3621 | 3618 | 3 |
| Play Mode | `test-results/unity/20261218T174951795Z` | 2736 | 2713 | 23 |
| Windows test player | `test-results/unity/20261218T183855309Z` | 113 | 99 | 14 |
| Test-id comparison vs `origin/main` | — | 4357 ids | PASS (all missing ids mapped) | — |
| Art pipeline (`test-art-pipeline.ps1`, at da160102) | — | 885 | 885 | 0 |

### Classification

**Edit Mode, 3 failures: caused by the D2 spike in the decision chain, not by T700.**
- `DevSceneScriptCheckTests.EveryBuildPlayerCallThatCanCarryTheDevToolsDefineAssertsItsDevScenesFirst`
- `LookProfileIsolationTests.NoAssemblyOutsideTheDevToolsTestsReferencesTheDevToolsAssembly`, with offender `IdleFactory.SpikeD2.Editor`
- `LookProfileIsolationTests.NoAssetOutsideTheDevHolderReferencesAPrototypeProfileOrPrototypeArt`: `F007D2Spike.unity` references the C prototype material and indicator art.

They also fail on 4447a688 (handoff), and they cannot fail on main, where `DevTools/SpikeD2` does not exist. Merging the branch as it stands would bring them into main.

**Consequence:** the T700 PR uses a clean branch, `claude/f007-t700-main` (85bea29a). It is built from:
1. `origin/main`;
2. one docs commit carrying the decision chain's `specs/` state (f0823715, `git restore --source=4447a688 -- specs`);
3. the cherry-picked T700 commits a470a28f..85bea29a.

The D2 spike code, its art-source and its run script stay on the spike branches. This updates `integration-strategy.md` §2 and §4.

**Play Mode, 23 failures**, in three groups:
- the lifecycle group (`FactoryRuntimeHostTests`, `LiveGapHostTests`, `OfflineSummaryPanelTests`, `RunLifecycleClassificationTests`, `RunLifecycleTests` and `RunPanelCompositionTests`; 20 tests);
- the desktop-only SessionLog checks (2 tests);
- the known flake, SessionLog 390x844 at 200 % (1 test).

The same 23-test group failed on base 4447a688 in the earlier baseline run. Its suspected cause is `Application.isMobilePlatform` under the editor target. **This is not yet proven pre-existing on main.** Run 2 adds a main baseline of exactly these classes.

**Windows test player, 14 failures. New in this run**; the earlier run on 282efcb2 passed 113/113.
- pixel-stability checks of the A/B/C site worlds, with 2,000 to 7,700 changed pixels where 0 are allowed;
- `PixelCrispnessTests` at 640/641 (777 non-uniform blocks);
- `W006VRealScenePlayerTests` C-94 (79 against 80);
- `HubPlayerTests` (`slot.occupied` false).

None of the changed files since 282efcb2 touches these areas: the only changes are test edits for UiIcon, TextScale, IndicatorAnchor, DeckComposite, SettingsSheet and RunHudLayout, plus docs. The leading hypothesis is the host environment during the run, at 19:38 local time: display state or a locked screen, and GPU work by another process. That is not proven. Run 2 repeats the player suite. If the failures reproduce on the clean branch, they get bisected against 282efcb2 before the PR.

### Noise cleaned after run 1
In `w/t700`:
- `ProjectSettings/ProjectSettings.asset` was restored (+132/-2, iOS icon slots).
- 35 `.png.meta` files under `Art/F007/Prototype/B/Environment` were restored.
- `Assets/UI Toolkit/` (`UnityDefaultRuntimeTheme.tss` and its metas) and `Assets/UI Toolkit.meta` were deleted.
- The worktree is clean.

## Run 2 (pending): `claude/f007-t700-main` at 85bea29a
1. Baseline the 23 Play Mode failures on `origin/main` (same worktree, before checkout of the head): `-TestFile` per failing class.
2. On 85bea29a:
   - full Edit Mode, full Play Mode (`-TimeoutSeconds 6000`) and the Windows test player;
   - `scripts/check-settings-noise.ps1 -Commit 85bea29a`;
   - the test-id comparison;
   - a URP/graphics diff review (`git diff origin/main..85bea29a -- ProjectSettings/GraphicsSettings.asset ProjectSettings/QualitySettings.asset 'Assets/**/*URP*.asset'`).
3. Emulator journey with the portrait lock, plus the merged-manifest `configChanges` check (`orientation|screenSize|smallestScreenSize|screenLayout|density|uiMode`) from the next Android build.
4. Classify the results and write the follow-up list. Then the PR, with the owner's OK.

Still open after T700 (follow-ups, not part of T700):
- the `DevTools/ContinuousCameraEnginePlayTests` 640×360 rows (a T659 evidence harness), which WP-C (camera) replaces;
- a decision on the Python art tooling that is kept on purpose for historical landscape evidence (classified in `reviews/t700-test-map.md`).
