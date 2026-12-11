# Agent Working Agreement

This repository uses Spec Kit as the source of product and implementation intent. The process was slimmed on 2026-12-11 (owner decision): the Spec Kit design gates stay, and the overhead around implementation, review, testing and knowledge capture shrank. This file holds the hard rules. Detail lives in on-demand documents that are part of this agreement and are read when their trigger applies:

| Read | When |
|---|---|
| [docs/spec-kit-greenfield-workflow.md](docs/spec-kit-greenfield-workflow.md) | Running any Spec Kit phase |
| [docs/agents/roles-and-reviews.md](docs/agents/roles-and-reviews.md) | Writing an assignment, dispatching a reviewer |
| [docs/agents/delegation.md](docs/agents/delegation.md) | Delegating to a subagent or MAQA worker (model tiers, assignment contract) |
| [docs/agents/tools-and-windows.md](docs/agents/tools-and-windows.md) | Using Unity MCP, ComfyUI, Blender, Unity plugin skills, GitHub CLI or Spec Kit scripts on Windows |
| [docs/agents/workstation-pitfalls.md](docs/agents/workstation-pitfalls.md) | Working in the main checkout, running Unity tests or builds, using the emulator or phone, removing worktrees |

## Authority and lifecycle

1. `.specify/memory/constitution.md` governs every specification, plan, task, and implementation decision. The active feature's `spec.md`, `plan.md`, and `tasks.md` define the intended scope.
2. Read `.specify/extensions.yml` before every Spec Kit phase. Execute mandatory hooks and explicitly evaluate relevant optional hooks.
3. Every non-trivial feature passes the design gates before implementation: wiki query, specify, clarify, mockups for visible work (below), plan, tasks, analyze, and the work-unit ledger. When tasks change, refresh and validate the ledger.
4. After any `specify extension add` or `update`, confirm that `before_specify` `speckit.wiki.query` still has `optional: false` and that `after_implement` `speckit.wiki.ingest` still exists; re-registration can restore extension defaults.
5. Spec Kit skills exist for every configured integration (Codex in `.agents/skills/`, Claude Code in `.claude/skills/`; Codex is the default). This document writes skills in Codex form (`$speckit-maqa-qa`); Claude Code uses `/speckit-maqa-qa`. Hook IDs map by replacing dots with hyphens.

## Work size and lanes

- **Small-change lane.** A bug fix, tuning tweak, copy fix, or small UI correction that changes no contract, save format, or approved product decision needs no spec, Issue, or batch: a branch, the targeted tests (below), one commit, one PR. The bug fix still adds its regression test. When in doubt, it is not small.
- **Direct lane (default for features).** `$speckit-implement` works through the ledger one user story (work unit) at a time, with `$speckit-checkpoint-commit` at reviewed story boundaries and one PR per story or per feature.
- **MAQA lane (only for real parallelism).** Use it only when at least two independent strands can run at the same time without sharing the Unity slot, files, or results, for example domain C# next to documentation or art. One Issue covers one user story or work unit of roughly 5–15 tasks, never a single task. Its title lists the task IDs before the first colon, for example `US3 T610..T614, T617: Contract board`. Create these Issues by hand from the ledger; do not run `$speckit-maqa-sync` or `$speckit-taskstoissues`, which create one Issue per task. The MAQA flow, leases, merge gate and coordinator steps are in the workflow document.
- In the MAQA lane GitHub Issues are the status authority; `tasks.md` checkboxes are derived data. After QA PASS the parent merges the Issue's PR itself with `scripts/maqa-merge.ps1 -Issue <n>`, without asking the user (user decision 2026-10-10); agents never merge a MAQA PR any other way.
- A feature uses exactly one of the direct and MAQA lanes. Do not run `specify workflow run speckit` for a MAQA feature.
- New sessions are started when the context has grown large or at a clean phase boundary, not after every batch. The standing permission (2026-10-10) to start or hand off a session without asking still applies; the handoff names the feature directory, last merged commit, next stories, blockers, and leases.

## Reviews

The parent owns scope, sequencing, integration, and final verification. Role agents get a bounded assignment and return evidence.

- Each story gets one independent Test/QA verdict and one combined Architecture + Product review on its committed result. Specialist lenses come from the changed paths: run `scripts/review-lenses.ps1` (optionally `-Base <ref> -Head <sha>`) and dispatch exactly the lenses it lists. The parent may add a lens or skip one only with a recorded reason. Compatible lenses may share one read-only review.
- Plan review is one combined Architecture + Test review plus the specialists the plan's scope requires; product discovery uses Product, Game Systems and UI/UX only when the feature changes the player experience.
- The Play-Tester runs once per feature or milestone that changes the core loop, not per batch. Its report goes to the owner, who keeps a veto; it never replaces a human playtest.
- Reviewers stay read-only. QA does not repair the implementation; failures return to the implementer. No agent approves its own work. There is no fixed cap on parallel agents (owner decision 2026-11-03); leases, write scopes, and dependencies limit parallelism.

## Tests

Tests stay strict in content and run less often (owner decision 2026-12-11). Run Unity only through `scripts/test-unity.ps1` under the resource leases.

- **While working on Core:** `scripts/test-core.ps1` (optionally `-Filter "FullyQualifiedName~<name>"`) runs the engine-free `IdleFactory.Core` logic and its Edit Mode tests with `dotnet test` in under a minute. It needs no lease and may run in parallel with anything. Unity-dependent tests are excluded automatically; `-List` shows which. It does not replace the per-story Unity run.
- **While working on Unity-facing code:** run only the affected tests, `-TestFile <path>` or `-Suite <EditMode|PlayMode> -Category <name>`.
- **Once per story, on the final commit:** the full Edit Mode and Play Mode suites. QA accepts the implementer's result when the run is bound to the exact commit under review (its results directory and the commit hash are in the hand-in) and the commit carries no change after the run; QA re-runs only when that evidence is missing, stale, or doubtful. QA still runs `scripts/check-settings-noise.ps1 -Commit <sha>`.
- **Once per feature or release candidate:** the Windows test player (`-StandaloneWindowsPlayer`), emulator or phone journeys, and `scripts/test-art-pipeline.ps1` when art-pipeline paths changed. Performance runs follow their declared workload.
- Docs-only changes need no Unity run.
- Gameplay and economy rules require Edit Mode tests. Scene, prefab, UI, input, save/load, and runtime integration require Play Mode tests when the behavior cannot be proven below the engine boundary.

## Questions to the owner

The owner is a game-design decision maker, not an art, graphics, or engine specialist (owner decision 2026-12-11). This applies to `$speckit-clarify`, `$speckit-learn-clarify`, and every other question an agent puts to the owner.

- Ask the owner only about vision, game feel, taste, scope, cost or licensing, and decisions that are hard to reverse.
- Decide expert questions yourself with the recommended default: for example texel density, color space, compression, LOD, shader parameters, import settings, or pipeline details. Record each one in the spec under `Agent-decided defaults`, with a one-line reason, so the owner can veto it later. Specialist review gates still apply to these decisions.
- When an art or visual question must go to the owner, phrase it in plain language without jargon and show 2–3 visual options (images, mockups, or screenshots) to choose from.

### Mockups before building

The owner wants to see what will be built before days of implementation go into it (owner decision 2026-12-11).

- For every feature with player-visible UI, visuals, world layout, or changes to the core loop, show the owner cheap mockups before `$speckit-plan`: 2–3 variants as a static HTML/SVG mockup, an annotated screenshot or paint-over of the current game, or a concept image. Choose whichever medium is fastest, and spend hours on mockups, not days.
- The owner picks a variant or asks for changes. Store the approved mockup under `specs/<feature>/mockups/` and reference it from `spec.md`; the plan and the UI/UX and Art reviews measure the result against it.
- Show an early look during implementation too: after the first playable or visible slice, send the owner a screenshot or short clip before building out the rest.

## Shared workstation resources

The workstation has one Unity editor slot, one Android emulator (`emulator-5554`) and one GPU. Sessions and MAQA workers that used them in parallel corrupted each other's evidence. Unity CLI runs and builds whose active build target is Android also end with "Killing ADB server", which takes the emulator offline. All three resources (`unity`, `emulator`, `gpu`) are therefore leased through `scripts/resource-lease.ps1`. A lease is an atomically created file in the Git common directory, so every worktree and session of this clone sees it.

- Before any Unity editor session, Unity CLI test run or build, emulator/`adb` work, or GPU work (ComfyUI generation, Blender renders), acquire the resource: `-Acquire -Resource unity|emulator|gpu -Owner <issue-n or session name> -Purpose <text> -TtlMinutes <n>`. When a Unity run may have Android as its active target, which is true for any worktree whose `Library/` came from an Android build, acquire both resources in one call: `-Resource unity,emulator`.
- Exit code 2 means another owner holds the resource. Wait, or ask that holder; never delete a live lease or take it over. An expired lease counts as free, and the takeover is reported. A lease owned by `issue-<n>` whose Issue GitHub reports as closed counts as stale and free the same way, because MAQA closes an Issue only after its merge; the script checks this itself (owner decision 2026-10-10), and a failed lookup keeps the lease live.
- Release as soon as the work ends: `-Release -Resource ... -Owner ...`. Acquiring again as the same owner renews the lease. Use `-Status` to see who holds what.
- In the MAQA lane, the parent acquires the leases a dispatched Issue needs, with owner `issue-<n>`, before the `SPAWN`. The parent releases them after QA and merge, or when the Issue is blocked. GitHub labels `resource:unity`, `resource:emulator` and `resource:gpu` mark which Issues need which lease; the labels are part of the MAQA label bootstrap. Issues without these labels, such as plain-C# domain work or documentation, may run in parallel.
- `gpu` covers ComfyUI generation and Blender renders. The parent acquires it per Issue labeled `resource:gpu` with owner `issue-<n>` before the `SPAWN`. An interactive Blender MCP or ComfyUI session acquires it itself under its session name and releases it when the work ends. The performance runs B1, B2, B3 and the emulator FPS runs hold `gpu` together with `unity,emulator` (`-Resource unity,emulator,gpu`), because GPU load from another session distorts frame timings.
- The physical Pixel 11 Pro phone is covered by the `emulator` lease because it shares the host's single adb server; when the emulator and the phone are both attached, every adb or journey run passes `-Serial` (the phone's serial for phone runs, `emulator-5554` for emulator runs), and phone performance runs hold `unity,emulator,gpu`.
- `scripts/android-emulator-journey.ps1` acquires the emulator lease for its run with `-LeaseOwner`. It renews a lease its owner already holds and stops before any `adb` call when someone else holds it.

## Unity architecture and asset rules

- Unity `6000.6.0f1` is pinned in `ProjectSettings/ProjectVersion.txt`. A version change requires an explicit plan and compatibility verification.
- Prefer `Assets/Scripts/Domain/`, `Simulation/`, `Application/`, `Presentation/`, and `Persistence/` as responsibility boundaries when the feature plan confirms they fit. Domain and simulation assemblies must remain independently testable without scenes.
- MonoBehaviours, views, input handlers, animation events, and editor tooling must delegate gameplay decisions to application/domain operations.
- ScriptableObjects may hold authored definitions and tuning data; mutable runtime state must have an explicit owner and must not silently mutate source assets.
- Commit `Assets/` with every required `.meta` file, `Packages/manifest.json`, `Packages/packages-lock.json`, and `ProjectSettings/`. Never edit or commit generated `Library/`, `Temp/`, `Logs/`, `Obj/`, or `UserSettings/`.
- Scene, prefab, material, animation, and importer changes must be made through Unity tooling where practical and reviewed for unintended serialized changes. Scene and prefab YAML is never hand-edited; a one-time serialization migration from a Unity re-save is accepted and reported.
- Unity builds and test runs re-serialize known noise into `ProjectSettings/`: empty iOS icon slots, an explicit Standalone managed code variant, an automatic Graphics API entry, a leaked GLES3 override, and Enter Play Mode options. `scripts/check-settings-noise.ps1` detects each signature a change introduces. The `.githooks/pre-commit` hook runs it on staged changes; enable the hook once per clone with `scripts/install-git-hooks.ps1`. MAQA QA also runs it with `-Commit <sha>` on the exact assignment commit, because a worker may commit without the hook. Commit a deliberate change to one of these settings only with `IDLEFACTORY_ALLOW_SETTINGS_NOISE=1` and a recorded decision.
- The feature-end Windows test-player command is `scripts/test-unity.ps1 -StandaloneWindowsPlayer`. It explicitly passes `-buildTarget win64` and runs only Play Mode tests tagged `[Category("StandalonePlayer")]`. A run on this host logged `Killing ADB server` at shutdown despite the Windows target, so until proven otherwise acquire both `unity,emulator` leases; the test does not launch or use an emulator.
- Generated visual or audio files must record source/provenance, license, generator/workflow version, transformation steps, and the approved brief. They are not production-ready until specialist review and Unity integration checks pass.

## Feature end and knowledge

- Query the wiki before specifying (the mandatory `before_specify` hook `speckit.wiki.query`) and carry cited pages and gaps into the spec. Every delegated assignment names its relevant `wiki/pages/<page>.md` paths, or "none relevant".
- After the feature's last story is merged, the parent runs, once per feature: `scripts/maqa-sync-task-checkboxes.ps1 -TasksFile specs/<feature>/tasks.md` (MAQA lane only), `$speckit-wiki-ingest specs/<feature>`, `$speckit-wiki-lint`, then `scripts/check-after-implement-hooks.ps1 -FeatureDir specs/<feature>`, then `$speckit-converge`. A failed gate blocks convergence. Both `after_implement` hooks are registered as optional so `$speckit-implement` does not run them after every story; decline them until the last story.
- `$speckit-learn-review` and `learn.md` are optional and run only when the owner asks for them.
- Keep the approved Art Bible, asset briefs, provenance, performance budgets, and import conventions in versioned artifacts. Freeze versioned Art Bible rules before producing an asset family; a style change needs a new approved version and a migration decision.
- Run Atlas Storybook at milestones only.
- The GitHub Project #4 board mirror and the per-merge stale-worktree report are no longer part of the process. `scripts/maqa-board-mirror.ps1` and `scripts/maqa-stale-worktrees.ps1` remain available for manual use.

## Completion gate

A feature is complete when its acceptance criteria pass; the full Edit Mode and Play Mode suites pass on the final commit; the Windows test player passes once for the feature; the Unity console has no relevant errors; QA passed on each story's committed result; convergence reports no remaining work; and the parent verifies the final repository state. Player-visible work also needs independent UI/UX acceptance against the approved mockup, covering accessibility, supported screen classes, and empty and error states; visual or audio work needs the applicable Art, Audio, and Technical Art evidence; performance-sensitive work needs measured results against its declared workload and target. The feature's implementation knowledge is ingested into the wiki and the knowledge gate passes.
