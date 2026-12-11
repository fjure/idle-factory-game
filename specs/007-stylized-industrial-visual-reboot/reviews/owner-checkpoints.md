# F007 owner checkpoints (O-2, FR-016a, OD7-14)

These checkpoints are go/adjust decisions per direction, not a ranking and not an elimination (OD7-2 full parity stands). A brief changes only on the owner's explicit word. The owner's answers are quoted verbatim.

## Checkpoint 1 (T639): World Bible v0.3 and the three direction briefs

- **Date**: 2026-11-29
- **Owner**: project owner, answering in a Claude Code session (structured questions in the parent orchestrator session, Opus)
- **Base**: `origin/main` 551fc6c9
- **Inputs reviewed**: [World Bible v0.3](../../../docs/world/world-bible-v0.3.md) (approved earlier as OD7-10); briefs [A](directions/A.md) (T616), [B](directions/B.md) (T620) and [C](directions/C.md) (T624). The open questions are A §14, B §18 (OQ-1 to OQ-7) and C §18, deduplicated in `wiki/pages/f007-batch-5-direction-briefs.md`.

### Answers to the open questions

| # | Question (short form) | Source | Owner's answer (verbatim) | Effect |
|---|---|---|---|---|
| Q1 | Texture budget: M2 measures against 8 MB with the levers, or against a stated higher figure? What applies if the M5 projection exceeds 8 MB? | A §14.1, B OQ-1 | "Raise budget for M2" | M2 measures A and B against a raised budget, not 8 MB. |
| Q1a | Which figure should M2 use? | follow-up to Q1 | "16 MB" | The M2 texture budget for A and B is **16 MB**. The production budget and the M5 rule are not decided here; they are decided from the M2 measurements (M3 or later). |
| Q2 | A light route: relax `m_Strip2DUnusedVariants` to 0 in the prototype build (Route 1), with Route 2 as fallback? | A §14.2 | "Yes, Route 1" | Route 1 is approved for the A prototype build only. Route 2 is the fallback if the M2 measurements fail. |
| Q3 | B renderer ceiling: six renderers per machine across 12 locations exceed the F006 worst case of 61. | B OQ-4 | "Measure, no fixed cap" | B has no fixed renderer cap in M2. The renderer count and the Pixel frame time are measured and reported. |
| Q4 | ComfyUI concept run for the prepared prompts? | A §14.4, B OQ-6 | "Yes, A and B" | A concept run is approved in principle for A and B. The model, the download, the output path and the `gpu` lease still need their own confirmation before any generation (AGENTS.md external-provider rule). |
| Q5 | Subject of B's one-machine 192 px test. | B OQ-2 | "Miner" | The 192 px test uses the Miner, inside T621. |
| Q6 | C shadows: blob only, or one real cascade on the selected machine if the spike allows it? | C §18.1 | "Blob only" | C uses contact-shadow blobs only. There is no real-time shadow cascade. |
| Q7 | C lamp allocation: depot, selected machine, then running machines nearest the camera centre? | C §18.2 | "Accept priority" | The brief's lamp priority stands. |
| Q8 | C environment: gantry frame and tall tanks as meshes only where they must interleave with machines, or all 2D? | C §18.3 | "Meshes where needed" | The brief stands. The C1 spike's sorting result decides which pieces are meshes. |
| Q9 | C floor: unlit by default, or should the spike also test a lit floor? | C §18.4 | "Spike tests lit floor" | **T625 adds a lit-floor variant** to its measurements. The unlit floor stays the default until T643. |
| Q10 | Clay-frame diagnostic tag: C only, or all directions? | C §18.5 | "All directions" | The model-flaw versus render-flaw tag is added to the A and B decision records too. It stays diagnostic only and does not affect any score. |

Not put to the owner, because the briefs mark them as no owner decision or as decided by measurement: A §14.3 (provisional palette, colour and frame figures are ratified only if A is taken forward), B OQ-3 (closed by review B-1), B OQ-5 (pass alignment, owned by the T613 contract and T621), B OQ-7 (sample count, decided in T621).

### Verdict per direction

| Direction | Owner's verdict (verbatim) | Adjustment (verbatim answer to "What should change in the briefs?") |
|---|---|---|
| A Enhanced Pixel Art | "Adjust" | "Just apply my answers" |
| B Stylized 3D-to-2D | "Adjust" | "Just apply my answers" |
| C Hybrid 2.5D | "Adjust" | "Just apply my answers" |

The adjustment is exactly the answers above, folded into each brief's open-questions section. Once those edits are applied, each direction proceeds. No other change to any brief was asked for.

### Consequences

- T617 (A first machine, #815) and T621 (B first machine, #816) are free to start once this record and the brief edits are merged.
- T625 (C1 spike, #817) includes the lit-floor variant (Q9). C machine art still waits for T643.
- No ranking was made. All three directions remain in M2 (OD7-2).

## Checkpoint 2 (T642): the first machine of each direction on the Pixel

- **Date**: 2026-12-01
- **Owner**: project owner, answering in a Claude Code session (structured question in the parent orchestrator session, Opus)
- **Base**: `origin/main` 869b6eae (T617, T621, T647 and T626 merged)
- **Inputs reviewed**:
  - The [device report](checkpoint-2/device-report.md): the Pixel 11 Pro captures of A, B and C in the first-machine showcase, following the [capture plan](checkpoint-2/capture-plan.md).
  - Dev APK sha256 `7ed2a406...85fd`.
  - The lit-floor whole-world series (G2).

| Direction | Owner's verdict (verbatim) |
|---|---|
| A Enhanced Pixel Art | "Go for A, B, C" |
| B Stylized 3D-to-2D | "Go for A, B, C" |
| C Hybrid 2.5D | "Go for A, B, C" |

The question also asked whether any known gap changes the verdict. The answer names no gap and no adjustment, so the known gaps in the capture plan stay known gaps and do not change the verdict.

### Findings recorded with the verdict (from the device report)

- **G2 lit floor: measured, PASS.** On the synthetic 12-machine fixture:
  - the chunked lit floor costs about +0.3 ms GPU per frame over a key-only floor;
  - variant D measured 2.39 ms mean and 2.92 ms p95, against the 2D control at 1.69 ms and 1.94 ms;
  - the present-interval p95 is 16 ms;
  - D is 1.38x the F006 baseline mean, within the 2x limit.
  
  Chunking saved nothing measurable at this load. The real world is re-measured in T622 and T623.
- **The C clay frame is flat and unshaded** on the device and on the workstation. The Q10 model-versus-render tag could not be judged. This is a follow-up fix (lit clay material plus a shading test) before the clay frame is used for a decision record.
- **The run loops keep animating in the stopped states** (A and B frames, and C's rail and spin). This is noted for T622 and T623 when the views are wired into the world.
- **The A upgrade glyph covers the boom** at its cue anchor. B's glyph position is a known gap (note 7, T631).

### Consequences

- T618 (remaining A machines), T622 (remaining B machines) and T627 (remaining C machines) are no longer blocked by checkpoint 2.
- The B 192 px question was not asked; it stays open for later, as the capture plan says.
- No ranking was made. All three directions remain in M2 (OD7-2).

## Checkpoint 3 (T643): the C1 gate

- **Date**: 2026-11-30
- **Owner**: project owner, answering in a Claude Code session (structured questions in the parent orchestrator session, Opus)
- **Base**: `origin/main` db81e116 (T625 merged through PR #862, QA PASS on 405abfc0, Software Architect review APPROVE)
- **Input reviewed**: [C-spike.md](directions/C-spike.md). The spike's own conclusion is "nothing in the spike stops C". The pipeline is isolated from release, the sorting order holds with overhang, and the Pixel gate is met for the unlit and lit floor in a one-machine scene.

| # | Question (short form) | Owner's answer (verbatim) | Effect |
|---|---|---|---|
| G1 | Continue, adjust or stop Direction C? | "Continue" | C proceeds to its first machine (T626) with the "T626 must own" list in C-spike.md §7. OD7-2 parity stands. |
| G2 | Which floor should T626 build: unlit (brief default) or lit (+0.62 ms in the spike; roughly +1.6 ms for the full factory, unmeasured; Forward gives each floor chunk its 4 strongest lamps)? | "Lit floor" | **T626 builds the lit floor.** It designs the floor chunking and the lamp allocation per chunk, and measures the whole-world cost. This replaces checkpoint 1 answer Q9's "unlit stays the default". |
| G3 | Multi-row pieces such as the stage-3 gantry: meshes, or 2D cut into per-row sprite slices? | first answer: "Das was empfohlen ist" ("the recommended one"). The spike document no longer recommends either option, so the parent asked again and recommended mesh. Answer: "Mesh if multi-row (Recommended)" | **Multi-row pieces such as the gantry are meshes** with row-consistent depth. Single-row pieces stay 2D. This narrows checkpoint 1 answer Q8 ("Meshes where needed"). |

### Consequences

- T626 (C first machine) may start; it needs T613 (merged) and the `unity` and `gpu` leases. C may join checkpoint 2 (T642) later than A and B.
- No ranking was made. All three directions remain in M2.

## Hands-on play (T644, O-1): every direction on the Pixel

- **Date**: 2026-12-11
- **Owner**: project owner, playing on the Pixel 11 Pro and answering in a Claude Code session (parent orchestrator session, Opus), partly through structured questions
- **Base**: `origin/main` 1a3cdd51 (T629 to T634, T652 and T632 merged)
- **Build**: profiler-free development APK with the DevTools look switch (F006, A, B, C), `PlatformBuildCommands.BuildAndroidArm64DevelopmentGles3DevTools -noProfilerAutoconnect`, built 2026-12-09 for T632 from the T632 branch (product code equal to 1a3cdd51), installed on the phone. The W007-D driver trigger file was removed before play, so the driver did not run. The parent held `unity,emulator`.
- **Play**: the owner played each look on the same factory (the look switch is a view change). The parent suggested the core loop per look: watch the running world, build, open a machine card and upgrade, produce a stopped state, sell through Office > Market, zoom and pan.

| Direction | Owner's impression (verbatim; English gloss in brackets) |
|---|---|
| A Enhanced Pixel Art | "Von Gesamteindruck gefällt mir 1 am besten." [Overall I like 1 best.] Confirmed by structured question: "1" means A ("Ja, A"). "Bei A gibt es mehr Farben, deswegen habe ich intuitiv A entschieden." [A has more colours, so I intuitively chose A.] |
| B Stylized 3D-to-2D | "B mag ich nicht, weil die assets zu hyper realistisch aussehen." [I don't like B because the assets look too hyper-realistic.] |
| C Hybrid 2.5D | "C gefällt mir sogar fast mehr als A, aber da fehlen definitiv Farben." [I almost like C even more than A, but it definitely lacks colour.] |
| A and C | "Eine Mischung aus A und C wäre möglicherweise super." [A mix of A and C might be great.] |

Problems the owner named, confirmed by structured question as applying to **all looks** ("Für alle Looks"):

1. **Badges**: "Badges sind viel zu groß und penetrant." [Badges are far too large and obtrusive.]
2. **Machine card jumps**: "wenn ein Item produziert wird und man die jeweilige Maschine offen hat, wurd durch die Statusmeldung "storage ist full" dauerhaft der Maschinen Container unten am Bildschirm hoch und runter gemoved, weil der Text ein bzw ausgeblendet wird." [With a machine card open while items are produced, the "storage is full" status line keeps appearing and disappearing, so the machine container at the bottom of the screen keeps moving up and down.]
3. **Missing visual elements and item icons; not cosy enough**: "Als letztes fehlen mir größtenteils visuelle Elemente oder insbesondere Icons auch für die Items. Es sieht leider noch zu wenig nach einem gemütlichen Spiel aus, sondern viel mehr nach trockener App." [Visual elements are largely missing, especially icons, including for items. It still looks too little like a cosy game and much more like a dry app.]

### Consequences

- This is the owner's hands-on input for M3 (FR-016a, OD7-13). It is an impression, not the direction decision: T635 assembles the recommendation, and T636 records the owner's decision.
- T635 must address the stated lean towards A, the rejection of B for its hyper-realistic assets, the near-tie with C limited by C's lack of colour, and the suggested A and C mix as an option in `direction-brief.md`.
- The three problems apply to every look, so they are not direction discriminators. T635 carries them as findings: badge size and salience (against FR-029), the machine card layout shift from the toggling "storage is full" line (a UI defect in the shared shell), and missing item icons and cosy visual elements.

## Owner decisions during M2 batch 9 (outside the checkpoints)

| Date | Question (short form) | Owner's answer (verbatim) | Effect |
|---|---|---|---|
| 2026-12-08 | Run the owner's timed trial for SC-009 ("problems at a glance") on the M2 directions? | "Skip it" | **SC-009 is not measured in M2.** The timed trial was not run (recorded on #826). SC-009 stays guidance; no direction gets a SC-009 result, and T635 must not cite one. F006 already skipped its timed trials. |
| 2026-12-10 | T632: wait for the Pixel to repeat the 10-minute sustained runs and the release-config check for B, or close without them? | "Ohne Handy abschließen" ("close without the phone") | **T632 merged (#895) without both phone items.** They are open gaps carried to T635, recorded in [performance-m2.md](performance-m2.md) §9 and §10. No sustained-drift or release-B verdict exists for M2. |

## R1 mockup pick (T654)

On 2026-12-11 the parent showed the owner `mockups/r1/R1-overview.png`, with V1 "closest to A", V2 "saturated" and V3 "calm", and asked which variant they preferred or what should change.

**Owner's answer (verbatim)**: "V2 aber die Lichter von v1" [V2, but with V1's lights]

### Consequences

- The approved R1 target is `mockups/r1/R1-chosen-phoneP.png` and `R1-chosen-640x360.png`, from the same script with variant `R1`. It uses V2's colours for the machines, floor, pads and ground, and V1's light: key light, lamp glow and dusk sky.
- This was a combination and needed no second mockup round, because the script assembles it from two already-shown parts. The owner sees it again in the engine on the Pixel at T665.
- The engine version (T655 to T661) follows it. The UI/UX check's notes stay engineering inputs: one trunk per machine, no indicator overlap at 640 × 360, and 44 pt hit areas.
