# Checkpoint 2 capture plan (T642, first machines of A, B and C on the Pixel)

Prepared by T647 (issue #867) and extended by T626 (issue #818) with Direction C. **No device run happened in T647 or T626.** This plan is for T642, with the owner. Direction C joined through the same showcase seam in T626: the C button now shows the C Miner (a real-time mesh) and the "Direction C has no first machine yet." empty state is gone; an invalid C profile still fails closed with its coded message (see "Direction C" below).

## What the owner sees

A dev-only build of the game (`IDLEFACTORY_DEV`, GLES3, development build, profiler autoconnect off) that contains the real game scene plus two dev-only scenes: the look-profile holder (`F007LookProfiles`, now holding `F007-A` and `F007-B`) and the **first-machine showcase** (`F007FirstMachines`). The showcase draws each direction's first machine, the Miner, on its own placeholder floor plate (no F007 floor art exists yet; floors are T618, T631 and T622), with:

- the run loop (A: one animated key, 8 frames at 8 fps; B: static base plus the 14-frame overlay strip at 8 fps, an additive emissive layer and a multiplied shadow layer);
- the six machine states through the real `MachineIndicatorView` and the look's `CueAnchors` (Running shows no indicator by design, FR-027b), and an upgrade-glyph toggle;
- a reduced-motion toggle (every layer on frame 0);
- a direction switch A, B, C and integer camera scale buttons (screen pixels per art pixel; "Fit all" picks the largest whole scale that fits above the control panel).

The release build contains none of this (`ReleaseBuildExcludesPrototypeAssets`, `scripts/check-release-build.ps1`).

## The build

The APK path, size and hash are recorded in the T647 report. It is built from the T647 commit with `PlatformBuildCommands.BuildAndroidArm64DevelopmentGles3` and `-noProfilerAutoconnect`. Package id `com.DefaultCompany.idlefactorygame` (the installed game is replaced; its data stays).

## Install and launch (Pixel 11 Pro over WiFi debugging)

Hold the `emulator` lease (it covers the phone: one adb server). `adb` is `%LOCALAPPDATA%\Android\Sdk\platform-tools\adb.exe`; start it from the main checkout, not from a worktree.

1. Ask the owner for the current wireless-debugging port (Settings, Developer options, Wireless debugging), then `adb connect 192.168.2.181:<port>`. If the emulator is also attached, pass `-s 192.168.2.181:<port>` on every command. If `connect` fails although the port is open, re-pair as in `docs/agents/workstation-pitfalls.md` (Pixel WiFi adb).
2. Keep the screen on for the session: `adb -s <serial> shell svc power stayon true` (restored below).
3. `adb -s <serial> install -r -d <apk>` (the build is a development build; allow a downgrade only if the owner agrees).
4. Cold launch once and let it settle: `adb -s <serial> shell am start -W -n com.DefaultCompany.idlefactorygame/com.unity3d.player.UnityPlayerGameActivity`. If the activity name differs, take it from `adb shell cmd package resolve-activity --brief com.DefaultCompany.idlefactorygame`.
5. The dev tools overlay appears at the top left under the HUD strip (time scale row, then the profile row). Wait until the game shows (`SetGameState isLoading: false` in `adb logcat -s Unity`).

## Open the showcase

1. In the overlay's profile row, tap **Showcase** (purple, next to F006, F007-A, F007-B). It loads the `F007FirstMachines` scene and leaves the game scene.
2. The scene opens on direction A at "Fit all". The dev overlay (time scale and profile rows) is hidden while the showcase is open and returns with **Back**. The control panel sits at the bottom, inside the safe area and at least 16 pt above the screen edge (out of the gesture bar), four rows, buttons 48 pt high (the touch floor is 44 pt):
   - row 1: `[A]` `B` `C` and **Back** (to the game);
   - row 2: **State: ...** (cycles the six states);
   - row 3: **Reduced motion: on/off** and **Upgrade glyph: on/off**;
   - row 4: **Scale -**, **Scale +**, **Fit all** and **Clay** (for C only; greyed out for A and B).
   The three-line text block above the buttons names the direction, profile, ppu and texture filtering (A point, B bilinear), the scale (and the fit scale), the state, reduced motion and the current frame numbers.
3. **Back** reloads the real game scene (a fresh start from the last checkpoint; the showcase touches no save).
4. If a direction shows a red-flag message instead of a machine ("profile failed validation: ..." or "layered view failed: ..."), take a screenshot of it and stop for that direction: that is a finding, not a capture.

## Screenshots to take (`adb -s <serial> exec-out screencap -p > <file>.png`, portrait 1080x2410)

Per direction (A, then B). Name files `cp2-<dir>-<what>.png`.

| # | What | How |
|---|---|---|
| 1 | Run loop, fit-all | Reduced motion off, state Running, scale at "Fit all". Take 3 shots about 400 ms apart so the loop shows different frames. |
| 2 | Each indicator state, 5 shots | Tap State until Waiting, Missing input, Storage full, Paused, Inactive in turn (Running is shot 1: no indicator). Same scale. |
| 3 | Upgrade glyph | Upgrade glyph on, state Running. |
| 4 | Reduced motion | Reduced motion on, state Running, then one shot with state Waiting. Frame numbers must read 0. |
| 5 | Fit-all scale | The opening scale, state Running, reduced motion off. |
| 6 | Zoomed | Scale + two or three times (A: from 6x, B: from 2x), so the machine fills the width; one shot of the machine detail, then Fit all again. |
| 7 | One shot per direction of the whole screen with the control panel | to show the legibility and the 44 pt targets. |

Also for B: one shot at the largest scale that still shows the whole machine, and one one step above, to look at shimmer, softness and edge quality of the bilinear 128 ppu art on the phone (the 192 px question is for later, see below).

### Owner checks while capturing (look at the shots for these)

1. **B fully inside the area above the panel at fit-all**, hull top not cropped (the content, including the indicator plate, is fitted above the panel by construction; confirm on the phone).
2. **A at an integer scale of 3x or more** (fit-all is 6x on this phone): edges are crisp, no shimmer or uneven pixels.
3. **B lamp glow readable at fit-all and one step above.** The emissive layer is additive without bloom; that is an intended runtime limitation of the plan, not a B regression.
4. **Shadow grounding is hard to judge** on the dark placeholder backdrop; judge it as "present and soft", not as final.
5. **The hourglass glyph is a shared-indicator trait** (the same plate family for every look), judged separately from the machine; do not resize it per look.
6. **The plate is a neutral placeholder**, not either direction's floor.
7. **The overlay carriage animates without seams or pops** (B) and the A loop has no pop at the wrap from frame 7 to 0.
8. **The filtering shown in the info line** is the look's own (A point, B bilinear).
9. **IMGUI taps register on every button** (all eleven). If one does not, note which, attach `adb logcat -s Unity` output, and retry once after a cold start only; do not keep retrying.
10. **The bottom row is not eaten by the gesture bar.**
11. **Labels and the info text are not clipped** (no truncated "Reduced motion" or frame readout).
12. **The whole-screen shot with the panel** (shot 7 above) is where overlap and clipping are judged; the other shots judge the art.

Do not run the Unity editor or other adb users during the captures. Note the host load (a PF-9 style line) in the record.

## Device settings to restore afterwards

- `adb -s <serial> shell svc power stayon false` (the pre-session value was the phone's own setting; record it before the run with `adb shell settings get global stay_on_while_plugged_in` and restore that value exactly).
- Leave no file on the phone except the installed app: `adb shell ls /sdcard` before and after if screenshots were pulled with `exec-out` there is nothing to delete; if any were written to the device, delete exactly those files by name.
- Uninstall nothing else. If the owner wants the game as before, install the earlier APK on request.
- Disconnect wireless debugging only when the owner asks; release the `emulator` lease and kill the adb server from the main checkout (`adb kill-server`) when done.

## Direction C (T626): what is different and what to capture

C is the hybrid: the Miner is a real-time lit mesh (1,556 triangles, one material, three draws) on a lit 2D floor, drawn through the **dev-only second URP asset** (a Universal renderer). The showcase switches to it when you press **C** and puts the shipped 2D renderer back when you press **A**, **B** or **Back**. The first time C is pressed there may be a short hitch while the shaders compile.

Extra controls and read-outs for C: the fourth cell of the bottom row is **Clay: on/off** (greyed out for A and B): it swaps the mesh to the neutral clay material, same pose, camera and scale. The info block shows the carriage place on the rail, the bit spin, the lamp level and the number of real lights. The indicator, the six states, the upgrade glyph, reduced motion, the scale buttons and Fit all behave as for A and B (reduced motion shows frame 0: carriage lowered, bit still, lamp constant).

Screenshots (name `cp2-C-<what>.png`, portrait 1080x2410, `adb exec-out screencap -p`):

| # | What | How |
|---|---|---|
| C1 | Run loop at fit-all | State Running, reduced motion off; three shots about 400 ms apart (the carriage should differ). |
| C2 | Each indicator state | Tap State through Waiting, Missing input, Storage full, Paused, Inactive. The lamp is on (Running), dimmed (Paused) and off in the four stopped states. |
| C3 | Reduced motion | On, state Running; carriage lowered, bit still. |
| C4 | Clay-frame comparison | State Running, reduced motion on (so the pose is frame 0). One shot with **Clay: off**, one with **Clay: on**, same scale. Use these two for the model-versus-render tag (Q10, diagnostic only, no score). |
| C5 | Zoomed | Scale + two or three times for the machine detail; then Fit all. |
| C6 | Whole screen with the panel | For legibility and the 44 pt targets. |

Owner checks for C (look at the shots for these; judge, do not tune):

1. **Toon read.** Three bands per form (light, mid, shade) with clean edges and no smooth gradient on the body; copper reads steeper than the steel, concrete flatter, cast iron dark. Check at fit-all and one step above.
2. **Rim halo.** A thin cool rim on the silhouette side away from the key (screen right and back), at most about 2 device pixels. It must separate the machine from the floor on the shade side and must not read as an outline or a halo.
3. **Blob.** A soft dark contact shadow under the machine that grounds it (nothing floats); present and soft, not too dark or too large. It is not part of the silhouette.
4. **Lamp pool.** With State Running the work lamp casts a warm pool on the floor next to the machine and the two lens faces glow; with Paused it dims; with any stopped state the lamp, the pool and the glow are off. The pool must be local (about a cell) and steady (no flicker, no pulse).
5. **Lit floor.** The floor is a cool blue-grey that is lit (the art value is multiplied by the key and the ambient). No visible seam where the lamp pool crosses a chunk edge; no banding; not darker than a dusk ground (the ground band is Y 0.045 to 0.115).
6. **Clay-frame comparison (C4).** For every defect you note, say whether it is **also in the clay frame** (model flaw, tag M) or **only under the C shader and lights** (rendering flaw, tag R); one line per note: capture id, machine, clay frame id, C frame id, tag.
7. **Silhouette edge.** With MSAA off the mesh edge is a hard stair-step; judge the stair-step and any crawl at fit-all and one step above, on a still and during a 2 s idle. The brief's aliasing metric is a device measurement and is not measured here.
8. **Depth and the plate.** The Miner stands on its plate (a neutral placeholder) with the drill pointing forward-left on screen and the tall engine at the rear right; the indicator plate sits at the profile's cue anchor and stays fully visible.
9. **No leakage.** After pressing C, then A or B, the A and B machines look exactly as before (no tint, no lit floor, no extra light), and Back returns to a normal game.

### Lit-floor cost: the whole-world steps for the owner (G2: design delivered; whole-world measurement open, an owner device step)

The chunk design and the workstation measurement are in [C-first-machine.md](../directions/C-first-machine.md). The question only the phone can answer: **what does the lit floor cost over the whole world at the Pixel's present interval and GPU time?** The checkpoint-2 APK answers it **without T622 and T623** through a dev-only **synthetic whole-world fixture** inside the showcase (labelled "synthetic, not the real world": twelve static C Miners on the shipped 4 x 3 lattice with its real sort keys and plates, the depot lamp plus the Q7 pool, a chunked floor covering the fit-all view, camera at fit-all, every machine Running so every lamp stays on). It has no simulation and no economy.

Floor variants (all four are selected by the options file, see 1a): **A** the shipped 2D renderer with an unlit floor and no mesh (the 2D control), **B** floor key-only (every chunk on the key material), **C** floor naive lit (every chunk reads the lamp loop), **D** floor chunked lit (only the chunks a pool lamp reaches read it). Never use State Waiting as the key-only control: B is the key-only control and every lamp is on in every variant.

1a. **Fixture and variant switch.** Hold `unity,emulator,gpu` (phone only, no host input, the `scripts/f007-c1/c1-spike-run.ps1` protocol; the runner sets and restores the phone settings itself). Write one options line per run and push it to the app's files folder as `f007c.txt`, as the runner does for the spike: `-f007c-fixture A` (or `B`, `C`, `D`) and `-f007c-stats 10`. Cold start the app, open the showcase (the profile row's **Showcase** button) and press **C**: with the option set, C shows the synthetic fixture for that variant (the info block says "C whole-world fixture (synthetic), floor X"). The runner's variant table for this APK: `A = -f007c-fixture A`, and so on.
2a. **Series.** Order **A B C D A B C D**, two rounds as in T625 section 6: 120 s screen-off cool-down with the app stopped before every run, 30 s warm-up, 58 s sample, thermal status at every start and end, `svc power stayon true` restored afterwards. Capture SurfaceFlinger TimeStats (present-to-present histogram), Perfetto `power/gpu_work_period` of the app uid (GPU busy time in 16.667 ms bins) and PSS, one shot per run.
2b. **Counts next to the timings.** Each switch and every 10 s the app logs one `[F007C] fixture ...` line (`adb logcat -d -s Unity`): the variant, machines, pool lamps, **floor renderer count**, **lamp-material chunk count**, **reached share of the visible floor** (chunks) and **approximate reached pixels**, **SetPass calls** and **render thread ms** where the dev build's profiler recorders are valid (`-1` where not). Save the lines per run and read them next to the histogram and the `gpu_work_period` summary.
3a. **Report.** For each variant the mean and p95 GPU ms (`gpu_work_period` bins) and the present-interval p95, then the differences **D minus B** (what the chunked lamp loop costs over a key-only floor), **C minus B** (the naive lamp loop) and **C minus D** (what the chunking saves), all against the **2D control A in the same session**. The verdict is against A (frame p95 at most 16.7 ms and GPU at most 8 ms at 60 Hz, hypothesis thresholds the owner can adjust) plus the ratio to the F006 baseline of T625 (GPU mean 1.73 ms, p95 2.5 to 2.6 ms: within 2x). Record the APK sha256, the host load and every deviation.
4. **Afterwards.** The runner restores the phone settings; kill the adb server from the main checkout.

**If the Pixel fails the gate** (proposal for the owner, not a decision): pull the levers in this order, re-measuring D against A after each: L1 finer chunks or a per-lamp reach quad (the lamp loop on a quad the size of the lamp footprint instead of 2 x 2 pitch chunks); L2 lamp range 3.2 to about 2.5 world units; L3 the floor reads at most two lamps (the machines still read the whole pool); L6 the key-only floor (variant B) as the stop line. L4 (a vertex-lit lamp term on the chunk meshes) and L5 (a baked lamp pool decal) change the look and need an owner decision first.

## Known gaps per direction (from `art-source/f007/prototype/{A,B}/miner/provenance.json`, `knownGaps`)

Judge these as known, not as new defects, and say if any of them decides the verdict.

**Direction A (Enhanced Pixel Art)**

- F3 residual [render flaw]: the lamp is loosely mounted and its bracket is barely visible at 1x.
- F5 [model flaw]: the run-loop peak is on frames 3-4, not 2-3, and there is no spark.
- F7 [n/a]: the all-round boom ink is heavy; check it at the phone fit-all scale.
- Wall AO [render flaw]: AO on the walls was traded for the indicator contrast; a later fix for T631 is AO at the hull base and cab base, away from the plate.
- N1 [n/a]: the boom dominates and the hull reads as a platform; check footprint legibility against the Smelter in T618.

**Direction B (Stylized 3D-to-2D)**

- Static feed rail, feed cylinder and bit guide (Art Director note 4, model flaw, scope): only the carriage assembly moves; the brief's boom-and-drill overlay is not met.
- The upgrade-glyph ring contrast is 2.275 in the worst case (note 7): the glyph anchor lies off the body and its plate ring is not gated; a UI backing ring for it is T631.
- The 192 px gain is modest (note 8): the comparison records memory and offline sharpness only; the Pixel 11 Pro capture, shimmer and load time are for the owner (H).
- The runtime layer compositor did not exist; T647 added `LayeredMachineView`, so the showcase shows the static base plus overlay, emissive and shadow. The world still draws the base only until T622 and T623 wire the view into the world.

**Direction C (Hybrid 2.5D), first machine (T626)** (from `art-source/f007/prototype/C/miner/provenance.json`, `knownGaps`)

- The silhouette aliasing and edge-crawl metric of the mesh at fit-all scale is a device measurement (owner check 7 above); with MSAA off the edge is a hard stair-step.
- Only the Miner exists; the pairwise silhouette IoU against the other three machine types (at most 0.70) needs the Smelter, Press and Assembler.
- Edge wear is geometry-borne (bevel strips), not a painted mask: it follows the edges exactly but carries no per-face stains.
- The floor under the Miner is a generated flat cool tile in lit chunks, not F007 floor art; the blob is a generated ellipse.
- The mesh machine view is not wired into the real world yet (T622, T623); the showcase is the one place C draws.

**Showcase limits (not art defects)**

- The floor plate is a generated flat diamond of the profile's lattice cell, not F007 floor art.
- Indicators sit at the profile's cue anchors on the machine origin; a real lattice with neighbours (overlap, hit areas, depth sorting) is T622, T623 and T645, not shown here.
- The control panel is dev tooling (IMGUI, 48 pt buttons on a 44 pt touch floor); the real shell UI is untouched.
- Landscape leaves little room above the panel; use portrait for the captures.

## Owner questions for T642

For each of A and B, record the owner's words verbatim:

1. **Go or adjust** for the first machine of this direction (look, readability at the fit-all scale, the six states, the run loop, reduced motion). If "adjust", what exactly should change?
2. Does any known gap above change the verdict?
3. Direction B only, later: the 192 px question (whether to author B's body layers at 192 px instead of 128 px). Not asked at this checkpoint; it needs the Pixel memory and sharpness data from the full pass.

Direction C is on this checkpoint's agenda from T626: record the owner's words verbatim for the C Miner as for A and B (go or adjust, and whether a known gap changes the verdict), and add the clay-frame tag notes of check 6.
