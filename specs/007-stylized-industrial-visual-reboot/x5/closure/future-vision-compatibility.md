# WP-I: Future Vision Compatibility Assessment

Date: 2026-12-19  
Status: **Assessment complete — missing authoritative bible flagged**

## 1. Repository Bible Reconciliation (Gap Check)
The repository currently contains:
- `docs/world/world-bible-v0.1.md`, `world-bible-v0.2.md`, `world-bible-v0.3.md` (starter neutral industrial platform, dusk lighting mood).
- `docs/art/F004-art-bible-v1.md` (D24 pixel-art bible, superseded directionally by F007).

> **Explicit Gap / Deviation:** No committed World & Art Bible file in this repository yet documents **Cozy Industrial Retro-Futurism**, the **Founders** lore, the five **Mega Projects**, or the five **Factions & Reputation** identities listed in the F007 Closure Brief. These elements must be authored in a dedicated **World & Art Bible v2** document *before* F008+ world/content production begins (not inside F007).

## 2. Compatibility Matrix (F007 Architecture vs. Future Vision)

| Future Vision Element | Planned Scope (Post-F007) | Compatibility with Locked F007 Architecture | Required Extension Point (no speculative code now) |
|---|---|---|---|
| **5 Worlds & Mega Projects** (Grand Railway Terminal, Aurora Research Complex, Titan Forge, Resonance Core, Stellar Gateway) | World/region features | ✅ Compatible | Keep palette, ambient/key tint, sky/backdrop, floor material set, and landmark slot definitions **data-driven per world** (no hard-coded World 1 hex values in shaders). |
| **World-specific lighting & palettes** | World features | ✅ Compatible | Parameterize `_KeyColor`, `_AmbientColor`, `_PoolColor`, and baked floor/wall textures per scene/world profile. |
| **5 Factions & Reputation** (Iron Guild, Volt Institute, Archive, Meridian Company, Horizon Initiative) | Factions feature | ✅ Compatible | Support trim/accent texture swaps or small emblem decals via shared material property blocks (no duplicate shader graphs). |
| **Technological evolution & Founders tech** | Progression / Prestige eras | ✅ Compatible | Existing F007 rule: 4 visual eras (Mechanical → Electrification → Automation → Precision) via pre-built child meshes & baked variant atlases. |
| **Distinct machine upgrades / build-out stages** | Machine evolution | ✅ Compatible | Preserve `level 0 / 10 / 25 / 50` pre-built stage toggling (FR-027a); never mutate materials at runtime. |
| **Environmental storytelling** | World design | ✅ Compatible | Keep prop/cutaway geometry modular and separate from grid/simulation occupancy. |
| **Large growing factories (25–200 machines)** | Logistics / scaling features | ⚠️ **Needs WP-E data** | Current benchmark covers only 2–12 visible machines. WP-E matrix + spatial culling/LOD policy must precede 50–200-machine gameplay. |
| **Physical logistics (belts, splitters, mergers)** | Gameplay feature (post-F007) | ⚠️ **Simulation gap** | Core simulation currently uses one **global inventory**. Do not draw decorative belts until simulation tracks machine-to-machine flow. |

## 3. Hard-Coding Guards (F007 Rule)
- Gameplay config (`Assets/IdleFactory/Content/*.json`) owns recipes, rates, costs, unlocks, research, and balancing — **never** shader/material paths.
- Visual catalogs own sprite/mesh/material bindings keyed by domain IDs (`machineId`, `worldId`, `eraId`, `stageIndex`).
- No speculative faction/mega-project frameworks are added in F007.
