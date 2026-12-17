# F007 X — independent reviews (2026-12-17)

Four read-only reviewers looked at commit `eec19c1c`. None of them wrote any of the work, and each was asked to challenge the designs rather than confirm them. Nine lenses were covered in four reviews; compatible lenses shared a review, as AGENTS.md allows. Game Design and Architecture stayed in separate reviews.

| Review | Lenses | Tier |
|---|---|---|
| R-A | Art Direction, Technical Art | High |
| R-G | Game Design / Product, Animation & Game Feel | Medium |
| R-U | Mobile UX, UI Design, Accessibility | Medium |
| R-P | Software Architecture, Performance | Medium |

Below: verdicts, the findings ranked by severity, and what the parent did about each (**fixed** in the follow-up commit, **brief** = taken into `decision-brief.md` as a condition or owner question, **next** = carried into the next prototype round).

## Verdicts

| Page | R-A | R-G | R-U | R-P |
|---|---|---|---|---|
| composition.html | promising with changes: layout studies, not yet art direction | C3 a sound lead, C1 fallback | tap-cell units inconsistent | C3 best balance, C1 cheapest |
| ui-lab.html | promising: U2 the right instinct, under-rendered | mixed: U2 most charming, U1 safest, U3 weakest | U1 4/5 usability but broke at 200 % and landscape; U3 colour-only lamps | U1 safest; U2 a performance and semantics hazard until measured |
| motion.html | strong principles, weak evidence (2D schematics) | strong cycle language; ladder under-tiered and inverted | flash limit unproven across 12 machines | blocker: Reduced contract conflicts with FR-030 |
| index / traceability | weak: cited missing files | — | A03 claim false for U3 | — |

**The reviewers agree on:**
- Composition: C3 Modular Complex as the lead and C1 as the fallback. Every review chose this.
- Interface: a hybrid of U2's world actions and U1's meta screens, with U3's material language and without the U3 console. R-P adds a condition: adopt U2's focus camera and tag only after measuring them.
- Motion: the proposal's architecture (JSON + validator, one clock, state→pose) stays.

## Findings and dispositions

### Blockers

| # | Finding | From | Disposition |
|---|---|---|---|
| B1 | **Reduced-motion contract.** motion.html keeps cycles running at 0.6× in "Reduced"; FR-030 and `EffectPool` say Reduced stops all machine and decorative motion. The earlier animation proposal resolved this as a player setting System/On/Off (On = Off) with Reduced only as an automatic battery/thermal tier. | R-P, R-U | **brief**: the earlier resolution is restored as the recommendation; it is an owner question only if the owner wants a visible "reduced" choice. |
| B2 | **Visual cycle tied to the real speed.** Machine speed reaches ×8 from milestones, plus research, Industry and Overdrive, and the minimum cycle is 0.1 s. A pop per production cycle would strobe. | R-G | **brief**: the visual cycle is decoupled from the simulation cycle and capped (≥ 1.5 s per pop per machine). The pop is decoration of the Running state, never a count of output (also R-P #3, FR-031). |
| B3 | **Performance claims without measurement.** Gate A is 2.42 ms mean / 3.69 ms p99 for a static scene with no UI or animation. Halos, roofs, per-level plates, the world-anchored tag and camera zoom are all unmeasured. | R-P, R-A | **next**: measurement plan in the brief §6. No alternative may claim fitting the budget before it is measured on the Pixel. |
| B4 | **U3 state lamps were colour-only** (FR-027b/028). | R-U | **fixed**: glyph badges on the keys, accessible names, and a legend without colour words. |
| B5 | **U1 at 200 % text and in landscape**: the sheet grew to 57 % and covered the factory, the ribbon clipped, and the buy button was off-screen in landscape. | R-U | **fixed**: sheet capped at 46 % with a sticky buy footer, ribbon wraps at 200 %, HUD height adjusted. Verified: the buy button is visible at 100 % and 200 % in portrait and landscape. |
| B6 | The owner page cited `decision-brief.md` and `reviews.md`, which did not exist yet. | R-A | **fixed**: both files are now present. |

### Major

| # | Finding | From | Disposition |
|---|---|---|---|
| M1 | **Coverage numbers are not comparable.** Composition bbox figures (89–91 %) are not the F1 machine-only measure (54 %), and "incl. architecture" counts floors. Traceability V02 claimed C4 is the route past 55 %, but C4 measured lowest. C3 machines are 89 px, not "as large as C1" (97 px). | R-A, R-G, R-U | **fixed** in traceability; **brief**: figures are relative only, and coverage is re-measured in Unity on one basis (machine silhouette pixels / HUD-free area, HUD of the chosen UI included). |
| M2 | **No art direction yet.** There is no light composition, focal point, foreground framing or depth. C3's radial ducts read as belts at phone size. C2's frontal wall clashes with the 3/4 machines. | R-A | **brief**: a lit composition pass is a condition of the C3 prototype; ducts become covered trenches; borrow C2's hall warmth and gantry. |
| M3 | **Prestige has no composition story.** Prestige resets factory size (F003 FR-022), so a C3 campus shrinks from 6 modules to 2. | R-G | **brief**: the prestige moment (campus re-forged, site-level finish) becomes a required part of the C3 prototype. |
| M4 | **The feedback ladder was inverted and invented.** The milestone ("100 machines built") does not exist in the game and was longer than prestige. Overdrive, contracts, items and offline return were missing. | R-G | **fixed**: milestone = first machine to reach a new stage (≤ 1.6 s), prestige labelled the largest event (≈ 3 s overall). **brief**: add Overdrive, contract completion and item use; offline return shows a summary, no catch-up animation (FR-031). |
| M5 | **U2 hid rates and the next goal at rest.** | R-G, R-U | **fixed**: a compact four-resource strip (stock and net rate) is always visible in U2. **brief**: add a slim goal hint (next research, contract, or prestige progress). |
| M6 | **Hold-to-buy as separate commands** risks command churn, frame-rate-dependent outcomes and effect floods. | R-P | **brief**: the hold ramps a displayed N and issues one ×N purchase, with an Edit Mode test that hold-N equals ×N. The explicit +10/Max buttons stay. |
| M7 | **U2 camera zoom** samples the baked plate at a different mip level, changes tap sizes at runtime, and needs per-frame repositioning of the tag. | R-P, R-A | **next**: measure; the tag is placed beside the machine, never over it (landscape **fixed**). |
| M8 | **The motion evidence does not transfer to D2.** The 2D side-view schematics differ from the D2 3/4 models; the "before" comparison was biased in their favour. | R-A | **brief**: motion principles accepted; readability judged only from a Blender/Unity loop per family at the chosen composition's machine size. |
| M9 | **Plate count multiplies.** Per-level plates × orientations × prestige variants could reach 40 plates. | R-A, R-P | **brief**: one plate per orientation plus additive module/prestige layers; budget the resident memory (portrait + landscape + crossfade). |
| M10 | **Effect budget.** `EffectPool` has 8 renderers and 3 active at a time; per-cycle pops and halos would exceed it. | R-P | **brief**: pops and halos are animation-definition channels on the machine nodes; the pool stays for events. |
| M11 | **U1 sheet blocks the lower bays.** You cannot switch machines without closing the sheet. | R-U | **fixed** partially: the camera keeps the selected machine above the sheet. **next**: tapping a covered bay should go through a sheet "next machine" control. |
| M12 | **Keyboard and screen reader**: there were no focusable bays, no aria-live and few labels. | R-U | **fixed**: bays and the depot are focusable buttons (Enter/Space), Escape closes, toasts are announced, and key labels are added. |
| M13 | **Errors were only transient toasts.** | R-U | **fixed**: a persistent "Need $X more" line on the disabled upgrade button (U1, U2). |

### Minor (selection)

- The U2 hint and state text were 9.6–11 px (**fixed**: larger). U3 small labels were also raised.
- The `#u2` / `#u3` deep links did not switch direction (**fixed**).
- Tap-cell units in composition mixed px and pt (**brief**: re-measured in Unity).
- Heat ramps as stepped material variants clash with continuous pulses → use global shader time plus a per-instance phase in vertex colour or UV2, which is SRP-Batcher-friendly (R-A). **brief**, decision for T672.
- `feedback` (sound/haptic ids) in the animation JSON has no consumer yet → defer until the owner approves sound and haptics (R-P).
- Possible scope additions against FR-001, flagged by R-G: bulk buying (×10/×25/Max) and the "need you" problem pill are **new application features**. The game has no bulk-buy command today. The lab's prestige preview uses lifetime earnings, while the spec uses Factory Value (illustrative only). → **brief** §7, separate owner proposal.
- The Buy Max label overstated coalescing ("1 pulse"): coalescing works per location (**fixed**: label).

## Claims the reviewers found unsupported (and status)

| Claim | Status |
|---|---|
| "Independent reviews exist" (before this file) | resolved |
| Coverage 89–91 % comparable with the 54 % baseline | withdrawn: relative only |
| "C3 machines as large as C1" | withdrawn: 89 vs 97 px |
| U1 accessibility ●●●●● | lowered to ●●●●○ after the fixes |
| Traceability A03: "lamps carry state without colour" for U3 | fixed in the page and the matrix |
| Motion readability at phone size | unproven: the schematics are a concept |
| CPU 0.25 ms p99, GPU +0.03 ms for the new motion | unmeasured for the new proposal; the earlier study numbers apply only to the study |
