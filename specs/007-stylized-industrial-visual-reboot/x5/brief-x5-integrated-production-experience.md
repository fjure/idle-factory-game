# F007-X5 – Integrated Production Experience & Premium Soft Stylized Industrial

## 1. Context and owner feedback

Review and continue the current F007 work across the following branches:

| Branch | Reviewed commit |
|---|---|
| `claude/f007-x-holistic-exploration` | `41a65f04` |
| `claude/f007-x3-slice` | `fc9770af` |
| `claude/f007-t700-portrait` | `1746095e` |
| `claude/f007-x4-art` | `0ccd63de` |

Inspect the latest commits and any newly available physical-device builds, recordings and performance measurements before starting.

The X4 art-quality exploration represents a substantial improvement over the previous iterations.

The fundamental concern regarding angular, artificial and primitive-looking assets has been addressed convincingly in the representative X4 assets.

The next objective is to combine the strongest results into a coherent, playable mobile game.

Do not restart the entire visual exploration. However, no individual design or implementation decision is immutable if a materially better solution becomes apparent.

## 2. Preferred design decisions

Proceed with the following preferred directions:

- Art Direction: Premium Soft Stylized Industrial.
- Geometry and modelling: X4 asset-quality standard.
- Rendering: Soft Stylized with selected PBR material characteristics.
- World composition: X3.1 production-first industrial cutaway factory.
- Camera: Adaptive portrait camera with zoom and scrolling.
- Animation: Purposeful industrial production cycles based on D2/X3.1.
- UI/UX: U4 Industrial Command, substantially refined.
- Gameplay: Existing authoritative Core simulation.
- Orientation: Portrait-only.
- Progression: Architectural factory growth, machine build stages and persistent technological prestige eras.

These decisions approve the direction for further development, not final production acceptance.

## 3. Branch consolidation and integration strategy

Inspect the relationships, dependencies and differences between the four branches.

Develop a coordinated integration strategy that:

- Preserves successful X3.1 performance optimizations.
- Integrates the X4 graphics foundation.
- Integrates T700 portrait-only changes.
- Preserves existing gameplay and simulation semantics.
- Resolves conflicting specifications and implementation decisions.
- Avoids duplicate animation, camera and UI systems.
- Maintains reproducible asset generation.
- Preserves existing Git and SDD workflows.

Do not blindly merge large branches or promote DevTools experiments into production.

Distinguish between reusable production components, experimental code and temporary evidence-generation tooling.

Define dependency-ordered work packages and appropriate integration checkpoints.

## 4. V01 – Establish the new visual quality standard

Use X4 Soft Stylized as the preferred rendering direction.

Preserve the qualities demonstrated by the new Miner and Smelter:

- Rounded and bevelled edges.
- Cohesive machine bodies.
- Natural geometric transitions.
- Curved pipes and mechanical connections.
- Credible industrial proportions.
- Controlled asymmetry.
- Sophisticated material definition.
- Subtle wear and surface imperfections.
- Soft lighting transitions.
- Convincing contact shadows.

Incorporate selected PBR characteristics where they improve material readability, particularly for steel, iron, painted metal and mechanical components.

Avoid making the entire scene darker or excessively realistic.

Correct remaining overexposure on bright surfaces, windows and machine housings.

Evaluate a more differentiated lighting setup:

- Soft neutral environmental light.
- Warm industrial work lights.
- Local production-related emissive effects.
- Slightly cooler shadows.
- Controlled material highlights.

The visual target is a warm, natural, characterful industrial miniature world.

Avoid generic low-poly aesthetics, hard toon shading, excessive geometric simplicity and photorealism.

## 5. Asset pipeline and machine identity

The X4 exploration demonstrates that procedural asset generation can produce substantially better results.

Continue improving the pipeline rather than replacing it without evidence.

However, reproducibility and automation must never take precedence over artistic quality.

Allow handcrafted refinements, hybrid workflows and commercially usable external assets where justified.

Establish an asset-quality reference covering:

- Silhouette.
- Proportions.
- Geometry.
- Bevel quality.
- Material definition.
- Texture resolution.
- Surface variation.
- Animation-ready geometry.
- LOD quality.
- Mobile readability.
- Performance cost.

Strengthen the individual character of every machine family.

### Miner

Heavy, powerful and mechanically convincing.

The current X4 Miner is visually improved but still appears somewhat lightweight. Explore more substantial structural supports, industrial machinery and convincing extraction mechanisms.

### Smelter

Massive, hot and energetic.

Preserve the strong X4 silhouette while improving visible material processing and industrial activity.

### Press

A powerful steel construction with recognizable mechanical force, hydraulics and workpiece transformation.

### Assembler

A sophisticated precision machine with recognizable robotic or mechanical assembly processes.

### Depot

A substantial industrial storage facility with visible automation, storage machinery and meaningful inventory-state representation.

Do not create all machines by recombining the same generic shapes.

Each family must remain recognizable from its silhouette and movement.

## 6. V02 – Adaptive portrait camera

The game is exclusively portrait-oriented.

Do not reintroduce landscape-specific layouts, assets or camera requirements.

Improve the camera for different factory sizes.

The current small-factory framing leaves too much unused ground and gives excessive visual weight to neighbouring buildings.

Explore factory-size-dependent default framing:

- Early factory: close, intimate and machine-focused.
- Intermediate factory: gradually expanded framing.
- Advanced factory: explorable industrial complex with scrolling and zoom.
- Optional overview: a zoomed-out representation of the complete factory.

Displaying every machine simultaneously is not a mandatory requirement.

Prioritize:

- Machine size.
- Animation visibility.
- Touch interaction.
- Spatial depth.
- Efficient vertical screen utilization.
- Readable production activity.
- Smooth camera navigation.

Preserve player-selected camera positions where appropriate.

Camera adjustments must never reset or modify authoritative gameplay state.

Support different portrait aspect ratios, safe areas and increased text sizes.

## 7. V03 and V06 – Living industrial environment

Transfer the X4 asset quality to the complete industrial environment.

The current X4 hall section is a substantial improvement but still appears somewhat sterile.

Develop a believable operational factory through carefully selected details:

- Industrial structural supports.
- Maintenance infrastructure.
- Tool storage.
- Electrical installations.
- Curved and connected pipe systems.
- Material storage.
- Industrial measuring instruments.
- Subtle floor wear.
- Oil and dust variation.
- Ventilation systems.
- Operational lighting.
- Cranes and other recognizable industrial hero elements.

Do not simply populate the environment with additional generic geometric objects.

Prefer fewer, high-quality details with a clear visual purpose.

The environment must support the machines rather than compete with them.

Maintain the production-first composition established by X3.1.

Redesign the presentation of locked and future construction areas. Avoid isolated metal plates that appear disconnected from the factory.

Explore visually convincing expansion areas, construction preparations, closed hall sections and developing infrastructure.

Do not imply physical conveyor logistics while the game uses a global inventory.

## 8. Architectural growth and technological prestige

Preserve three independent visual progression dimensions:

1. Factory growth within a run.
2. Individual machine build stages.
3. Persistent technological prestige progression.

The factory should evolve architecturally rather than simply become longer.

Every factory stage must look intentionally designed and visually complete.

The early factory must be particularly attractive because it defines the player's first impression.

Complete the missing environment representations for factory levels 2–4.

Retain the four preferred technological eras:

- Mechanical industry.
- Electrification.
- Automation.
- Precision manufacturing.

Improve their differentiation through actual technological characteristics, not merely recolouring.

Evaluate era-specific:

- Machine geometry.
- Mechanical components.
- Production animations.
- Materials.
- Energy infrastructure.
- Lighting.
- Depot technology.
- Architectural details.

A small factory after several prestige cycles should look technologically more advanced than a newly started T0 factory.

Preserve unlimited prestige cycles after the final visual era.

Research resets during prestige. Items and designated permanent meta-progression survive according to the authoritative gameplay specification.

Validate the real prestige workflow, not exclusively a development stepper that changes the era.

## 9. A01–A08 – Purposeful production animations

Transfer the existing D2/X3.1 animation architecture to the new X4 geometry.

The current X4 art spike contains basic moving components. This is sufficient for an art study but not the final animation implementation.

Implement complete, recognizable industrial production cycles for every machine family.

Examples:

- Miner: extraction, drilling, hydraulic movement and material handling.
- Smelter: charging, heating, melting, tapping and cooling.
- Press: positioning, pressing, forming and releasing a workpiece.
- Assembler: grabbing, positioning, processing and assembly.
- Depot: intake, lifting, transferring and storing representative materials.

These are artistic suggestions, not immutable animation sequences.

The production process must be visually understandable at normal smartphone viewing size.

Do not rely exclusively on:

- Simple rotation.
- Repetitive oscillation.
- Scaling effects.
- Emissive pulses.
- Generic particles.

Use the actual machine geometry and visible material transformation.

Preserve the separation between presentation and authoritative simulation.

Machine activity must follow actual operating states, including running, paused, missing input, waiting, disabled and full storage.

Keep animation speed independent from unbounded economic production-rate increases.

Preserve Full, Reduced and Off motion semantics.

Maintain data-driven, validated animation definitions that can be edited by human developers and AI agents.

## 10. V08 – Fundamental UI/UX redesign

Treat the UI as an equally important part of the visual reboot.

The X3.1 Unity dock provides a good technical foundation, but its appearance remains development-oriented.

It does not yet demonstrate the intended U4 Industrial Command identity.

Do not merely recolour the existing rectangular panels.

Develop a coherent premium industrial interface that visually belongs to the new X4 world.

Reconsider:

- Resource indicators.
- Production-rate displays.
- Bottom navigation.
- Machine selection.
- Machine control panels.
- Upgrade interactions.
- Bulk buying.
- Inventory.
- Research.
- Contracts.
- Items.
- Industry and prestige.
- Settings.
- Notifications.
- Goal progression.
- Warning indicators.
- Typography.
- Icons.
- Buttons and panels.
- UI transitions.

Preserve the strongest interaction improvements from X3.1:

- Adaptive machine dock placement.
- Selected-machine visibility.
- Accessible touch targets.
- Complete information access at 200% text size.
- Bulk purchasing.
- Predictable hold-to-buy behaviour.
- Contextual machine information.

Redesign the existing large, pixelated warning indicators.

They should remain clearly recognizable without visually dominating the machines.

Explore a coherent custom icon system and more sophisticated industrial status indicators.

The interface must feel like a commercially polished game, not a Unity development tool or a conventional mobile dashboard.

V08 must have its own implementation workstream and acceptance criteria.

## 11. Complete representative player flows

The integrated slice must demonstrate actual gameplay rather than isolated visual showcases.

Implement representative flows using the authoritative Core systems:

- Start a new factory.
- Observe production.
- Select a machine.
- Purchase upgrades.
- Purchase multiple upgrades.
- Reach a machine build-stage milestone.
- Build a new machine.
- Resolve production shortages.
- Inspect and manage inventory.
- Expand the factory.
- Purchase research.
- Observe actual research effects.
- Execute prestige.
- Observe the persistent technological transformation after prestige.

Validate research behaviour end to end to close X3-09.

Validate the actual prestige flow, including reset and persistence semantics.

Verify all earlier X3-01–X3-09 findings against the integrated implementation.

Do not mark findings as resolved exclusively because a corresponding mockup or pure presentation rule exists.

## 12. Game feel, audio and haptics

Continue developing a coherent feedback system for production and progression.

Include representative feedback for:

- Machine operation.
- Successful purchases.
- Bulk purchases.
- Machine-stage transitions.
- Construction.
- Factory expansion.
- Research completion.
- Contract completion.
- Item use.
- Overdrive.
- Prestige.
- Offline return.

Explore industrial sound effects, layered factory ambience and optional haptic feedback.

Avoid playing a large number of competing audio loops.

Frequent interactions should remain quick and unobtrusive.

Rare progression milestones should feel increasingly rewarding.

Bulk purchases must coalesce redundant feedback.

No visual, audio or haptic effect may delay authoritative gameplay or block interaction unnecessarily.

Provide independent accessibility settings for motion, audio and haptics.

## 13. Mobile performance – X4 scalability gate

The current X4 geometry is approximately 10–15 times more complex than the corresponding X3 machine geometry.

The current art slice contains approximately 82,000 LOD0 triangles and only two machine families.

Do not assume that the full factory meets its performance budget based on this small scene.

Before beginning full-scale asset production, establish a representative X4 scalability benchmark.

Reuse or instantiate existing X4 assets where necessary to simulate realistic factory density.

### Required scenarios

| Scenario | Purpose |
|---|---|
| 2 X4 machines | Establish the new graphics baseline |
| 6 X4 machines | Intermediate factory |
| 12 X4 machines | Fully populated factory |
| 12 machines with LOD | Validate LOD effectiveness |
| Different shadow configurations | Isolate shadow costs |
| Soft Stylized vs. PBR | Compare rendering costs |
| Full production animations | Measure runtime animation cost |
| Complete representative UI | Measure integrated presentation |
| Sustained operation | Thermal and frame-pacing validation |

Measure individual rendering features before drawing conclusions about the combined cost.

Investigate:

- Triangle counts.
- Active renderer counts.
- Draw calls.
- SetPass calls.
- Shadow-map costs.
- Additional light costs.
- Texture memory.
- Shader complexity.
- LOD transitions.
- CPU animation evaluation.
- Garbage collection.
- Frame-time percentiles.
- Thermal behaviour.

Evaluate:

- Geometry optimization.
- Screen-size-dependent bevel complexity.
- Normal-map replacement for small geometric details.
- Texture atlases.
- Shared materials.
- GPU instancing where appropriate.
- SRP Batcher compatibility.
- Baked static environmental details.
- Selective real-time shadows.
- Shadow distance and resolution.
- Local light budgets.

Do not compromise the newly achieved visual quality through premature optimization.

Measure first, identify the actual bottlenecks and then optimize.

## 14. Performance acceptance criteria

Preserve the established performance objectives:

- Average GPU time within 3.5 ms.
- Stable 60 FPS target.
- Existing GPU percentile budgets.
- Existing memory budgets.
- Zero recurring allocations from presentation update logic.
- Animation CPU p99 within the established 0.25 ms budget.
- Sustainable thermal behaviour.

Preserve the X3.1 improvements:

- Approximately five SetPass calls in the measured X3.1 baseline.
- Zero measured slice-update allocations.
- Substantially reduced overall frame allocations.
- Shared material handling instead of unnecessary MaterialPropertyBlocks.

These baseline values are comparison references, not a requirement to achieve exactly five SetPass calls with a more sophisticated rendering architecture.

Investigate the unresolved intermittent 33–50 ms frames.

Do not dismiss them as platform-related without sufficient evidence.

Perform repeated comparable measurements and a sustained test of at least ten minutes.

Use Perfetto GPU work-period measurements where supported. Do not rely exclusively on previously unreliable FrameTimingManager GPU counters.

Record device conditions, thermal state, charging status, build configuration and commit identifiers.

Use the currently running physical-device builds and newly available evidence as inputs.

If device access is temporarily unavailable, continue independent work and explicitly record the blocked validation.

Never invent or extrapolate measurements as verified results.

## 15. T700 – Complete portrait-only integration

Integrate the T700 changes into the combined development state.

Verify:

- Application orientation is locked to portrait.
- No landscape-specific player layouts remain.
- Portrait smartphones and tablets remain supported.
- Safe-area and text-scaling behaviour remain correct.
- Gameplay state survives relevant configuration changes.
- Existing portrait functionality is preserved.

Run the complete relevant regression suites on the final integrated commit.

The previously reported affected-class test passes are not a substitute for a complete final regression run.

Document pre-existing failures separately and establish follow-up work where required.

Do not silently remove tests that cover still-relevant behaviour.

## 16. Integrated Unity vertical slice

Deliver an integrated Unity vertical slice combining:

- X4-quality machines.
- X4-quality environment.
- Soft Stylized rendering.
- Adaptive portrait camera.
- Purposeful production animations.
- Actual simulation-driven states.
- Representative factory growth.
- Machine build-stage progression.
- Technological prestige progression.
- Refined U4 interface.
- Representative game feel.
- Audio and haptic feedback.

Use at least an early and a densely developed factory state.

The slice must allow the owner to assess the complete experience rather than individual components in isolation.

Clearly distinguish production-ready components from experimental implementation.

Do not claim production readiness merely because the integrated prototype runs successfully.

## 17. Evidence and independent review

Provide an updated owner review page containing:

- Previous X3 versus integrated X5 comparisons.
- X4 geometry and rendering refinements.
- Actual Unity screenshots.
- Physical-device screenshots.
- Default-zoom machine animation recordings.
- Representative player-flow recordings.
- Early, intermediate and advanced factory states.
- Prestige reset and technological progression.
- Refined UI/UX.
- Performance comparisons.
- Scalability measurements.
- Regression-test results.
- Known limitations.
- Remaining owner decisions.

Provide both close-up and actual phone-scale evidence.

Request independent reviews covering:

- Art Direction.
- Asset Quality.
- Technical Art.
- Animation.
- Mobile UX.
- UI Design.
- Game Design.
- Game Feel.
- Accessibility.
- Architecture.
- Performance.

Reviewers must challenge the result rather than merely confirm implementation completeness.

Preserve traceability to V01–V08, A01–A08, X3-01–X3-09 and all subsequent owner decisions.

Update the existing specifications, tasks, Art Bible and architecture documentation without creating unnecessary duplicate artifacts.

## 18. Approval gates

Use the following implementation checkpoints.

### Gate A – Integration and scalability

- Consolidated implementation strategy.
- T700 integration.
- Final X4 device measurements.
- Representative dense-factory scalability benchmark.
- Identified performance bottlenecks and proposed solutions.

### Gate B – Integrated visual experience

- X4-quality representative machine families.
- Refined industrial environment.
- Adaptive camera.
- Purposeful animations.
- Premium U4 interface.
- Representative gameplay flows.

### Gate C – Quality and validation

- Integrated physical-device measurements.
- Complete relevant regression testing.
- Independent reviews.
- Updated traceability.
- Resolution or explicit acceptance of remaining findings.

### Gate D – Owner acceptance

Present the integrated experience for owner approval before declaring the visual reboot complete.

Do not freeze the final Art Bible or begin unrestricted mass production of all asset variants before the scalability risks have been sufficiently addressed.

Independent UI, animation and architecture work may continue in parallel.

## 19. Final objective

The game must feel like a living, growing industrial miniature world.

The player should enjoy observing the factory even when not actively interacting with it.

Machines should appear powerful, purposeful and characterful.

The environment should feel industrial, warm and believable.

Progression should be visually rewarding.

The UI should be intuitive, cohesive and commercially polished.

Combine:

- The graphics quality of X4.
- The production-first composition of X3.1.
- The technical performance improvements of X3.1.
- The purposeful animation principles of D2.
- The interaction concepts of U4.
- The portrait-only focus of T700.

The target is a commercially competitive premium mobile Idle Factory Game, not a collection of successful technical demonstrations.

Continue challenging individual decisions where justified, but avoid unnecessary repetition of successful exploration.

Prioritize the quality of the integrated player experience.
