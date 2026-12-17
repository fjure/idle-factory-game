# D2 animation, industrial life and game feel (owner brief A01–A08): proposal

Status: **proposal, 2026-12-17. Nothing here is locked before the owner approves the animation studies** (`mockups/d2/animation/index.html`).
Branch: `claude/f007-d2-animation-5f9202`. Author: the D2 animation session, which runs in parallel with the R1.1 / Gate A session.
This file holds the additions to `spec.md`, `tasks.md` and the Art Bible (T667). The R1.1 session owns those files and folds this proposal in; this session does not edit them.

The owner brief (A01–A08) arrived through the session that started this one, verbatim. In summary:
- the existing animation architecture is approved as a technical foundation;
- the visual result is not;
- at phone size the operating factory and the reduced-motion factory look almost the same.

The studies confirm this. In the spike clips the press stroke, robot swing and drill plunge cover 2–3 mm on the phone, with no material change, and the frame looks the same with motion on and off.

## 1. Where A01–A08 land (existing work first, no duplicate packages)

| Brief | Lands in (existing) | Change proposed |
|---|---|---|
| A01 Purposeful machine animations | FR-020 (animation characteristics), US6, **T695** (liveliness: production-driven motion, phase offsets), **T676 / T677** (Miner, Smelter, Press, Assembler build-out), **T678** (depot) | T695 becomes the home of the **production-cycle evaluator and the animation definition** (section 3). T676–T678 deliver per family: (1) the moving parts as named mover nodes; (2) the stand-in parts of the study as modelled parts (workpiece, ore bucket, molten stream, ladle level, pallet, gripped part, stacker carriage); (3) a **stopped variant** (D2 `running=False`), so a stopped machine is never just the running pose frozen. No new task. |
| A02 Mobile readability | SC-002 (animation dimension), **T697 / T682** captures, **T698** re-evaluation | New binding check **SC-015 Motion readable at phone zoom** (section 2.4), measured on the Pixel at the default camera, not in close-ups. The Art Bible v2 motion section gets the amplitude and timing floors of section 4. |
| A03 Operating states | FR-027, FR-027b, FR-028, **T674** (indicators), **T692** | One mapping table from the existing `MachineVisualState` to a pose binding (section 2.3); **no new state, no second precedence**. "Upgrading" is a presentation event (A04), not a simulation state. |
| A04 Upgrade and prestige feel | FR-027a ("the short upgrade effect"), FR-031, **T680** (effects family), F006 `EffectPool` coalescing | T680 gains the five event tiers and their limits (section 2.2): upgrade pulse, stage rebuild, prestige wave, construction, bay unlock. Bulk purchases coalesce through the existing `EffectPool` window. No new task. |
| A05 Environmental animation | **T679** (site infrastructure), **T694** (ground and lower area), hybrid plates (D2-concept §5) | T679 adds a small set of environment movers on top of the baked plate (fans, steam, status lights, the jib hoist, a construction crane during expansion), from the same animation definition, class `environment`. The plate stays baked; no conversion to runtime 3D. |
| A06 Animation architecture | — (gap) | Folded into **T695** (runtime) and **T670** (pipeline v2: the mover-node naming and the definition file as a pipeline artefact). Section 3 is the design. |
| A07 Accessibility and performance | FR-030, SC-010, **T660** (`SiteReducedMotionTests`), **T672** (budget set v2), **T685** | Three motion modes evaluated (section 2.5); T660 tests Off (the SC-010 still frame) and Reduced; T672 adds an animation-evaluation CPU budget and the "MaterialPropertyBlock or material-variant" rule (section 3.5). |
| A08 Visual evidence | **T697** (R1.1 matrix: D7 motion clip, SC-010 capture), **T682** (final matrix), **T699 / T687** owner checkpoints | The recording list of section 5 becomes part of the T697 and T682 matrices (device clips at default zoom first, close-ups second). |

## 2. Proposed requirement text (for `spec.md`)

### 2.1 FR-020 (amend) and new FR-020a

> **FR-020a**: Each machine type MUST show a **machine-specific production sequence** of at least three readable phases, including at least one visible change of material or workpiece:
> - Miner: lower, drill, raise, hoist;
> - Smelter: charge, melt, tap, cool;
> - Press: feed, press, form, lift, eject;
> - Assembler: pick, carry, place, weld, unload;
> - Depot: intake, transfer, store.
>
> Repetitive rotation or oscillation alone does not meet this. A sequence shows only what the machine itself does: material enters and leaves the machine, never another machine (FR-024, global inventory).

### 2.2 FR-031a (new): progression feedback

> **FR-031a**: Progression events MUST play a short presentation that never blocks input, never delays the simulation update, and grows with the event's weight:
> - regular upgrade: a pulse of at most 0.5 s;
> - build-out stage change: a rebuild of at most 1.2 s;
> - prestige: a staggered wave of at most 2 s per location;
> - new machine: a construction of at most 1.8 s;
> - bay unlock: at most 1.8 s.
>
> A bulk purchase plays at most one pulse per location per coalesce window. A stage change within a bulk purchase replaces its pulses. In Reduced and Off the new look appears at once, without motion.

### 2.3 FR-027 (amend): state → pose mapping

The simulation state drives the presented state, and `SlotGridModel.StateFor` stays the single precedence. The animation only selects a pose.

| Owner term | Existing `MachineVisualState` | Cycle | Pose | Work lamps | Cue (existing sprite) |
|---|---|---|---|---|---|
| Running | Running | runs | — | on, pulses with the work | none |
| Idle | Paused | holds | rest (tools parked, no workpiece) | dimmed (0.35) | `paused` |
| Blocked | Waiting | holds | done (finished piece held in the machine) | on | `waiting` |
| Input shortage | MissingInput | holds | empty (no workpiece, feed empty) | on | `missing-input` |
| Output unavailable | StorageFull | holds | output (finished piece at the output, not taken) | on | `storage-full` |
| Disabled | Inactive | holds | rest | off | `inactive` |
| Upgrading | — (event) | runs on | — | — | the A04 event, not a state |

A state change eases to the new pose in about 0.45 s (Full and Reduced) or switches at once (Off). A machine that stops never "finishes" a cycle on screen, because that would show production the simulation did not perform (FR-031, SC-010).

### 2.4 SC-015 (new, binding): motion readable at phone zoom

> **SC-015 — Motion readable at phone zoom** *(binding)*. On the target phone at the default camera, no zoom: (a) a reviewer who did not author the motion names running against stopped for every machine of a dense factory correctly within 5 s (≥ 90 % over 3 sessions); (b) each machine type is named from a 4-second clip with its body masked to a silhouette (≥ 3 of 4); (c) the Full and Off captures of the same factory differ visibly in a side-by-side review. Close-ups do not count as evidence.

### 2.5 FR-030 (amend) and new FR-030a: motion modes

> **FR-030a**: The presentation MUST support three motion modes, evaluated from one animation definition:
> - **Full**: everything moves.
> - **Reduced**: only production cycles, at 0.6× speed, with state poses easing; no environmental motion, no event effects, no glow pulsing.
> - **Off**: the SC-010 still frame. Every machine shows its state pose and its static lamp level, nothing changes between frames, and state switches are instant.
>
> Every gameplay-relevant information stays available in Off, through pose, lamps and the indicator glyph.

**Recommendation for the setting (A07 "without unnecessary settings complexity"):** keep the existing single switch, **System / On / Off**.
- "On", and the OS reduce-motion signal under "System", maps to **Off**. That keeps SC-010 and the T660 test exactly as they are.
- **Reduced is not a player setting.** It is the automatic tier for battery saver and thermal status ≥ 2, and the data contract for a later setting if the owner wants one. This is open owner question 2 on the page.

## 3. A06: the data-driven animation definition (design)

### 3.1 Where it lives

- **Content file:** `Assets/IdleFactory/Content/Presentation/machine-animation.json`, with its schema at `Assets/IdleFactory/Content/Schemas/presentation-animation-v1.schema.json`. It sits beside the gameplay content, but it is a presentation document: no simulation code reads it.
- **Loader and validator:** in `Assets/IdleFactory/Unity/Content/` (`PresentationAnimationReader`, `PresentationAnimationValidator`), with the same conventions as `GameplayContentValidator`:
  - every finding is a `ContentDiagnostic` with a code, a JSON path and an entry id;
  - the codes are `ANIM_*`;
  - a failing document fails closed (the default definition, no partial load);
  - an Edit Mode test runs the validator on the shipped file.
- **Prototype:** the study runs this exact shape: `Assets/IdleFactory/DevTools/SpikeD2/Anim/d2-animation-study.json` and `D2AnimDefinition.cs` (DTOs, validator, key evaluation).

### 3.2 Document shape (v1)

| Block | Holds | Who edits it |
|---|---|---|
| `motionModes[]` | `full`, `reduced`, `off`: which channel classes move (machine motion, glow pulse, environment, effects, state blend) and a cycle-speed factor | designers and agents; the validator forbids motion in `off` and environment or effects in `reduced` |
| `states[]` | the six bindings of section 2.3: `gameState` (checked against `MachineVisualState`), `cycle` (`run` or `hold`), `pose`, `lamp`, `cue` | designers; only `running` may run the cycle (validator) |
| `families[]` | per machine family: `cycleSeconds`, `phases[]` (named, covering 0..1), `poses[]` (`work`, `rest`, `done`, `empty`, `output`), `props[]` (study only: in production the parts are mesh nodes), `tracks[]` | technical artists and agents; numbers only, no code |
| `tracks[]` | `target` (a mover node id such as `Carriage`, `Spinner`, `Swing0` or `Swing1`, a part id, or `body`), `channel` (`position`, `scale`, `emissive`, `visible`, `travel`, `plunge`, `spin`, `swing`), `a` and `b` values, `keys` as (cycle position, weight) pairs, `ease` | as above |
| `environment[]` | the same family shape, class `environment`, anchored on the plate | environment artist |
| `events[]` | `upgrade`, `stage`, `prestige`, `construct`, `unlock`: `seconds`, `scalePeak`, `staggerSeconds`, `coalesceSeconds`, `ringSeconds`, `dust` | designers; the validator holds the FR-031a limits |
| `limits` | the event limits, the flash limit (≤ 3 peaks per second), the minimum cycle length (pace) | Art Bible v2, changed only with an owner-approved version |

Values are authored in the **D2 builders' coordinate frame** (metres, Blender axes, the machine's own origin), so the numbers match `d2_blender.py`. The importer stores each part's basis, so a track never depends on FBX axis conversions.

### 3.3 Runtime (T695)

- **Compile once.** At load, every (bay, variant) gets a flat array of channels with resolved transforms and renderers. Per frame there is one key lookup per channel (`AnimChannels.Weight`), a lerp and one transform or emissive write. No allocation, no `Animator`, no `AnimationClip`.
- **One shared clock.** The existing `PresentationAnimationClock` (unscaled, paused while suspended) drives it. The per-location phase offset is the T695 hash (spread ≥ 0.25 cycle).
- **Input is the presented state only.** The view passes `MachineVisualState` per location, and the evaluator never reads or writes simulation state. The cycle position is cosmetic. It does not follow production progress, so offline catch-up and Overdrive never replay cycles (FR-031).
- **Events come from the existing signals.** Purchase, upgrade, stage, prestige and unlock arrive through the existing view paths. Coalescing reuses the `EffectPool` window (250 ms), and dust uses the pooled sprites of the effects family (T680).
- **Stage and tier switches** toggle pre-built children with `SetActive` (D2 hitch rule). Each variant has its own pre-compiled channel set, so a switch costs no lookup.
- **Emissive.** Work lamps and glows are driven per renderer. This needs a decision in T672 (section 3.5).

### 3.4 Pipeline (T670, T676–T679)

- **Mover-node naming.** The builders export moving parts as named nodes (`Carriage_*`, `Spinner_*`, `Swing_*_0`, `Swing_*_1`, plus new `Part_<id>_*` nodes for workpieces and loads). The export records each node's pivot and axis in the manifest (the spike's `motion.json` already does this).
- **Running and stopped variants.** The builders export both (D2 `running=False`): lamps and glow cells off, tools parked.
- **Depot crane.** The stacker crane mast and lift carriage become mover nodes. In the spike they are merged into the rack mesh, so the study could only show the intake.
- **Reproducibility.** The animation definition is versioned with the art and listed in the provenance of each family. The validator runs in the art pipeline test (`scripts/test-art-pipeline.ps1`).

### 3.5 Decisions for T672 (budget set v2)

- **Emissive per renderer.** The study uses one `MaterialPropertyBlock` per machine renderer (`_EmissiveIntensity`). A property block makes that renderer incompatible with the SRP Batcher. Production must choose between:
  - (a) per-state material variants swapped by `sharedMaterial`, with at most 3 levels per material set (on, dim, off) and the glow pulse carried by a mover part's own small material;
  - (b) the lamp level as a per-vertex mask with one global pulse.
  
  **Recommendation: (a).** The phone numbers of section 6 show what the study's property-block route costs.
- **CPU budget.** Animation evaluation ≤ 0.25 ms per frame at the worst case (12 machines, depot, environment) on the Pixel, and 0 B GC per frame.

## 4. Art Bible v2 (T667): proposed motion section

- **Amplitude floor at the default zoom.** A production motion covers ≥ 0.3 m in world terms (≥ 36 px on the 1080 px portrait at 120 px/m, about 2.5 mm on the Pixel), or it changes a material (glow, colour) that covers ≥ 0.15 m. A rotation alone does not count unless a silhouette part (a blade, arm or wheel) ≥ 0.3 m turns.
- **Timing.**
  - Cycle 2.5–6 s, keeping the #903 pace ("somewhat slower").
  - One fast accent per cycle (stroke, tap, weld) against slower travel.
  - A dwell of ≥ 0.2 s on the key pose: the workpiece formed, the bucket at the top.
- **Material feedback.**
  - Hot-to-cool workpieces go from ember to steel.
  - The molten stream and ladle glow while tapping.
  - Sparks only at the bit or the weld.
  - At most one glow pulse per cycle (flash limit ≤ 3 per second).
- **Offsets.** Same-type machines are out of phase (T695 rule).
- **Environment.** Its motion is slower than machine motion and lower in contrast: fans, steam and beacons with periods ≥ 1.5 s. It never sits in front of a machine, cue or hit area (FR-025).
- **Events.** The FR-031a tiers. Light ring colours: work-lamp cream for upgrades, warm brass for prestige. No full-screen flash and no camera shake.
- **Motion modes.** FR-030a.

## 5. Evidence (A08) and where it is

Every clip is labelled either **Unity-Editor** (batch editor render, MediaEncoder) or **Gerät** (device: Pixel 11 Pro, `adb screenrecord`).

| A08 item | Unity-Editor | Gerät |
|---|---|---|
| Previous D2 vs refined D2 | — | `unity-spike/clips/clip-static.mp4` beside `animation/device/clip-full-full.mp4` |
| Individual machine cycles (close-up) | `animation/editor/closeup-{press,miner,smelter,assembler}.mp4` and `-phases.png` | `animation/device/clip-closeup-*.mp4` (default zoom; the device has no close-up camera, so the caption names the machine and its state) |
| Fully operational factory, default zoom | `animation/editor/factory-full.mp4` | `animation/device/clip-full-full.mp4` |
| Running vs stopped | `animation/editor/running-vs-stopped.mp4` | `animation/device/clip-toggle-full.mp4` |
| Machine states | `animation/editor/states.mp4`, plus the state sequence in each close-up | `animation/device/clip-states-full.mp4` |
| Stage upgrades, prestige, construction, unlock | `animation/editor/progress.mp4` | `animation/device/clip-progress-full.mp4` |
| Depot operation | `animation/editor/closeup-depot.mp4` | `animation/device/clip-closeup-depot-full.mp4` |
| Environment | `animation/editor/closeup-env.mp4` | `animation/device/clip-closeup-env-full.mp4` |
| Reduced and Off | `animation/editor/factory-reduced.mp4`, `factory-off.mp4` | `animation/device/clip-full-reduced.mp4`, `clip-full-off.mp4` |

## 6. Measurements

Pixel 11 Pro, study APK (GLES3, IL2CPP, development build), 2026-12-17. Protocol PERF-7: 60 Hz fixed, brightness 128, battery saver off, 60 s screen-on cool-down, 20 s warm-up, 60 s capture. Thermal status 0 throughout (SoC 31–33 °C). Order: Full, Off, Full, Off, Reduced. Data: `mockups/d2/animation/device/perf-summary.tsv`, `perf-driver-results.txt`, `perf-protocol.txt`.

| Mode | GPU ms/frame mean (p99) | Frame ms p50 / p99 / max | Animation evaluation µs p50 (p99) | SetPass | GC B/frame |
|---|---|---|---|---|---|
| Full (2 runs) | 2.49 / 2.50 (3.66 / 3.83) | 16.65 / 16.84 / 17.9 | 174 / 172 (354 / 335) | 41.2 | 416.7 |
| Off (2 runs) | 2.47 / 2.47 (3.72 / 3.81) | 16.65 / 16.81 / 28.9 | 140 / 138 (277 / 264) | 42.0 | 416.7 / 418.2 |
| Reduced | 2.33 (3.63) | 16.65 / 16.92 / 33.3 | 158 (337) | 40.1 | 416.7 |

Results:
- **GPU budget (3.5 ms): kept in every mode.** Full animation costs about 0.02–0.03 ms of GPU over Off, which is inside run-to-run noise. The spike's static D2 measured 2.42–2.50 ms.
- **60 FPS: held.** Frame p99 is ≤ 16.92 ms in every run. The single 29 ms and 33 ms frames were in Off and Reduced, not in Full. They match the 1–2 platform hitches per minute already seen in the spike's plate-only runs.
- **Animation CPU: 0.17 ms p50 and 0.35 ms p99** for 13 bays plus the environment. Off still costs 0.14 ms, because the study driver keeps walking its channels and writes the rest pose. Production should skip evaluation entirely in Off; this goes into the T672 budget as **≤ 0.25 ms p99 in Full and ≈ 0 in Off**.
- **GC is not zero, and the animation does not cause it.** The study adds about 253 B per frame over the spike baseline (163.9 B), and the amount is the same in Off. The unverified suspect is the study driver's `OnGUI` caption hook: IMGUI allocates every frame, even when it draws nothing. It is a study-only shortcut (section 8). Production keeps the existing zero-allocation rule, and T660 / T695 add a frame-allocation assertion for the animation system.
- **SetPass rises from 5 (spike) to about 41.** The likely causes are the body-emissive `MaterialPropertyBlock` (it takes renderers out of SRP Batcher batches) and the separate stand-in prop materials. GPU time did not change, but this is the evidence behind the "material variants, not MPB" rule in section 3.5.
- **Readability at phone size:** see the device clips. This is the owner's judgement (open question 1), not a measured result.

## 7. Agent-decided defaults (for `spec.md`, owner may veto)

| Default | Reason |
|---|---|
| The studies use stand-in parts (boxes on the spike atlas) for workpieces, buckets, streams and pallets; production models them in the D2 builders | Hours, not days: the question is whether purposeful sequences read at phone size, not what the final parts look like. |
| The six owner states map onto the existing `MachineVisualState` values (section 2.3); "Upgrading" is an event | FR-027: one state source, one precedence; no new simulation state for presentation. |
| Cycle lengths: Press 2.8 s, Miner 4.0 s, Smelter 5.0 s, Assembler 4.8 s, Depot 6.0 s; phase offset by slot hash | Inside the #903 pace window; each family keeps a distinct rhythm (FR-020). |
| Press stroke 1.1 × the spike's 0.36 m; Miner plunge 1.25 × 0.28 m; robot swings 65–75° | Meets the amplitude floor of section 4 at the default zoom. |
| State change: 0.45 s ease to the pose; no "finish the cycle" | FR-031: no production the simulation did not perform. |
| Reduced = production cycles at 0.6× speed only; Off = still frame; the existing setting maps "On" to Off | Keeps SC-010 and T660 unchanged; no new player setting (A07). |
| Events: upgrade 0.35 s (coalesce 0.25 s), stage 0.9 s, prestige 1.4 s with a 0.07 s stagger per location, construction 1.4 s, unlock 0.8 s | Inside the FR-031a limits; regular upgrades stay unobtrusive, and larger events feel larger. |
| The data definition is JSON with a validator in the gameplay-content style, not ScriptableObjects | The brief asks for agent-editable structured content; JSON diffs and validates in CI like the gameplay content. |
| The study's emissive control is a `MaterialPropertyBlock`; production uses material variants (section 3.5) | Study speed; the SRP Batcher cost is measured, then decided in T672. |
| The depot crane does not move in the study (it is merged into the rack mesh); the intake shows the depot operation | Re-exporting the spike meshes would need the Blender route and the gpu lease for hours; production exports the crane as movers (section 3.4). |

## 8. Study shortcuts that must not be promoted

- The scripted scenarios that stand in for the simulation (`D2AnimStudyDriver.Scenario`).
- Stand-in box props, and the procedural puff sprite.
- Captions drawn with `OnGUI`: they allocate, and they are for clips only.
- Body emissive through `MaterialPropertyBlock` (section 3.5).
- The spike material and atlas (Art Bible version pending, as in the spike README).
- Squash-and-grow by scaling a variant node. Production uses authored build-up parts, or the same scale on a pivot at the plinth.

## 9. Open questions for the owner

See the page (`mockups/d2/animation/index.html`). The answers are recorded verbatim in `reviews/owner-checkpoints.md` by the session that owns it.
