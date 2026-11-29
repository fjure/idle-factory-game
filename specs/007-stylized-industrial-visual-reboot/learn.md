# What I Learned: Stylized Industrial 2.5D Visual Reboot (F007)

**Feature**: Replace the pixel-art presentation with a stylized industrial 2.5D look; no gameplay, economy, content or save changes
**Generated**: 2026-11-27 (batch B0), merged 2026-11-28 with batch B1, updated 2026-11-29 for batch B2
**Scope**: Batches B0, B1 and B2 (B2: T645; B0: T600, T602, T603, T638; B1: T609, T610, T611, T612, T613, T615; T601 and T604 deferred until the physical Pixel is connected)
**Implementation status**: 11/46 tasks completed (B0: T600, T602, T603, T638; B1: T609-T613, T615; B2: T645). T603 was accepted by the owner on 2026-11-27 despite QA FAIL #3.

---

## Key Decisions

### 1. Binding ledger over task prose when ordering disagrees

**What we did**: The T600 gate re-check treated the orchestration ledger as authoritative where task text and ledger conflict (for example T604 waits for T603, although the task text lists only T601 and T602).

**Why**: Task prose is edited by hand and drifts; the ledger is validated mechanically (45/45 rows, prerequisites only earlier units). Safer to serialise too much than to run a dependent capture early.

**Alternatives considered**:
| Approach | Why it wasn't chosen |
|----------|---------------------|
| Follow the task text | Carries stale `[P]` hints and would start T604 before its baseline exists |
| Fix all text drift before B0 | The 3 MEDIUM and 4 LOW findings are non-blocking; they fold into the T637 regeneration |

**When you'd choose differently**: When the ledger itself is stale (not refreshed after a task change); then refresh it first.

---

### 2. Exact-id rebaseline map for missing tests

**What we did**: `tools/test-ids/compare_test_ids.py` compares test ids (3758 scanned) and accepts a missing id only through an exact-id row marked `moved` or `removed` in `reviews/rebaseline-map.md`. Class-level `.*` rows never satisfy it.

**Why**: A wildcard row can silently excuse deleted tests, which defeats the purpose of a test-preservation gate before a visual rewrite.

**Alternatives considered**:
| Approach | Why it wasn't chosen |
|----------|---------------------|
| Class-level wildcard rows | Hide individual deletions |
| Rely on pass counts | A renamed or removed test with another added keeps the count equal |

**When you'd choose differently**: With generated or parameterised tests, where exact ids cannot be listed; the parser does not evaluate `#if` or expand TestCaseSource, so such ids need a separate check.

---

### 3. Lease coverage for new hardware and new art paths

**What we did**: The physical Pixel 11 Pro is covered by the `emulator` lease (with `-Serial` when two devices are attached); art-path triggers now include `Art/F006/` and `Art/F007/`.

**Why**: Parallel sessions corrupt device evidence, and a path trigger that misses a folder lets commits skip the art-pipeline gate (a real gap: commit 137da8e4).

**Alternatives considered**:
| Approach | Why it wasn't chosen |
|----------|---------------------|
| Separate `phone` lease | Same contention risk, more bookkeeping; adb is one server |

**When you'd choose differently**: If a second device is permanently attached and runs independently, give it its own resource name.

---

### 4. Look profile as a seam, tuning as ScriptableObjects, rules as pure functions

**What we did**: Per-look differences (pitch, cue anchors, keep-outs, shipped default) are instance data on `LookProfile` (T609-T611, #805/#806/#807). Build-out stages and finish tiers (T612, #808) are pure functions over existing state (machine level, `PrestigeCount`) with thresholds in ScriptableObject assets under `Art/F007/Settings/`. `LookProfile` and both SO types sit in the `JsonContentAuthorityTests` exemption, guarded by a reflective no-simulation-type check.

**Why**: Presentation must change without touching simulation or saves; a pure function reading one value and writing nothing cannot leak into the economy, and the guard makes that a test, not a promise. The owner chose this on 2026-11-28 as "Unity best practice".

**Alternatives considered**:
| Approach | Why it wasn't chosen |
|----------|---------------------|
| Thresholds in the content JSON | JSON is the gameplay-content authority; presentation tuning there blurs ownership |
| Hard-coded constants | Not retunable per look; the 25 vs 50 second threshold stays a one-value asset change |
| Static `LookProfile.CreateF006()` at start-up | Contract rule 4 says the shipped default is named in settings; T615 replaced it with a serialized reference that fails closed |

**When you'd choose differently**: If a presentation value must ever change gameplay (a reward, an unlock), it is no longer presentation and belongs in content JSON with Edit Mode economy tests.

---

### 5. Fail closed on layouts the art does not support yet

**What we did**: Switching to a dense pitch draws no deck or links and logs guard errors until the dense art exists (T610); a null `shippedLookProfile` raises `presentation.lookprofile.missing` (T615).

**Why**: A silent fallback shows a wrong-looking game that passes tests; a loud refusal is found immediately.

**Alternatives considered**:
| Approach | Why it wasn't chosen |
|----------|---------------------|
| Fall back to the F006 profile | Hides a missing wiring and makes captures lie |
| Draw degraded deck and links | Misleading evidence in direction comparisons |

**When you'd choose differently**: In a shipped player build you may prefer a safe fallback with telemetry; the refusal fits a pre-release prototype phase.

---

### 6. A contract route must be invocable end to end

**What we did**: T613 (#809) failed QA once because the mesh-export route and the per-family atlas existed only as library helpers. Round 2 added the `mesh-export` CLI, sidecar and `CreateFamilyAtlas`.

**Why**: Unit-tested helpers prove pieces, not that an artist can run the route the contract names.

**Alternatives considered**:
| Approach | Why it wasn't chosen |
|----------|---------------------|
| Accept helpers now, wire later | Leaves a gate looking green with no usable route; `CreateFamilyAtlas` is still not called by a build step, a known warning |

**When you'd choose differently**: For a purely internal library with a later scheduled consumer, a recorded deferral is fine; here the contract named the route.

---

### 7. Accepting a known residual risk explicitly

**What we did**: The owner accepted T603 (#800) on 2026-11-27 although the third QA verdict failed on job-order-dependent framing (about 41 px), and accepted editor Play Mode for classes larger than the display. The FAIL stays on record.

**Why**: The baseline is a reference for human-eyed direction comparison, where 41 px on one cell is cheaper to caveat than to chase.

**Alternatives considered**:
| Approach | Why it wasn't chosen |
|----------|---------------------|
| One more fix round with per-job framing reset | Cost judged higher than the risk for this use |
| Add a tolerance | Hides the cause; comparisons stay caveated instead |

**When you'd choose differently**: If a pixel-diff gate (not a human) consumes the baseline, the offset would cause false failures and the reset is mandatory.

---

### 8. Depth decides overlapping taps, by layout envelope, behind a per-profile flag (B2, T645)

**What we did**: A tap resolves marker icon first, then the front-most machine whose layout-owned body envelope (`MachineRectOf`) contains it, then the registered hit shape. The depth path runs only when `LayoutPitch.DepthSelectsOverlap` is set, so F006 stays bit-identical. A flagged pitch fails closed in `Problems` when width is below the 70 px plate or height below 35 px.

**Why**: Dense pitches make art overlap; the owner chose "front row wins" (UX-4 option b). The envelope is independent of the art, so selection is deterministic and allocation-free (closed form over at most 3 rows). The Architect also made the contract say "envelope", not "opaque pixel", because the envelope only approximates the painted silhouette.

**Alternatives considered**:
| Approach | Why it wasn't chosen |
|----------|---------------------|
| Pixel-accurate opaque hit testing | Couples input to art and needs per-sprite reads; deferred as a possible later refinement |
| Keep registered hit shapes only | Leaves the front machine untappable where a back machine's shape lies under its art |

**When you'd choose differently**: If a direction's silhouettes differ strongly from the envelope; D3 (T634) checks this per direction. Carry-overs: D1 (T619) enforce the flag on dense pitches, D2 (T617) keep markers behind a front envelope tappable.

---

## Concepts to Know

### Determinism of pixel baselines

**What it is**: A baseline capture is only useful if the same input gives the same pixels. Wall-clock state, glyph packing order and carried-over camera state each break that silently.

**Where we used it**: T603 (#800) failed QA three times (eee053f, a6eb469, 9f62c16) on exactly these: live-session HUD values, TextCore dynamic atlas packing (+-1 AA jitter, 7 px seen), and 640x360 framing panning about 41 px after another cell.

**Why it matters**: Fixes are: `OverrideRunCompositionForTests` (fixed UTC, 0 active seconds, temp root), a fixed-order font pre-warm (`ClearFontAssetData` plus `TryAddCharacters`), and per-job camera reset. Prove determinism with a shuffled job order, not repeated same-order sessions.

### Mutation-testing the metric tests

**What it is**: Deliberately breaking the code under test to see whether tests notice.

**Where we used it**: T603 metric tests; it exposed untested IoU centering and outward rect rounding, now covered.

**Why it matters**: Image metrics look right on easy inputs and fail at rounding edges.

### Host display limits for player captures

**What it is**: A Windows player window cannot exceed the 1920x1080 display, so tabL 2560x1600 and emuP 1080x2400 need editor Play Mode with `PlayModeWindow.SetCustomRenderingResolution` (`buildKind` `editor-playmode`).

**Where we used it**: T603 capture route; accepted by the owner on 2026-11-27.

**Why it matters**: Evidence from a different build kind may not be comparable with device captures.

---

### Independent review conditions as a carry-over ledger

**What it is**: Approve-with-conditions findings (architect N1-N6 and F1-F4, UI/UX and Art Director C1-C5, Art Director N1-N6, Game Systems cost corrections) are assigned to a named later task instead of blocking the merge.

**Where we used it**: tasks.md (T645 carry-over list, T617, T615 N1) and the Issue comments for #805-#811; see the B1 wiki page on gates and owner decisions.

**Why it matters**: Findings kept in comments get lost; findings attached to a task with an owner get done. A reviewer's corrected numbers (Game Systems cost table) also replace the worker's figures rather than coexisting.

### Per-API baselines instead of one number

**What it is**: The shader variant count differs by graphics API (GLES3x 356, Vulkan 352, D3D11 329, D3D12 329), so each is pinned and checked against the 490 bound.

**Where we used it**: `check-release-build.ps1` with BuildReport (T615, #811).

**Why it matters**: One cross-API number would let a regression hide inside the slack of a cheaper API.

### Environment failures that look like code failures

**What it is**: Long worktree paths broke 22 urtshader imports and produced a fatal LogError that failed unrelated tests (35 Play Mode failures in #811, a runner exit 1 in #808).

**Where we used it**: Parent verification on a moved short-path worktree reproduced the failure on the base commit and then passed 3323/3323 and 3659/3659.

**Why it matters**: Reproduce on the base commit before blaming the change. Recorded in `docs/agents/workstation-pitfalls.md`.

### Process lessons from B2

**What it is**: Three small workflow facts: the full PlayMode suite needs `-TimeoutSeconds` of at least 3000, a QA run stopped mid-run leaves `.unity-test-runner.lock` that blocks the next run, and independent reviewer conditions caught a contract sentence that over-claimed.

**Where we used it**: T645 (#843): QA was stopped once and rerun on the remediated commit b7f7f037; the worker fixed rule 7 wording and added the fail-closed preconditions.

**Why it matters**: Remove the stale lock before rerunning; give long suites an explicit timeout; let a contract claim only what the code proves.

---

## Architecture Overview

B0 adds tooling around the visual work, not product code: gates record (`reviews/gates.md`), test-id comparison (`tools/test-ids/`, optional `-CheckTestIds` in `scripts/test-unity.ps1`), lease and trigger rules, and a capture harness (T603, accepted). B1 adds the presentation seam: `LookProfile` (pitch, cue anchors, shipped default), `MachineIndicatorView`, pure build-out and finish-tier functions with SO settings, art pipeline v2 (mesh export, per-family atlas), and the capture matrix with release isolation. Prototype art comes in later batches; B2 adds overhang tap selection by depth (T645), gated per profile; no shipped look profile sets the flag yet.

## Glossary

| Term | Meaning |
|------|---------|
| Rebaseline map | `reviews/rebaseline-map.md`: candidates that excuse a missing test id |
| buildKind | Capture metadata naming the route, here `editor-playmode` |
| OD7-n | F007 owner decision numbers in plan.md |
| Plate | The small backing shape behind an indicator glyph, 26 px at the dense pitch |
| Depth decides | Owner rule UX-4 option (b): a tap on overlapping body envelopes selects the front row (T645) |
