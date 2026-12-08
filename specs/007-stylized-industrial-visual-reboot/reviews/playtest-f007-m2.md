# F007 M2 play-test: the three directions in the real game (T633, Issue #829)

Role: Play-Tester (Medium). For the owner, who keeps a veto over every finding and disposition. This report does not choose a direction (that is T635 and the owner). Every statement about how something would feel is labelled **inference**: an agent cannot feel delight or boredom, it can only read what the screen shows.

## Build

| Item | Value |
|---|---|
| Build commit | `dda0ad8babab9e55c45f38c546876e656bd960d8` (main d63369fd + T629 merge) |
| Method | `PlatformBuildCommands.BuildAndroidArm64DevelopmentGles3DevTools -noProfilerAutoconnect`, a temporary uncommitted `Assets/csc.rsp` with `-define:IDLEFACTORY_DEV` (deleted afterwards), `Library/Bee/Android` deleted first; the T647 route, nothing new invented |
| Kind | Development build, GLES3 only, IL2CPP ARM64, **profiler-free** (no `ConnectWithProfiler`), DevTools define (look switch F006, A, B, C and the Showcase button) |
| APK | `C:\Users\Domenik\ai-projects\idle-factory-game\w\b3\w\829\test-results\android\f007-m2\F007-m2-dev-gles3-devtools.apk` (git-ignored, not committed) |
| Size | 48,878,946 bytes (46.6 MiB) |
| SHA-256 | `0bd6f358685cc480537b35e2f5412a8e3e5381cef0318ce2306ff8a94d9e5088` |
| Result | `Build Finished, Result: Success`, 0 errors, 0 warnings, 0 missing-script lines |
| Build log | `...\test-results\android\f007-m2\build.log` (final build); `build-attempt1-enospc.log` is a first attempt that failed because drive C: ran out of space (about 5 GB free at the start, `Copying the file failed: not enough space`). The second attempt reused the intermediates and passed. No code was changed. |

Content revision, save and time: fresh install (uninstall, install, first launch), new save, no pushed fixtures. The dev time scale was used (x60, x600) only to fill the store and earn cash quickly. All look screenshots after the first look were taken at x1 or x600, as labelled below.

## Channel

- Android emulator `IdleFactory_Test_API_36` as `emulator-5554`, cold boot, `-gpu host`, headless (`-no-window`), 1080x2400, 2.631 px/pt. Booted, installed and driven by adb from this worktree's shell; no Unity editor ran during the session (the build finished first).
- Input only through `adb shell input tap/swipe`, observation only through `adb exec-out screencap` and `logcat`. No host mouse or keyboard injection. Not covered: physical phone (T644 owner hands-on), Windows player, landscape, other screen classes, 640x360, text scale other than default.
- One OS dialog ("Bluetooth keeps stopping", emulator system image) appeared once during the first placement and was dismissed through adb. It is not a game defect.

## Session design

One continuous session on one install. The save state carries across looks (the look switch is a view change), so each direction was judged on the same factory: F006 first (nothing built yet), then A, B and C on the grown factory. In each direction the player loop was played: look at the running world, tap an empty slot (placement preview), build a Miner, open the machine card (Details), upgrade, switch a machine off, produce a stopped state (switched off, or store full), sell through Office > Market. Per-direction steps actually done:

| Step | F006 | A | B | C |
|---|---|---|---|---|
| Build / place (preview and confirm) | yes (loc 1, 2) | yes (loc 3) | yes (loc 4) | yes, after Remove (loc 4, via the Build panel, not the preview strip) |
| Run machines | yes | yes | yes | yes |
| Collect and sell (Office > Market > Sell all) | yes (shared state) | shared | shared | shared |
| Upgrade | yes (loc 1, loc 2) | yes (loc 3) | yes (loc 4) | yes (loc 4, then removed and rebuilt) |
| Open machine card (Details) | yes | yes | yes | yes |
| Stopped machine | store full (both miners) | switched off, store full | switched off, store full | switched off, store full |
| Remove confirmation | not shown | not shown | not shown | yes |

Collect: the "FULL / 1" badge in the HUD did not react to taps (two attempts, tap and 100 ms hold); selling happens in Office > Market (see Cross-direction notes). The "Mine" button was tapped once in F006 (it shows a charge bar); no sell or cash effect was observed, so manual mining is **not covered** beyond that.

Strategy: casual hands-on loop, not a balance-runner strategy. No `contentRevision` was read from the device, so numbers are only what the screens show. Wall time of the whole session about 15 minutes after load (first load of the cold install about 40 s with a black screen).

## Evidence

All under `specs/007-stylized-industrial-visual-reboot/reviews/playtest-f007-m2/`, PNG, 256-colour quantised for size (cards and the F006, A frames are full 1080x2400; the images listed as reduced were scaled down to stay within about 300 KB: B-1, B-2, C-1, C-6 at 810 or 648 px wide, B-5 at 540 px). Unquantised full-resolution originals stay in the ignored `test-results/android/f007-m2/raw/`.

| File | What it shows |
|---|---|
| `F006-1-place-preview.png` | placement strip, selected slot, Miner ready to confirm |
| `F006-2-stopped-store-full.png` | store full: miner "Paused", orange badge over the machine, "Store is full" line, x600 banner |
| `F006-3-machine-card.png` | Details card (status, rate, next level, upgrade, switch off, remove) |
| `F006-4-two-miners-upgrade-stopped.png` | two miners, one upgraded, both stopped by a full store |
| `F006-5-running-upgradeable.png` | running world after selling, upgrade chevrons |
| `A-1-running-upgradeable.png` | first frame after switching to A |
| `A-2-place-preview.png` | placement preview ghost, Miner at location 3 |
| `A-3-machine-card.png` | Details card in A |
| `A-5-switched-off.png` | one machine switched off (gray badge) |
| `A-6-store-full-stopped.png` | store full, orange badges, x600 |
| `B-1-running-switched-off.png` | first frame after switching to B |
| `B-2-place-preview.png` | placement preview in B |
| `B-3-machine-card.png` | Details card in B |
| `B-5-store-full-stopped.png` | store full in B, x600 (reduced) |
| `C-1-running-after-switch.png` | first frame after switching to C |
| `C-2-machine-card.png` | Details card in C |
| `C-3-remove-confirm.png` | Remove confirmation dialog over the C world |
| `C-6-store-full-stopped.png` | store full in C, x600 (reduced) |

Log checks over the whole session: 0 `FATAL EXCEPTION`, the app process stayed the same PID, 10+ look switches (F006, A, B, C in several orders, including C to F006 to C) all took effect on the first tap with no error. The only `E Unity` line is at start-up (`ClassNotFoundException: com.google.android.play.core.assetpacks.AssetPackManager`, a Play Asset Delivery probe, present before any look switch). Warning `presentation.scale.belowFloor: n=1 below n_min=1 at 1080x2400 px, 2.631 px/pt` is logged each time B is selected and not for F006, A or C (clear-log test, five switches).

Motion (measured, still-frame difference): changed share of the world band between consecutive screencaps about 0.5 s apart, running machines at x1: F006 0.04 / 0.82 / 0.68 %, A 1.22 / 1.76 / 1.71 %, B 0.77 / 0.84 / 1.01 %, C 0.40 / 0.42 / 0.54 %. All four animate. This measures how much of the picture moves, not how it feels. Cycle timing, frame rate and the motion feel were not measured (no profiler, emulator).

## Direction by direction

### F006 (the shipped look, reference)

- **Clarity**: the whole factory is on screen: vein, store at the right edge, 3 x 4 location grid, boundary fence. Locked slots show a lock glyph with the factory level, empty slots show a plain pad with a cross, built machines are the same small isometric block. The next action (tap an empty location) is stated in the top hint line.
- **Feedback**: placement shows a blue-framed selected slot and the Miner ghost; a store-full stop shows an orange badge over each stopped machine, the machine label "Paused" and the line "Store is full" in the card; upgrade chevrons appear when affordable; a switched-off machine (set later, visible after switching back to F006) is shown by a small gray round badge over the machine; no F006 frame in the evidence set shows it.
- **Readability**: machine bodies are small relative to the slot, so the machine type is hard to tell apart from the slot pad at a glance (inference: with only a Miner built this does not matter yet; with Press and Assembler it may). Text and badges are crisp, high contrast.
- **Feel** (inference): flat and calm, like a diagram. The most legible of the four, with the least character.

### A

- **Clarity**: the world fills the width with larger machines and a dusk skyline above. Machines are easier to identify than in F006 (a recognisable arm/miner silhouette with an orange boom). The vein at the left edge and the store at the right edge are half off screen (A-1, A-6); the player can see them only partly.
- **Feedback**: the placement ghost (translucent machine on a blue-framed pad) is the clearest of the four (A-2). Upgrade chevron plus a green arrow badge, orange store-full badges, gray switched-off badge all show. A switched-off machine keeps the same body colour as a running one and is told apart only by the small gray badge (A-5, A-3); in a busy factory this may be missed (inference).
- **Readability**: badges (arrow, store-full, switched-off) sit on top of the machine body and hide part of it (A-1). The slot locks are easy to read.
- **Feel** (inference): grounded and industrial, the most "game-like" of the three at first glance; the dark floor and the light machines separate well. The cropped vein and store may feel like the factory is bigger than the screen, or like a framing mistake.

### B

- **Clarity**: the real-run camera shows a much bigger scale than F006 or A: only about two and a half columns of the three are on screen, the vein and the store are not visible at all, and the machines are larger than their pads (B-1, B-2). The player cannot see where ore goes. The HUD still shows the store bar and the FULL state.
- **Feedback**: the placement preview works (B-2) and the Details card is the same as in the other looks (B-3). Store-full badges and the gray switched-off badge show. The third column is cut at the right screen edge, so its badge is partly clipped (B-1, B-5).
- **Readability**: machine bodies read well as a lit white-and-blue unit with a copper stripe, but the green upgrade arrows and white chevrons overlap the bodies and the neighbouring pads, and in the top row the machines sit under the dev overlay (the overlay is dev-only and would not be in a release build) (B-1). Lock labels are readable.
- **Feel** (inference): dense and tactile, closer to a close-up of a factory floor than a map. With the vein and store out of frame, the loop's start and end are not visible (inference: the player may lose the feeling that ore flows somewhere).

### C

- **Clarity**: the factory is on screen with a margin and the store only partly visible at the right edge, the vein cropped at the left edge (C-1). The machines are drawn as small meshes with a lit look; at this scale the machine type shows as a dark arm with a light body. The pads and the lock glyphs read clearly.
- **Feedback**: Details card and the Remove confirmation (C-3) work, the build panel for an empty slot is the same as in the other looks. Store-full badges and the switched-off badge show (C-6). The switched-off badge overlaps the green upgrade arrow of the same machine (C-6, third machine), so two states are drawn on top of each other.
- **Readability**: lowest contrast between machine body and pad of the four, in particular the dark machine on the blue-gray plate (C-1, C-6). The look switch to C worked on every attempt (T651 path), and the key light and ambient make the machines render lit, not black (T650): no black or unlit machine was seen.
- **Feel** (inference): the most atmospheric and dusk-toned, the quietest; the motion measured is the least of the four (0.4 to 0.5 % of the world band changes), which may read as a still scene when little is happening.

## Defects found

Severity is the Play-Tester's proposal; the owner decides disposition. FR-038 and constitution IX are served by reporting these; none is a crash.

| # | Observed | Evidence | Direction | Severity | Proposal |
|---|---|---|---|---|---|
| D1 | At 1080x2400 the real run camera crops the factory in B: vein and store are not visible, the third column is cut at the right edge, machines are bigger than their pads. `presentation.scale.belowFloor n=1 below n_min=1` is logged whenever B is selected | B-1, B-2, B-5 | B | Medium (it hides the start and end of the loop) | Defect for the B direction framing or the scale floor; compare with the T629 `phoneP` cell, which also crops B |
| D2 | Vein and store are half off screen at the left and right edges | A-1, A-6, C-1, C-6 (B: not visible at all) | A, C (B) | Low to Medium | Camera framing per look, same cause family as D1 |
| D3 | A switched-off machine is only told apart from a running one by a small gray badge; the body looks identical. In C the switched-off badge sits on top of the upgrade arrow | A-5, C-6 | A, C (B similar) | Low | Badge placement and a stronger switched-off body cue |
| D4 | The HUD "FULL / n" badge looks like a button but did nothing on tap (tap and 100 ms hold); collecting is done in Office > Market. The "Mine" button showed a charge bar but no visible effect | F006-2 (badge) | All (UI, not look) | Low | Out of F007 scope; report to the owner for a later feature |
| D5 | Market scroll position is not stable between visits (the Iron Ore card sits at different offsets), which made repeated sell and auto-sell taps miss | session | All (UI) | Low | Out of F007 scope |
| D6 | Cold start: about 40 s of black screen before the factory on a fresh install on the emulator | logcat `isLoading` 18:39:21 to 18:40:00 | All | Info (emulator, cold boot; expected on this channel) | None |
| D7 | The dev overlay covers the top row of machines in B (and part of the sky in A and C) | B-1, A-1 | B | Info (dev build only) | None for release |

Not defects: the Bluetooth OS dialog; the asset-pack `ClassNotFoundException` probe at start-up (also in the T647 build; no look-related error).

## Cross-direction comparison (facts first, then inference)

Facts:
- All four looks were reachable through the dev switch on the real game scene, in any order, with no error, no crash and no unlit machine in C.
- Only B raises the `belowFloor` warning; only B hides the vein and store completely at this screen size.
- The world band changes the most in A, then B, F006, C (running machines, 0.5 s apart).
- The Details card, the Remove confirmation, the build strip and the HUD are identical across looks; only the world rendering and the badge layering differ.

Inference (agent opinion, not feel):
- A gives the best balance of identifying a machine and keeping the factory on screen; its weak points are the clipped vein and store and the badges covering the machine.
- B reads best as a machine close-up and worst as a factory map at this screen size.
- C looks most refined but has the lowest machine-to-pad contrast.
- F006 is the most legible and the least expressive; the owner's hands-on (T644) on the Pixel decides how much of this matters on the real device, whose class (1080x2410) is close to this emulator.

No direction is chosen here.

## Process notes

- Disk space: drive C: had about 5 GB free during the build and dropped to about 2.4 GB at the il2cpp copy stage; the first build attempt failed with "not enough space" and the retry passed. Free space on this host is a risk for further Android builds (T644 or rebuilds), see pitfalls "Check disk space before an Android build".
- The emulator and adb server were killed at the end (`emu kill`, `kill-server`); the unity and emulator leases remain with the parent (`issue-829`) and were not touched.
- Temporary files: the `Assets/csc.rsp` and the Unity run noise (`ProjectSettings`, `UniversalRenderPipelineGlobalSettings`, `.meta` files, `Assets/Resources`) were restored or removed before the commit; no production code changed.
