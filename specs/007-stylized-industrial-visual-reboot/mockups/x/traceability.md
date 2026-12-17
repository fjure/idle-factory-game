# F007 X — traceability matrix V01–V08, A01–A08 (2026-12-17)

Source briefs, both binding for traceability, neither binding for implementation details (owner brief "Holistic Visual Redesign", 2026-12-17, §2):

- **V-brief** — "D2 Conditional Approval and Visual Quality Refinement", recorded in `reviews/owner-checkpoints.md` § "T690 decision" (branch `claude/f007-r1-1-mockups-cc17d3`).
- **A-brief** — "Animation, Industrial Life & Game Feel", recorded in `d2-animation-proposal.md` (branch `claude/f007-d2-animation-5f9202`, not merged).
- **X-brief** — this round: fundamental redesigns of V03 and V08 are explicitly allowed; D2 is a starting point, not immutable.

**Note on a changed owner instruction.** The T690 decision said "Do not restart the visual redesign or introduce an unrelated D3 direction". The X-brief (2026-12-17, later) relaxes this: "Fundamental redesigns of individual visual and UX components are explicitly permitted and encouraged". This round therefore explores alternatives **per component** (composition, UI, animation, feedback) and keeps D2's machine geometry, light B and the D2 material language as the shared base. It proposes no new overall art direction ("D3").

## 1. Classification key

| Code | Meaning | Who may change it |
|---|---|---|
| **PV** | Product vision | owner only |
| **FR** | Functional requirement (what the player must be able to see or do) | owner approves; agents propose |
| **TC** | Technical constraint (budgets, architecture, semantics, constitution) | changes need a recorded decision |
| **PD** | Preferred design direction (owner taste, current favourite) | owner; open to a better alternative |
| **EX** | Exploratory concept (no commitment) | free to replace |
| **EI** | Existing implementation decision (spike, D2 builder, R1 code) | replaceable on merit; effort spent is not an argument |

## 2. Matrix

Status: ✅ evidenced · 🟡 partial / study only · ⛔ open · 🔄 reopened by the X-brief.
Evidence paths are relative to `specs/007-stylized-industrial-visual-reboot/`.

| ID | Requirement (short) | Class | Status | Evidence so far | Remaining work | Challenge / proposed improvement (this round) |
|---|---|---|---|---|---|---|
| **V01** | Lighting, colour, material presentation; Warm Industrial preferred | PD + TC (no photorealism, no bloom, mobile budget) | 🟡 Gate A done; owner prefers **B Warm Industrial** | `mockups/d2/unity-spike/gate-a/` sheets A/B/C/D, Pixel runs: B 2.42 ms GPU mean | Fix the observed **overexposure of machine surfaces**; colour fidelity vs Blender reference; contact shading under machines; lock B in Art Bible v2 (T667) | The overexposure comes from the stepped `Lift()` toon ramp plus swatch recalibration (README §2: "steps quantise"). Propose a **soft-shoulder ramp** (highlight band compressed above 0.85) and per-family albedo caps instead of lowering the key — keeps warmth, restores fidelity. Needs a Unity study, not a mockup. |
| **V02** | Camera composition, factory dominant, ~65 % coverage target | FR + EX (65 % is exploratory) | 🟡 F1 / F1L proposed: 53.8 % / 56.2 % | `gate-a/README.md` §3, `metrics-editor.json` | 65 % unreachable with the square 3×4 layout; full-factory S3 validation; occlusion at S3 (0.85 m into the row behind) | **Reopened with V03**: coverage is a layout problem, not a camera problem. `composition.html` compares four layouts on a tile-bounding-box basis. Those figures are **relative only**; they are not comparable with the 54 % machine-only F1 figure (reviews M1). A taller-than-wide arrangement (C1 with the depot below, C3 stacked pads) is the most promising route; C4 measured lowest. Coverage is re-measured in Unity on one basis: machine silhouette pixels / HUD-free area, with the chosen UI's HUD. Bay-based selection alone is not accepted as the occlusion answer (X-brief §10) → stagger rows or increase pitch for S3. |
| **V03** | Living factory, production readable at default zoom, states distinguishable, no fake logistics, reduced motion | FR + TC (FR-024, FR-031) + 🔄 now a **major design workstream** | 🔄 animation studies exist (A01–A08); composition never explored | Animation branch: device clips `mockups/d2/animation/device/*.mp4`; owner: "at phone size the operating and reduced-motion factory look almost the same" | Choose a composition (layout, scale, depot, rows, architecture, growth); prove motion readability at default zoom (SC-015 proposed) | `composition.html`: four compositions (Refined Diorama, Living Production Hall, Modular Complex, Portrait Vertical Factory) with measured coverage, machine size, occlusion. `motion.html`: stronger purposeful cycles with visible material change and a phone-size honesty check. |
| **V04** | Utility infrastructure must not read as conveyors | TC (FR-024, global inventory) | ✅ in D2 builders (covered trenches) | merge `61e7c454` "V04 utility trenches" | Keep the rule in every new composition | All four compositions route utilities **only to the depot** (or hub); none links machine to machine. C3's radial ducts make the "everything feeds the depot" idea explicit, which also explains the global inventory visually. |
| **V05** | Warm local light at running machines, ≤ 4 lights or cheaper | PD + TC | 🟡 measured: pools +0.10 ms, lights +0.15 ms, both +0.20 ms | `gate-a/sheet-local-light.png`, `gate-a/pixel/runs.txt` | Decide lights vs pools vs both; lamp intensity vs toon steps | Recommend **pools for every running hot machine + max 2 real lights on the selected/most important machines**; pools are the only option that warms the floor; a real light on the selected machine doubles as selection feedback. Pools pulse with the production cycle (motion page). |
| **V06** | Environment refinement (platforms, vents, pipes, railings, markings, storage, structure, foreground) | PD + TC (baked where possible) | 🟡 D2 plates contain much of it; not reviewed against a new composition | D2 plates `mockups/d2/render/env-*.png` | Re-author per chosen composition; foreground layering | Environment should **grow with factory level** (plate variants per level 1–5 instead of one plate with locked pads) — growth becomes visible architecture (X-brief §3 "growing industrial architecture"). Cost: 5 plates × 1.24 MB ETC → stream one at a time. |
| **V07** | Prestige identity: family-specific geometric progression, T2→T3 especially, distinct from stages | FR + PD | 🟡 tiles t0–t3 for S3 exist | `mockups/d2/render/tiles/*-s3-t[0-3]-run.png` | T2→T3 difference still reads as trim at phone size; s0–s2 have only t1 renders; site-level prestige marks | Prestige should change the **site**, not only machines: depot finish, hall roof, lighting temperature step, a brass "foundry plaque" plinth trim. Machine T3 needs one **silhouette-level** addition per family (e.g. Smelter twin stack, Press gantry crane, Miner second wheel, Assembler third arm). |
| **V08** | UI consistency: cues, icons, colour semantics, anchoring, touch targets, contrast, HUD/world composition | FR + 🔄 now a **holistic redesign workstream** | 🔄 R1 HUD is functional only | R1 HUD strips in `gate-a/sheet-framings-portrait.png` | Choose an interaction model and visual system; icon family; type scale; motion/feedback language | `ui-lab.html`: three directions (U1 Control Deck, U2 Foreman's Tag, U3 Control Room), each running all seven player flows on the real content. |
| **A01** | Purposeful machine animations | FR | 🟡 studies show sequences; owner: still too subtle | animation branch `d2-animation-proposal.md` §1–2, device clips | Readability at phone size; material change; stopped variants | `motion.html` raises amplitude, adds anticipation/overshoot, a visible "product pop" at output, and light as carrier (glow follows the cycle). |
| **A02** | Mobile readability of motion | FR | ⛔ not yet met per owner | — | SC-015 proposal (binding check at default zoom) | Keep SC-015; add a **silhouette-mask test** at the chosen composition's real machine size (composition page shows the size). |
| **A03** | Operating states readable | FR + TC (one precedence, `MachineVisualState`) | 🟡 mapping table proposed | proposal §2.3 | Device evidence per state; colour-free check | UI lab glyphs carry state without colour (grayscale check toggle). U3's console mirrors every bay's state as a glyph badge on its key (the first version used colour-only lamps; fixed after review B4). |
| **A04** | Upgrade and prestige feel | FR | 🟡 event tiers proposed (0.5/1.2/2/1.8/1.8 s) | proposal §2.2 | Sound, haptics, milestone tier, research completion, expansion | `motion.html` ladder adds research-complete and milestone tiers, coalescing proof (naive vs played count), optional sound and haptics (off by default). |
| **A05** | Environmental animation | PD + TC | 🟡 movers on baked plate proposed | proposal §1 (T679) | Pick the set; distraction budget | `motion.html` §4 rates 6–8 vignettes for atmosphere vs distraction vs cost. |
| **A06** | Animation architecture, data-driven | TC | 🟡 JSON definition + validator designed and prototyped | proposal §3, `D2AnimDefinition.cs` (spike) | Production loader/validator, mover-node export | Keep: JSON + validator in the gameplay-content style is the right fit for "agents edit validated config" (X-brief §11). Add `pop`, `stillFrame` and `material.ramp`; defer `feedback` (sound/haptic ids) until the owner approves sound and haptics (reviews, R-P). |
| **A07** | Accessibility and performance of motion | TC | 🟡 Full/Reduced/Off measured on Pixel; GPU ≈ +0.03 ms; CPU 0.17 ms p50 | proposal §6 | 0 B GC; SetPass 5 → 41 regression (MPB) | Material variants instead of `MaterialPropertyBlock` (proposal §3.5) — agree. All three UI directions keep information available with motion, sound and haptics off. |
| **A08** | Visual evidence | TC | 🟡 editor + device clips for the study | proposal §5 | Repeat on the chosen composition and final assets | Evidence plan per alternative in `decision-brief.md` §6. |

## 3. Cross-cutting constraints that every alternative keeps (TC)

- FR-001: no change to production, economy, balancing, research, prestige rules, save format. UI redesign changes presentation and interaction only.
- FR-024 / World Bible OD-2: machines link only to the depot; nothing reads as machine-to-machine transport.
- FR-025 / FR-026: selected machine stays fully visible with panels open; overhang never changes which machine a tap selects.
- FR-027b / FR-028: state carried by a glyph (normative), never colour alone.
- FR-030 / FR-031: reduced motion keeps all information; effects never block or lead the simulation; no catch-up animation after offline progress.
- FR-036: 44 pt targets, 100–200 % text, keyboard/pointer, 640 × 360 landscape class.
- Budgets: GPU ≤ 3.5 ms mean, 60 FPS sustained, measured in the complete scene (X-brief §12).

## 4. What this round deliberately does not decide

- No Unity production work; no change to `spec.md` / `tasks.md` (owned by the R1.1 session) until the owner picks.
- No gameplay changes. Where a UI direction would want one (e.g. auto-sell, contracts in the HUD), it is listed as a separate proposal in `decision-brief.md` §7, not built in.
