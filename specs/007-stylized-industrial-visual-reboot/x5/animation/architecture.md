# F007-X5 A01-A08: production animation architecture

Status: design proposal for the X5 plan, 2026-12-18. Nothing here is implemented or approved. Author lens: Software Architect with Animation lens, read-only on code.
Binding input: `x5/brief-x5-integrated-production-experience.md` section 9 (A01-A08), 5, 8, 12, 13-14, 3. Companion files: `storyboards.html` (owner, German), `traceability-a.md`.

Paths: `slice/` = `w/slice` (branch x4-art, DevTools spikes), `t700/` = `w/t700` (production presentation on the T700 branch). `file:line` cites are against those worktrees on 2026-12-18.

## 0. Summary of decisions

1. **One production animation system** under `Assets/IdleFactory/Unity/Presentation/Animation/` in the existing `IdleFactory.Unity` assembly (it is the only Unity runtime assembly; `t700/Assets/IdleFactory/Unity/IdleFactory.Unity.asmdef:1-17`). It replaces `MeshMotion` + `MeshMachineView.Advance` (the fixed Look C carriage/spinner beat) and does not run beside them.
2. **Definition format: JSON + validator** (`machine-animation.json`, schema v2), not ScriptableObject. Reasons in section 3.1.
3. **Geometry owns "what moves and how far", the definition owns "when".** Each mover's pivot, axis, rest and max value come from a sidecar rig manifest written by the Blender export; the JSON only names roles and gives timing weights. This removes the D2 blender-frame maths from the runtime.
4. **Mover = Empty pivot node with LOD0/LOD1 meshes as children.** One transform write per mover regardless of LOD, and the mover-on-mover hierarchy (arm segments, drill on carriage) survives export. The current X4 export does neither (section 5).
5. **State input is the existing `MachineVisualState` only** (`StateCueSet.cs:12-19`, resolved by `SlotGridModel.StateFor`, `SlotVisualModel.cs:195-218`). Cycle length is cosmetic, fixed per family, and optionally scaled by the three existing `ActivityPace` tiers; it never reads `BatchFactor`/`ProgressPpm`.
6. **Motion modes Full / Reduced / Off** from one definition. The player setting stays the existing System/On/Off; effective "reduced" maps to **Off** (still frame), and **Reduced** is the automatic tier for power saving or thermal stress (D2 recommendation, `d2-animation-proposal.md:80-82`).
7. **No `MaterialPropertyBlock`, no per-machine material instances.** Lamp level, heat ramp and era are pre-built shared material variants swapped via `sharedMaterial`. (Production today creates a per-machine instance: `MeshMachineView.cs:244`, `SetFloat` at `:391`.)
8. **Feedback hooks** are a fixed-capacity, allocation-free event queue written after a Core command has committed and read in the animation step. Events never block or delay the simulation and are never replayed after offline.
9. **Budget finding (needs a parent decision):** the X3.1 baseline does not meet the 0.25 ms p99 budget (dense Full p99 386-406 us) and its wall-clock p99 metric has a noise floor of about 370-385 us (Off run p99 with p50 8 us). Section 6 proposes a pass metric that is attributable, plus the levers to bring p50 near 100 us.
10. **Critical path:** definition model + validator and rig contract in parallel, then runtime + integration seam, then Miner and Smelter (X4 art exists) as the first visible slice for an owner early look. Press, Assembler, Depot need new X4 geometry first.

## 1. What exists today (evidence)

### 1.1 Spike code (DevTools, not promotable as is)

| Item | Where | Verdict |
|---|---|---|
| D2 JSON definition, DTOs, validator `ANIM_*`, `AnimChannels.Weight` | `slice/.../SpikeD2/Anim/D2AnimDefinition.cs:14-186` (DTOs), `:143-179` (Weight), `:189-414` (validator) | Maths and validator pattern are good; promote after rewrite. |
| Mover ids are hard-coded to four names | `D2AnimDefinition.cs:136` (`Carriage`, `Spinner`, `Swing0`, `Swing1`) | Cannot express X4 movers (`Wheel`, `DrillHead`, `Door`, `Crucible`, `Bellows`, `x4_blender.py:640-655,694-741`). Replace by manifest roles. |
| Axis maths in Blender frame at runtime | `D2AnimPart.cs:25-42`, `D2AnimDefinition.cs:181-182` (`FromBlender`) | The X4 FBX uses other axis settings (`x4_blender.py:1486-1489`). Resolve once at import, not per frame. |
| X3.1 animator: compile once, one key lookup per channel, Full/Reduced/Off, events, shared-material lamp bank, 0 B slice update | `slice/.../SpikeX3/X3SliceAnimator.cs:8-18` (intent), `:159-196` (Compile), `:699-737` (Step), `:739-754` (cycle), `:824-855` (channel writes), `:857-920` (material swaps) | The right architecture; the implementation is class-per-channel, string-compares, `GetComponent` in `Body()` (`:914`). Rewrite with the same behaviour. |
| Off costs nothing per frame (dirty slots only) | `X3SliceAnimator.cs:703-716` | Keep as an invariant. |
| Event tiers with coalescing and "stage replaces upgrade" | `X3SliceAnimator.cs:481-518`, `:554-641` | Keep semantics; scale-squash on the variant node (`:643-654`) is a study shortcut (D2 `:208`). |
| Scripted state map to D2 ids | `slice/.../SpikeX3/X3SliceRules.cs:94-104` | Replace by compile-time mapping from `MachineVisualState`. |
| X4 movers: Spin/Swing/Pump only, sine/cos, art-study level | `slice/.../SpikeX4/X4SliceDriver.cs:29-47,220-241` | Stays DevTools. |

### 1.2 Production presentation (T700 branch)

| Item | Where |
|---|---|
| State vocabulary: `Running, Waiting, MissingInput, StorageFull, Paused, Inactive` | `t700/.../Unity/Presentation/StateCueSet.cs:12-19` |
| Single precedence: inactive, missing input, storage full, waiting, paused, running | `.../World/SlotVisualModel.cs:189-218` |
| Core read model: `MachinePhase {Running, Paused, Waiting}`, `MachineBlocker {None, Inactive, MissingInput, StorageFull}` | `t700/.../Core/Run/Application/MachineStateView.cs:4-25` |
| One shared clock: integer ms, unscaled, paused while suspended, `ReducedMotion` flag, `Drive` calls `SlotGridView.AdvanceFrames` | `.../Presentation/PresentationAnimationClock.cs:7-10,36,48-57,77-84` |
| The seam: `AdvanceFrames` advances every slot, then `meshWorld.Step` | `.../World/SlotGridView.cs:271-290` |
| Current Look C mesh motion: fixed profile beats, nodes `Carriage/Spinner/RailStart/...`, frame 0 when reduced or not running | `.../Look/MeshMachines.cs:7-14,44-60,138-215`; `.../World/MeshMachineView.cs:21-29,353-380` |
| Per-machine material instance and `SetFloat` emissive | `MeshMachineView.cs:244,383-396` |
| Lamp feed (four-light pool) from lamp level | `.../World/MeshMachineWorld.cs:148-185` |
| Pace tiers from cycle time (bounded, existing) | `.../World/MachinePresentationModel.cs:8-16,147-150,200-222` |
| Completion pops: real `CompletionsDelta`, capped at 3, zero after baseline reset/offline | `MachinePresentationModel.cs:158-161`; `.../World/EffectPool.cs:355-376` |
| Effect coalescing window 250 ms per (kind, location) | `EffectPool.cs:77,305-330`; seam `.../World/MachineEffects.cs:4-25` |
| Reduced-motion preference `FollowSystem/On/Off` and resolver | `t700/.../Unity/Persistence/DisplayPreferencesStore.cs:10-60` |
| Rule: only ScriptableObject types on an exemption list may live next to gameplay content | `t700/.../Tests/EditMode/JsonContentAuthorityTests.cs:56-66,82-84` |

### 1.3 X4 art pipeline today

- Assets: `ASSETS` has only `miner` (movers `Wheel`, `DrillHead`), `smelter` (`Door`, `Crucible`, `Bellows`) and `plinth` (`x4_blender.py:1308-1312`). Press, Assembler, Depot do not exist in X4.
- Export joins each mover's meshes into one object per mover, sets its origin to the mover empty, **un-parents everything** (`:1436-1463`), builds `_LOD1` copies by decimation (`:1464-1476`), and exports FBX with `object_types={"MESH"}` and `use_custom_props=False` (`:1486-1489`). There is no motion manifest (only `tris.json`, `:1498-1501`), no axis, no rest/max value, no Empty in the FBX.
- One material per asset (`:1440`); emission is baked to a map only if non-black (`:1427-1429`).

## 2. Component design

### 2.1 Placement

```
Assets/IdleFactory/Unity/Presentation/Animation/
  Model/      pure C#, no UnityEngine: AnimationDefinition (DTOs), AnimationValidator, ChannelMath (Weight, ease),
              StateClipTable, MotionMode, PaceTable, FeedbackTier/limits.  Guard: an Edit Mode test scans these files
              for "using UnityEngine".
  Runtime/    MachineAnimationSystem (one update loop), RigBinding (compiled channel arrays), MachineMaterialBank,
              FeedbackQueue, MotionModeResolver, IProductionFeedback.
Assets/IdleFactory/Editor/Animation/     RigImporter (prefab from FBX + manifest), bank builder, fidelity probe
Assets/IdleFactory/Content/Presentation/machine-animation.json
Assets/IdleFactory/Content/Presentation/rigs/<family>.rig.json        (written by the Blender export)
Assets/IdleFactory/Content/Schemas/machine-animation-v2.schema.json, machine-rig-v1.schema.json
```

Same assembly (`IdleFactory.Unity`), namespace `IdleFactory.Unity.Presentation.Animation`; a later carve-out into an engine-free assembly is possible because of the `Model/` split. The Editor tooling lives in the existing editor assembly. MonoBehaviours only host data; the system is a plain C# object driven by the existing clock (`PresentationAnimationClock.Drive`, `:77-84`).

### 2.2 Reuse versus DevTools

| Reuse (rewritten, same behaviour) | Stays DevTools / evidence tooling | Never promoted |
|---|---|---|
| `ChannelMath.Weight` + eases (`D2AnimDefinition.cs:143-179`); phase-offset hash (`:185`); validator style and `ANIM_*` codes with `ContentDiagnostic` (`Unity/Content/ContentDiagnostic.cs`); emissive step bank (`X3SliceAnimator.cs:22,198`); Off-is-free rule; event tiers and coalescing semantics; `PresentationAnimationClock` (existing production) | `D2AnimStudyDriver` scenarios, `X3SliceRig`/`X3SliceGame` scripted states, `X4SliceDriver` movers, capture/probe drivers (`X3SliceDriver` sampling) | Stand-in box props, `OnGUI` captions, MPB emissive, scale-squash of a variant node, procedural puff sprites (D2 section 8, `:201-208`) |

The new production system must be the only place that poses machine parts; the Look C `MeshMotion` path is deleted in the integration package, and its manifest-equality tests (`MeshMachines.cs:139-140`) are replaced by rig-manifest tests.

### 2.3 Data flow per frame

```
Core session  --(MachineStateView, existing)-->  MachinePresentationModel  --> SlotGridModel.StateFor --> MachineVisualState per slot
PresentationAnimationClock.Drive(ms) -> SlotGridView.AdvanceFrames -> MachineAnimationSystem.Step(ms, mode)
     for each active slot: state -> clip (compiled table) -> cycle phase u -> channel weights -> transform writes (movers)
                                  + material step swaps (body lamp, hot prop) + prop visibility
     FeedbackQueue.Drain -> event overlays (pulse, rebuild, construct, prestige wave, research sweep)
```

The system reads state, writes transforms and `sharedMaterial`/`enabled`; it never writes simulation state and never calls Core.

## 3. Animation definition

### 3.1 JSON, not ScriptableObject: reasons

| Criterion | JSON + validator | ScriptableObject |
|---|---|---|
| Agent and human edit as text, review as diff | yes | YAML asset diffs are noisy, and scene/prefab/asset YAML must not be hand-edited (AGENTS.md "Unity architecture") |
| Validated in CI without Unity | yes: schema + Python check beside the Blender manifests (`scripts/test-art-pipeline.ps1` runs the art pipeline tests) | needs the editor |
| Matches the repo's content authority rule | yes, gameplay content is JSON (`JsonContentAuthorityTests.cs:56-66`) | needs an entry on the exemption list (`:82-84`) |
| Fail closed with `ContentDiagnostic` | same style as `GameplayContentValidator` | custom |
| Inspector editing | no | yes |

Counter-precedent: B1 chose ScriptableObjects for look tuning (wiki `f007-batch-1-indicators-and-buildout.md`, T612). That was tuning scalars, not timelines with cross-references that need validation. ScriptableObjects remain right for the **material bank** (an asset list; add its type to the exemption list).

### 3.2 Document model (v2)

```jsonc
{
  "schemaVersion": 2,
  "limits":  { "minBaseCycleSeconds": 2.5, "maxBaseCycleSeconds": 6.0, "minEffectiveCycleSeconds": 2.0,
               "maxFlashHz": 3, "upgradeMaxSeconds": 0.5, "stageMaxSeconds": 1.2, "constructMaxSeconds": 1.8,
               "researchMaxSeconds": 1.2, "prestigeMaxSecondsPerLocation": 2.0, "stateBlendSeconds": 0.45 },
  "motionModes": [ { "id":"full", "cycleSpeed":1.0, "machine":true, "glowPulse":true, "environment":true, "effects":true, "stateBlend":true },
                   { "id":"reduced", "cycleSpeed":0.6, "machine":true, "glowPulse":false, "environment":false, "effects":false, "stateBlend":true },
                   { "id":"off", "machine":false, "glowPulse":false, "environment":false, "effects":false, "stateBlend":false } ],
  "paceScale": { "slow":0.85, "normal":1.0, "fast":1.2 },         // ActivityPace tiers only, never raw rate
  "states": [ { "id":"running", "visualState":"Running", "cycle":"run",  "pose":null,    "lamp":1.0 },
              { "id":"waiting", "visualState":"Waiting", "cycle":"hold", "pose":"done",  "lamp":0.75 },
              { "id":"missingInput", "visualState":"MissingInput", "cycle":"hold", "pose":"empty",  "lamp":0.55 },
              { "id":"storageFull",  "visualState":"StorageFull",  "cycle":"hold", "pose":"output", "lamp":0.55 },
              { "id":"paused", "visualState":"Paused",   "cycle":"hold", "pose":"rest", "lamp":0.35 },
              { "id":"inactive","visualState":"Inactive","cycle":"hold", "pose":"rest", "lamp":0.0 } ],
  "families": [ {
      "id":"press", "cycleSeconds":3.0, "startPhase":0.0,
      "phases": [ {"id":"feed",  "from":0.00,"to":0.22}, {"id":"press","from":0.22,"to":0.45}, {"id":"form","from":0.45,"to":0.62},
                  {"id":"lift",  "from":0.62,"to":0.82}, {"id":"eject","from":0.82,"to":1.00} ],
      "poses":  [ {"id":"work","at":0.50}, {"id":"rest","at":0.0}, {"id":"empty","at":0.0}, {"id":"done","at":0.62}, {"id":"output","at":0.95} ],
      "stillFrame": "work",                                                  // what Running shows in Off
      "tracks": [
        { "role":"Ram",     "channel":"translate", "amplitude":1.0, "ease":"smooth",
          "keys":[0,0, 0.18,0, 0.22,-0.08, 0.40,1.0, 0.50,1.0, 0.62,0.0] },   // anticipation (-0.08) and dwell (0.40-0.50)
        { "role":"Blank",   "channel":"visible",   "keys":[0,0, 0.02,1, 0.45,0] },
        { "role":"Part",    "channel":"visible",   "keys":[0,0, 0.45,1, 0.98,1, 1.0,0] },
        { "role":"Part",    "channel":"heat",      "ramp":"ember-steel", "keys":[0,0, 0.45,1.0, 0.95,0.15] },
        { "role":"Ejector", "channel":"translate", "keys":[0,0, 0.82,0, 0.92,1.0, 1.0,0] },
        { "role":"Part",    "channel":"pop",       "scalePeak":1.12, "at":0.46, "duration":0.08 },
        { "role":"body",    "channel":"lamp",      "keys":[0,0.8, 0.45,1.0, 0.6,0.8, 1.0,0.8] } ],
      "stages": [ { "stage":2, "extraTracks":[ ... ] } ],            // optional per stage/era masks (section 3.4)
      "eras":   [ { "era":3, "cycleScale":0.9, "replace":[ {"role":"Ram","with":"RamHydraulic"} ] } ] } ],
  "environment": [ ... ],                                           // class environment, Full only
  "events": [ { "id":"upgrade","seconds":0.35,"scalePeak":1.04,"coalesceSeconds":0.25 }, { "id":"stage",... }, { "id":"prestige","staggerSeconds":0.07,... },
              { "id":"construct",... }, { "id":"unlock",... }, { "id":"research","seconds":1.0,"scope":"world" } ]
}
```

Rules that make it human- and agent-editable:

- **Tracks address roles, not transforms.** `role` is a closed vocabulary per family (section 5.3). The channel must match the role's manifest `motion.type` (`translate` on a translate mover), checked by `ANIM_ROLE_CHANNEL`. The numbers are weights in 0..1 between the manifest's `rest` and `max`; anticipation and overshoot are weights slightly outside 0..1, limited to [-0.15, 1.15] (`ANIM_OVERSHOOT`).
- **`amplitude`** multiplies the manifest travel (0.5..1.2) for tuning without re-export.
- **Channels:** `translate`, `rotate`, `scale` (axis from manifest), `visible`, `heat` (prop material step ramp), `lamp` (body emissive multiplier), `pop` (one-shot scale accent at a cycle position). These are the traceability additions `pop`, `stillFrame`, `material.ramp` (`mockups/x/traceability.md` row A06). The `feedback` block (sound, haptic ids) stays deferred until the owner approves sound and haptics (same row).
- **Eases:** `linear`, `smooth`, `in`, `out`, `step` (D2, `D2AnimDefinition.cs:138-140`) plus `back` (overshoot) and `hold`.
- **Phases** must cover 0..1 without gaps; **poses** are cycle positions and every state's pose must exist (`ANIM_POSE_MISSING`, `D2AnimDefinition.cs:334-340`).
- **States** must equal `Enum.GetNames(typeof(MachineVisualState))` (`ANIM_STATE_SOURCE`): a seventh state added to the enum fails the validator test until the definition covers it. Only `Running` may have `cycle: run` (`ANIM_STATE_RUN`, `D2AnimDefinition.cs:254-257`). There is no priority field; precedence stays in `StateFor`.
- **Flash safety:** emissive peaks per second <= `maxFlashHz` (existing check, `D2AnimDefinition.cs:408-411`).

### 3.3 State to clip mapping and precedence

Table (extends D2 section 2.3, `d2-animation-proposal.md:51-65`, with production state names):

| Presented state | Clip | Pose | Lamps | Cue (existing indicator) |
|---|---|---|---|---|
| Running | production cycle | n/a | working level, pulses per cycle | none |
| Paused | hold | `rest` (tools parked, no workpiece) | dim | paused glyph |
| Waiting | hold | `done` (finished piece held in the machine) | on | waiting glyph |
| MissingInput | hold | `empty` (feed empty, tool parked) | on | missing-input glyph |
| StorageFull | hold | `output` (finished piece at the output tray, not taken) | on | storage-full glyph |
| Inactive | hold | `rest` | off | inactive glyph |

Precedence of overlays, highest first (a lower item never starts while a higher one runs; this is the X3.1 rule, `X3SliceAnimator.cs:484-488`): construct/unlock, stage rebuild/prestige wave, upgrade pulse, state clip. A state change eases the channels to the new pose in 0.45 s (Full and Reduced) or switches at once (Off). A stopped machine never completes its cycle on screen (no production the simulation did not perform; D2 `:65`).

Blend risk and answer: blending each channel's weight linearly from "where it was" to the pose weight can briefly interpenetrate (ram through workpiece). Mitigations in the definition: per-family `settleOrder` (movers listed in the order they must move; the blend staggers them by up to 0.15 s) and a visual clip review gate; the blend is short.

### 3.4 Stages, eras and variants

- Build stages (S0-S3 plus crown) and eras are separate prefab variants (`X3Stage.VariantIndex`, D2 variant model). **Compatibility rule:** every variant of a family exposes the same *role set that its tracks use*, with its own pivots and travel. A track can carry `stages`/`eras` masks; the validator proves `role in manifest(variant)` for every variant where the track is active (`ANIM_ROLE_MISSING`).
- Era differences are real mechanics, not tints: an era may add or replace roles (hand crank wheel versus servo arm) through `eras[].replace` and `extraTracks`. Pre-compile one channel array per (family, variant) at load, as X3.1 does (`X3SliceAnimator.cs:126-135`); switching a variant swaps the compiled set and toggles pre-built children with `SetActive`.
- Prestige era beyond the last visual era clamps to the last look (existing X3 rule, `X3SliceRules.cs:11-24`).

### 3.5 Speed decoupled from economic rate

- Inputs to the cycle clock: base `cycleSeconds` (2.5-6 s per family), `paceScale` of the **existing** `ActivityPace` tier (`MachinePresentationModel.cs:200-222`, three tiers) and the mode's `cycleSpeed`. `BatchFactor`, `ProgressPpm` and any speed multiplier are never read.
- Effective cycle = `cycleSeconds / (paceScale * cycleSpeed)`, validated >= `minEffectiveCycleSeconds` (2.0 s) for Full; Reduced is slower by construction (0.6).
- Hard bound: a presentation cycle can never exceed 1.2x the base rate however large the production rate. Whether to use `paceScale` at all, or leave all three at 1.0, is an owner taste question (Q2 in `storyboards.html`); default 1.0 for all three until answered.
- Cycle phase accumulates only in the Running state: `u += dt * cycleSpeed * paceScale / cycleSeconds`, `dt` clamped to 0.1 s, so a stall or resume never replays cycles. The slot phase offset (hash of slot id, `D2AnimDefinition.cs:185`) keeps same-type machines out of step.

### 3.6 Motion modes (never hide information)

| | Full | Reduced | Off |
|---|---|---|---|
| Production cycle | 1.0x | 0.6x | none: `stillFrame` pose |
| State pose blend | 0.45 s | 0.45 s | instant |
| Lamp pulse / glow | yes | held at pose level | static level |
| Environment motion | yes | no | no |
| Event feedback | all tiers | none (new look at once) | none (new look at once) |
| Per-frame cost | normal | normal | 0 (pose written once when state/stage/era changes) |

Resolution: `MotionModeResolver(effectiveReducedMotion, powerSignal)`: effective reduced motion (existing resolver, `DisplayPreferencesStore.cs:41-60`, cached by the bootstrap per wiki `unity-presentation-boundary.md`) gives **Off**; otherwise battery saver or thermal status >= 2 gives **Reduced**; otherwise **Full**. This keeps the existing preference, the existing clock flag (`PresentationAnimationClock.cs:36`) and the SC-010 still-frame tests unchanged. A power/thermal signal needs a small `IPowerSignal` beside `IReducedMotionSignal`; without it Reduced is simply unused in v1 (WP-A7, optional).

**Information invariant I-1** (tested): in Off, for every family the six state frames are pairwise distinct in (pose vector, lamp step, cue key), so no gameplay-relevant information exists only in motion. The indicator glyph (`MachineIndicatorView`, wiki `f007-batch-1-indicators-and-buildout.md`) remains the redundant carrier.

### 3.7 Feedback event tiers and hooks

`IProductionFeedback` (presentation-only, called after a Core command succeeded and the view refreshed):

| Hook | Source | Tier (limit) | Coalescing / rule |
|---|---|---|---|
| `Upgrade(loc, levels)` | machine upgrade, bulk buy | pulse, <= 0.5 s | one pulse per location per 250 ms window (reuse `EffectPool.CoalesceMilliseconds`, `EffectPool.cs:77,324-328`); `levels` only scales a counter, never the animation count |
| `StageChanged(loc, from, to)` | build-out threshold crossed (10/25/50) | rebuild, <= 1.2 s | replaces pending pulses of that location in the same bulk purchase |
| `Built(loc)` / `Unlocked(bay)` | construction, expansion | <= 1.8 s | hides the machine, rises it, no input lock |
| `ResearchCompleted(id)` | research | world sweep, <= 1.2 s | at most one running; later ones queue max depth 1 |
| `PrestigeCommitted(eraFrom, eraTo)` | real prestige command | staggered wave, <= 2.0 s per location, stagger 0.07 s | replaces every other overlay; Reduced/Off switch at once |
| `Completion(loc)` | existing `CompletionsDelta` (`EffectPool.cs:355-376`) | existing CompletionPop effect | stays in `EffectPool`; the animation system does not duplicate it |

Properties: (a) events are written into a fixed ring (`FeedbackQueue`, capacity 64, struct entries; a full ring coalesces by kind+location keeping the larger weight), (b) the animation step reads them; nothing waits on animation, so simulation advance and command return are unaffected (test: Core state hash identical with and without the animation system), (c) after an offline return the model baseline resets and emits no events (`EffectPool.cs:355-357` doc); the animation additionally drops events older than 1 s at drain, (d) sound and haptic sinks are future `IFeedbackSink` implementations behind the same hooks with their own accessibility switches (brief section 12); v1 ships the visual sink only.

## 4. Runtime design and performance

### 4.1 Update loop

One `MachineAnimationSystem.Step(presentationMs, mode)` called from `SlotGridView.AdvanceFrames` (`SlotGridView.cs:271-290`) beside `meshWorld.Step`. No Update/FixedUpdate on machines, no `Animator`, no `AnimationClip`.

Data layout (struct-of-arrays, allocated once at load):

- `ChannelData[]` (struct: kind, targetIndex, easeId, keyOffset, keyCount, amplitude, from, last) in one array per (family, variant), with a `RangeInt` per machine instance.
- `float[] keys` pool; `Transform[] movers`; `Renderer[][] hotProp`; state ids compiled to ints (no string compare in `Step`; the spike compares `s.cycle == "run"` per frame, `X3SliceAnimator.cs:742,764`).
- Transform write: one `SetLocalPositionAndRotation` per mover that changed more than epsilon since `last` (translation 0.001 m, rotation 0.05 deg). Movers are shallow (pivot Empty directly under the machine root, or one level under another mover).
- Materials from `MachineMaterialBank`: `[asset][era][step]` body variants and `[asset][era][heat step]` prop variants, 6 steps (`X3SliceAnimator.cs:22`), built at editor time as assets (no runtime `new Material`). Size estimate: 5 assets x 4 eras x 6 steps x 2 channels = 240 small materials, shared by all machines of an asset. A swap is `renderer.sharedMaterial = bank[i]` only when the step changes.
- No `MaterialPropertyBlock` anywhere (test, section 7), no `renderer.material` (creates an instance).

### 4.2 Cost model

```
T_step = N_act * (c_slot + sum_channels(c_key + w * c_write)) + N_swap * c_swap + N_evt * c_evt + c_env
```

Calibration from the X3.1 device runs (`slice/.../x3-1/unity/device/perf-summary.tsv`, Pixel 11 Pro, 60 s, `X3SliceDriver.cs:376-378` times only `animator.Step`):

| Run | eval p50 | eval p99 |
|---|---|---|
| dense Full (x2) | 196.8 / 194.5 us | 386.5 / 406.2 us |
| dense Off (x2) | 7.9 / 9.5 us | 371.2 / 385.4 us |
| dense Reduced | 178.8 us | 448.8 us |
| small Full | 93.0 us | 221.2 us |

Reading: p50 scales with active channels (about 1.6 us per channel if the dense preset is about 12 machines with about 10 channels; the preset size is not in the logged line, verify). **The Off p99 equals the Full p99 although Off does almost no work (p50 8 us): the wall-clock p99 of a 0.1 ms section contains about 0.37 ms of scheduler/frequency noise in 1 % of frames.** So "p99 <= 0.25 ms" measured as a wall-clock Stopwatch is not attributable to animation, and the baseline already exceeds it.

Naive port estimate for X4 (K = 12 channels per machine because X4 machines have more movers and props): 12 x 12 x 1.6 = about 230 us p50. Levers, each with an estimated effect (to be measured, not assumed):

| Lever | Estimated saving | Cost / risk |
|---|---|---|
| L1 evaluate on change: skip channels in dwell segments and in hold poses; Off is already free | 10-20 % | none |
| L2 channel `detail` tier: secondary channels (smoke, spark, minor props) skipped at overview zoom | 0 % at default zoom, 30-40 % at overview | needs zoom input from the camera model |
| L3 cull: machines outside the camera rectangle or fully hidden do not evaluate | proportional to hidden share; large in scrolling factories | pose on re-entry (cycle phase is cheap to recompute) |
| L4 time slicing: non-selected machines evaluated on alternating frames (30 Hz); selected machine and fast accents at 60 Hz | about 40 % of p50 and, more importantly, halves the per-frame peak | slow industrial motion tolerates 30 Hz; the 0.15 s stroke accent keeps 60 Hz via `accent` channels |
| L5 one combined transform call, epsilon-skipped writes | 15-25 % of write cost | none |
| L6 Burst/Jobs `TransformAccessArray` | uncertain for about 150 transforms | contingency only; not in v1 |

Prediction: L1 + L4 + L5 bring dense p50 to about 90-120 us and per-frame peak to about 60 us, at K = 12, N = 12. Unproven; WP-A8 decides.

**Budget gate proposal (parent decision needed):** (1) `Full p99 - Off p99 <= 0.10 ms` and `Full p50 <= 0.12 ms`, (2) absolute `Full p99 <= 0.25 ms` is reported but only binding if `Off p99 <= 0.05 ms` on the same run (i.e. the noise floor is controlled), (3) deterministic proxies asserted in tests: channels evaluated per frame <= 144, transform writes per frame <= the same, 0 B allocated in `Step` (`GC.GetAllocatedBytesForCurrentThread` delta), SetPass delta Full vs Off <= 1. The brief's number (0.25 ms p99) stays the target.

### 4.3 Allocation and batching rules

- `Step` allocation-free: no LINQ, no closures, no string concatenation, no `foreach` over `List<T>` of reference types, no `GetComponent` (the spike's `Body()` calls it at `X3SliceAnimator.cs:914`).
- Renderer budget per machine: Body + at most 5 mover meshes + at most 3 props; hidden props are `enabled = false` (no draw). Each asset has one atlas and one shader, so the SRP Batcher keeps SetPass flat; draw calls still scale with parts (about 8 x 12 = 96 plus LOD handling), which the performance addendum's isolation matrix must include.
- Flat stage swaps via `SetActive` of pre-built variant children; no instantiate or destroy in the frame loop.

## 5. Mover export contract (Blender to Unity)

### 5.1 Rules

| # | Rule |
|---|---|
| R1 | Every moving part is an **Empty pivot** named `MV_<Role>`; it is the single transform the runtime writes. Its origin is the physical joint (hinge, axis centre, piston base). |
| R2 | Meshes of the part are children of the pivot with identity local transform: `<asset>_<Role>` (LOD0) and `<asset>_<Role>_LOD1`. LOD0 and LOD1 share the pivot, so LOD consistency is structural and a LOD switch never pops a mover. |
| R3 | Static geometry is `<asset>_Body` (+ `_LOD1`) under the asset root. |
| R4 | Props (workpieces, ore chunk, ingot, crate, formed part) are `PR_<Role>` pivots with their own meshes. A prop that rides a mover is a child of that mover's pivot. Props not riding anything sit under a socket `SK_<Role>`. |
| R5 | A mover that rides another mover (drill head on carriage, forearm on arm) is a child of that pivot. The exporter must keep this hierarchy; the current exporter un-parents (`x4_blender.py:1446-1449`). |
| R6 | Rest pose = modelled pose = Unity prefab rest pose (all movers at weight 0). The "stopped" look is a pose of the same mesh, not a second mesh. |
| R7 | The exporter writes `<asset>.rig.json` (schema `machine-rig-v1`): per node `name`, `role`, `kind` (`body|mover|prop|socket|lamp`), `parent`, `motion {type: translate|rotate|scale|none, axis (unit vector in Unity node-local space), rest, max, unit, pivot}`, `visibleAtRest`, `materialChannel` (`body|heat|none`), and `lod: [LOD0 name, LOD1 name]`. Axes are converted once, in Python, with the same settings as the FBX export (`axis_forward=-Z, axis_up=Y`, `x4_blender.py:1486-1489`); the runtime never converts frames. |
| R8 | The manifest sha and the animation-definition sha are recorded in the family's provenance (T670 pipeline rule, `d2-animation-proposal.md:119-125`). |
| R9 | Role names come from a closed vocabulary (section 5.3, file `rig-vocabulary.json`); an unknown role is an export error. |
| R10 | The FBX export includes `EMPTY` (`object_types={"MESH","EMPTY"}`) and keeps `bake_anim=False`. Custom props stay off; the sidecar is the carrier. |

### 5.2 Verification chain (three independent checks)

1. Python art pipeline test (offline, no Unity): manifest valid against schema; roles in vocabulary; LOD0/LOD1 have the same pivot; every `role` used by `machine-animation.json` for the family exists in the manifest of every variant where the track is active; channel type matches `motion.type`.
2. Edit Mode `RigFidelityTests`: import the prefab, set each mover to weight 1, assert the world-space displacement or angle equals the manifest value and the mesh bounds centre moved in the expected direction (catches axis flips from FBX conversion).
3. Play Mode state-follow tests (section 7).

### 5.3 Proposed roles per family (proposal for Art/Blender; names stay free until the asset brief is approved)

| Family | Movers (type, axis idea) | Props / material change | Notes |
|---|---|---|---|
| Miner | `Wheel` (rotate), `Carriage` (translate along mast), `DrillHead` (rotate, child of Carriage), `Arm` + `Piston` (hydraulic, translate), `Bucket` (translate + rotate to tip) | `Ore` (rides Bucket, visible), `Cuttings` (small prop at the bit) | X4 has `Wheel`, `DrillHead` today (`x4_blender.py:640-655`); the brief asks for a heavier structure and hydraulics |
| Smelter | `Door` (rotate hinge), `Crucible` (rotate tilt), `Bellows` (scale), `Charger` (translate feed slide), `Flap` (rotate vent) | `Charge` (ore chunk), `Stream` (visible + heat), `Ingot` (heat ramp ember to steel, visible), glow window as body `lamp` | X4 has `Door`, `Crucible`, `Bellows` today (`:694-741`) |
| Press | `Ram` (translate), `Rod` (translate, hydraulic, child of crossbeam), `Feeder` (translate), `Ejector` (translate) | `Blank` (flat), `Part` (formed, heat ramp) | not in X4 yet |
| Assembler | `Swing0`, `Swing1` (rotate chain), `Gripper` (rotate/scale fingers, child of Swing1), `Table` (rotate), `Torch` (translate + `lamp` flicker) | `PartA`, `PartB`, `Product` | not in X4 yet |
| Depot | `Stacker` (translate X), `Lift` (translate Z, child of Stacker), `Fork` (translate Y, child of Lift), `Hatch` (rotate) | `Crate` (rides Fork), `Stock01..Stock08` (rack crates, visible by fill level) | not in X4 yet; depot is a static profile today (`MeshMachines.cs:7-14`) |

Depot states: only Running (cycle runs while the factory delivers), Paused, StorageFull and Inactive are meaningful for a depot; `MissingInput` and `Waiting` should be unreachable there (confirm against `DepotLinkModel`, `World/DepotLinkModel.cs:340`, in A2) and the storyboards show only the three reachable stopped states. Depot fill level needs one more presentation input (inventory fill, quantised to 8 steps). Whether Core already exposes a storage fill read value must be checked in WP-A2; if not, a read-only additive value is needed (one-line Core read model addition, no state).

### 5.4 No logistics implied

A production cycle shows material entering and leaving **that machine only** (own hopper, own chute, own output tray). No frame shows a part travelling to another machine or along a conveyor (global inventory; D2 FR-020a, `d2-animation-proposal.md:31-38`).

## 6. Production-honesty rules

- Cycle phase is cosmetic and is not synchronised to simulation progress; it never shows completed production the simulation did not perform. Real completions already trigger the existing CompletionPop (`EffectPool.cs:355-376`).
- No catch-up: after suspend or offline the clock excludes the gap (`PresentationAnimationClock.cs:48-57`), `dt` is clamped, and the baseline reset yields no events.
- Stopped means visibly stopped: poses `rest/done/empty/output` are distinct silhouettes (storyboards).

## 7. Test strategy

| Layer | Tests (all must pass on the committed result) |
|---|---|
| Edit Mode: model | Validator: one failing fixture per `ANIM_*` code plus the shipped file passes; Off cannot move (`ANIM_OFF_MOVES`); states equal `MachineVisualState` names; phases cover 0..1; poses exist; flash <= 3 Hz; event and cycle limits; overshoot bounds; `Weight` maths golden values; determinism (same inputs give same weights); phase continuity across state changes; `dt` clamp; `ActivityPace` to `paceScale` mapping bounded; **I-1** Off signatures distinct per family; no `UnityEngine` in `Model/`. |
| Edit Mode: rigs | Manifest schema; vocabulary; roles of every track exist for every variant/era; `RigFidelityTests` (section 5.2); LOD pivots equal; part budget (<= 8 renderers per machine). |
| Edit Mode: materials | Every machine renderer material is a bank entry; no name ending `(Instance)`; no `MaterialPropertyBlock` use in `Presentation/Animation/**` (source scan) and `HasPropertyBlock()` false in the Play Mode scene. |
| Play Mode: state-follow | Synthetic `MachineStateView` rows for the six states: Running moves at least K channels within one cycle; the other five hold constant for 2 s and equal the pose; transition <= 0.45 s; Off writes 0 transforms in steady state (counter like `LastPoseWrites`, `X3SliceAnimator.cs:89`); an unlock/prestige event never changes pose of the state clip afterwards. Then the same through the real Core `RunSession` (missing input, storage full, paused, disabled) via `MachinePresentationModel`. |
| Play Mode: events | Bulk buy of 25 levels in one tick: <= 1 pulse per location; stage crossing replaces the pulse; 12 locations prestige wave finishes <= 2.0 s + 11 x 0.07 s; Core state hash identical with the system on or off; 8 h offline return enqueues no event and does not advance cycle phase. |
| Budget (Windows editor/player) | 12 machines, 600 frames: `GC.GetAllocatedBytesForCurrentThread` delta in `Step` == 0; channels evaluated and writes per frame within the proxies; regression guard `Step` p99 < 0.10 ms on the desktop (device numbers are the real gate). |
| Device (Pixel, leases `unity,emulator,gpu`) | PERF-7 protocol (`d2-animation-proposal.md:170`): Full, Off, Full, Off, Reduced; report p50, p99, p99.9, Full-Off differential, writes per frame, B per frame, SetPass Full vs Off, GPU ms. Repeat at 2/6/12 machines. |
| Readability (A02) | Silhouette-mask test at default zoom on the Pixel (SC-015: >= 3 of 4 machine types named from a masked 4 s clip; running versus stopped named correctly >= 90 % within 5 s). |

## 8. Work packages (dependency ordered)

| WP | Content | Size | Depends on | Leases |
|---|---|---|---|---|
| A1 | Definition model v2, schema, validator, `ChannelMath`, eases, fixtures and Edit Mode tests; shipped file with stub families | M | none | none (plain C#; dotnet-testable only if Model is carved out) |
| A2 | Rig contract: `rig-vocabulary.json`, `machine-rig-v1` schema, Python validator in `scripts/test-art-pipeline.ps1`, exporter changes (Empty pivots, hierarchy, manifest, LOD pivot rule); decision on depot fill read value | M | none | gpu (Blender runs) |
| A3 | Editor `RigImporter` (prefab from FBX + manifest), `MachineMaterialBank` builder, `RigFidelityTests` | M | A2 | unity |
| A4 | Runtime: `MachineAnimationSystem`, compiled channels, state-clip table, `MotionModeResolver`, phase accumulator, material step swaps, Off still-frame path | L | A1 | unity (Play Mode) |
| A5 | Integration: hook into `SlotGridView.AdvanceFrames`, retire `MeshMotion`/`MeshMachineView` motion and instance material, feed lamp level to `MeshMachineWorld`, migrate their tests | L | A4, A3 | unity |
| A6 | Feedback queue, tiers, coalescing, stage/construct/prestige/research overlays, hooks from the real command paths | M | A5 | unity |
| A7 | Optional `IPowerSignal` (battery saver, thermal) for the Reduced tier | S | A4 | unity |
| A8 | Budget harness and measurements (probe, Full/Off/Reduced, 2/6/12 machines), levers L1-L5 as needed | M | A5 | unity, emulator, gpu |
| A9 | Family authoring, first slice **Miner + Smelter** (X4 art exists): definitions, rest/stopped poses, props; **early look to the owner** (AGENTS.md) | M each | A2, A3, A4 | gpu for exports |
| A10 | Press, Assembler, Depot (needs new X4 geometry from the art workstream first, then the same steps) | L each | A9 | gpu |
| A11 | Evidence (A08): device clips at default zoom, silhouette-mask test, running-vs-stopped, states, events, Reduced/Off | M | A9/A10 | unity, emulator |

Critical path: A1 -> A4 -> A5 -> A9 (Miner, Smelter) -> early look. A2/A3 run in parallel with A1/A4.

## 9. Risks

| # | Risk | Mitigation |
|---|---|---|
| 1 | The 0.25 ms p99 budget is already exceeded by the X3.1 baseline and the wall-clock metric has a 0.37 ms noise floor | Section 4.2 gate; levers L1-L5; parent decides the metric before A8 |
| 2 | Press, Assembler, Depot geometry does not exist in X4, so five of five families cannot be animated yet | A9 starts with Miner and Smelter; the storyboards fix the readable motion intent for the art brief |
| 3 | Un-parented export and mesh-origin pivots lose mover hierarchy (assembler arm, drill on carriage) | R1/R5/R10; A2 first |
| 4 | Axis conversion errors between Blender, FBX and Unity | Manifest axes converted once in Python; `RigFidelityTests` |
| 5 | Material bank growth with eras x stages x assets; 6-step glow may band visibly | Estimated 240 materials; steps configurable; device check at 6 vs 8 steps |
| 6 | Blend between a mid-cycle pose and a hold pose can interpenetrate | `settleOrder`, short blend, clip review |
| 7 | Production code today assumes the Look C node names and a sprite-era `frame 0` rule for non-running states (`StateCueSet` row semantics) | Replacing rule needs a spec amendment of FR-027/030 (stopped machines show a state pose, not frame 0); parent updates the spec |
| 8 | Draw-call growth from separate mover meshes (about 8 renderers per machine) | Part budget; props disabled when hidden; included in the performance isolation matrix |
| 9 | Time slicing at 30 Hz can look choppy on fast accents | Accent channels keep 60 Hz; owner review at the early look |
| 10 | Depot "meaningful inventory state" may need a new read value | Check in A2; additive read-only |
| 11 | Spec drift: D2 used `idle/blocked` names, production uses `Paused/Waiting` | Definition uses the production enum names; validator ties them |
| 12 | Rate coupling (`paceScale`) is a taste decision | Default 1.0, owner question Q2 |
