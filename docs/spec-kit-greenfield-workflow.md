# Spec Kit Greenfield Workflow

Stand: 2026-09-13, process slimmed 2026-12-11 (owner decision). Where this document and `AGENTS.md` disagree, `AGENTS.md` wins.

## Platform status

The one-time Spec Kit platform bootstrap is complete; its audit, GitHub Projects mapping, verification record, and bootstrap steps are archived in [docs/archive/spec-kit-bootstrap-record.md](archive/spec-kit-bootstrap-record.md). Unity `6000.6.0f1` is the selected application stack, and the repository runner provides the MAQA Edit Mode and Play Mode commands.

In every clone, including existing ones, enable the versioned Git hooks once. The pre-commit hook rejects known Unity `ProjectSettings/` re-serialization noise:

```text
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/install-git-hooks.ps1
```

Installed extensions and their compatibility notes:

| Extension | Installed state | Readiness and intended use |
|---|---|---|
| Orchestration Task Context Management 0.0.0 | 2/2 commands registered; hooks present | Use after stable task generation for direct implementation. On Windows, always pass `specs/<feature>/tasks.md` explicitly because the no-argument fallback references a missing Bash script. |
| Atlas 0.1.0 | 2/2 commands registered; `uv` present; 6 tests pass | Use Storybook at milestones for this repository. Use Map only for a real multi-repository workspace. The operational scripts are under `skill/scripts/`. |
| Branch Convention 1.0.0 | 3/3 commands registered; hook present | GitFlow is configured as `{type}/{seq}-{kebab}` for branches and `{seq}-{kebab}` for spec folders. Validation passes. The hook validates names; it does not create a feature branch. |
| Checkpoint 1.0.0 | 1/1 command registered | Use after reviewed Spec Kit phases and coherent direct-implementation units. It stages all changes, so run it only in a clean, correctly scoped checkout. Do not use it inside MAQA workers. |
| LLM Wiki 1.0.0 | 5/5 commands registered; config valid; hooks present | `wiki/` is initialized with the Idle Factory Game scope. Query before new specs and ingest after plan/implementation. The `before_specify` `speckit.wiki.query` hook is project-registered and mandatory (the extension does not ship it); the `after_implement` ingest hook is registered optional and runs once per feature, enforced by `scripts/check-after-implement-hooks.ps1`; `after_plan` remains optional. Delegated assignments name their relevant wiki pages. |
| Learning 1.1.0 | 3/3 commands registered; hook present | The `after_implement` `speckit.learn.review` hook is optional since 2026-12-11 (priority 20, after wiki ingest); run it only when the owner asks for `learn.md`. Local installation is correct. `specify extension info learn` shows stale catalog metadata for 1.0.0 with two commands; the installed manifest, registry, and the three skills of each installed integration consistently use 1.1.0. |
| MAQA 0.3.1 | 5/5 commands registered; config valid | GitHub identity, default branch `main`, and all four MAQA labels are configured; `auto_push` and the Unity UI accessibility/responsive/empty-state checks are enabled. Full and focused Unity commands use the proof-tested repository runner. The rendered sync skill points to a missing extension-local script; use the installed core PowerShell script documented in `AGENTS.md`. |
| MAQA GitHub Projects 0.1.0 | 2/2 commands registered; Project #4 and all four Status IDs verified | Setup is valid; its config supplies the board IDs. The extension itself has no per-Issue sync: populate creates one draft card per feature. `scripts/maqa-board-mirror.ps1` can mirror each MAQA Issue instead, and populate is not used. The board mirror is no longer a process step (2026-12-11); use it manually if wanted. |

## Per-feature design workflow

### 1. Recover context and define the outcome

Start each feature by reading accumulated project knowledge:

```text
$speckit-wiki-status
$speckit-wiki-query <domain question for this feature>
```

`$speckit-specify` enforces the query through the mandatory `before_specify` hook `speckit.wiki.query`. Pass the feature's domain question rather than running it without arguments, and carry the cited pages and every reported coverage gap into the spec's assumptions or open questions.

Create and switch to a branch that follows `.specify/branch-convention.yml`, then validate it. The Branch Convention extension is a validator and renamer; it does not create the branch.

When the feature changes the player experience, run one combined discovery review. These lenses describe what it covers:

- Game Designer/Product Owner: player value, core-loop impact, mechanics, controls, stories, acceptance, priority, exclusions, and measurable outcomes.
- Game Systems/Economy: core loop, progression, production formulas, upgrades, unlocks, offline progress, balance and abuse cases.
- UI/UX: player journey, touch/pointer behavior, HUD/build flow, feedback states, accessibility, and supported screen classes.
- Art Director: visual language, silhouette/state readability, grid constraints, and Art Bible impact when the feature introduces or changes visuals.

Run a technical-feasibility review when the idea crosses system boundaries:

- Software Architect: boundaries, constraints, risks, dependencies, and data ownership.
- Technical Artist: asset/import, prefab, animation, atlas, memory, and production-pipeline feasibility.
- Performance Engineer: simulation/render scale, device workload, budgets, and measurement approach.
- Security/Privacy: trust boundaries, player data, abuse paths, validation and authorization.
- DevOps/Operations: runtime dependencies, deployment, observability, migrations and recovery.

Activate only the applicable specialist reviews and state omissions and reasons. The parent agent reconciles their findings into the feature description before continuing.

### 2. Specify and clarify

```text
$speckit-specify <complete feature description>
$speckit-learn-clarify
$speckit-checklist requirements
$speckit-checkpoint-commit
```

Use `$speckit-clarify` instead of the learning variant when compact questions are preferred. Do not run both unless unresolved ambiguity remains. Ask the owner only owner-level questions and record expert decisions under `Agent-decided defaults` (see "Questions to the owner" in `AGENTS.md`).

For player-visible UI, visuals, world layout, or core-loop changes, show the owner 2–3 cheap mockups before planning and store the chosen one under `specs/<feature>/mockups/` (see "Mockups before building" in `AGENTS.md`).

Exit gate:

- User stories are independently valuable and prioritized.
- Acceptance scenarios are observable.
- Edge cases, failure paths, exclusions, and success criteria are explicit.
- No implementation detail has leaked into product requirements without a genuine constraint.
- Game Designer/Product Owner findings are resolved.
- New visual or audio work has a named production owner, review owner, and required brief.
- Visible work has an owner-approved mockup referenced from the spec.

### 3. Plan architecture

```text
$speckit-plan
$speckit-wiki-ingest <active feature directory>
$speckit-learn-diagrams --all
$speckit-checkpoint-commit
```

Run one combined plan review (Software Architect + Test/QA) plus the specialists the plan's scope requires. `$speckit-learn-diagrams` is optional. The lenses below describe what each looks at:

- Software Architect checks plain-C# domain/simulation boundaries, Unity-facing adapters, state ownership, data, contracts, persistence, reliability, and evolution cost.
- Test/QA derives Edit Mode, Play Mode, build/device, simulation, negative-path, and regression coverage from acceptance criteria.
- Gameplay Developer reviews C#, grid, factory, logistics, input, save, and application contracts it will implement.
- UI/UX Developer and an independent UI/UX Reviewer check UI state ownership, touch/pointer behavior, feedback, loading, disabled, empty, error, recovery, navigation/focus, and screen-size behavior.
- Game Systems/Economy checks that formulas, tuning parameters, progression invariants, offline calculations, and balancing telemetry are explicit.
- Art Director checks the Art Bible, perspective, palette, silhouettes, state readability, scale, and briefs for new visual work.
- Asset Artist or 3D/Render Artist reviews source-production feasibility; Technical Artist reviews import, sprite/atlas, animation, prefab, compression, and memory requirements.
- Performance Engineer defines representative factory/device workloads, metrics, baselines, budgets, and profiling points for scale-sensitive work.
- Sound Designer reviews cues, loops, transitions, variation, loudness, licensing, import, and mixing requirements when audio changes.
- Online Services reviews client/service contracts only when the feature introduces cloud save, accounts, analytics, live operations, or another remote boundary.
- Security/Privacy checks every affected trust boundary and persistence path.
- DevOps/Operations checks Unity batch commands, build reproducibility, CI, target-platform configuration, logs, artifacts, deployment, migration, backup, and rollback obligations.

The parent resolves findings in `plan.md`, `research.md`, data models, and contracts before task generation.

### 4. Generate tasks and pass the consistency gate

```text
$speckit-tasks
$speckit-analyze
```

For the MAQA lane, create Issues only when tasks are stable, one per user story or work unit, never one per task (see `AGENTS.md`). First resolve all critical/high analysis findings and regenerate tasks when the spec or plan changed.

When tasks are stable:

```text
$speckit-orchestration-task-context-management-prepare specs/<feature>/tasks.md
$speckit-orchestration-task-context-management-validate specs/<feature>/tasks.md
$speckit-checkpoint-commit
```

Always include the explicit task path on Windows. Refresh the ledger after every task change.

Exit gate:

- Every requirement and acceptance criterion has task coverage.
- Dependencies and safe parallel work are explicit.
- Gameplay, Unity UI, Edit Mode, Play Mode, standalone Player Play Mode, asset production, Technical Art, audio, profiling, build, migration, documentation, and operational tasks exist where relevant.
- Player-relevant acceptance has tests tagged `[Category("StandalonePlayer")]`; when no feature behavior belongs in the Player, the feature-end run remains a build and test-harness smoke check only.
- Economy and progression tasks include deterministic formulas, boundary cases, tuning ownership, and tests where relevant.
- Asset tasks preserve the sequence brief → production → Art Director review → Technical Art integration → Unity validation.
- Performance tasks name the workload, device class, metric, baseline, target, profiler evidence, and regression check.
- Parallel work units have disjoint Unity paths; shared scenes, prefabs, settings, and package files have one writer at a time.
- Analysis has no unresolved critical finding.
- The orchestration ledger covers every task exactly once.

## Choose one implementation lane

### Token and tool budget

Apply the model-routing table in `AGENTS.md` to every worker and reviewer. The Low tier handles deterministic, tightly specified work; the Medium tier is the implementation and QA default; the High tier is reserved for recorded high-risk ambiguity, cross-boundary architecture/security/persistence, or remediation still unresolved after Medium at `high` reasoning. Each agent runtime uses its own model mapping for these tiers. Escalate reasoning before model class, never use `max` by default, and route bounded follow-up work back down after the risky decision is resolved.

The parent prepares one compact Issue evidence packet and reuses it across the wave. Include exact requirements, changed paths, relevant contract sections, validation commands, prior findings, and omitted-role rationale; reference stable repository sections instead of copying whole artifacts. Resume the same worker for fixes, make reviews diff-first, combine only compatible optional read-only lenses, and retain independent Product, Architecture, and Test/QA verdicts.

For Unity-facing work, verify a real Unity MCP call in the target session and use focused MCP inspection for scenes, objects, importers, console state, and targeted test status. Keep the repository CLI runner as the reproducible full-suite gate and fallback. Do not consume tokens parsing broad Unity logs or serialized files when an equivalent structured MCP query is available.

### Lane A: direct Spec Kit implementation

Default lane for features. Work one user story (work unit) at a time; run targeted tests while working and the full Edit Mode and Play Mode suites once on the story's final commit (see "Tests" in `AGENTS.md`).

```text
$speckit-implement
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/resource-lease.ps1 -Acquire -Resource unity,emulator -Owner batch-<feature> -Purpose "Windows Player Play Mode feature validation" -TtlMinutes 120
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/test-unity.ps1 -StandaloneWindowsPlayer
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/resource-lease.ps1 -Release -Resource unity,emulator -Owner batch-<feature>
$speckit-converge
```

The parent agent must execute the mandatory orchestration validation with the explicit active `tasks.md` path. `$speckit-implement` offers the optional `after_implement` hooks after each run; decline them until the feature's last story, then run the feature-end steps from `AGENTS.md` (wiki ingest, lint, knowledge gate). Run the Windows Player check once per feature, before convergence; hold both leases through that run and release both even when the runner fails. A failed run blocks convergence until the affected work is fixed and rechecked. Delegate independent work units using the role and assignment contract in `AGENTS.md`. Use `$speckit-checkpoint-commit` after coherent reviewed units.

If convergence appends tasks:

```text
$speckit-orchestration-task-context-management-prepare specs/<feature>/tasks.md refresh
$speckit-orchestration-task-context-management-validate specs/<feature>/tasks.md
$speckit-implement
$speckit-converge
```

Repeat until converged.

### Lane B: MAQA multi-agent implementation

Use only when at least two user stories or work units are independent and can run at the same time without sharing the Unity slot, files, or results. Create one Issue per story by hand; do not run `$speckit-maqa-sync`, which creates one Issue per task. The title lists the covered task IDs before the first colon so `scripts/maqa-sync-task-checkboxes.ps1` can mirror them.

```text
gh issue create --label maqa --title "US<n> T<a>..T<b>, T<c>: <story>" --body "<tasks, acceptance criteria, allowed paths, validation commands>"
$speckit-maqa-coordinator
```

Compatibility rule: if MAQA Sync asks for `.specify/extensions/maqa/scripts/powershell/check-prerequisites.ps1`, use `.specify/scripts/powershell/check-prerequisites.ps1 -Json -RequireTasks -IncludeTasks` instead.

On the Windows agent host, use the process-scoped direct-access procedure in [`docs/integrations/github-cli.md`](integrations/github-cli.md) for GitHub CLI requests and Git fetch/push operations when proxy variables point to the refusing `127.0.0.1:9` endpoint. Verify `gh auth status` and the exact `origin` repository before coordinating; do not refresh a valid keyring token just because the proxied request failed.

Before a `SPAWN` whose Issue carries `resource:unity`, `resource:emulator` or `resource:gpu`, the parent acquires that lease with owner `issue-<n>`. Art-generation Issues (ComfyUI, Blender) carry `resource:gpu`, and performance runs hold `gpu` together with `unity,emulator`. Unity work acquires `unity,emulator` when the worktree's active build target may be Android. If the lease is held (exit code 2), the Issue waits and the next independent Issue is dispatched instead. The parent releases the lease after QA and merge, or when the Issue is blocked. Rules and commands are in `AGENTS.md`, under "Shared workstation resources".

```text
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/resource-lease.ps1 -Acquire -Resource unity,emulator -Owner issue-<n> -Purpose "<task>" -TtlMinutes 120
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/resource-lease.ps1 -Release -Resource unity,emulator -Owner issue-<n>
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/resource-lease.ps1 -Status
```

The parent consumes the coordinator's `SPAWN` records and dispatches agents concurrently within the leases and disjoint write paths:

- Gameplay Developer for assigned domain, simulation, factory/logistics, application, persistence, input, and C# test paths.
- UI/UX Developer for assigned Unity UI, presentation, interaction, layout, accessibility, and UI test paths.
- Technical Artist for approved asset imports, sprites/atlases, animation, materials, prefabs, and definition wiring.
- Asset, 3D/Render, or Audio production agents for source content in paths that do not overlap Unity integration.
- Online Services or DevOps for explicitly specified remote-service, CI, build, or release paths.

For economy or progression Issues, use Game Systems as the design lens and Gameplay Developer as the implementation partner. For visual production, preserve the dependency chain Art Direction → source asset → Art review → Technical Art; do not parallelize dependent stages. For infrastructure Issues, use DevOps as primary and require Architecture and Security review. Secondary reviewers never edit the same worktree concurrently.

Each assignment names its relevant wiki pages as `wiki/pages/<page>.md` paths, chosen from `wiki/INDEX.md` (or through `$speckit-wiki-query`) for the Issue's domain, or states "none relevant". QA and specialist reviewers receive the same list. The MAQA skills do not read the wiki themselves, so this handoff is the only path by which recorded pitfalls reach them.

Each worker uses `$speckit-maqa-feature`, works only in its assigned worktree, and commits exactly once with the required assignment trailer. Do not use `$speckit-checkpoint-commit` inside that worktree.

For every completed worker result:

1. Return the result to `$speckit-maqa-coordinator results ...`.
2. Dispatch `$speckit-maqa-qa` for the exact commit. QA includes `powershell -NoProfile -ExecutionPolicy Bypass -File scripts/check-settings-noise.ps1 -Commit <sha>`. Known Unity re-serialization noise in `ProjectSettings/` is a QA FAIL unless the commit records a deliberate settings decision. QA accepts the worker's full-suite result when it is bound to the exact commit and re-runs only when that evidence is missing, stale, or doubtful.
3. Have one combined Architecture + Product review verify boundaries and acceptance.
4. Dispatch exactly the specialist lenses that `scripts/review-lenses.ps1 -Base origin/main -Head <sha>` lists, plus any the parent adds with a recorded reason.
5. On QA or specialist-review failure, dispatch only the reported fixes through `SPAWN_FIX`.
6. Merge only a QA-approved commit with every applicable specialist gate satisfied.
7. Return `$speckit-maqa-coordinator merged #<issue>` so it verifies the merge, closes the issue, removes the clean worktree, deletes the exact merged MAQA branch locally and from `origin`, verifies both refs are absent, and reassesses readiness. Branch deletion occurs only after the Issue is complete and the QA-approved commit is confirmed on the default branch; cleanup never uses force deletion.
Run `scripts/maqa-stale-worktrees.ps1` occasionally, not after every merge, to clean up leftover worktrees. It removes nothing and prints non-forcing removal commands.

Once per feature, after its last story is merged, acquire the Unity and emulator leases and run `scripts/test-unity.ps1 -StandaloneWindowsPlayer` against the integrated result. This builds and executes only Play Mode tests tagged `[Category("StandalonePlayer")]` in a Windows 64-bit Player. The runner passes `-buildTarget win64` and `-testPlatform StandaloneWindows64`, so it does not depend on a worktree's previous active target. It does not launch or use the emulator, but this host logged `Killing ADB server` when the Windows Player run exited; keep the emulator lease until a later run proves the ADB server remains available. If another session holds either lease, wait; if the Windows Standalone module is unavailable or the run fails, the feature cannot proceed to the knowledge step or convergence until resolved. Release both leases after the run, including on failure.

After the feature's last story is merged and its Windows Player check passes, the parent runs the feature-end knowledge step once. MAQA never passes through `$speckit-implement`, so nothing dispatches it automatically in this lane:

```text
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/maqa-sync-task-checkboxes.ps1 -TasksFile specs/<feature>/tasks.md
$speckit-wiki-ingest specs/<feature>
$speckit-wiki-lint
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/check-after-implement-hooks.ps1 -FeatureDir specs/<feature>
$speckit-converge
```

The checkbox sync mirrors closed Issues into `tasks.md`, so `$speckit-converge` sees the real implementation status. GitHub Issues remain the authority, and neither `$speckit-maqa-sync` nor the coordinator reads checkboxes. Commit the synchronized `tasks.md` and wiki changes together on a docs branch. Add `$speckit-learn-review` only when the owner asks for `learn.md`. The gate script must report PASS before `$speckit-converge` runs. Workers and QA agents never run these steps.

If convergence appends tasks, refresh the orchestration ledger, create story Issues for the new tasks, and continue through the coordinator.

Do not use `specify workflow run speckit` in this lane. Its bundled graph proceeds from tasks directly to core implementation and bypasses the MAQA issue/worktree flow.

## Unity production pipelines

These pipelines sit inside the selected Direct or MAQA implementation lane. They do not replace Spec Kit gates or create a third lane.

### Gameplay and simulation

1. Game Designer/Product Owner defines observable mechanics and player outcomes.
2. Game Systems/Economy makes formulas, units, caps, rounding, tuning ownership, and exploit cases explicit.
3. Software Architect defines plain-C# domain/simulation boundaries and Unity adapters.
4. Gameplay Developer implements the assigned paths with deterministic Edit Mode tests.
5. Test/QA verifies boundary, persistence, offline-progress, regression, and Play Mode scenarios.
6. Performance Engineer runs scale tests when the feature affects tick, graph, rendering, allocation, or large-factory behavior.

### Visual assets and Unity integration

The Art Director owns an approved, versioned Art Bible and approves every asset-family brief before production. Each brief must include at least:

```yaml
asset:
  id: smelter_mk1
  type: production_building
grid:
  width: 2
  height: 2
perspective: top-down-pseudo-isometric
ports:
  input: left
  output: right
states: [idle, working, no_power]
targets:
  source_size: <pixels>
  unity_pixels_per_unit: <value>
art_bible: <approved-version>
source_and_license: <provenance>
```

The production chain is mandatory:

1. Asset Artist creates source candidates with the approved local or external workflow.
2. Art Director checks style, silhouette, scale, perspective, ports, states, and visual noise.
3. Technical Artist imports only approved candidates and configures sprite mode, pivot, compression, sorting, atlases, animation, prefab, grid footprint, and definition references.
4. UI/UX or Game Designer checks player readability; Test/QA validates the prefab and required states in Unity.
5. Performance reviews atlas, texture, batching, animation, memory, and render cost when material.

ComfyUI is the preferred optional local exploration/2D production tool once an approved workflow exists. Blender is a later option for assets that benefit from a fixed-camera, fixed-lighting 3D-to-2D render pipeline. Neither tool is required for version 0.1, and generated assets never bypass Art Director and Technical Artist review.

### Audio

Start audio after representative factory scenes exist. Sound Design defines machine loops, belts, construction, upgrades, UI feedback, ambience, loudness, variation, looping, licenses, and triggers. Technical Art or the assigned Unity integrator configures import and mixer settings; Gameplay/UI code owns explicit trigger contracts. Composition begins after the core loop and regional progression are stable. Prefer local tools and licensed libraries; hosted generation remains an explicitly selected fallback.

### QA and performance simulation

QA derives acceptance tests, runs Edit Mode and Play Mode suites, inspects compilation and console output, validates builds, and uses deterministic factory scenarios such as 1 hour, 24 hours, and 7 days of simulated progress. Once per feature, the parent also runs Play Mode tests tagged for standalone execution in a Windows 64-bit Player with `scripts/test-unity.ps1 -StandaloneWindowsPlayer`; this is an automated test-player run, not a substitute for manual player journeys. The command explicitly selects the `win64` build target. Hold both Unity and emulator leases because this host logged an ADB shutdown on exit even with the Windows target. Performance work uses declared workloads such as machine and belt counts on a named device class, records simulation time, frame time, GC allocations, and memory, and returns a decision brief before any readability-reducing optimization.

Android emulator evidence comes from `scripts/android-emulator-journey.ps1`, not from hand-typed `adb` sequences. The script writes screenshots, raw output, pulled checkpoints, `journey.md` and `journey.json` to `test-results/android/journey-<timestamp>/` and exits 1 on any FAIL. It supports these steps:

| Step | What it covers |
|---|---|
| `Preflight` | AVD, API, ABIs, native bridge and GLES renderer |
| `Install` | Install the APK, then `pm clear` |
| `Launch` | Process ID, ABI, graphics device, time to first display |
| `Rotation` | The T055/T058 sensor and lock matrix |
| `Home` and `Lock` | A departure checkpoint and a return checkpoint in the same process |
| `ColdRestart` | Reconciliation in a new process, and the restored building set |
| `LogScan` | Crash and persistence-diagnostic counts |
| `Profile` | The T040 procedure: restore a fixed checkpoint, warm up without input, then capture SurfaceFlinger frame statistics, process CPU time and PSS per run. The script compares the start-state fingerprints and marks runs with different start states as not comparable. |

The emulator is a single shared resource, like the Unity editor. The script acquires the `emulator` lease for its run (`-LeaseOwner`, see `scripts/resource-lease.ps1`) and stops before any `adb` call when another owner holds it. Unity builds and batch tests with Android as the active build target end with "Killing ADB server", so they must hold the `emulator` lease too. If the adb server restarts during a run, the script fails the run anyway. Touch interaction depends on the HUD layout and stays with the Play Mode suites. Allocations/GC and asset cost need the Unity Profiler, and the script reports them as unavailable. Label every result as emulator-only evidence.

```text
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/android-emulator-journey.ps1 -Apk <gles3.apk>
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/android-emulator-journey.ps1 -Steps Preflight,Profile -RestoreCheckpoint <pulled Checkpoints/v1 dir>
```

## Role-specific completion evidence

| Role | Required evidence |
|---|---|
| Game Designer/Product Owner | Acceptance matrix, player-value outcome, mechanic/control decisions, exclusions, and uncovered product questions. |
| Software Architect | Plain-C# and Unity boundary review, state ownership, dependencies, contract changes, risks, and constitution alignment. |
| Gameplay Developer | Changed C# paths, gameplay/state/save behavior, deterministic evidence, Edit Mode/Play Mode commands, and console result. |
| UI/UX Developer | Changed UI paths, state/interaction contracts, touch/navigation behavior, loading/disabled/empty/error states, and tests. |
| UI/UX Reviewer | Reviewed screens and states, touch targets, navigation/focus, screen-class checks, accessibility findings, and acceptance impact. |
| Test/QA | Risk-based Edit/Play/build/simulation scenarios, commands/results, clean relevant console output, regression evidence, and exact failures. |
| Game Systems/Economy | Formula and invariant review, progression simulation cases, balance assumptions, exploit risks, telemetry gaps. |
| Art Director | Art Bible version, brief approval, style/silhouette/perspective/state-readability review, and rejected deviations. |
| Asset or 3D/Render Artist | Source paths, brief/version, workflow/model settings, provenance/license, produced states, and Art review result. |
| Technical Artist | Import settings, pivots/sorting/atlases/animation, prefab and grid validation, memory/render checks, and reproducibility. |
| Sound Designer | Source and import paths, cue/loop/variation checks, loudness/mix evidence, license/provenance, and trigger coverage. |
| Composer | Source paths, theme/layer/transition map, loop and progression checks, license/provenance, and review result. |
| Performance Engineer | Named workload/device, baseline, metric and target, profiler evidence, bottleneck analysis, options, and recommendation. |
| Online Services | Contract, validation/auth, failure/retry behavior, migrations, observability, and service/client tests. |
| Security/Privacy | Threat scenarios, trust boundaries, validation/auth evidence, data exposure and dependency findings. |
| DevOps/Operations | Unity batch/build/CI evidence, target configuration, artifacts, secrets, observability, deployment, rollback, and recovery checks. |

## Knowledge and architecture closeout

After implementation converges, make sure the feature-end knowledge step covered the final state, and rerun it if convergence added work:

```text
$speckit-wiki-ingest <active feature directory>
$speckit-wiki-lint
$speckit-wiki-status
```

The GitHub Project #4 board mirror is no longer a process step (2026-12-11). `scripts/maqa-board-mirror.ps1 -Backfill` can rebuild the board from Issue state when someone wants it. Do not run `$speckit-maqa-github-projects-populate`. The board is never workflow authority.

At a milestone or release candidate:

```text
$speckit-atlas-storybook
```

Use `$speckit-atlas-map` only after the product spans multiple repositories and an atlas workspace can describe their relationships.

Final feature gate:

- All acceptance criteria pass.
- The full Unity Edit Mode and Play Mode suites pass on the final commit, and the Windows test player and applicable device tests pass once for the feature.
- Compilation succeeds and the Unity console contains no relevant errors or unexplained warnings.
- Independent QA passed on each story's committed code.
- The combined Product + Architecture review and the path-derived specialist reviews pass; visible work matches the approved mockup.
- New visual/audio assets have approved briefs, provenance/licenses, specialist review, valid Unity imports, required states, and no missing `.meta` files.
- Performance-sensitive work meets its declared workload and budget with profiler or simulation evidence.
- `$speckit-converge` reports no remaining work.
- Relevant knowledge has been ingested and linted.
- `scripts/check-after-implement-hooks.ps1` passes for the feature (wiki ingest after the last implementation commit, wiki lint after the ingest).
- The final branch and repository state have been verified by the parent agent.

## Fast invocation prompt

Use this when starting the application design:

```text
Follow AGENTS.md and docs/spec-kit-greenfield-workflow.md. Verify the Greenfield and Unity test/tool gates first. Then design the feature through wiki recovery, Game Designer/Product Owner discovery, applicable Unity production-role reviews, specification, clarification, owner mockups for visible work, planning, tasks, analysis, and orchestration readiness. Stop at the implementation-lane decision and present the evidence for choosing Direct or MAQA, including activated and omitted roles.
```
