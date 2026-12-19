# WP-J: Production Asset Pipeline (Consolidated Reference)

Date: 2026-12-19  
Audience: Human developers, technical artists, and future AI agents.

## 1. Separation of Concerns (Binding Rule)
- **Gameplay & Economy Authority:** `Assets/IdleFactory/Content/*.json` (recipes, rates, costs, unlocks, research, balance). Zero visual settings live here.
- **Visual Asset Authority:** `art-source/` (Blender source & generation scripts), `tools/art-pipeline/` (deterministic checks & provenance), and `Assets/IdleFactory/Art/**` (imported Unity assets & catalog bindings).
- **No DevTools Leakage:** Experimental assets stay under `Assets/IdleFactory/DevTools/**` (`IDLEFACTORY_DEV`). Release builds are verified via `scripts/check-release-build.ps1`.

## 2. Step-by-Step Machine Creation Pipeline
1. **Modeling & Geometry (Blender 5.2.1):**
   - Bevelled, chunky industrial silhouettes matching the approved family identity (Miner, Smelter, Press, Assembler, Depot).
   - Controlled asymmetry, curved pipes/connections, readable at small portrait zoom.
   - Author **LOD0** (close-up/inspection) and **LOD1** (default portrait zoom for dense factories; target ~40–55 % triangle reduction).
   - Pivot at **plinth bottom center** (`Y=0`), uniform scale `1 unit = 1 meter`, facing consistent with the cutaway isometric camera.
2. **Textures & Baked Detail (`bake_r1` / `bake_pools`):**
   - Offline-bake AO, curvature wear, soft relief, and emission into the compact `X4Baked` 2-texture layout (Albedo+Emission / Packed Mask).
   - Store provenance JSON (source file, tool version, parameters, input/output SHA-256 hashes, license) alongside every baked output.
3. **Materials:**
   - Use the shared production baked shader (no per-machine custom shader graphs).
   - No runtime `new Material(...)` calls. World/faction tints use shared materials or material property blocks.
4. **Animation:**
   - Author purposeful, recipe-faithful production loops on the shared animation clock (`balanced` intensity, 3 bounded throughput levels).
   - Respect `reducedMotion` from the separate local display-preferences store (never stored in gameplay save).
   - Validate **GPU cost** (should remain ~0 ms delta) and **CPU cost** (target p99 ≤ 0.25 ms, 0 recurring GC allocations).
5. **Blob Shadows & Lighting:**
   - Pair every machine plinth with one soft projected blob-shadow quad (`X4Blob`).
   - Do **not** enable dynamic real-time hard shadows on default mobile profiles.
   - Add warm work-light pools as clipped analytic decals on floor/walls rather than per-pixel point lights.
6. **Prefab & Grid Integration:**
   - Pre-build build-out stages (0 / 10 / 25 / 50) as toggleable child groups inside the machine prefab.
   - Keep tap target aligned to the full bay cell (≥ 44 pt / 7 mm physical rule on touch profiles).
   - Attach state-cue anchor above the machine (shape-coded, never color-only, never occluding neighbors).
7. **Automated Validation:**
   - Run `powershell -NoProfile -File scripts/test-art-pipeline.ps1` (must exit `0`; `885/885` baseline).
   - Run Unity Edit Mode & Play Mode tests + `scripts/check-settings-noise.ps1`.
   - Record before/after still captures on mobile portrait aspect ratios (`1080×2410` / `390×844` / `360×640`).

## 3. Adding a New World (Post-F007)
- Duplicate the world lighting/palette profile (key/ambient/pool colors, sky/backdrop, floor/wall baked textures).
- Keep all machine shaders identical; swap only textures and palette parameters.
- Author mega-project stages as modular background/landmark prefabs outside the active simulation grid.

## 4. Reference Budgets
- Default mobile GPU budget: **≤ 3.5 ms** mean at 60 FPS (current 2M: **3.22 ms** ✅; 12M LOD1: **3.84 ms** — see WP-D/DOD-08).
- Animation CPU target: **p99 ≤ 0.25 ms**, **0 B/frame** recurring GC allocations (probe pending on device, WP-F).
- Frame pacing: **60 FPS** target on Pixel 11 Pro reference device.
