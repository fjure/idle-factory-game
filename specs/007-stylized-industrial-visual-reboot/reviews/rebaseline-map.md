# F007 test re-baselining map

Purpose (QA-5, R19, FR-036): when Feature 007 moves, renames or removes a C# test, the old test id is
recorded here with its new id (or "removed"), the reason, the task and the reviewer. The script
`tools/test-ids/compare_test_ids.py` (T638) lists every `[Test]`, `[UnityTest]` and `[TestCase]` id under
`Assets/IdleFactory/Tests/` at a ref, compares it with `origin/main`, and fails unless every missing id
has a row below. `scripts/test-unity.ps1 -CheckTestIds` runs it before Unity starts.

## How the script reads this file

- Only the table whose header is exactly `Old id | New id or removed | Reason | Task | Status` is parsed.
  Escape a literal `|` inside a cell as `\|`. Backticks around cells are ignored.
- Id format: `<namespace>.<Class>[.<Nested>].<Method>`; a `[TestCase(args)]` id is
  `<...>.<Method>(<args as written, whitespace collapsed>)`. A row whose Old id is a method id without
  `(...)` covers every `[TestCase]` id of that method.
- Status values: `moved`, `removed`, `not yet moved`, `out of scope`.
- Only an exact-id row with status `moved` or `removed` satisfies a missing id. For `moved`, the New id must
  exist at head; for `removed`, column 2 must be the word `removed`. Class-level rows (Old id ending in
  `.*` or `::*`, or a file path) are candidates only: they never satisfy a missing id, whatever their
  status. When a class moves, replace its candidate row with one exact-id row per test id; run the script
  with `--emit-rows` for a paste-ready draft.
- Reviewer: the Test/QA reviewer who accepted the move is named in the Reason cell (`reviewer: <name>`)
  when the row is set to `moved` or `removed`.

## Map

| Old id | New id or removed | Reason | Task | Status |
|---|---|---|---|---|
| `IdleFactory.Tests.EditMode.AndroidRuntimeRotationTests.PlayerAllowsAutoRotationToAllFourOrientations` | `IdleFactory.Tests.EditMode.AndroidRuntimeRotationTests.ThePlayerSettingsLockPortraitAndNoLandscapeOrUpsideDownRotationIsAllowed` | the player settings now lock portrait (T700, FR-011b) | T700 | moved |
| `IdleFactory.Tests.EditMode.AndroidRuntimeRotationTests.RotationActivityLeavesEveryOrientationRequestToAndroid` | `IdleFactory.Tests.EditMode.AndroidRuntimeRotationTests.TheActivityPinsEveryOrientationRequestToPortrait` | the activity pins every orientation request to portrait (T700) | T700 | moved |
| `IdleFactory.Tests.EditMode.F006.AttentionModelTests.EveryMarkerBoxOfEveryShippedLayoutAvoidsEveryMachineCellAndKeepOut(WorldOrientation.Landscape)` | removed | the 4 column (landscape) lattice no longer exists; the 3 column cases remain (T700) | T700 | removed |
| `IdleFactory.Tests.EditMode.F006.StageTriptychDeltaTests.AdjacentStagesDifferInGrayscaleAtNMin("4x3")` | removed | the 4 column (landscape) lattice no longer exists; the 3 column cases remain (T700) | T700 | removed |
| `IdleFactory.Tests.EditMode.F006.StageTriptychDeltaTests.TheWorldSpriteCensusStaysInsideArtBible2112AtTwelveLocations("4x3", 9)` | removed | the 4 column (landscape) lattice no longer exists; the 3 column cases remain (T700) | T700 | removed |
| `IdleFactory.Tests.EditMode.F006.WorldLayoutParityTests.BoundsIsTheF004ExtentInArtPixelsAndTheMarginStaysSeparate(4, 280f, 162f)` | removed | the 4 column (landscape) lattice no longer exists; the 3 column cases remain (T700) | T700 | removed |
| `IdleFactory.Tests.EditMode.F006.WorldLayoutParityTests.EveryLocationGeometryEqualsTheF004Functions(4)` | removed | the 4 column (landscape) lattice no longer exists; the 3 column cases remain (T700) | T700 | removed |
| `IdleFactory.Tests.EditMode.F006.WorldLayoutParityTests.TryHitEqualsTheF004HitTestOnADensePointGrid(4)` | removed | the 4 column (landscape) lattice no longer exists; the 3 column cases remain (T700) | T700 | removed |
| `IdleFactory.Tests.EditMode.F007.ContinuousCameraTests.TheMachineAreaFactorAgainstF006OnPhonePortraitAndTabletMeetsTheTargetAndIsLogged` | `IdleFactory.Tests.EditMode.F007.ContinuousCameraTests.TheMachineAreaFactorAgainstF006OnPhonePortraitMeetsTheTargetAndIsLogged` | tablet-landscape row dropped, phone portrait kept (T700) | T700 | moved |
| `IdleFactory.Tests.EditMode.F007.ContinuousCameraTests.ThePhoneLandscape640At100PercentKeepsTheWholeLoopAndAHitAreaOver44PointsAndAt200PercentTheNumbersAreReported` | removed | the 640x360 phone-landscape class no longer exists (T700) | T700 | removed |
| `IdleFactory.Tests.EditMode.F007.LayoutPitchTests.ADenserPitchIsAValidLayoutWithDisjointHitAreasAndNoOverlap(4)` | removed | the 4 column (landscape) lattice no longer exists; the 3 column cases remain (T700) | T700 | removed |
| `IdleFactory.Tests.EditMode.F007.LayoutPitchTests.ADenserPitchKeepsTheIdsTheUnlockOrderAndTheCellOfEveryLocation(4)` | removed | the 4 column (landscape) lattice no longer exists; the 3 column cases remain (T700) | T700 | removed |
| `IdleFactory.Tests.EditMode.F007.LayoutPitchTests.TheDefaultPitchReproducesTheF006GeometryBitForBit(4)` | removed | the 4 column (landscape) lattice no longer exists; the 3 column cases remain (T700) | T700 | removed |
| `IdleFactory.Tests.EditMode.RunViewportDriverTests.ARotationThereAndBackUnderAnOpenCardThenBackIsAFreshFit` | removed | rotation between portrait and landscape no longer exists; cancel-on-rotation and card-band-pending stay covered by other tests (T700) | T700 | removed |
| `IdleFactory.Tests.EditMode.RunViewportDriverTests.ARotationUnderAnOpenCardThenBackRefitsTheWorldToTheNewScreen` | removed | rotation between portrait and landscape no longer exists; cancel-on-rotation and card-band-pending stay covered by other tests (T700) | T700 | removed |
| `IdleFactory.Tests.EditMode.ScreenClassScaleTableTests.TheFormerViolationIsOnlyResolvedByTheTolerance` | removed | the 1280x720 phone-landscape device row was removed (T700) | T700 | removed |
| `IdleFactory.Tests.EditMode.ViewBoundsTests.ARotationRefitsWithTheNewViewExtent` | removed | rotation between portrait and landscape no longer exists; cancel-on-rotation and card-band-pending stay covered by other tests (T700) | T700 | removed |
| `IdleFactory.Tests.PlayMode.BuildCardTests.ARotationKeepsTheCardTheSelectionAndThePreviewAndRedocksIt` | removed | rotation between portrait and landscape no longer exists; cancel-on-rotation and card-band-pending stay covered by other tests (T700) | T700 | removed |
| `IdleFactory.Tests.PlayMode.BuildCardTests.CashAndOverdriveStayOnScreenWhileTheBuildCardIsOpenOnAPhoneInLandscape` | removed | landscape-only (T700, portrait only FR-011b) | T700 | removed |
| `IdleFactory.Tests.PlayMode.CardCameraTests.ARotationUnderAnOpenCardRedocksItAndWaitsForTheNewBand` | removed | rotation between portrait and landscape no longer exists; cancel-on-rotation and card-band-pending stay covered by other tests (T700) | T700 | removed |
| `IdleFactory.Tests.PlayMode.F007.IndicatorAnchorTests.TheKeepOutsOfAnF006LayoutAreTheF006BoxesAroundTheAnchor(WorldOrientation.Landscape)` | removed | the 4 column (landscape) lattice no longer exists; the 3 column cases remain (T700) | T700 | removed |
| `IdleFactory.Tests.PlayMode.GateCFixTests.RotatingWithTheBuildSurfaceOpenAndClosingItWithBackRefitsTheWorld` | removed | rotation between portrait and landscape no longer exists; cancel-on-rotation and card-band-pending stay covered by other tests (T700) | T700 | removed |
| `IdleFactory.Tests.PlayMode.GateCFixTests.RotatingWithTheMachineCardOpenAndClosingItWithBackRefitsTheWorld` | removed | rotation between portrait and landscape no longer exists; cancel-on-rotation and card-band-pending stay covered by other tests (T700) | T700 | removed |
| `IdleFactory.Tests.PlayMode.HubPanelTests.RotationKeepsTheHubOpenAndSwitchesItsContainer` | `IdleFactory.Tests.PlayMode.HubPanelTests.AConfigurationChangeKeepsTheHubOpenAndSwitchesItsContainer` | a size change (configuration change) keeps the hub open; portrait intent kept (T700) | T700 | moved |
| `IdleFactory.Tests.PlayMode.HubPanelTests.TheLandscapeEntryNeverCoversTheRectangleTheCameraFrames` | removed | landscape-only (T700, portrait only FR-011b) | T700 | removed |
| `IdleFactory.Tests.PlayMode.MachinePanelGuidanceTests.AtPhoneLandscapeThePausedReasonIsInTheFirstViewAndMovesNoAction` | removed | landscape-only (T700, portrait only FR-011b) | T700 | removed |
| `IdleFactory.Tests.PlayMode.PersistentLayerTests.CashTheStoreFillAndOverdriveStayOnScreenWhileTheCardDetailsOrASheetIsOpenOnAPhoneInLandscape` | removed | landscape-only (T700, portrait only FR-011b) | T700 | removed |
| `IdleFactory.Tests.PlayMode.PersistentLayerTests.OverdriveInTheBandShowsEveryStateDistinctlyAndTapsOnlyWhenReady` | removed | landscape-only (T700, portrait only FR-011b) | T700 | removed |
| `IdleFactory.Tests.PlayMode.PersistentLayerTests.TheWholeFactoryFitsTheWorldBandOnAPhoneInLandscapeWithAndWithoutTheZoomButtons` | removed | landscape-only (T700, portrait only FR-011b) | T700 | removed |
| `IdleFactory.Tests.PlayMode.RunDeviceProfileTests.APointerDeviceAndAnUnknownDpiKeepTodaysScaleSoALandscapePhoneGetsTheDesktopLayout` | `IdleFactory.Tests.PlayMode.RunDeviceProfileTests.APointerDeviceAndAnUnknownDpiKeepTodaysScale` | landscape-phone clause dropped; scale rule kept (T700) | T700 | moved |
| `IdleFactory.Tests.PlayMode.RunDeviceProfileTests.TheProfileHoldsTheScreenDpiAndOrientationAndKnowsThePhysicalSizeOnlyWithADpi` | `IdleFactory.Tests.PlayMode.RunDeviceProfileTests.TheProfileHoldsTheScreenAndDpiAndKnowsThePhysicalSizeOnlyWithADpi` | Orientation assertions removed; dpi and physical-size assertions kept (T700) | T700 | moved |
| `IdleFactory.Tests.PlayMode.RunHudLayoutTests.ARotationRelayoutsAnOpenSheetAndCancelsAnOpenDialogWithoutOverlap` | removed | rotation between portrait and landscape no longer exists; cancel-on-rotation and card-band-pending stay covered by other tests (T700) | T700 | removed |
| `IdleFactory.Tests.PlayMode.RunHudLayoutTests.PhoneSheetIsAtMostSixtyPercentOfTheSafeAreaHeightAndLandscapeSheetsAreSideSheetsOfAtMostHalfTheWidth` | `IdleFactory.Tests.PlayMode.RunHudLayoutTests.PhoneSheetIsAtMostSixtyPercentOfTheSafeAreaHeight` | side-sheet branch removed; bottom-sheet rule kept (T700) | T700 | moved |
| `IdleFactory.Tests.PlayMode.ScreenClassScalePlayTests.The1280x720PhoneAt320DpiNeedsTheOnePercentToleranceAndPassesWithIt` | removed | the 1280x720 phone-landscape device row was removed (T700) | T700 | removed |
| `IdleFactory.Tests.PlayMode.SettingsSheetTests.RadioLabelsWrapToAtMostTwoLinesOnNarrowLandscapeColumnsAt200Percent` | removed | landscape-only (T700, portrait only FR-011b) | T700 | removed |
| `IdleFactory.Tests.PlayMode.SlotGridTests.ColumnsFollowTheScreenAspectAndTheGridHoldsTwelveSlots` | `IdleFactory.Tests.PlayMode.SlotGridTests.TheGridIsAlwaysThreeColumnsAndHoldsTwelveSlots` | the grid is always 3 columns by 4 rows (T700) | T700 | moved |
| `IdleFactory.Tests.PlayMode.SlotGridTests.FitAllReproducesTheArtBibleTableAndStaysAboveTheReadableFloor(1560f, 1032f, 4, 123.2f)` | removed | the 4 column (landscape) lattice no longer exists; the 3 column cases remain (T700) | T700 | removed |
| `IdleFactory.Tests.PlayMode.SlotGridTests.FitAllReproducesTheArtBibleTableAndStaysAboveTheReadableFloor(640f, 256f, 4, 33.0f)` | removed | the 4 column (landscape) lattice no longer exists; the 3 column cases remain (T700) | T700 | removed |
| `IdleFactory.Tests.PlayMode.SlotGridTests.FitAllReproducesTheArtBibleTableAndStaysAboveTheReadableFloor(664f, 720f, 4, 52.4f)` | removed | the 4 column (landscape) lattice no longer exists; the 3 column cases remain (T700) | T700 | removed |
| `IdleFactory.Tests.PlayMode.SlotGridTests.FitAllReproducesTheArtBibleTableAndStaysAboveTheReadableFloor(844f, 286f, 4, 36.9f)` | removed | the 4 column (landscape) lattice no longer exists; the 3 column cases remain (T700) | T700 | removed |
| `IdleFactory.Tests.PlayMode.SlotGridTests.FitAllReproducesTheArtBibleTableAndStaysAboveTheReadableFloor(920f, 672f, 4, 72.6f)` | removed | the 4 column (landscape) lattice no longer exists; the 3 column cases remain (T700) | T700 | removed |
| `IdleFactory.Tests.PlayMode.F007.OverhangTapTests.ATapOnThePlateFootprintOfAMachineSelectsThatMachineAndACellCornerSelectsNothing` | `IdleFactory.Tests.PlayMode.F007.OverhangTapTests.ATapOnTheBodyOfAMachineSelectsTheFrontMostMachineAtThatPoint` | T610 plate-footprint-only test replaced by the real rule-7 depth test (architect finding F1); reviewer: Software Architect (T645 review, 2026-11-29) | T645 | moved |
| `CameraScaleModelTests.*` | - | QA-5 candidate (research.md R19); class moves with the F007 camera/scale model | T6xx (TBD) | not yet moved |
| `SlotGridLatticeTests.*` | - | QA-5 candidate; lattice geometry under the new look profile | T6xx (TBD) | not yet moved |
| `PixelCrispnessTests.*` | - | QA-5 candidate; pixel crispness rules under the new art direction | T6xx (TBD) | not yet moved |
| `StateCueSetTests.*` | - | QA-5 candidate; state cue set under the new look profile | T6xx (TBD) | not yet moved |
| `AtlasPageBudgetTests.*` | - | QA-5 candidate; atlas page budget for F007 assets | T6xx (TBD) | not yet moved |
| `PresentationSpriteCatalogTests.*` | - | QA-5 candidate; sprite catalog for F007 assets | T6xx (TBD) | not yet moved |
| `AttentionModelTests.*` | - | QA-5 candidate: F006 marker tests (class names resolved against the Tests tree) | T6xx (TBD) | not yet moved |
| `UpgradeMarkerTests.*` | - | QA-5 candidate: F006 marker test | T6xx (TBD) | not yet moved |
| `UpgradeMarkerSceneTests.*` | - | QA-5 candidate: F006 marker scene test (Play Mode) | T6xx (TBD) | not yet moved |
| `AttentionMarkerSceneTests.*` | - | QA-5 candidate: F006 marker scene test (Play Mode) | T6xx (TBD) | not yet moved |
| `DeckLayoutTests.*` | - | QA-5 candidate: F006 layout test | T6xx (TBD) | not yet moved |
| `WorldLayoutParityTests.*` | - | QA-5 candidate: F006 layout test | T6xx (TBD) | not yet moved |
| `WorldLayoutValidationTests.*` | - | QA-5 candidate: F006 layout test | T6xx (TBD) | not yet moved |
| `LayoutIndependenceTests.*` | - | QA-5 candidate: F006 layout test (named suite, must pass unchanged under every profile) | T6xx (TBD) | not yet moved |
| `DevelopmentStageTests.*` | - | QA-5 candidate: F006 stage test | T6xx (TBD) | not yet moved |
| `StageTriptychDeltaTests.*` | - | QA-5 candidate: F006 stage test | T6xx (TBD) | not yet moved |
| `StageDressingViewTests.*` | - | QA-5 candidate: F006 stage test (Play Mode) | T6xx (TBD) | not yet moved |
| `StageWiringSceneTests.*` | - | QA-5 candidate: F006 stage test (Play Mode) | T6xx (TBD) | not yet moved |
| `DevToolsOverlayLayoutTests.*` | - | QA-5 candidate: `DevToolsOverlay*Tests` | T6xx (TBD) | not yet moved |
| `DevToolsOverlayPlacementTests.*` | - | QA-5 candidate: `DevToolsOverlay*Tests` | T6xx (TBD) | not yet moved |
| `DevToolsOverlayPointerTests.*` | - | QA-5 candidate: `DevToolsOverlay*Tests` | T6xx (TBD) | not yet moved |
| `DevToolsOverlayTests.*` | - | QA-5 candidate: `DevToolsOverlay*Tests` | T6xx (TBD) | not yet moved |
| `tools/art-pipeline/tests/test_checks.py` | - | QA-5 candidate; Python (pytest), outside the C# id scan | T6xx (TBD) | out of scope |
| `IdleFactory.Tests.EditMode.F007.BuildOutStageTests.AMovedSecondThresholdOfFiftyGivesTheSameThreeStages` | `IdleFactory.Tests.EditMode.F007.BuildOutStageTests.AMovedThirdThresholdKeepsTheSameFourStages` | OD7-16: third threshold replaces the moved second one | T646 | moved |
| `IdleFactory.Tests.EditMode.F007.BuildOutStageTests.TheDefaultsAreTenAndTwentyFiveAndGiveThreeStages` | `IdleFactory.Tests.EditMode.F007.BuildOutStageTests.TheDefaultsAreTenTwentyFiveAndFiftyAndGiveFourStages` | OD7-16: four looks at 10/25/50 | T646 | moved |
| `IdleFactory.Tests.EditMode.F007.BuildOutStageTests.TheDefaultsAreTheFirstTwoExistingSpeedMilestonesOfEveryMachine` | `IdleFactory.Tests.EditMode.F007.BuildOutStageTests.TheDefaultsAreTheFirstThreeExistingSpeedMilestonesOfEveryMachine` | OD7-16: three thresholds | T646 | moved |
| `IdleFactory.Tests.EditMode.F007.BuildOutStageTests.TheStageChangesExactlyAtTheThresholds(100, 2)` | `IdleFactory.Tests.EditMode.F007.BuildOutStageTests.TheStageChangesExactlyAtTheThresholds(100, 3)` | OD7-16: stage at level 100 is now 3 | T646 | moved |
| `IdleFactory.Tests.EditMode.F007.BuildOutStageTests.TheStageChangesExactlyAtTheThresholds(50, 2)` | `IdleFactory.Tests.EditMode.F007.BuildOutStageTests.TheStageChangesExactlyAtTheThresholds(50, 3)` | OD7-16: stage at level 50 is now 3 | T646 | moved |
| `IdleFactory.Tests.EditMode.F007.BuildOutStageTests.TheStageChangesExactlyAtTheThresholds(int.MaxValue, 2)` | `IdleFactory.Tests.EditMode.F007.BuildOutStageTests.TheStageChangesExactlyAtTheThresholds(int.MaxValue, 3)` | OD7-16: stage at int.MaxValue is now 3 | T646 | moved |
| `IdleFactory.Tests.DevTools.FirstMachineShowcaseTests.EachAvailableDirectionResolvesAndRendersAndCShowsItsEmptyState` | `IdleFactory.Tests.DevTools.FirstMachineShowcaseTests.EachDirectionResolvesAndRendersAndAnInvalidCStaysFailClosed` | T626: C has its first machine, so the "C shows its empty state" assertion is replaced by C ready and drawn as a mesh; the A and B assertions are unchanged; fail-closed C is covered by `AProfileWhoseDevPipelineAssetIsMissingLogsTheErrorStaysOnThe2DRendererAndDrawsNothingForC`; reviewer: pending QA | T626 | moved |
| `IdleFactory.Tests.EditMode.F007.F007CFirstMachineTests.TheCProfileIsAPrototypeAt96PixelsPerUnitNamingTheUniversalRendererWithItsDevAssetAndAMeshSet` | `IdleFactory.Tests.EditMode.F007.F007CFirstMachineTests.TheCProfileIsTheShippedLookAt96PixelsPerUnitNamingTheUniversalRendererWithItsProjectAssetAndAMeshSet` | F007-C is the shipped look: not a prototype, and it names the project Universal pipeline instead of the DevTools one. | T673 | moved |
| `IdleFactory.Tests.EditMode.F007.F007ImportRulesTests.OnlyPngsInsideAPrototypeLookFolderAreGovernedAndResolveALook` | `IdleFactory.Tests.EditMode.F007.F007ImportRulesTests.OnlyPngsInsideAPrototypeOrProductionLookFolderAreGovernedAndResolveALook` | The C art moved to `Art/F007/Production`; the same import rules govern both roots. | T673 | moved |
| `IdleFactory.Tests.EditMode.F007.LookProfileIsolationTests.NoAssetOfTheAuthoredSceneClosureReachesTheShadersMaterialsMeshesPrefabProfileOrDevPipelineOfDirectionC` | `IdleFactory.Tests.EditMode.F007.LookProfileIsolationTests.TheAuthoredSceneReachesTheShippedDirectionCArtAndNeverItsDevPipeline` | The scene ships direction C, so it reaches the C art; the DevTools pipeline stays forbidden. | T673 | moved |
| `IdleFactory.Tests.EditMode.F007.LookProfileIsolationTests.TheShippedDefaultAssetIsF006AndIsNeverAPrototype` | `IdleFactory.Tests.EditMode.F007.LookProfileIsolationTests.TheF006AssetStaysTheSceneCatalogLookAndIsNeverAPrototype` | F006 is no longer the default; it stays as the scene-catalog look and is still no prototype. | T673 | moved |
| `IdleFactory.Tests.EditMode.F007.PrototypeReferenceGuardTests.TheShippedSceneNamesTheF006ProfileAssetOnTheBootstrap` | `IdleFactory.Tests.EditMode.F007.PrototypeReferenceGuardTests.TheShippedSceneNamesTheF007CProfileAssetOnTheBootstrap` | The shipped look changed from F006 to F007-C. | T673 | moved |
| `IdleFactory.Tests.EditMode.RenderPipelineConfigurationTests.TheFactoryCameraUsesRendererZeroWithPostProcessingOff` | `IdleFactory.Tests.EditMode.RenderPipelineConfigurationTests.TheFactoryCameraUsesTheUniversalRendererWithPostProcessingOff` | PD-R1: the lit machines need the Universal renderer; post-processing stays off. | T671 | moved |
| `IdleFactory.Tests.EditMode.RenderPipelineConfigurationTests.ThePipelineUsesTheProject2DRendererAsItsOnlyAndDefaultRenderer` | `IdleFactory.Tests.EditMode.RenderPipelineConfigurationTests.ThePipelineHoldsTheDefault2DRendererAndTheUniversalRendererOfTheShippedLook` | PD-R1: the pipeline holds both renderers; 2D stays index 0 and default. | T671 | moved |
| `IdleFactory.Tests.EditMode.F007.F007CEnvironmentTests.TheProposedPitchIs70By54F006PixelsAndTheProfileOwnsTheSiteThroughTheCFamily` | `IdleFactory.Tests.EditMode.F007.F007CEnvironmentTests.TheRowsStandAtTheOwnersVariantCPitchAndTheProfileOwnsTheSiteThroughTheCFamily` | The owner chose row pitch C (3.6) on 2026-12-22; the column pitch and all other assertions are unchanged. (reviewer: Test/QA agent, round 4) | T701 | moved |
| `IdleFactory.Tests.EditMode.F007.IndicatorGlyphSizeTests.TheChevronIsSmallerThanEveryStatePlateOnScreen` | `IdleFactory.Tests.EditMode.F007.IndicatorGlyphSizeTests.TheChevronIsAsLargeAsAStatePlateAndKeepsTheFloor` | **Opposite rule**: the chevron is now 24 pt like a state plate, the 24 pt touch and reading target of T692, because the smaller one failed two reviews. The owner once asked for it "small and calm" and still has to confirm it. (reviewer: Test/QA agent, round 4) | T705 | moved |
| `IdleFactory.Tests.PlayMode.F007.F007CR1LookTests.TheDeckSitsInTheWbGroundBandUnderTheWarmKeyAndTheMachinesSeparateFromThePadsByAtLeastOnePointThree` | `IdleFactory.Tests.PlayMode.F007.F007CR1LookTests.TheDeckHasTheLightWarmValueOfTheApprovedPictureUnderTheMoodCap` | Deck value 0.24-0.30 instead of 0.12-0.21, after the approved picture; the mood cap 0.30 is unchanged. The machine-to-pad half moved to the shipped machines, `F007MachineWorldTests.EveryMachineSeparatesFromThePadAndFloorBehindIt`, with **another measure**: the median contrast per pixel, where darker counts too, instead of the ratio of the means. (reviewer: Test/QA agent, round 4) | T701 | moved |
| `IdleFactory.Tests.PlayMode.F007.F007CSiteWorldTests.ALookThatDrawsNoTrunksShowsNeitherTrunksNorMarks` | `IdleFactory.Tests.PlayMode.F007.F007CSiteWorldTests.ALookWithoutProductionLinesShowsNeitherLinesNorMarks` | The trunks became bundled production lines; same rule. (reviewer: Test/QA agent, round 4) | T703 | moved |
| `IdleFactory.Tests.PlayMode.F007.F007CSiteWorldTests.EveryOccupiedLocationShowsOneTrunkThatEndsAtTheDepotUnderTheMachinesAndNothingTakesATap` | `IdleFactory.Tests.PlayMode.F007.F007CSiteWorldTests.TheProductionLinesShowOneBranchPerMachineAndOnlyTheMainsThatAreFed(12, 2)` | One branch per machine into a shared main that ends at the depot, instead of one trunk per machine (owner 2026-12-22). The assertion that the lines draw under the machines is now a depth check: `F007MachineWorldTests.TheProductionLinesOfTheLiveSiteFollowTheMachines` (the lines lie behind every machine). (reviewer: Test/QA agent, round 4) | T703 | moved |
| `IdleFactory.Tests.PlayMode.F007.F007CSiteWorldTests.TheTraceTestAnswersNoForEveryPairOfMachinesAndNoTrunkRunsParallelToACosmeticRun` | `IdleFactory.Tests.PlayMode.F007.F007CSiteWorldTests.NoProductionLineLeadsFromOneMachineToAnotherAndNoTwoMainLinesCross` | **Narrower rule**: the machines of two rows share one main line, so the old "no trace between any pair" cannot hold. The assertions on the clearance to parallel cosmetic runs (W-01), on the spacing of the lines and on their distance to the plates were **dropped**. It follows the amended FR-024, which stays pending until the owner signs T669. | T703 | moved |

## R1 re-baselines (T655, assertion changes, no test id moved)

T655 (R1 colours, warm key, 1.4 times pace) changed values these tests assert. Every test id is kept; only the assertion changed. This table has a different header on purpose, so `compare_test_ids.py` does not parse it. Reviewer: pending QA.

| Test | Old assertion | New assertion | Reason |
|---|---|---|---|
| `MeshLookDataTests.TheCarriageEqualsDirectionBsFrameTableAtEveryWholeFrameAndFrameZeroIsTheLoweredPose` | `MinerMotion.LoopMilliseconds == 1750` | `== 2450` | Pace 1.4 (owner: somewhat slower); the frame table is unchanged. |
| `F007CFirstMachineTests.TheToonMaterialIsOneMaterialInTheTransparentQueueWithTheRampTheSwatchesAndTheEmissiveMask` | `_RampTex` is the T626 `f007-c-ramp.png` | `_RampTex` is `f007-c-r1-miner-ramp.png` (`R1RampPath(R1MinerSet)`) | The Miner material reads the R1 miner ramp. |
| `F007CMachinesTests.TheImportedMeshAssetsAreThePipelineBytesAndEveryPrefabCarriesItsBlob` | every prefab uses `F007CMinerToon.mat` | each prefab uses the toon material of its ramp set (`ToonMaterialPathOf(row.RampSet)`) | Miner family, Press and Depot, Smelter, Assembler now have a material each (R1 ramp sets). |
| `F007CMachinesRenderTests.TheSmelterReadsHotWithAnAmberMouthAndNoNearWhiteCore` | amber pixels with the lamps off `< on / 4` | lamps add `>= 150` amber px over the off frame (measured on 628, off 402) | A's copper light band is itself amber (222, 134, 64), so the off frame holds amber paint; the glow is what the lamp adds. |
| `F007CRealSceneLightTests.*`, `F007CLitFloorTests.*` | unchanged | unchanged (all passed in the first R1 build) | Re-run in phase 2 after the warm deck (remediation); a threshold that moves is re-baselined here. |
| `F007CR1LookTests.TheDeckSitsInTheWbGroundBandUnderTheWarmKeyAndTheMachinesSeparateFromThePadsByAtLeastOnePointThree` (new in T655, re-baselined in the same task) | deck Y in 0.045 to 0.115, hue 215 to 225 | deck Y in 0.12 to 0.21, hue within 40 degrees of red (warm), red above blue, mean Y at most 0.30; void floor and the machine-to-pad separation of 1.3 unchanged | Owner pick: V2's warm floor over the WB 9 band (C.md section 20.3). |
| `tools/art-pipeline/tests/test_f007_c_environment.py::test_the_surfaces_keep_their_value_steps` | ground mean Y 0.045 to 0.115 | ground mean Y 0.030 to 0.075 (`R1_GROUND_Y_BAND`); the deck, wall, coping and skyline steps are unchanged | Warm dark mauve outer ground (remediation). |
| `tools/art-pipeline/tests/test_f007_c_environment.py::test_the_render_ran_at_96_samples_at_96_ppu_without_a_denoiser` | `reviewedBy` is an Art Director APPROVE | `reviewedBy` is an Art Director APPROVE, or empty with `r1Grade.reviewPending` true | The graded outputs are new art; the reviewer fills `reviewedBy` in its own commit. |
| `env_checks_c.py` `infra_without_lit_tones`, `mood_anchors` | no warm saturated tone above V 0.2; ground in the WB band | no warm tone above V 0.65 (`INFRA_WARM_V_MAX`); ground in the R1 band (`R1_GROUND_*`) | Warm brown infrastructure and ground (C.md section 20.3). |

New tests (additions, not re-baselines): `F007CR1LookTests` (Play Mode: deck band and machine-to-pad separation, lamp state follows running and stopped, early-look captures) and `F007CR1RampsTests` (Edit Mode: ramp rows, iron vs steel, materials, warm key, pace); pytest `tools/art-pipeline/tests/test_f007_c_r1_ramps.py` and `tools/art-pipeline/tests/test_f007_c_r1_environment.py`.

## R1 camera policy re-baselines (T659, assertion changes, no test id moved or removed)

T659 gives the mesh look (F007-C) a continuous camera: zoom between the whole-loop fit and a capped maximum (R15, brief s5). `CameraScaleModel` keeps its integer behaviour for F006, A and B bit for bit (its zoom is now a float that only holds whole numbers under the integer policy), so every `CameraScaleModelTests`, `PixelCrispnessTests`, `OverhangTapTests`, `CardCameraTests` and `F006/LayoutIndependenceTests` id stays and keeps its assertion. This table has a different header on purpose, so `compare_test_ids.py` does not parse it. Reviewer: pending QA.

| Test | Old assertion | New assertion | Reason |
|---|---|---|---|
| `F007CFirstMachineTests.TheCProfileIsAPrototypeAt96PixelsPerUnitNamingTheUniversalRendererWithItsDevAssetAndAMeshSet` | `profile.CameraPolicy == IntegerScale` ("rule 8: the integer camera model") | `== Continuous` | R15 at M4: the mesh look zooms continuously. Holds once the profile step of `F007CArtIntegration` has rebuilt `F007-C.asset` (phase 2, Unity). |
| `LookProfileResolutionTests.ProfileFieldRulesFailClosed` (fragment `Continuous`) | a Continuous profile is refused "before M4" | a Continuous profile is refused unless it draws meshes; the assertion on the word "Continuous" is unchanged | The policy is now allowed for the mesh look only. |
| `LookParityRig` tap round trip (helper of the determinism parity tests) | `camera.Scale` (int) | `camera.ZoomScale` (float) | Under the continuous policy the rounded `Scale` is not the zoom on screen. Same value for integer looks. |
| `CameraScaleModel` statics `OrthographicSize`, `SnapCoordinate`, `IsOnPixelGrid`, `FootprintPoints`, `MarginFraction` | `int scale` parameter | `float scale` parameter | Source-compatible for every existing call; results identical for whole numbers. |

Camera-scale rows (old to new), by policy:

| Item | F006, A, B (integer) | F007-C (continuous) |
|---|---|---|
| Zoom values | whole numbers `[n_min, 6]` | any value in `[whole-loop fit, 2.0]` (units of D = 96) |
| Default view | largest n at which the content, then content plus depot, then the whole loop fits (`ExtentFor` tiers) | always the whole loop (`ViewBounds`: vein, 12 locations, depot) at the largest zoom that fits |
| Fit margin | layout margin 0.5 world units | the smaller of the layout margin and 0.1 |
| Step | one level | factor 1.3, clamped to the range |
| Pinch end | nearest whole level | the previewed value, clamped |
| Hit height | `HitHeightWorld x n x D / ppp` | the same formula, with the continuous zoom |

New tests (additions, not re-baselines): `F007/ContinuousCameraTests` (Edit Mode): per-class whole-loop-in-view with the 44 pt floor, range and steps, pinch, single level, layout change, card visibility with the mesh overhang, machine-area factor against F006 on emuP and tabL, the integer policy unchanged, the single camera writer.
