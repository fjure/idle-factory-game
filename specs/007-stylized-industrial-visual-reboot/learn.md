# What I Learned: Stylized Industrial 2.5D Visual Reboot (F007)

**Feature**: Replace the pixel-art presentation with a stylized industrial 2.5D look; no gameplay, economy, content or save changes
**Generated**: 2026-11-27 (batch B0), merged 2026-11-28 with batch B1, updated 2026-12-11 for batches B2 to B10
**Scope**: Batches B0 to B10 (B10: T635, T636; B9: T629 to T634, T650 to T652; B8: T619, T623, T628; B7: T618, T622, T627 plus the earlier T648, T649; B6: T617, T621, T625, T626, T639, T643, T647; B5: T605, T606, T607, T608, T616, T620, T624, docs only; B4: T601, T604, T614; B3: T646; B2: T645; B0: T600, T602, T603, T638; B1: T609, T610, T611, T612, T613, T615)
**Implementation status**: 48/53 tasks checked in tasks.md after mirroring (B10: T635 merged, T636 recorded; B9 merged: T629 to T634, T650 to T652; earlier batches as listed in their sections)

---

## Key Decisions

### X5 experiment, 2026-12-19 · Separate the cost of each visual effect

Removing lamps and shadows from X4 still left the two-machine baseline over budget. Simplifying just the shader got below budget but lost the lit windows. The [first segment](x5/perf/seg1/README.md) shows why a fast image can still fail its purpose.

The [next experiment](x5/perf/r-variants.md) moves fixed surface detail into textures. A second texture stores specular intensity, gloss, emission and ambient occlusion in four channels. Clipped light patches and contact shadows can then be toggled independently. Runtime material copies keep a test from changing the next test's starting values. The trade-off is that painted relief follows a rotated surface even when the sun stays fixed.

Read the logged controls before interpreting a result. The first 50 runs all used full animation. Their stable allocation average cannot rule animation in or out. Compare the same 12-machine layout with full, reduced and stopped movement, and keep screenshot encoding outside the measurement interval.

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

### 9. Four build-out looks at the compounding speed milestones (B3, T646)

**What we did**: `MachineBuildOutStages` now has `ThresholdCount` 3 and `StageCount` 4: stages 0-3 at machine levels 10, 25 and 50. `Validate` loops over strictly ascending thresholds and `StageFor` is the sum of three `>=` comparisons, so it stays pure, total and allocation-free. The shipped asset was edited through a temporary `-executeMethod` editor script with `SerializedObject`, then the script was deleted.

**Why**: The speed milestones compound x2, x4, x12 and x60 (OD7-16, owner 2026-11-29), so level 25 and level 50 are both real power steps; showing only 25 would hide the x12 jump. Stage 3 is the fully built look and no look implies level 100 or "maxed". `FacilityFinishTiers` (prestige 1/3/6) is unchanged.

**Alternatives considered**:
| Approach | Why it wasn't chosen |
|----------|---------------------|
| Move the second threshold from 25 to 50 (withdrawn proposal) | Leaves the x4 milestone at 25 without a visible payoff |
| Store thresholds in an `int[]` now | Three fixed fields are simpler for one more stage; reviewers suggest `int[]` when a further stage arrives |

**When you'd choose differently**: Standing rule (owner 2026-11-29): a later feature that makes a further speed milestone reachable (for example level 100) adds the matching build-out stage for every machine type in that feature. That change touches `ThresholdCount`, the fields, `StageFor`, constructors, the asset, defaults and tests. Carry-overs for T617, T618 and M5: art ships stage-3 parts for every type, art lookups use `StageCount` and not a literal 3, presentation reads `StageFor` only and never derives "maxed", and stages are built as part layers on one animated base loop where M2 shows that is feasible.

---

### 10. Measure with a proxy when the device cannot, and say so (B4, T604)

**What we did**: The Pixel baseline reports frame times, GPU busy time, PSS and cold load from the device, but overdraw from a Windows/Editor proxy: a replacement-material fragment count at 1080x2410 (1.65 layers per pixel, p95 9, max 15). AGI 3.3.3 does not support the Tensor G6/PowerVR device (0/62 counters) and the driver Perfetto `gpu.counters` producer is absent. QA loop 1 failed until the measurement existed; the owner chose the proxy and a caveat for the degraded minutes 2/3/5/9 of the 10-minute run instead of a re-run.

**Why**: A missing metric is a gate failure, not a free pass, but an unobtainable counter should not block forever. The proxy is labelled as a proxy in `reviews/baseline-device.md`, so later batches compare like with like.

**Alternatives considered**:
| Approach | Why it wasn't chosen |
|----------|---------------------|
| URP Rendering Debugger overdraw view | It has no 2D overdraw mode |
| Re-run the sustained test | Owner accepted a caveat; the gaps look like screen timeout, thermal status stayed 0 |

**When you'd choose differently**: When a vendor tool supports the device, use its counters and keep the proxy only as a cross-check.

---

### 11. A probe must be able to fail (B4, T614)

**What we did**: The ASTC 6x6 sweep loaded 1448x1448 (937,024 B) and 2048x2048 (1,871,424 B) on the Pixel (max 2.72 / 2.71 s) and the emulator (5.43 / 5.37 s). The RGBA32 controls loaded too, including the 2 MiB size where F006 hung. So the 1 MiB cap stays and `AtlasPageBudgetTests` is unchanged.

**Why**: A probe that passes for the known-bad case proves nothing about the good case. Mipmaps were excluded (ASTC 1448x1448 with mips is about 1.19 MiB) and the emulator's ASTC decode path is unknown.

**Alternatives considered**:
| Approach | Why it wasn't chosen |
|----------|---------------------|
| Raise the cap on the passing sweep | The control shows the sweep cannot detect the hang |

**When you'd choose differently**: Add a positive control that hangs, or exercise the real atlas load path, before trusting a pass.

### 12. A direction comparison is only fair if the arithmetic and the rules are shared (B5, T606, T616-T624)

**What it is**: The three direction briefs are scored against each other, so each disposition (P, X, R) and each memory figure must use the same arithmetic and the same rule for all three. The independent review of the audit caught A's 4x texel cost (about 14 MiB against the 8 MB budget) being called "inside the budget" while B got the opposite verdict for the same arithmetic. It also caught a baked soft shadow coded P for B and X for C. The briefs then share one memory-table scope and format (X-2): four machines at stage 0, the depot, the environment, one stage-1 machine, finish tier 1, selection and effects, with unlevered and levered columns and every cell labelled H.

**Where we used it**: `reviews/audit-review.md` (25 findings, all fixed in 5b9508f3); `reviews/directions/A.md`, `B.md`, `C.md` (derived totals: A about 10 MiB, 6.7 levered; B 11.0 MB, 4.17 levered; C 3.90 MB, 2.84 levered). C's first QA failed on a memory table outside the shared scope.

**Why it matters**: A choice between looks that rests on mismatched figures or a weaker brief for one side is a biased choice. Review all briefs together, in one session, so parity gaps show.

### 13. Make a mood measurable before scoring against it (B5, T607, T608)

**What it is**: World Bible v0.3 turns "dusk" into checkable numbers: ground band Y 0.045 to 0.115, void floor Y at least 0.028 for 99.5 % of pixels, lamp core at least 6:1 over the ground outside the glow, sky at most Y 0.30, and warm hue only from lamps (key 42 deg, ground 206 to 230). The rubric anchors are written the same way: eight dimensions, anchors 1, 3 and 5 from observable criteria, F006 scored and not used as an anchor, only fresh sessions score, and one anchor-1 property already gives a 1.

**Where we used it**: `docs/world/world-bible-v0.3.md` (OD7-10) and `reviews/rubric-anchors.md` (OD7-11), both approved 2026-11-29 before any prototype scoring.

**Why it matters**: Taste cannot be reviewed twice the same way; luminance, hue and contrast can. Approve the yardstick before the first asset exists.

### 14. The renderer is platform state, not art (B6, T626, N1)

**What it is**: Look-profile rule 3 forbids a silent fallback between profiles, but a profile that names the Universal renderer with a missing dev pipeline asset must not draw another look either. `LookProfile.RendererProblem()` (`lookprofile.renderer.missing`) sits outside `FirstProblem`, because the profile itself is sound. The caller logs the error, the shipped 2D renderer stays, and nothing is drawn.

**Where we used it**: `DevRenderPipelineSwitch.ApplyFor`, `FirstMachineShowcaseModel.DescribeMesh`, `reviews/directions/C-first-machine.md` section 4.1.

**Why it matters**: "Fail closed" and "stay on the default" look like opposites until you separate what is content (never substituted) from what is platform (never changed by a failure).

### 15. Sorting as profile data, depth derived from the plate (B6, T625, T626)

**What it is**: C's layer order (floor 0, blob, mesh 8 x row, marker, effect, frame, indicator) is a `SortOrderTable` on the profile, and mesh depth is `z = zBase + (plateY - yFrontRow) x cot(e)` with `zBase >= maxMeshHeight x sin(e) + margin`. Meshes live in the transparent queue (route b) so sorting layers and orders decide, as for sprites. Per owner G3, multi-row pieces such as the gantry are meshes; single-row pieces stay 2D.

**Where we used it**: `MeshLookSettings` (`SortOrderTable`, `MeshDepthSettings`), `F007-C.asset`, `C1SortingTests`, `reviews/directions/C-spike.md` section 3.

**Why it matters**: Constants that cannot express an ordering a new look needs must become data with a validator; a hand-set depth would drift from the layout.

### 16. A lit floor is bounded by lamp reach, not by lamp count (B6, T626, G2)

**What it is**: The pool is capped at 4 lamps, equal to Forward's per-object limit, so the Q7 priority is decided once and no chunk can drop a lamp. Chunks a lamp reaches read the lamp loop, others use the key only, with identical pixels where the lamp adds zero. But chunks are 4-6 times the lamp footprint, and the synthetic 4 x 3 fixture reached 8 of 32 chunks (50 %) at fit-all. The workstation cannot show the fill cost (submit-bound), so G2 stays an owner device step with the lever order L1, L2, L3, L6.

**Where we used it**: `LampAllocator`, `LampPool`, `LitFloorChunkPlan`, `F007CLitFloor`, `reviews/directions/C-first-machine.md` sections 4.5, 4.6, 5.

**Why it matters**: An optimisation that works per object can lose to granularity; measure the reached share before promising a saving, and say which numbers do not transfer to the phone.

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

### Process lessons from B3

**What it is**: Unity runs leave an untracked `Assets/UI Toolkit/` folder and ProjectSettings iOS-icon noise that must be cleaned before commit. Six test ids moved with the level-50 cases and are mapped in `reviews/rebaseline-map.md`; `StageAndTierComposeOrthogonally` needed level 50 to cover all 4x4 combinations. Issue sync created only T646 (#847); Parent and Owner tasks get no issue by practice.

**Where we used it**: T646 (#847, PR #848, merge 30724031): QA PASS with Edit Mode 3326/3326 and Play Mode 3700/3700; Game Systems and Architect review APPROVE_WITH_NOTES. The pixel gate (T601, T604, T614, T605) stays closed until the owner confirms the Pixel 11 Pro is connected.

**Why it matters**: Clean generated noise before committing, map renamed tests by exact id, and treat missing issues for Parent tasks as expected.

### Process lessons from B4

**What it is**: Phone measurement facts. Sustained runs need a screen-on hold (`svc power stayon`). The WiFi adb port changes and Unity CLI kills the ADB server, so reconnect afterwards; if the IP:port entry drops, use the mDNS serial. The dev APK needs the `BuildAndroidArm64DevelopmentGles3` method for `-noProfilerAutoconnect`. Gapis auth tokens, host names and user paths in tool logs must be redacted before committing evidence.

**Where we used it**: T601 (PR #850), T604 #801 (PR #851, redaction follow-up e293d630) and T614 #810 (PR #852, 70ad1396).

**Why it matters**: Without the screen-on hold the run shows frame gaps that look like performance problems; leaked tokens in committed logs are a security finding.

### Process lessons from B5

**What it is**: A docs-only batch. The audit's facts to remember: Light2D variants are stripped from the build (`m_Strip2DUnusedVariants` 1), the camera clears to about #090C0E and not to `ui_bg`, and the F006 atlases are 7 uncompressed 512 pages (about 3.49 MiB). The APK log's "Release" is the editor binary; the player is a development build. Reviewing all three briefs in one session caught parity gaps. A fresh-session-only scoring rule keeps authors out of the rubric. The GitHub GraphQL secondary rate limit hit during closeout, while REST `gh api` still worked.

**Where we used it**: T605 (#802, PR #854), T606, T607 (#803, PR #856), T608 (#804, PR #855), T616 (#812, PR #857), T620 (#813, PR #858), T624 (#814, PR #859, QA PASS, merge pending on the rate limit).

**Why it matters**: Close out through REST when GraphQL is limited, and never let the author of a brief or asset score it.

---

### Process lessons from B6

**What it is**: Pitfalls from the first-machine batch. (1) Render queue: an opaque clay material in queue 2000 was covered by the transparent-queue floor sprites (queue order beats sorting order); the isolated render had no floor and hid it, so the clay mesh shares the toon queue. (2) A DevTools fixture left its scene active and broke 54 overlay tests, and class renames hid it; a teardown and a guard test fixed it. (3) QA must describe a PNG by what is visible: an empty clay frame was once reported as "renders". (4) A stale `Library/Bee/Android` gave a 67 MB APK; delete it before every APK build. (5) Art Director `reviewedBy` goes in its own commit with the test updated. (6) Contract rule 3 plus the content-key check keep one-machine profiles out of the real game, which is why the dev-only showcase (T647) exists.

**Where we used it**: T626 (#818, PR #870), T647 (#867, PR #869), T617 (#815, PR #864), T621 (#816, PRs #865, #868), T625 (#817, PR #862); owner checkpoints T639 and T643 in `reviews/owner-checkpoints.md`.

**Why it matters**: Every one of these passed a narrower test than the real scene. Test the thing in its real neighbours, and read the pixels. T627 starts from the entry conditions in `C-first-machine.md` section 10.

---

### Process lessons from B7

**What it is**: The remaining A, B and C machines (Smelter, Press, Assembler, Depot, Miner stage 1, finish tier 1). (1) A stopped machine must hold a still frame: `Advance(ms, reduced, running)` takes the run flag, and the read model has to supply it (T619, T620, T628). (2) The upgrade glyph centre is per-profile data (A (-8,-7), B (-8,-8), C (14,3)) with a tested overlap limit against moving parts (4 %, C Press exception 10 %). (3) The Art Director reviews found the same faults in every direction: a hot smelter that did not read amber, loops with too few distinct frames, a Depot FULL that looked like HIGH, a glyph on a moving sweep, an indicator ring under 3:1 contrast. (4) Builder constants drifted from the `.mat` (clay grey 0.5 against 0.75), and CRLF hashes broke a fresh checkout (T649). (5) Process: the `reviewedBy` record goes in its own `--review-only` commit after remediation, because driver edits change every provenance hash; the art-pipeline pytest runs first (about 4 minutes) and the full PlayMode suite needs a timeout above 900 s; Unity pixel arrays are bottom-up, so flip before a Python IoU.

**Where we used it**: T618 (#819, PR #876), T622 (#821, PR #877), T627 (#823, PR #878), T648 (`F007CClay`), T649 (`mesh_export.py`); records in `reviews/directions/` and the A, B and C `provenance.json` `knownGaps`. Wiki: `f007-batch-7-remaining-machines.md`.

**Why it matters**: Write the lessons of one direction's review into the brief of the next before building it, keep one source of truth for a constant that appears in code and in an asset, and test the stopped state as carefully as the running one. Open items go to the owner checkpoint: B F1 to F5, C F2, F4, F6 to F8, and T623's lit-floor re-measure.

---

### Process lessons from B8

**What it is**: Site environments and world wiring for A, B and C. (1) The environment is one seam: `SiteEnvironmentPlan.Build(layout, stage, tier, SiteArtSet)` plus a serialized `ownsSiteEnvironment` flag tied to a site family, checked in both directions; a site-owning profile with a null art set throws, and only the explicit A shortcuts default. That closed F2 (A and B bypass the deck tile, C sits on the lattice). (2) Fail-closed choices: an unmapped mesh logs once and draws nothing; with no `LookRendererHook`, `Apply` refuses a mesh profile, logs `lookprofile.renderer.unavailable` and hides the world views, and the Universal renderer is allowed only on prototype profiles. (3) Unity rewrites a `SpriteRenderer`'s scale when `drawMode` leaves Tiled or Sliced, so a pooled renderer must reset `localScale` after the setters; this caused the C lit-floor chunk seams (45.9 down to 1.64 of 255). (4) A seam test must compare neighbour steps in both axes (the first sky test missed a 22/255 vertical join) and needs a negative control. (5) Contrast between layers is a value-step rule with numbers (deck/ground 1.25, wall face and wall top and skyline foot 1.3), pinned by pytest. (6) Reviewers must open each capture they cite; `maqa-merge.ps1` needs the full 40-character SHA and does not release `gpu`; a review commit must not edit hashed sources.

**Where we used it**: T619 (#820, PR #880), T623 (#822, PR #881), T628 (#824, PR #882); `reviews/directions/A.md` section 9, `B.md` section 20, `C.md` section 19; `contracts/look-profile.md`. Wiki: `f007-batch-8-environments-and-world-integration.md`.

**Why it matters**: A seam that owns one decision (who draws the environment) is easier to fail closed than a pile of per-look branches, and a test is only as good as the axes and controls it checks. Carried to the owner: the run camera frames only about 41 % of the site height (sky, gantry and front kerb are cropped in play), the Pixel cost of the C lit floor (1.572 ms lit against 1.588 ms unlit on the workstation), and the accepted deviations in the direction records.

---

### Process lessons from B9

**What it is**: The M2 comparison of F006, A, B and C inside the real game, and what it taught about measuring honestly. (1) A look must own everything it needs in the real scene: C rendered black because only dev rigs created its key light (T650), and the content-key check judged C by sprite keys so the switch silently fell back to F006 (T651). Both were found only by running the real game, so "fix first, re-capture" was cheaper than capturing a wrong look. (2) Evidence has a method ceiling: the matrix is editor Play Mode, the trials use fresh-agent namers, the phone runs use a dev build and a substitute workload; each record labels what it is not. (3) A rubric that every look fails (no look passes SC-002) is a result, not a bug; the procedure says a failure blocks unless the owner records an exception. (4) Revised scores were not committed per round, so the history survives only in `rubric/disagreements.md`. (5) A long phone run needs the screen held on or minutes vanish silently; the first in-app 10-minute set was invalid for that reason. (6) About 5 KB per frame is allocated in every look including F006, so it is a baseline finding, not a direction finding, until it is attributed. (7) Emulator frame rates (45 to 50 FPS even for F006) cannot rank looks; the phone is authoritative. (8) `F006/ReducedMotionWorldTests` fail under A and B because `FactoryDeckView` refuses a non-F006 lattice by design; the suite proves a property of the F006 deck, so the question for T635 is whether an equivalent proof for the site environment is needed, not whether to loosen the guard.

**Where we used it**: T650 #885, T651 #887, T629 #825, T633 #829, T630 #826, T631 #827, T634 #830, T652 #893 (`-LookProfile` runner switch, `LookProfileUnderTest` fixture, a `[SetUpFixture]` because an assembly-level `ITestAction` did not run), T632 #828; `reviews/performance-m2.md`, `trials-f007.md`, `rubric/result.md`. Wiki: `f007-batch-9-m2-evidence.md`, `f007-batch-9-m2-reviews-and-owner.md`, `f007-batch-9-m2-performance.md`.

**Why it matters**: The owner's hands-on (T644) leans to A, rejects B as hyper-realistic, finds C almost better but short of colour, and suggests an A and C mix; its three cross-look problems (badges too large, machine card moving when "storage is full" toggles, missing item icons and cosy feel) are shared-shell findings, not discriminators. SC-009 was skipped by the owner. Open for T635: A world art 15.1 MB against the 8 MB budget, the 10-minute sustained Pixel repeat, the release-config check for B, and the reduced-motion proof under A and B.

---

### Process lessons from B10

**What it is**: The M3 gate: an Art Director brief turns the M2 measurements into one recommendation, and the owner decides on the owner's own terms. (1) The brief recommends a revise option (R1, C shapes and light with A colours) instead of choosing among three imperfect looks, because the owner's own hands-on had already pointed at a mix; measured facts and labelled assumptions are kept apart ([F] and [A] marks), and the new option is explicitly "unbuilt and unmeasured" so it cannot pass as evidence. (2) Cross-look problems the owner found (oversized badges, a jumping machine card, a dry feel) became binding conditions for every option rather than discriminators, so they survive whichever look wins. (3) Questions to the owner were asked in plain language with a recommended option; expert numbers (pitch 70x54, machine-area factor 2.0, framing rule) were decided as agent defaults and stay open to veto. (4) The owner named another game as a quality reference; the parent recorded it as a reference for qualities, not a template, and scheduled a clarifying question in the mockup round, so no rule names or imitates another game. (5) The decision file quotes the owner verbatim and is committed before any production Issue exists (SC-013), which keeps the audit trail clean. (6) The QA nits (FR-022 read through SC-004 scope, D2 applying to A and C, indicator ratio 0.45 against about 0.5, effort as an assumption) are wording and bounds issues, not gate failures; carry them into Art Bible v2 rather than reopening the brief.

**Where we used it**: T635 #831 (PR #898, ac8370ed), T636 (3ed4bd7e); `reviews/direction-brief.md`, `reviews/direction-decision.md`. Wiki: `f007-batch-10-m3-direction-decision.md`.

**Why it matters**: The owner chose R1 with the whole loop always in view and deferred item icons and cosy details to the next feature. The next work is T637 (cleanup plan and task regeneration for M4 to M6), then a recolour mockup round with the owner, Art Bible v2 and World Bible v0.4, budget set v2 after a 10-minute Pixel soak, and a re-score of SC-002, SC-005 and SC-008 on R1. R1 itself has no capture, score or phone measurement yet.

---

## Architecture Overview

B0 adds tooling around the visual work, not product code: gates record (`reviews/gates.md`), test-id comparison (`tools/test-ids/`, optional `-CheckTestIds` in `scripts/test-unity.ps1`), lease and trigger rules, and a capture harness (T603, accepted). B1 adds the presentation seam: `LookProfile` (pitch, cue anchors, shipped default), `MachineIndicatorView`, pure build-out and finish-tier functions with SO settings, art pipeline v2 (mesh export, per-family atlas), and the capture matrix with release isolation. Prototype art comes in later batches; B2 adds overhang tap selection by depth (T645), gated per profile; no shipped look profile sets the flag yet. B5 adds no code: the audit, World Bible v0.3, rubric anchors and the A/B/C briefs are the inputs to the M2 prototypes.

## Glossary

| Term | Meaning |
|------|---------|
| Rebaseline map | `reviews/rebaseline-map.md`: candidates that excuse a missing test id |
| buildKind | Capture metadata naming the route, here `editor-playmode` |
| OD7-n | F007 owner decision numbers in plan.md |
| Plate | The small backing shape behind an indicator glyph, 26 px at the dense pitch |
| Four looks | OD7-16: build-out stages 0-3 at speed milestones 10, 25 and 50 (T646) |
| AGI | Android GPU Inspector; 3.3.3 does not support the Pixel 11 Pro counters |
| Dusk anchors | World Bible v0.3 section 9: measurable luminance and hue bands for the shared mood (OD7-10) |
| X-2 | The shared memory-table scope and format that makes the A/B/C totals comparable |
| Depth decides | Owner rule UX-4 option (b): a tap on overlapping body envelopes selects the front row (T645) |
