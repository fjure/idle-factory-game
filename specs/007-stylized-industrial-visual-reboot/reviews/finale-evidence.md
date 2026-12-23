# Evidence of the finalisation (T706, PR 914)

Date 2026-12-23. Code under test: `8202e3b6`. Every number names where it was taken. The phone figures are in `performance-final.md`. Agent reviews are in `finale-reviews.md`, editor figures in `f007-final-figures.txt`, moved test ids in `rebaseline-map.md`, the owner's page is `F007-Finale-Abnahme.html`.

## Status words

- **Implemented and tested**: T701-T705 and the five additions of 2026-12-23, T707-T711.
- **Reviewed by agents**: all five lenses, `finale-reviews.md`.
- **Accepted in principle by the owner** (2026-12-22, verbatim in `owner-checkpoints.md`): the visual direction, Variant C, the colours, the diagonal orientation, the bundled lines, the turn of the Assembler, and 16 MB of texture memory subject to the phone measurement.
- **Not accepted yet**: the final visual acceptance (T687), which now includes the five additions, the signatures (T669) and the merge.
- **Accepted in principle** (2026-12-23): the look and all five additions stay; the merge is a separate decision.
- **Measured on the phone** (2026-12-23, `performance-final.md`): GPU, frame pacing, allocations, ten minutes, heat, power. The evening session added the final GPU check, the cold starts and the clean memory comparison (+51 MB: above the goal of 40, inside the tolerable 60 of the owner's provisional budget). The emulator and a release build were not measured, so T685 stays open.
- **Not done by people yet**: ratings, recognition test, state test, colour-vision test (`F007-Test-fuer-Menschen.html` is ready).
- **Moved out of F007**: the list in `tasks.md`, Phase 6d. None of it is built.

## Tests

All on `8202e3b6`, Unity 6000.6.0f1, Windows workstation, 2026-12-23 16:23 to 17:13:

| Suite | Result |
|---|---|
| Edit Mode | 3655 of 3655 passed |
| Play Mode | 2944 passed, 0 failed, 32 skipped (all of them explicit capture tests) |
| Windows test player (`StandalonePlayer`) | 120 of 120 passed |
| Art pipeline | 886 passed |

The runner reports exit 1 for Play Mode because the explicit capture tests count as skipped.

**Earlier runs of the same day on `aa76581d` that were not green:**

- Edit Mode, 3654 of 3655: `W001MeasuresWarmedCoreAdvanceAndZeroManagedAllocations` saw one allocation in one sample. This feature does not change that code; the repeated full suite passed.
- Play Mode directly after an Android build, 3 failures. **One of them was a real fault of this feature.** `TheLampLightOnTheFloorHasNoStepAcrossAChunkBoundary` (26.5, limit 3) led to hard, jagged patches in the floor with the shaders of the Android target. The cause was the cheaper wave of `a203ff7a` in half precision. Fixed in `ffa4286c`; `TheBareFloorHasNoHardEdges` is new (Android target: 48.7 before, 7.5 after, limit 10; Windows target 2.9, limit 6). The phone pictures taken with the old formula show no patches.
- The other two: `TheSkyHasNoLineAtTheTileJoinsAndTheZenithBandJoin` fails with Android textures with exactly this value (2.50, `docs/agents/workstation-pitfalls.md`). `FlushThroughTheRealFileLayerStaysInTheAllocationAndMillisecondBudget` measures a disk write (183 ms once, limit 25) and passed in the repeated suite.
- Repeated full Play Mode suite with the Windows target: 2943 passed, 0 failed, 32 skipped.

**Known limit:** with the Android target active the lamp test still reads 7.9 (limit 3), from a thin seam between two floor tiles. On the phone pictures that seam is below 2 of 255 steps on average and was there before this change.

The capture tests of `F007AcceptanceCaptureTests` are explicit: they write the pictures of the owner's page and are skipped in the suites. The runner's default limit of 900 seconds is too short for the full Play Mode suite on this PC (about 17 minutes); it was run with `-TimeoutSeconds 3000`.

`TheSmelterInstanceAndTheLitFloorAreMeasuredInTheRealWorld` failed once in a windowed editor session (10 material switches instead of 2). The triangle count of that run was exactly double, so the editor's own game view was counted as well. All suite runs, which have no window, give 2. The test was not changed.

## Release build

`check-release-build.ps1 -RequireVariantCount` on the release APK of `8202e3b6` (`BuildAndroidArm64Release`): PASS, 0 findings. Size 51,706,298 bytes (limit 150 MB). Shader variants 370 GLES3 and 366 Vulkan, limit 490 per API; the stored figures were lowered from 374 and 370 because the shadow variants of `F007Baked` are gone. SHA-256 `9853c00576afe77e666f6b2a81b18575655363f1bd8f7dfe0944b745726a1c64`.

Two measuring builds were used in the second phone session (`performance-final.md`, section 9): `idle-factory-f007-pixel4.apk` (this state) and `idle-factory-main-pixel.apk` (branch `claude/f007-t700-portrait`, F006 look without the 3D machines) as the clean memory baseline.

## Phone measurement

Run on 2026-12-23 on the owner's Pixel 11 Pro after the owner's release; results, limits and what is missing are in `performance-final.md`. The player's own folder was compared file by file with the copy made before: unchanged. The owner's app (rc10) and all phone settings were put back; for the long run this was done by hand because it was stopped early, so there is no script file for it.

To repeat it: `scripts/f007-t632/make-w005l-set.ps1 -OutDir <set>`, then `scripts/f007-t632/w007d-run.ps1 -Phase Abab|Sustained|ColdLoad -Serial <ip:port> -OutDir <dir> -SetDir <set> -Apk <measuring build> -Looks F006,F007-C -Rounds 2 -InApp`. Install with `adb install -r` only; `scripts/f007-t604/phone-run.ps1` must not be used on the owner's phone, it deletes the player's save. The comparison build starts F007-C first, so its F006 memory is no baseline.

## Can players tell which machines produce?

The owner asked for this on 2026-12-23 because of Smelters that glow, steam and show a red sign at the same time (film of the new stage, 1.8 to 2.8 s).

- **What happens:** those Smelters do work, in short pushes. They use up their material, wait a moment and go on. Motion, lamps, glow and steam follow the real state at once. The red sign stays 1 second after the shortage ended (`MachineIndicatorView.HoldSeconds`), so that it does not blink.
- **Measured in the running game, short supply:** such machines work 28 to 89 % of the time but show the sign 70 to 100 % of the time. Their longest standstill is mostly 0.1 to 0.4 s.
- **Answer: no, not clearly.** The sign says "too little material", not "stands still". A machine that really stands still shows the sign and has no motion, no light and no steam; that case is clear. A machine in short supply looks like both.
- **Nothing was changed.** The owner keeps the design of warnings for F008. Option for F008: show the sign only after a machine stood still for a full second. Whether players misread it today is part 1 and 2 of the human test.

## Knowledge gate

`scripts/check-after-implement-hooks.ps1` passes 5 of 6 checks. The sixth, checkboxes against GitHub Issues, fails on purpose: T660 and T664 belong to closed story Issues but stay unticked, as `tasks.md` explains. The missing part of T660 (3D machines stand still under reduced motion) is in this PR and tested; it is ticked after the merge. The missing part of T664 (phone memory per minute) was measured on 2026-12-23 with the final look; it is ticked after the merge.
