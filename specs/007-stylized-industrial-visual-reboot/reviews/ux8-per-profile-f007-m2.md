# T652: UX-8 per profile and FR-001 parity C leg (F007, checkpoint 2)

Issue #893. Worker: Test/QA developer (Sonnet tier). Unity 6000.6.0f1, editor Play Mode in batch mode.

## What was added

- FR-001 parity C leg: `LookParityRig` now loads the real `Art/F007/Profiles/F007-C.asset` and applies it through `LookProfileWorldViews.Apply(profile, catalog)` (mesh world, renderer hook played by the rig, restored on Dispose).
  `LookProfileDeterminismParityTests` runs the determinism/parity assertions for C (hashes, taps, save bytes), the switches F006 to C, C to F006, A to C, and a planted-mutation negative control for C. No assertion was weakened.
- UX-8 fixture: `Tests/PlayMode/F007/LookProfileUnderTest.cs` (test assembly only): a test look source, a resolver-based `Apply(id)` that fails loudly (unknown id, missing asset, invalid profile, not active), and an assembly-wide `[SetUpFixture]` (global namespace) that applies the profile named by the environment variable `IDLEFACTORY_TEST_LOOK_PROFILE` before the first test and verifies it after the last. An unset variable leaves an ordinary run untouched.
  The fixture makes the profile's lattice pitch the active one (`LatticeLayoutBuilder.UsePitch`, the seam the bootstrap uses) and installs the source as `CoreGameFoundationBootstrap.DefaultLookProfileSource`. An assembly-level `ITestAction` was tried first and did not run in this runner; the SetUpFixture is the working hook.
- Runner: `scripts/test-unity.ps1 -LookProfile F006|F007-A|F007-B|F007-C` sets the variable for the Unity process, and FAILS when the Unity log lacks the fixture line `LOOK_PROFILE_UNDER_TEST active=<id>`. It writes no file and changes no project setting. Not combinable with EditMode, `-StandaloneWindowsPlayer`, `-DevTools`, `-ArtPipelineOnly`.
- Self-test `LookProfileUnderTestTests` (8 tests): requested profile is the active one, each of the four ids resolves to itself with 24/48/128/96 pixels per unit, a not-active profile is detected (negative control), unknown/production/null ids throw, release restores source and pitch.
- No product code changed.

## What the six suites do and do not see (important for reading the table)

The six named suites build their own harnesses (`ShellRig`, `CardHarness`, `DeckTestRig`); none composes the bootstrap or reads a `LookProfile`. A profile therefore reaches them only through the active lattice pitch (`LatticeLayoutBuilder.ActivePitch`, used by `CardCameraTests.LayoutFor` and `ReducedMotionWorldTests`) and the default look source. Suites that never call the shipped-lattice builder (`TextScaleLayoutTests`, `RunHudLayoutTests`, `RunKeyboardFocusTests`, `LayoutIndependenceTests` with its own layouts) are profile-independent by construction; their per-profile rows prove that the profile is active and the suite is green around it, not that the UI re-lays out for the look. A UI-level per-profile proof needs the bootstrap scene (capture-style, T629) and is not what these suites test.

## Commands

Each run: `powershell -NoProfile -File scripts/test-unity.ps1 -LookProfile <P> -TestFile Assets/IdleFactory/Tests/PlayMode/<Suite>.cs -TimeoutSeconds 3600` with P in F006, F007-A, F007-B, F007-C. Every run printed `LOOK_PROFILE_UNDER_TEST confirmed active=<P>` for passing and failing results alike.
Parity: `scripts/test-unity.ps1 -TestFile Assets/IdleFactory/Tests/PlayMode/F007/LookProfileDeterminismParityTests.cs` (13 tests, 13 passed). Self-test: `... -LookProfile <P> -TestFile .../F007/LookProfileUnderTestTests.cs` for each P and with no profile (8 of 8 passed in all five runs).

## Per suite, per profile (tests / passed)

| Suite | F006 | F007-A | F007-B | F007-C |
|---|---|---|---|---|
| CardCameraTests | 48/48 | 48/48 | 48/48 | 48/48 |
| TextScaleLayoutTests | 26/26 | 26/26 | 26/26 | 26/26 |
| RunHudLayoutTests | 238/238 | 238/238 | 238/238 | 238/238 |
| F006/LayoutIndependenceTests | 20/20 | 20/20 | 20/20 | 20/20 |
| F006/ReducedMotionWorldTests | 3/3 | 0/3 FAIL | 0/3 FAIL | 3/3 |
| RunKeyboardFocusTests | 47/47 | 47/47 | 47/47 | 47/47 |

All counts are above zero.

## Findings for T635 (failures under A/B)

All three tests of `F006/ReducedMotionWorldTests` fail identically under F007-A and F007-B:

1. `ZeroDecorativePixelsMoveOver120FramesUnderReducedMotion` and `TheControlRunWithTheLoopsRunningShowsMovingPixelsSoTheHarnessSeesMotion`: unhandled log message `[Error] world.layout.pitch.f006only: FactoryDeckView draws the F006 lattice only; layout lattice-12x3+<hash> has another pitch, so the deck is not drawn.` (Unity fails a test on an unexpected error log).
2. `TheDecorativeLayersCarryNoAnimator`: `Expected: greater than 0 But was: 0` on `deck.PropRenderers.Count`.

Likely cause (not a product regression): A and B use the dense pitch; `FactoryDeckView` deliberately refuses a non-F006 lattice (T610 review F2, the same guard `LookProfileDeterminismParityTests` expects as two coded errors per dense profile), so the F006 deck, its props and edges are not drawn and the suite, which exists to prove reduced motion for that F006 deck, has nothing to measure. These tests belong to the F006 deck path; under A/B the deck is replaced by the site environment. T635 should decide whether an A/B equivalent (reduced motion for the site environment view and mesh/sprite machines under the dense lattice) is required instead; this record does not change product code. F007-C keeps the F006 pitch (2.9167 x 2.25) and passes.

Parity result for C: state hashes, tap sequences and save bytes equal F006's; C differs only in the 96 pixels per unit camera (tap screen pixels differ), not in the lattice.
Note: the F007-B asset has 128 pixels per unit; the parity rig's synthetic B profile uses 64.

## Release check

Documented release route of `scripts/check-release-build.ps1` (Windows release player, Mono, non-development), run on this worktree (commit 0ba54767 plus this record). Build output and report went to the session scratchpad, outside the repository, and were deleted afterwards.

1. `Unity.exe -batchmode -quit -projectPath <w/893> -buildTarget win64 -executeMethod IdleFactory.Editor.PlatformBuildCommands.BuildWindows64 -buildOutput <scratchpad>\t652-release\win64\IdleFactory.exe -logFile ...` with `F007_SHADER_LOG` (deleted before) and `F007_REPORT_OUT` set; waited on the process (`Start-Process -Wait`): exit 0. A first attempt passed a folder as `-buildOutput`, which produced a single file, not a player folder; the check reported `FINDING [error] ... OpenRead` for it. The output must be the .exe path. That attempt was discarded and rebuilt.
2. `Unity.exe -batchmode -quit -projectPath <w/893> -executeMethod IdleFactory.Editor.F007BuildReportExport.DumpLatest`: exit 0. Report: `platform StandaloneWindows64`, `result Succeeded`, `development false`, `variantCount 658` (shaderCount 79).
3. `powershell -NoProfile -File scripts/check-release-build.ps1 -BuildPath <out>\win64 -BuildReport <out>\report.json -RequireVariantCount` (the Windows player supports the variant count, so the flag is used):

```
INFO   shader variants 658 from 79 shaders (D3D11=329, D3D12=329); budget 490
check-release-build: PASS, 0 findings
```

Exit 0, 0 findings. This covers the DevTools assembly and type names (file names and a byte scan of every Managed dll), the `boot.config` development marker, the F007 prototype assets, dev-only scenes and renderers in the report, and the per-API shader variant baseline (D3D11=329, D3D12=329 equal to the baseline). The T652 fixture lives only in the PlayMode test assembly (`UNITY_INCLUDE_TESTS`), is not in the build, and needs no `IDLEFACTORY_DEV` define: the player has no DevTools and no test fixture. The dev switch is not used by this build.
Also: `check-release-build.ps1 -ProjectSettingsOnly` PASS, 0 findings; `IDLEFACTORY_DEV` is absent from ProjectSettings.asset. The fixture and its environment variable appear only in `Tests/PlayMode/F007/` and `scripts/test-unity.ps1`.