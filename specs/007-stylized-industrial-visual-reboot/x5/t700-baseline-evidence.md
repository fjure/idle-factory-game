# T700 Clean `origin/main` Baseline Evidence & Pre-Existing Test Debt

Date: 2026-12-19  
Baseline commit: `origin/main` @ `1790da6c` (`Merge pull request #912 from fjure/maqa/issue-904-r1-evaluation`)  
Candidate commit: `claude/f007-t700-main` @ `85bea29a` (worktree `w/t700m`)

## 1. Play Mode Proof (23 / 23 Pre-Existing)
All 7 failing Play Mode classes from T700 Run 2 were executed individually on clean detached `origin/main` (`1790da6c`) on the same host and Unity version (`6000.6.0f1`). Every single one of the 23 failures reproduced identically:

| Test Class | `origin/main` Fails | T700 Run 2 Fails | Classification |
|---|---:|---:|---|
| `FactoryRuntimeHostTests` | 1 | 1 | Pre-existing (`PauseAndFocusLossExcludeBackgroundTimeAndResumeFromFreshBoundaries`) |
| `LiveGapHostTests` | 3 | 3 | Pre-existing (all 3 identical) |
| `OfflineSummaryPanelTests` | 5 | 5 | Pre-existing (all 5 identical) |
| `RunLifecycleClassificationTests` | 4 | 4 | Pre-existing (all 4 identical) |
| `RunLifecycleTests` | 5 | 5 | Pre-existing (all 5 identical) |
| `RunPanelCompositionTests` | 2 | 2 | Pre-existing (all 2 identical) |
| `SessionLogPanelTests` | 5 (3 portrait + 2 landscape) | 3 (portrait) | Pre-existing (2 landscape cases removed by T700 portrait-only) |
| **Total** | **25** (23 portrait + 2 landscape) | **23** | **0 T700/F007 regressions** |

Baseline XML/log folders (in `w/t700m/test-results/unity/`):
- `FactoryRuntimeHostTests`: `20261219T123513274Z/PlayMode-results.xml`
- `SessionLogPanelTests`: `20261219T133617489Z/PlayMode-results.xml`
- (Full console log captured in conversation task `task-293`.)

## 2. Edit Mode Failures (2 / 2 Unity Re-Save Noise)
On T700 Run 2 (`85bea29a`), `3619 / 3621` Edit Mode tests passed. The 2 failures were:
- `RenderPipelineConfigurationTests.TheGlobalSettingsAssetKeepsItsSettingsListAndTheAuthoritativeStrippingValues`
- `RenderPipelineConfigurationTests.TheGlobalSettingsGuardFailsOnAnEmptiedListAndOnLostOrFlippedStrippingValues`

Both reported: `Assets/IdleFactory/Rendering/UniversalRenderPipelineGlobalSettings.asset (a noisy Unity re-save? restore it with git checkout)` — `m_Settings.m_RuntimeSettings.m_List has no entries`. Restoring the committed asset resolves both cleanly; the committed asset on `85bea29a` has no diff against `origin/main`.

## 3. Windows Test Player
- Run 1 (`34785680`): `99 / 113` (14 fails, environment-dependent).
- Run 2 (`85bea29a`): **`113 / 113` passed** (`20261219T012226508Z/PlayerPlayMode-results.xml`).

## 4. Separate Technical Debt (Follow-up Issues — NOT T700 Blockers)
1. **TD-T700-01 (Lifecycle/Focus Editor Tests — 20 tests):** Under the Windows Editor target, `Application.isMobilePlatform` causes desktop focus semantics to run in tests asserting mobile departure/rotation behavior. Fix by injecting `LifecyclePlatform` explicitly in the test fixtures.
2. **TD-T700-02 (SessionLog Desktop-Only Checks — 2 tests):** Same `isMobilePlatform` seam in `SessionLogPanelTests`.
3. **TD-T700-03 (SessionLog `phone-portrait 390x844 @200%` — 1 test):** `focused 'session-log-last-export' is not scrolled into view (bottom)` (`774.0f` vs `747.5f`, pre-existing on `origin/main`).
4. **TD-T700-04 (Unity Batch-Mode Settings Noise):** Batch runs overwrite `UniversalRenderPipelineGlobalSettings.asset`, `ProjectSettings/ProjectSettings.asset`, and 35 `.png.meta` files under `Art/F007/Prototype/B/Environment/`.
