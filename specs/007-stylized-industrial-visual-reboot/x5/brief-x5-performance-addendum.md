# X5 Addendum – Updated X4 Performance Findings

The updated F007 review package dated 2026-12-18 contains the first physical-device performance results for the X4 graphics exploration.

## 1. Updated evidence

Reported Pixel 11 Pro results:

| Rendering configuration | Average GPU time |
|---|---:|
| X3.1 baseline | 2.6 ms |
| X4 Refined Toon | 5.5 ms |
| X4 Soft Stylized | 6.1 ms |
| X4 Stylized PBR | 6.3 ms |
| Established GPU budget | 3.5 ms |

All three X4 styles reportedly maintain 60 FPS.

However, every X4 rendering configuration substantially exceeds the established GPU budget.

The X4 measurements cover only two machines and a representative hall section.

These results do not demonstrate scalability to a complete factory.

The review package does not contain the underlying raw measurement data. Retrieve and inspect the actual device logs, profiling traces, build configuration and measurement protocol before drawing final technical conclusions.

Update the handoff documentation accordingly.

## 2. Art direction remains approved for exploration

Premium Soft Stylized Industrial remains the preferred visual direction.

Do not revert to the old X3 geometry or generic low-poly aesthetics as a first optimization measure.

Preserve:

- Rounded and bevelled geometry.
- Cohesive machine bodies.
- Natural geometric transitions.
- Convincing industrial proportions.
- Sophisticated materials.
- Warm industrial atmosphere.
- Visual depth.
- Convincing ground contact.
- Characterful machine silhouettes.

The objective is to preserve the achieved visual quality while substantially reducing rendering costs.

The current implementation of lighting, shaders, shadows and materials is not immutable.

## 3. Mandatory rendering-cost isolation

Before beginning full-scale production of additional machine families and asset variants, systematically isolate the X4 rendering costs.

Use identical geometry, camera framing, resolution, device conditions and Soft Stylized materials where appropriate.

Measure:

- New X4 geometry without dynamic shadows or additional lights.
- Directional-light shadows alone.
- Additional point lights alone.
- Combined shadows and additional lights.
- Different shadow-map resolutions.
- Hard versus soft shadows.
- Different shadow distances.
- Different additional-light counts.
- Normal-map sampling.
- ORM texture sampling.
- LOD0 versus LOD1.
- Material complexity.
- Renderer and draw-call overhead.

Do not assume that lighting is the dominant bottleneck without isolated measurements.

Report the individual costs and relevant interactions between rendering features.

## 4. Explore alternative lighting architectures

Evaluate approaches capable of preserving the visual quality of X4 within the mobile performance constraints.

Potential approaches include:

- Baked static environmental lighting.
- Baked ambient occlusion.
- Baked ground-light pools.
- Lightmapped architecture.
- Selective real-time shadows.
- Simplified shadow casters.
- Reduced shadow-map resolution.
- Dynamic machine-only shadows.
- Contact-shadow alternatives.
- Emissive production feedback.
- Prioritized dynamic lights.
- Hybrid static and dynamic lighting.

These are exploratory options, not mandatory implementation choices.

Select the final architecture based on measured performance and actual visual quality.

Do not remove convincing ground contact or spatial depth merely to achieve a lower GPU time.

## 5. Geometry and material optimization

Evaluate whether the increased X4 geometry complexity is appropriate at actual portrait smartphone scale.

Investigate:

- Screen-size-dependent bevel complexity.
- Simplified geometry for visually insignificant details.
- Normal-map replacement for small surface features.
- Optimized moving-part meshes.
- Improved LOD transitions.
- Shared textures and materials.
- Texture atlases.
- Texture compression.
- SRP Batcher compatibility.
- Renderer consolidation.
- GPU instancing where appropriate.

Preserve characteristic silhouettes and natural-looking geometric transitions.

Do not optimize exclusively for triangle counts.

Identify the actual device bottlenecks before selecting optimization techniques.

## 6. Scalability benchmark

After establishing an optimized X4 lighting and rendering configuration, repeat measurements with:

- Two X4 machines.
- Six X4 machines.
- Twelve X4 machines.
- Twelve machines with representative advanced build stages.
- Active machine animations.
- Representative environmental activity.
- Complete representative UI.
- Reduced-motion mode.

Existing X4 Miner and Smelter assets may be reused to simulate realistic factory density before all machine families are produced.

Evaluate sustained operation for at least ten minutes.

Use repeatable measurement protocols and Perfetto GPU work-period evidence where supported.

## 7. Mandatory production gate

Do not approve unrestricted asset production until the scalability risks have been sufficiently addressed.

The optimized representative factory must demonstrate:

- Average GPU time within the established 3.5 ms budget.
- Stable 60 FPS.
- Existing GPU percentile budgets.
- Acceptable thermal behaviour.
- Existing memory and allocation budgets.
- Acceptable animation CPU costs.
- Preserved X4 visual quality.

If the budget cannot be achieved without material visual degradation, present alternative rendering architectures and their measured quality/performance trade-offs for owner approval.

Do not silently relax the established performance budgets.

## 8. Independent work may continue

The graphics scalability gate must not unnecessarily block independent work on:

- V08 holistic UI/UX redesign.
- A01–A08 purposeful production animations.
- Adaptive portrait camera.
- T700 integration and regression testing.
- Gameplay-flow integration.
- Audio and haptic concepts.
- Data-driven configuration.
- Architecture and maintainability.

All other requirements of the previous F007-X5 prompt remain applicable.

The new objective is not to abandon the successful X4 art direction.

The objective is to make the new visual quality scalable, sustainable and suitable for the complete portrait-only mobile game.
