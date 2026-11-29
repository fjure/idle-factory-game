# T614 ASTC page-cap sweep (R13, FR-032, TA-1, TA-3, PERF-2, QA-11)

Recorded 2026-11-29 by the T614 worker (Performance, Technical Art lens). Every number is **dev build**, measured by the method below. Evidence: `page-cap-astc/`.

## Verdict

| Size | Pixel 11 Pro (authoritative), max of 3 cold loads | Emulator, max of 3 cold loads | Verdict |
|---|---|---|---|
| ASTC 6x6, 1448 x 1448 (0.894 MiB) | 2.72 s, no hang | 5.43 s, no hang | **PASS** |
| ASTC 6x6, 2048 x 2048 (1.785 MiB) | 2.71 s, no hang | 5.37 s, no hang | **PASS** |

Gate: playable shell at `SetGameState: isLoading: false, ..., label: 0`, seconds from the device-clock time before `am start`. A hang means no gate within 120 s (phone) or 150 s (emulator). No run hung.

**Read this verdict with its limit.** The probe has no positive control. The RGBA32 reference of the F006 hang size (512 x 1024, 2 MiB) also loaded in 2.73 s at most (phone) and 5.51 s (emulator), and so did a 16 MiB RGBA32 page. The probe therefore does not reproduce the F006 hang and cannot show that ASTC avoids it. It shows only that a single-texture first scene with a page of these sizes loads promptly on both devices. The F006 hang occurred in the real game's scene and atlas set, and its cause stays unidentified (R13). **Recommendation: do not relax the cap on this evidence.** `AtlasPageBudgetTests` stays at 1 MiB; raising it needs the owner's acceptance (QA-11) and a re-measure inside the real game (for example one real F007 atlas page at 2048 x 2048 ASTC in the M2 build).

## Full results (seconds to the gate, 3 cold loads each, dev build)

| Variant | Texture bytes (raw) | Pixel runs | Pixel max | Emulator runs | Emulator max |
|---|---|---|---|---|---|
| RGBA32 512 x 512 (1 MiB, known good) | 1,048,576 | 2.91, 2.76, 2.65 | 2.91 | 7.53, 5.34, 5.28 | 7.53 |
| ASTC 6x6 1448 x 1448 | 937,024 | 2.71, 2.72, 2.65 | 2.72 | 5.43, 4.86, 5.03 | 5.43 |
| ASTC 6x6 2048 x 2048 | 1,871,424 | 2.71, 2.63, 2.66 | 2.71 | 5.37, 4.75, 4.77 | 5.37 |
| RGBA32 1448 x 1448 (texel control of the first ASTC row, 8 MiB) | 8,386,816 | 2.79, 2.59, 2.64 | 2.79 | 5.50, 4.72, 4.78 | 5.50 |
| RGBA32 2048 x 2048 (texel control of the second ASTC row, 16 MiB) | 16,777,216 | 2.73, 2.70, 2.60 | 2.73 | 5.45, 4.79, 4.77 | 5.45 |
| RGBA32 512 x 1024 (2 MiB, the F006 hang size) | 2,097,152 | 2.73, 2.65, 2.69 | 2.73 | 5.51, 4.78, 4.76 | 5.51 |

Byte and texel matching (TA-1): ASTC 6x6 is 16 bytes per 6 x 6 block (0.444 B/px). 1448 x 1448 gives 242 x 242 blocks = 937,024 B, byte-matched to the 1 MiB RGBA32 page at 8x the texels. 2048 x 2048 gives 342 x 342 blocks = 1,871,424 B, byte-matched to the F006 hang page at 8x the texels. The RGBA32 rows at the same dimensions hold the texel count and vary the bytes (8.9x). The load time does not follow either bytes or texels in this probe: the spread within a device is inside the run-to-run noise (phone 2.59 to 2.91 s, emulator 4.72 to 5.51 s apart from one cold-emulator first run of 7.53 s).

## Method (dev build)

- **Builds.** One development IL2CPP arm64 GLES3-only APK per variant (profiler autoconnect off), built in batch mode with Unity 6000.6.0f1 by a temporary editor method (`page-cap-astc/T614Build.cs.txt`, driver `build-variant.ps1`). Each APK's only scene holds an orthographic camera and one `SpriteRenderer` showing a generated 1-texture sprite (no game scripts, no Addressables). The texture is generated in memory (noise over a colour gradient), compressed with `EditorUtility.CompressTexture(ASTC_6x6, Fast)` when needed, made non-readable, no mipmaps, and saved as a plain Texture2D asset. A screenshot of the 2 MiB variant on the phone confirmed the sprite renders (not committed, 3.7 MB). The assets, scene and tooling were temporary and are deleted; nothing under `Assets/` and no production atlas or import setting changed. The test APKs sit in the worktree's untracked `test-results/android/t614/apks/` and are not committed.
- **Cold load.** `page-cap-astc/cold-load.ps1`: `am force-stop`, 3 s pause, `logcat -c`, device-clock epoch, `am start -W`, then `logcat -v epoch` until the gate line. Three cold loads per variant per device, variants installed over the same package with `adb install -r -d`.
- **Phone.** Pixel 11 Pro, Android 17, over WiFi adb, thermal status 0, battery 84 to 85 %, not charging (`reviews/devices-f007.md`). The GLES renderer is ANGLE over Vulkan (PowerVR), which lists `GL_KHR_texture_compression_astc_ldr`. Settings changed for the runs and restored afterwards (below).
- **Emulator.** `IdleFactory_Test_API_36` (Android 16, x86_64, arm64 translation), cold boot with `-gpu host -no-snapshot-load -no-snapshot-save`, run after all phone runs under the same lease window, never in parallel. Host CPU load sampled before each variant: 45 to 71 % (the emulator itself and background load). Killed with `emu kill` at the end.

## ASTC support

- **Pixel 11 Pro: native.** Vulkan `textureCompressionASTC_LDR = 1` and GLES `GL_KHR_texture_compression_astc_ldr` (`reviews/devices-f007.md`, Unity log).
- **Emulator: advertised.** The Unity log lists `GL_KHR_texture_compression_astc_ldr` on "Android Emulator OpenGL ES Translator (NVIDIA GeForce RTX 5070 Ti)", OpenGL ES 3.1. An extension string does not show whether the host driver decodes ASTC in hardware or the translator does so in software, so the emulator is not authoritative (TA-3). The phone is.

## Phone state (PERF-7)

| Setting | Original | During runs | Restored and verified |
|---|---|---|---|
| `global low_power` (battery saver) | 0 (already off) | unchanged | 0 |
| `system screen_brightness_mode` | 1 (adaptive) | 0 | 1 |
| `system screen_brightness` | 6 | 100 | 6 |
| `system peak_refresh_rate`, `min_refresh_rate` | unset | 60 | unset |
| `system screen_off_timeout` | 120000 | 900000 | 120000 |
| `global enable_gpu_debug_layers` | 0 at read time (the assignment expected 1) | not touched | 0 |

The renderFrameRate was 60 Hz at read time. The test APKs were installed over the T601 dev build (same package, `-r`); the T601 dev APK was reinstalled at the end.

## Not covered, risks

- The probe is a single-texture scene, not the real game's load path. No positive control (see Verdict).
- Mipmaps (R13 sets them for B and C) were not in the probe; they add about 33 % bytes (ASTC 1448: about 1.19 MiB, over the 1 MiB budget).
- Per-page GPU memory and SetPass behaviour were not measured. `GL mtrack` on the 2 MiB variant was about 52 MB total; no per-variant memory sweep was done.
- Dev build numbers; the release build was not measured.

## Files

- `page-cap-astc/pixel/`, `page-cap-astc/emulator/`: per-variant `*-summary.json` (all columns, including the `am start -W` total and the time of `isLoading: true`) and `*-logcat.filtered.txt` (Unity renderer and `SetGameState` lines only; the rest of the log is not kept).
- `page-cap-astc/T614Build.cs.txt`, `build-variant.ps1`, `cold-load.ps1`: the test-only tooling.
