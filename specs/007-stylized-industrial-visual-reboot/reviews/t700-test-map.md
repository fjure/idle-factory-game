# T700 test map (portrait only, F007 FR-011b)

One line per changed test file under Assets/IdleFactory/Tests. kept = intent unchanged, changed = edited, removed = test(s) deleted because they only exercised landscape. tasks.md names this file portrait-only-test-map.md; the coordinator asked for t700-test-map.md.

- DevTools/DevToolsOverlayPlacementTests.cs: changed: landscape screen, layout or orientation parameter removed (portrait intent kept) (+1/-1)
- EditMode/AndroidRuntimeRotationTests.cs: changed: activity pins portrait; new guard tests for portrait player settings (code and serialized) (+25/-15)
- EditMode/CameraScaleModelTests.cs: changed: landscape screen, layout or orientation parameter removed (portrait intent kept) (+7/-3)
- EditMode/F006/AttentionModelTests.cs: changed: landscape screen, layout or orientation parameter removed (portrait intent kept) (+1/-3)
- EditMode/F006/DeckCompositeProofTests.cs: changed: landscape screen, layout or orientation parameter removed (portrait intent kept) (+1/-1)
- EditMode/F006/DeckTestSupport.cs: changed: landscape screen, layout or orientation parameter removed (portrait intent kept) (+1/-2)
- EditMode/F006/DeckWiringTests.cs: changed: landscape screen, layout or orientation parameter removed (portrait intent kept) (+1/-1)
- EditMode/F006/LatticeGeometryExportTests.cs: changed: 3 columns only; export no longer rewrites the frozen JSON (+9/-11)
- EditMode/F006/RunViewportDriverTests.cs: removed: rotation refit tests (no landscape) (+1/-73)
- EditMode/F006/StageTriptychDeltaTests.cs: changed: landscape screen, layout or orientation parameter removed (portrait intent kept) (+0/-2)
- EditMode/F006/TestLayouts.cs: changed: landscape screen, layout or orientation parameter removed (portrait intent kept) (+5/-1)
- EditMode/F006/ViewBoundsTests.cs: removed: 4-column layout and rotation refit test (+2/-19)
- EditMode/F006/WorldLayoutParityTests.cs: changed: skips the retired 4-column snapshot rows; columns always 3 (+17/-10)
- EditMode/F006/WorldLayoutValidationTests.cs: changed: landscape screen, layout or orientation parameter removed (portrait intent kept) (+5/-7)
- EditMode/F007/ContinuousCameraTests.cs: changed: classes are portrait only (emuP, tabP 1600x2560, phoneP-card t100/t200, phoneP-360pt); landscape cases removed (+10/-49)
- EditMode/F007/F007AEnvironmentTests.cs: changed: landscape screen, layout or orientation parameter removed (portrait intent kept) (+1/-1)
- EditMode/F007/F007BEnvironmentTests.cs: changed: landscape screen, layout or orientation parameter removed (portrait intent kept) (+1/-1)
- EditMode/F007/F007CEnvironmentTests.cs: changed: landscape screen, layout or orientation parameter removed (portrait intent kept) (+1/-1)
- EditMode/F007/LayoutPitchTests.cs: changed: landscape screen, layout or orientation parameter removed (portrait intent kept) (+1/-5)
- EditMode/ScreenClassScaleTableTests.cs: changed: landscape device and point rows removed, tablet-portrait row added; former-violation test removed (landscape-only) (+8/-39)
- EditMode/SlotGridLatticeTests.cs: changed: landscape screen, layout or orientation parameter removed (portrait intent kept) (+6/-6)
- PlayMode/ArtFallbackTests.cs: changed: landscape screen, layout or orientation parameter removed (portrait intent kept) (+1/-1)
- PlayMode/BuildCardTests.cs: changed: portrait-only screens; landscape and rotation cases removed (+5/-81)
- PlayMode/CardCameraTests.cs: removed: rotation test; shares simplified (+1/-34)
- PlayMode/ContractsAutoDeliverPanelTests.cs: changed: landscape screen, layout or orientation parameter removed (portrait intent kept) (+0/-1)
- PlayMode/ContractsPanelTests.cs: changed: landscape screen, layout or orientation parameter removed (portrait intent kept) (+0/-1)
- PlayMode/F006/AttentionDisplayTests.cs: changed: landscape screen, layout or orientation parameter removed (portrait intent kept) (+1/-1)
- PlayMode/F006/AttentionMarkerSceneTests.cs: changed: landscape screen, layout or orientation parameter removed (portrait intent kept) (+1/-1)
- PlayMode/F006/BaselineMatrixTests.cs: changed: landscape screen, layout or orientation parameter removed (portrait intent kept) (+0/-3)
- PlayMode/F006/DeckRenderTests.cs: changed: landscape screen, layout or orientation parameter removed (portrait intent kept) (+2/-2)
- PlayMode/F006/DepositViewTests.cs: changed: landscape screen, layout or orientation parameter removed (portrait intent kept) (+3/-4)
- PlayMode/F006/GateCFixTests.cs: removed: C-F2 rotation section (+4/-96)
- PlayMode/F006/LayoutIndependenceTests.cs: changed: landscape screen, layout or orientation parameter removed (portrait intent kept) (+1/-1)
- PlayMode/F006/SurfaceConsistencyTests.cs: changed: landscape screen, layout or orientation parameter removed (portrait intent kept) (+0/-1)
- PlayMode/F006/TestLayouts.cs: changed: landscape screen, layout or orientation parameter removed (portrait intent kept) (+1/-1)
- PlayMode/F007/DenseLayouts.cs: changed: landscape screen, layout or orientation parameter removed (portrait intent kept) (+2/-2)
- PlayMode/F007/F007CR1LookTests.cs: changed: landscape screen, layout or orientation parameter removed (portrait intent kept) (+0/-4)
- PlayMode/F007/IndicatorAnchorTests.cs: changed: landscape screen, layout or orientation parameter removed (portrait intent kept) (+1/-5)
- PlayMode/F007/OverhangTapTests.cs: changed: landscape screen, layout or orientation parameter removed (portrait intent kept) (+3/-6)
- PlayMode/HubPanelTests.cs: removed: landscape-entry test; rotation test renamed to a configuration-change test (+5/-23)
- PlayMode/IndustryPanelTests.cs: changed: landscape screen, layout or orientation parameter removed (portrait intent kept) (+0/-1)
- PlayMode/ItemsPanelTests.cs: changed: landscape screen, layout or orientation parameter removed (portrait intent kept) (+0/-1)
- PlayMode/KeyboardTraversalTests.cs: changed: landscape screen, layout or orientation parameter removed (portrait intent kept) (+2/-2)
- PlayMode/MachineCardStorageLineTests.cs: changed: landscape screen, layout or orientation parameter removed (portrait intent kept) (+1/-1)
- PlayMode/MachineCardTests.cs: changed: landscape screen, layout or orientation parameter removed (portrait intent kept) (+4/-11)
- PlayMode/MachinePanelGuidanceTests.cs: removed: phone-landscape reason test; 640x480 test now compact portrait (+1/-52)
- PlayMode/MarketSellPanelTests.cs: changed: landscape screen, layout or orientation parameter removed (portrait intent kept) (+2/-2)
- PlayMode/NavigationInputTests.cs: changed: landscape screen, layout or orientation parameter removed (portrait intent kept) (+3/-3)
- PlayMode/OfflineSummaryPanelTests.cs: changed: landscape screen, layout or orientation parameter removed (portrait intent kept) (+1/-2)
- PlayMode/OreVeinPanelTests.cs: changed: landscape screen, layout or orientation parameter removed (portrait intent kept) (+1/-1)
- PlayMode/PersistentLayerTests.cs: removed: landscape status band, landscape C1 and band tests; kept portrait/hub/zoom tests (+2/-226)
- PlayMode/PrestigePanelTests.cs: changed: landscape screen, layout or orientation parameter removed (portrait intent kept) (+0/-1)
- PlayMode/ResearchPanelTests.cs: changed: landscape screen, layout or orientation parameter removed (portrait intent kept) (+0/-1)
- PlayMode/RunDeviceProfileTests.cs: changed: ShellOrientation assertions removed; devices portrait (+15/-19)
- PlayMode/RunHudLayoutTests.cs: removed: landscape branches and the rotation relayout test (+3/-59)
- PlayMode/RunKeyboardFocusTests.cs: changed: landscape screen, layout or orientation parameter removed (portrait intent kept) (+0/-1)
- PlayMode/RunLifecycleClassificationTests.cs: changed: landscape screen, layout or orientation parameter removed (portrait intent kept) (+6/-6)
- PlayMode/RunLifecycleTests.cs: changed: landscape screen, layout or orientation parameter removed (portrait intent kept) (+2/-2)
- PlayMode/RunPanelCompositionTests.cs: changed: landscape screen, layout or orientation parameter removed (portrait intent kept) (+1/-1)
- PlayMode/RunShellFocusAndLabelsTests.cs: changed: landscape screen, layout or orientation parameter removed (portrait intent kept) (+1/-1)
- PlayMode/RunShellLayoutAssertions.cs: changed: landscape screen, layout or orientation parameter removed (portrait intent kept) (+3/-5)
- PlayMode/RunShellTestSupport.cs: changed: landscape screen, layout or orientation parameter removed (portrait intent kept) (+6/-5)
- PlayMode/ScreenClassScalePlayTests.cs: removed: landscape devices and the 1280x720 tolerance test (+1/-48)
- PlayMode/SettingsSheetTests.cs: removed: two landscape-only radio tests; gear test portrait only (+2/-47)
- PlayMode/SlotGridTests.cs: changed: wide window now expects 3 columns (+6/-6)
- PlayMode/StartupHudTests.cs: changed: landscape screen, layout or orientation parameter removed (portrait intent kept) (+0/-3)
- PlayMode/StartupStatusPanelTests.cs: changed: landscape screen, layout or orientation parameter removed (portrait intent kept) (+0/-1)
- PlayMode/StateCueOverlayTests.cs: changed: landscape screen, layout or orientation parameter removed (portrait intent kept) (+3/-3)
- PlayMode/UiIconIntegrationTests.cs: changed: landscape screen, layout or orientation parameter removed (portrait intent kept) (+1/-5)
- PlayMode/UiReviewFixesTests.cs: changed: landscape screen, layout or orientation parameter removed (portrait intent kept) (+0/-1)

## Re-baselined F004-B2 frames (T700)

Wide desktop windows no longer render the 4-column landscape lattice, so these 10 committed post-switch (B2) frames were regenerated with `IDLEFACTORY_RENDER_BASELINE_WRITE=1`: `w003s-640x480-shell/world`, `w004v-nmin-640x480-world`, `w004v-fitall-640x480-world`, and `w003s-world`, `w004v-nmin-world`, `w004v-fitall-world` for 1280x720 and 1920x1080. B1 (pre-switch) frames are untouched, and the other B2 frames (phones, tablet, the 1280x720 and 1920x1080 shells) keep their old bytes. Reviewed old against new: the same machines and overlays now sit in 3 columns by 4 rows, nothing is clipped, and the world is not empty. The 640x480 shell now uses the compact portrait strip and bottom action row (a 640x480 window is a compact portrait class).
- UiIconIntegrationTests: the Store glyph is not expected in a compact portrait strip (hidden by design, T433); the 640x480 scene window is that class now.
- UiIconIntegrationTests (second change): the surface test runs in the desktop 1280 window; a new case `ACompactPortraitStripShowsItsRestyledIconsWithoutTheStoreGlyph` (phone-portrait 360 and scene 640x480, 100 and 200 percent, Hud surface) keeps the compact strip covered. Unverified until the parent's Play Mode run.

## Gaps closed before final regression

1. UiIcon portrait-strip coverage: after moving the surface test to the desktop 1280 window, no test covered the compact portrait strip. `UiIconIntegrationTests.ACompactPortraitStripShowsItsRestyledIconsWithoutTheStoreGlyph` now asserts the compact portrait class, a visible strip, no placeholder icons, and the cash, settings and hub-entry keys (no Store glyph expectation) at 360x640 and 640x480, 100 and 200 percent. Written without a Unity run: unverified until the parent's run.
2. Landscape remnants under `tools/`: all are closed F006/F007 evidence tooling (recorded captures were landscape) or the frozen F006 snapshot `tools/art-pipeline/f006/lattice-geometry.json`, and were kept unchanged. The T700 export test no longer overwrites that snapshot (it asserts the file stays in place), so nothing needs regenerating; the compositor and the A03 tooling still read its landscape rows.
3. Static T700 checks: `ProjectSettings.asset` has `defaultScreenOrientation: 0` (Portrait) and all four autorotate flags 0 (guarded by `AndroidRuntimeRotationTests`); `IdleFactoryGameActivity` forces `SCREEN_ORIENTATION_PORTRAIT`; the custom manifest leaves `screenOrientation` and `configChanges` to Unity's Player Settings merge (not asserted by a test, so check the merged manifest of the next Android build); no production class under `Assets/IdleFactory/Unity/` branches on landscape (only comments, and `Screen.orientation` observers in the bootstrap and navigation adapter, which are lifecycle notifications).

## Remaining 640x360 and landscape-named test cases (T700 follow-up)

`FactoryHudDocument.Classify` has no landscape class: any window under 1100 pt wide is compact portrait (or tablet portrait), so 640x360 is only a small window. Search: `git grep -nE "640, ?360|640x360|phoneL|tabL|Landscape" -- Assets/IdleFactory/Tests`. Changes are unverified until the parent's run (no Unity run here).

| Hit | Class | Outcome |
|---|---|---|
| PlayMode/TextScaleLayoutTests.cs (doc, 640x360 200 % capture branch) | (b) dead branch: `Phones()` has no 640x360 | now 360x640, capture `contracts-360x640-200` |
| EditMode/F006/DeckCompositeProofTests.cs:274 (depot visibility log, no assertion) | (b) | smallest class is 360x640 (same chrome heights); comment updated |
| PlayMode/F007/IndicatorAnchorTests.cs:493 `phoneL640x360` 1 px/pt, 360 px high | (b) | `phoneP360x640`, 640 px high (density row, same ppp) |
| EditMode/F007/IndicatorGlyphSizeTests.cs and tools/art-pipeline/tests/test_f007_indicators.py `phoneL 640x360` | (b) | renamed `phoneP 360x640` (ppp unchanged, name only) |
| PlayMode/MachineCardTests.cs:19 (doc: including 640x360) | (b) | doc says 360x640 |
| PlayMode/PrioritiesPanelTests.cs:67 `Pointer(640, 360, 0)` | (a) pointer window profile for a small desktop window, which is still supported (it classifies compact portrait like any narrow window); the tests check input handling, not orientation | kept |
| `emuL`/`tabL` rows (IndicatorAnchorTests, IndicatorGlyphSizeTests, python mirror) | (a) density rows only (2.625 and 2 px/pt, the same ppp as emuP and phoneP-card); the 2560x1600 tablet window is a Desktop class | kept |
| DevTools/ContinuousCameraEnginePlayTests.cs:52-53 `phoneL640` (160 dpi), 57 `tabL` | (c) unclear: dev-only harness (T659Engine) for closed T659 evidence; its `knownConflict` flag at 200 % encodes the 640x360 result (loop vs 44 pt floor), and a 360x640 equivalent needs a measured run to pick that flag | kept; the parent decides after a Unity run |
| PlayMode/F006/F006TrialCapturePlayerTests.cs:22, W006VWorldPlayerTests.cs:52 (method name `...PortraitAndLandscapeLayouts`, loops over columns {3} only), ContinuousCameraTests.cs:20 (doc), AndroidRuntimeRotationTests (asserts landscape is off) | (a) names, docs and guards; no landscape case runs | kept |

## Test id mapping and a restored test

`rebaseline-map.md` now carries one exact-id row for each of the 41 missing ids: 8 `moved` (to the renamed portrait tests) and 33 `removed` (landscape only). `SettingsSheetTests.TheSelectedChoiceStaysNonColourWhenTheSuffixIsHidden` was restored as a portrait test (360 and 390 pt phones at 200 %, same id, unverified until the Play Mode run), because the selected-state rule is not landscape specific. `RunDeviceProfileTests.TheProfileHoldsTheScreenDpiAndOrientation...` kept its dpi and physical-size assertions and is mapped as `moved` to the renamed test.
- RunHudLayoutTests: new `APortraitSizeChangeRelayoutsAnOpenSheetAndCancelsAnOpenDialogWithoutOverlap` (390x844 to 412x915 to 360x640 with a sheet and a dialog open; brief 15, state survives a configuration change). Unverified until the parent run.
