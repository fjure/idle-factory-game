# Evidence of the finalisation (T706, PR 914)

Date 2026-12-23. Code under test: `c4e77980`. Every number names where it was taken. **Nothing here was measured on a phone.** Agent reviews are in `finale-reviews.md`, editor figures in `f007-final-figures.txt`, moved test ids in `rebaseline-map.md`, the owner's page is `F007-Finale-Abnahme.html`.

## Status words

- **Implemented and tested**: T701-T705 and the five additions of 2026-12-23, T707-T711.
- **Reviewed by agents**: all five lenses, `finale-reviews.md`.
- **Accepted in principle by the owner** (2026-12-22, verbatim in `owner-checkpoints.md`): the visual direction, Variant C, the colours, the diagonal orientation, the bundled lines, the turn of the Assembler, and 16 MB of texture memory subject to the phone measurement.
- **Not accepted yet**: the final visual acceptance (T687), which now includes the five additions, the signatures (T669) and the merge.
- **Measured on the phone**: nothing yet (T685).
- **Moved out of F007**: the list in `tasks.md`, Phase 6d. None of it is built.

## Tests

All on `c4e77980`, Unity 6000.6.0f1, Windows workstation, 2026-12-23 04:01 to 04:38:

| Suite | Result |
|---|---|
| Edit Mode | 3655 of 3655 passed |
| Play Mode | 2865 passed, 0 failed, 16 skipped (the explicit capture tests) |
| Windows test player (`StandalonePlayer`) | 118 of 118 passed |
| Art pipeline | 886 passed |

The runner reports exit 1 for Play Mode because the explicit capture tests count as skipped; no test failed.

The capture tests of `F007AcceptanceCaptureTests` are explicit: they write the pictures of the owner's page and are skipped in the suites. The runner's default limit of 900 seconds is too short for the full Play Mode suite on this PC (about 17 minutes); it was run with `-TimeoutSeconds 3000`.

`TheSmelterInstanceAndTheLitFloorAreMeasuredInTheRealWorld` failed once in a windowed editor session (10 material switches instead of 2). The triangle count of that run was exactly double, so the editor's own game view was counted as well. All suite runs, which have no window, give 2. The test was not changed.

## Release build

`check-release-build.ps1 -RequireVariantCount` on the release APK of `c4e77980` (`BuildAndroidArm64Release`): PASS, 0 findings. Size 53,175,374 bytes (50.7 MB; limit 150 MB). Shader variants 374 GLES3 and 370 Vulkan, limit 490 per API. SHA-256 `f2069774131114cee842d9d90c6fac6d6fac870ea6006bd379dae946cd9b142d`.

## Phone measurement, prepared and not run

The owner ruled out phone tests for the night of 2026-12-23. Needs the owner's word and a time slot of about 45 minutes, the phone unlocked, charged and in the same network.

1. Build `Builds/apk/idle-factory-f007-pixel.apk` (`BuildAndroidArm64DevelopmentGles3DevTools -noProfilerAutoconnect`, a development build with the measuring tools). Built from `c4e77980`, 72,983,817 bytes, SHA-256 `9ee126b87fe473d802f54486fd09aed5345912f02d7ca7d06a87c908a0d9cb78`.
2. Scene: checkpoint W005-L, 12 producing machines at levels 52 to 59. `scripts/f007-t632/make-w005l-set.ps1 -OutDir <set>` writes it.
3. A/B run against the F006 look, two rounds: `scripts/f007-t632/w007d-run.ps1 -Phase Abab -Serial <ip:port> -OutDir <dir> -SetDir <set> -Apk Builds/apk/idle-factory-f007-pixel.apk -Looks F006,F007-C -Rounds 2 -InApp`, then `-Phase ColdLoad` and `-Phase Sustained`.
4. Install with `adb install -r` only. If that fails because of another signature, stop and ask: an uninstall would delete the saves. The script copies the whole files folder of `com.DefaultCompany.idlefactorygame` first, stops when the copy is incomplete, writes only to the development folder `IdleFactory-Dev`, never to the player's folder, and puts the development saves back at the end. `scripts/f007-t604/phone-run.ps1` must not be used on the owner's phone: it deletes the player's save.
   Dry run on the emulator: done on 2026-12-23 with the build above on `IdleFactory_Test_API_36`: a missing file and the wrong APK are refused before anything changes; one run each of F006 and F007-C (15 s warm-up, 30 s window) finished, the development saves were put back, the player's folder was unchanged and the marker was gone. No steam of F007-C stayed in the F006 picture. The emulator draws with the graphics card of the PC, so its frame times are no measurement and are not used here. `ColdLoad`, `Sustained` and the phone-only parts (thermal state, Perfetto) were not tried.
5. Limits: `budget-set-v2.md`. The comparison build starts F007-C and then switches to F006, so the memory and the cold start of its F006 runs are not a clean baseline; frame times and GPU times are. The earlier phone run of this feature had a GPU mean of 3.82 ms with simpler machines, against a limit of 3.5 ms: this limit is at risk. W005-L has only 2 Smelters; add a run with 12 working Smelters, the worst case for steam and glow; that checkpoint still has to be made.

## Knowledge gate

`scripts/check-after-implement-hooks.ps1` passes 5 of 6 checks. The sixth, checkboxes against GitHub Issues, fails on purpose: T660 and T664 belong to closed story Issues but stay unticked, as `tasks.md` explains. The missing part of T660 (3D machines stand still under reduced motion) is in this PR and tested; it is ticked after the merge. The missing part of T664 (phone memory per minute) needs the phone measurement.
