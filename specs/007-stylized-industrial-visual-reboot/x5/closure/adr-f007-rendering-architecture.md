# F007 Rendering Architecture Decision Records (WP-C)

Status: **Proposed Lock (awaiting owner visual sign-off DOD-05 and 12-machine GPU budget decision DOD-08)**  
Date: 2026-12-19  
Evidence base: Pixel Segment 1 (`x5/perf/seg1/README.md`), Pixel Segment 2 (`x5/perf/seg2/README.md`), T700 Run 2 (`w/t700m` @ `85bea29a`).

## Summary Matrix

| Area | Locked Direction | Evidence | Status |
|---|---|---|---|
| Lighting | **Baked Lighting** (`X4Baked`, AO/curvature/relief baked offline; analytic light-pool decals) | Seg 2: `R1` 2.98 ms vs `A-bare` 3.83 ms; `R1-R2` 3.18 ms vs `B` 6.22 ms (−49 %) | Proposed Lock |
| Machine Shadows | **Blob Shadows** (soft projected contact quads under plinths) | Seg 2: `R3-blob-m2` 3.22 ms vs `R3-shadow-m2` 3.47 ms; `m12` 3.99 ms vs 4.35 ms (−0.36 ms) | Proposed Lock |
| Dynamic Hard Shadows | **Off by default** (reserved only as optional high-tier/desktop profile) | Seg 2: +0.25–0.43 ms GPU cost over blobs, no pacing advantage | Proposed Lock |
| LOD | **Scalable LOD system** (LOD0 close/inspection, LOD1 at portrait default zoom for dense layouts) | Seg 2: `R3-blob-m12-lod1` 3.84 ms vs `m12` 3.99 ms (−0.15 ms) | Proposed Lock |
| Object Management | **Pre-built pools & toggle** for machines, VFX, decals, contact quads (no runtime `Instantiate`/`new Material`) | Eliminates hitch/rebuild pattern from F007 R1 (`T696`) | Proposed Lock |
| Machine Animation | **Retained** (purposeful production cycles, balanced intensity, 3 throughput levels) | Seg 2: **0.00 ms GPU delta** (`3.99` vs `4.00` vs `4.00` ms). CPU probe still required (WP-F) | Proposed Lock |
| MSAA 4× | **Rejected as production default** | Seg 2: `B-msaa4` 8.15 ms vs `B` 6.22 ms (+1.93 ms) | Locked |
| Render Scale | **Configurable quality parameter** (default `1.0`, optional fallback for lower tiers) | Seg 2: `B-rs085` 6.17 ms vs `B` 6.22 ms (−0.05 ms on shader-bound scene) | Proposed Lock |
| Orientation | **Portrait-Only** | T700 (`85bea29a`): Player Settings locked, landscape layouts removed, Windows Player 113/113 | Pending PR merge |
| Quality Profiles | **Extensible per device class** (e.g., Low / Balanced / High) | Allows future dynamic shadow/LOD/render-scale scaling without changing gameplay code | Proposed Lock |

## ADR-001: Baked Lighting & Analytic Pools over Real-Time Multi-Light PBR
- **Context:** On Pixel 11 Pro (GLES3, PowerVR), real-time per-pixel point lights cost ~0.5–0.6 ms each, and the full PBR-like surface shader alone exceeds the 3.5 ms budget (`A-bare` = 3.83 ms, `B-asmeasured` = 6.22 ms).
- **Decision:** Bake AO, curvature wear, soft relief and emission into a compact 2-texture surface setup (`X4Baked`) and represent warm work-light pools as clipped analytic decals on floor/walls plus subtle `_TopLight` lift.
- **Consequences:** Cuts 2-machine GPU cost from 6.22 ms to **3.18 ms**. Visual trade-off: static relief does not rotate with moving sub-parts and pools multiply rather than add irradiance — must be accepted visually in WP-B (`DOD-05`).

## ADR-002: Blob Shadows as Default Ground Contact
- **Context:** Hard main-light shadows at 1024 with tight frustum still add 0.25–0.43 ms over blob contact shadows and introduce extra shadow-caster rendering passes (54–108 casters at 12 machines).
- **Decision:** Use pre-built, soft blob contact quads (`X4Blob`) under machine plinths as the default mobile ground-contact method. Disable dynamic real-time hard shadows on default mobile profiles.
- **Consequences:** Saves ~0.36 ms at 12 machines and removes shadow-map pass overhead. Trade-off: no directional cast shadows on adjacent walls; acceptable for miniature cutaway readability unless owner vetoes in WP-B.

## ADR-003: Scalable LOD & Pool-First Runtime Lifecycle
- **Context:** Geometry reduction alone (LOD1) does not solve pixel-shading cost, but still saves **0.15 ms** at 12 machines and will matter much more at 25–200 machines (WP-E).
- **Decision:** Every production machine family ships with LOD0 (inspection/close-up) and LOD1 (dense/overview). Runtime visuals toggle pre-built pooled children rather than calling `Instantiate` or allocating `new Material`.
- **Consequences:** Deterministic memory footprint and reduced CPU/GPU spike risk during upgrades, stage swaps and factory growth.

## ADR-004: Portrait-Only Platform Target (T700)
- **Context:** Dual-orientation support multiplied UI layout debt, test matrix size, and camera dead-band compromises.
- **Decision:** Lock Android/iOS builds to Portrait-Only; remove landscape layouts and keep desktop window tests strictly portrait-ratio-compatible.
- **Consequences:** Enables closer machine-first framing (Variant C adaptive portrait camera) and halves UI surface maintenance.

## ADR-005: Isolation of Experimental Rendering Paths
- **Context:** `DevTools/SpikeX4` and `DevTools/SpikeD2` carry multiple comparison knobs (`full`, `bakedtoon`, `shadowfit`, `msaa4`, `rs085`, `pools0/8`).
- **Decision:** Keep experimental switches strictly inside `Assets/IdleFactory/DevTools/**` (define-guarded by `IDLEFACTORY_DEV`). They are **never** compiled into release builds (guarded by `scripts/check-release-build.ps1` and `LookProfileIsolationTests`). Production code receives only the locked path (`Baked + Analytic Pools + Blob Shadows + LOD + Quality Profile`).
- **Consequences:** Zero runtime branch complexity in release builds while preserving reproducible benchmark evidence on spike branches.
