# F007 X — decision brief (2026-12-17)

**What this is.** This round explores the four topics you opened:
1. the living factory and world composition (V03);
2. the interface (V08);
3. purposeful machine motion;
4. progression feedback.

**Starting point.** D2's machines, Warm Industrial light B and the D2 material language are the shared base. Everything else was open.

**Evidence status.** Every alternative is a browser concept made from real D2 renders. Nothing here is Unity or device evidence. Four independent reviews challenged the work (`reviews.md`), and their blockers are either fixed or turned into conditions below.

**Pages.**
- `index.html` — start here;
- `composition.html` — the factory layouts;
- `ui-lab.html` — the interface directions, all playable;
- `motion.html` — machine motion and feedback;
- `traceability.md` — the V01–V08 and A01–A08 status.

## 1. Context and constraints

- **Gameplay stays as it is** (FR-001): no change to production, costs, research, prestige rules or the save. Where an interface idea would add a feature, it is listed separately in §7.
- **Machines connect only to the depot**, and nothing may read as a conveyor between machines (FR-024).
- **State is never shown by colour alone.** Reduced motion keeps every piece of information. Effects never block or lead the simulation.
- **Budget:** GPU 3.5 ms mean and a steady 60 FPS, measured in the complete production scene on the Pixel.
- **What the evidence covers so far:** the Gate A static scene measured 2.42 ms mean and 3.69 ms p99, with no UI and no animation. Animation, UI, halos, roofs and zoom have not been measured yet.

## 2. Factory composition (V03, with V02 and V06)

| | C1 Refined Diorama | C2 Living Production Hall | **C3 Modular Factory Complex** | C4 Portrait Vertical Factory |
|---|---|---|---|---|
| Idea | Today's grid, tightened; depot below so the factory is taller than wide | Machines inside a cut-away hall with roof trusses and a gantry crane | Two-bay workshop pads around a central depot hub; each factory level adds a building | 2 columns × up to 6 stepped terraces; freight lift; depot at the bottom |
| Player experience | Familiar, calm, readable | Most atmospheric, a real sense of place | Growth is visible as architecture; a campus you build up | Striking silhouette, a tower you climb |
| Machine size (relative, portrait) | largest (97 px) | smaller (82 px) | close (89 px) | smallest (71 px) |
| Occlusion at Stage 3 | none in the study | none | none | 2 plinths covered |
| Landscape | reflows well | good | reflows well | poor without panning |
| Expansion beyond 12 bays | add rows | extend the hall | add modules | add terraces (pan) |
| Technical | reuses the grid, smallest change | roof and crane overdraw, plates per growth state | module table (data), hub ducts, canopy sightlines | camera rig, tier-over-tier sorting, pan |
| Cost | S | M–L | M | L |

The coverage figures on the page are relative only: they use tile bounding boxes, not the 54 % machine-only basis (reviews M1).

**Recommendation: C3 as the prototype, with C1 as the fallback.** All four reviewers agree. Conditions from the reviews:
- a lit composition pass: light pools on hot machines, a focal light on the depot hub, darker periphery, foreground framing;
- the hub ducts become covered trenches, so they never read as belts;
- borrow C2's hall warmth and one gantry crane as the hero life element;
- a designed **prestige moment**: prestige shrinks the campus back to its first modules (F003), so that moment must feel like a re-founding, with a new finish on the site — not like a loss;
- coverage and tap cells re-measured in Unity on one basis.

## 3. Interface (V08)

| | U1 Control Deck | U2 Foreman's Tag | U3 Control Room |
|---|---|---|---|
| Idea | Resource ribbon, bottom tabs, machine bottom sheet with ×1/×10/×25/Max | World first: tap a machine and a work tag hangs from it; build ring on the bay; one ledger for Depot / Research / Industry | The phone is the plant desk: bay keys with state badges, rotary amount dial, brass buy button |
| Factory on screen (portrait, idle) | ≈ 78 % | ≈ 100 % behind floating controls | ≈ 56 % |
| Strength | Safest, all rates visible, maps to today's UI | Most charming; the factory is the hero; build in place | Strongest identity; every bay's state at a glance |
| Weakness | Genre default; chrome takes about 22 % of the screen | Meta screens one step away; camera zoom and anchored tag must be measured | Console takes 44 %; tied to 12 bays; cockpit density |
| Cost | S–M | M–L | M–L |

**Recommendation: a hybrid.**
- **Factory:** U2 for everything that happens on the factory — tap a machine for its tag, build in place, problem pill.
- **Meta screens:** U1's predictable full screens for Depot, Research and Industry, inside the ledger.
- **Visual system:** U3's material language for all of it — machined metal, amber numerals, a brass primary button.
- **Always visible:** a slim strip with the four resources and their rates, plus one next-goal hint (next research, a contract, or prestige progress).
- **Not built:** the U3 console.

Conditions:
- the tag is redrawn as a physical object (card stock, brass eyelet) and placed beside the machine, never over it;
- hold-to-buy issues one ×N purchase (not many single purchases), and the +10/Max buttons stay;
- the camera zoom and the tag's per-frame placement are measured on the Pixel before they are kept.

## 4. Machine motion (A01–A03, A05–A07)

- **Accepted (reviews: strong):** light and material as first-class motion channels; anticipation and overshoot on the key stroke; one visible material change per cycle; an output "pop" that stays at the machine; a stopped machine shows a stopped pose plus a glyph, not just a frozen frame.
- **Changed after review:**
  - The visual cycle is **decoupled from the real production speed**. Machines reach ×8 and more, and a pop per production cycle would strobe. Pops are capped at about one per 1.5 s per machine and decorate the Running state; they never count output.
  - Pops and glows are animation channels on the machine, not pooled effects.
  - The maintenance cart is dropped (it reads as transport between machines).
- **Still to prove:** the page shows 2D schematics. Readability at phone size is judged only from a Blender or Unity loop of each real D2 machine at the C3 machine size.
- **Motion setting:** keep the existing single switch, System / On / Off, where "On" stops all motion and keeps every state visible. A gentler "reduced" tier stays automatic (battery saver, heat), as the earlier animation proposal already decided.

## 5. Progression feedback (A04)

Effects get bigger as the event gets rarer:

| Tier | Event | Feel |
|---|---|---|
| 1 | single or held upgrade | a short pulse; bulk buys play one pulse per machine |
| 2 | Overdrive on, item used, contract delivered | — |
| 3 | stage rebuild at Lv 10/25/50/100 | stage rebuild |
| 4 | new machine built, bay unlocked | construction |
| 5 | research complete | — |
| 6 | first machine to reach a new stage (milestone) | — |
| 7 | prestige, the largest event | staggered brass wave over the whole site, new finish tier |

- Offline return shows a summary, never a catch-up animation.
- Sound and vibration: built so they can be switched on, **off by default** until you decide (question 4).

## 6. What the next round proves (on the Pixel, sustained)

1. **Build in Unity:** C3 with the hybrid UI, light B with decal pools, and one machine family with the full motion sequence, built from the real D2 parts.
2. **Measure each addition one at a time against the Gate A baseline:**
   - UI HUD (portrait and landscape);
   - the tag;
   - camera zoom;
   - halos ×12;
   - canopy/hub overlays;
   - heat ramps;
   - the effect pool at full load.
3. **Measure the combined worst case:** 12 machines at Stage 3 / top tier, every light, every animation, a Buy-Max burst plus a prestige wave, in portrait and landscape, early / mid / full, for 10 minutes.
   - Record GPU mean, p95 and p99, CPU, GC, SetPass, memory per plate set, and heat.
4. **Edit Mode tests:**
   - hold-N equals ×N;
   - the animation reads presented state only;
   - zero allocations;
   - the motion-mode semantics.
5. **Early look:** a screenshot and a short clip from the phone go to you after the first playable slice, before the rest is built.

## 7. Separate proposals (new features, not part of F007's "no gameplay change")

- **Bulk buying ×10 / ×25 / Max.** The game has no bulk purchase today. It adds no economic change (same costs, summed), but it is a new player feature with its own command and tests. Every interface direction assumes it.
- **"Need you" problem pill** that jumps the camera between stopped machines.
- **Persistent next-goal hint.**

These would be specified as their own small feature, or explicitly folded into F007 with your approval.

## 8. Decided by agents (you may veto)

| Default | Reason |
|---|---|
| Sheet height ≤ 46 % with a sticky buy button | Keeps the selected machine visible (FR-025) at 200 % text and in landscape |
| Glyph badges on every state indicator, including the U3 keys | The colour-free rule (FR-028) |
| Light pools under hot machines, at most 2 real lights | Measured cheapest (+0.10 ms) and the only way to warm the floor |
| Fix the overexposed machine tops with a softer highlight in the toon ramp, not a weaker key light | Keeps the warmth of light B |
| Pulses via shader time plus a per-machine phase, not material swaps | Keeps batching (the study's SetPass 5 → 41 regression) |

## 9. Questions for you

1. **Factory composition:** prototype **C3** (recommended, C1 fallback), or compare two on the phone?
2. **Interface:** go with the **hybrid** (U2 on the factory, U1 screens in the ledger, U3's look), or one of the three as it is?
3. **Machine motion:** is the stronger, more theatrical production cycle the right energy for the game, or too busy for an idle game you leave running?
4. **Sound and vibration:** part of the game's feel from the start (switchable), or later?
5. **Bulk buying (×10 / Max):** fold it into F007, or a separate small feature?
