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

## R1 verdict (T665)

On 2026-12-16 the owner read the R1 evaluation page `reviews/owner-r1-decision/index.html` (rubric T662, blind tests T663, Pixel measurement T664, improvement list a–g and taste questions 1–4) and answered in the session that started the R1.1 mockup round. The owner decided from the evaluation page; the hands-on pace check on the Pixel moves to the R1.1 re-evaluation (T699).

**Owner's answer (verbatim, decision part)**:

> ENTSCHEIDUNG T665 – VORSCHLAG ZUR BESTÄTIGUNG: Option 2 – R1 anpassen. R1 bleibt die gestalterische Grundlage. Eine endgültige Freigabe erfolgt erst nach der Verbesserung und erneuten Bewertung. Übernimm alle Punkte a bis g aus der R1-Bewertung. Vorgeschlagene Entscheidungen zu den Geschmacksfragen: 1. Option B – Halb ausgebaute Fabrik größer darstellen. Strebe mindestens den ursprünglich vorgesehenen Faktor 2,0 an. 2. Option B – Leitungen auf zwei bis drei sichtbare Hauptleitungen reduzieren. Gedämpftes, mattes Kupfer verwenden. 3. Option B – Beige Ladefläche visuell zurücknehmen und durch dezente industrielle Bodenmarkierungen ersetzen. 4. Option A – Die vollständige Fabrik im kleinen Querformat bei 200 Prozent Schriftgröße sichtbar halten. Die bestehende Zoom-Möglichkeit für mindestens 44 pt erhalten. Diese Ausnahme ausdrücklich dokumentieren und überprüfen.

**Owner's vision and work order (verbatim)**:

> ZIEL UND VISION: Wir möchten ein hochwertiges, stilisiertes industrielles Idle Game mit einer warmen, glaubwürdigen und lebendigen Fabrikwelt entwickeln. Der Spieler soll Freude daran haben, seiner Fabrik bei der Arbeit zuzusehen. Jede Maschine soll eine erkennbare Funktion besitzen. Produktionsketten sollen visuell nachvollziehbar sein. Die Fabrik soll sich wie eine liebevoll gestaltete industrielle Miniaturwelt anfühlen. Sie soll mit dem Fortschritt des Spielers sichtbar wachsen und zunehmend beeindruckender werden. Behalte die bisher genehmigte R1-Stilrichtung bei. Erhalte insbesondere die großen, charakteristischen Maschinen, die warme Abendstimmung, den industriellen Hintergrund, die stilisierten Formen und die gute Wiedererkennbarkeit. Vermeide visuelle Überladung, grelle Neonfarben, unnötige Partikeleffekte und dauerhaft blinkende Hinweise.

> R1.1 – UNMITTELBARE VERBESSERUNGEN
> 1. Bildaufbau und Kamera: Verbessere die Raumaufteilung im Hochformat und Querformat. Nutze den verfügbaren Bildschirm abhängig von Ausbauzustand, Bildschirmgröße und geöffneten Bedienflächen sinnvoll aus. Reduziere den ungenutzten unteren Bildschirmbereich. Bei geöffneter Maschinenkarte soll die ausgewählte Maschine gut sichtbar bleiben. Vermeide störende Kamerasprünge und unnötige Zoombewegungen.
> 2. Materialien und Oberflächen: Stahl soll als kühlgraues bis leicht bläuliches Metall erkennbar sein. Eisen soll dunkler und rauer erscheinen. Kupfer soll warm und gedämpft wirken. Beton soll eine dezente industrielle Oberflächenstruktur besitzen. Erhalte Türkis als charakteristische Lackfarbe einzelner Maschinen. Zeige an Kanten, mechanischen Bauteilen und Verbindungen das darunterliegende Metall. Prüfe dezente Kontaktschatten, Lichtkanten, Befestigungen und Gebrauchsspuren innerhalb der genehmigten Stilrichtung.
> 3. Visuelle Hierarchie: Produktionsprobleme besitzen die höchste visuelle Priorität. Die Leitungen dürfen Warnhinweise nicht überstrahlen. Upgrade-Symbole müssen eindeutig als interaktive Möglichkeit erkennbar sein. Verbessere Größe, Umrandung, Hintergrundkontrast und Platzierung. Vermeide eine Überdeckung wichtiger Maschinendetails. Erhalte die Verständlichkeit in Graustufen und bei Farbsehschwächen.
> 4. Lebendigkeit: Versetze die Animationen baugleicher Maschinen zeitlich leicht gegeneinander. Erhalte das bereits gewünschte ruhigere Bewegungstempo. Prüfe dezente, produktionsabhängige Bewegungen, beispielsweise Kolben, Greifarme, Verarbeitungsglühen und Materialtransport. Eine stillstehende Maschine muss auch optisch stillstehen. Verändere durch kosmetische Animationen niemals die tatsächliche Produktionsgeschwindigkeit oder die deterministische Simulation.
> 5. Technische Qualität: Untersuche die in R1 gemessenen kurzen Ruckler anhand eines reproduzierbaren Profilings. Behebe die Ursache und überprüfe das Ergebnis erneut auf dem physischen Pixel 11 Pro. Erhalte mindestens folgende Qualitätsziele: Stabile 60 FPS auf dem bisherigen Referenzgerät. GPU-Zeit höchstens 3,5 ms im definierten Referenzszenario. Höchstens ein relevanter Hänger innerhalb von zehn Minuten. Keine thermische Drosselung. Keine unnötige Erhöhung des Speicherverbrauchs. Keine Verschlechterung der bestehenden Bedienbarkeit.

> WEITERFÜHRENDE DESIGNOPTIONEN FÜR R1.2 UND SPÄTER: Erarbeite zusätzlich Vorschläge für folgende Bereiche. Behandle diese als eigenständige Erweiterungen, die vor einer Implementierung eine Freigabe und gegebenenfalls ein separates Spec-Kit-Feature benötigen. A. Sichtbarer Materialfluss zwischen den Maschinen. B. Optische Maschinenentwicklung mit mehreren erkennbaren Ausbaustufen. C. Sichtbarer Lagerfüllstand durch Waren, Kisten und Paletten. D. Eine mit dem Spielfortschritt wachsende Fabrikumgebung. E. Eine hochwertigere industrielle Benutzeroberfläche, die gestalterisch zur Fabrikwelt passt. F. Dezente visuelle Belohnungen bei Käufen, Upgrades, Freischaltungen und erreichten Produktionsmeilensteinen. G. Eine atmosphärische Gestaltung des ungenutzten unteren Bildschirmbereichs durch industrielle Architektur.

> AKZEPTANZKRITERIEN: Mindestens 4 von 5 Punkten in allen acht Bewertungskategorien. Bestehende Maschinenerkennung von 40 aus 40 erhalten. Mindestens 8 von 10 Materialien korrekt erkannt. Upgrade-Möglichkeiten werden im unabhängigen Blindtest erkannt. Warnungen sind ohne Erklärung verständlich. Die Fabrik wirkt in allen Ausbauphasen bewusst komponiert. Die Darstellung funktioniert auf allen unterstützten Bildschirmgrößen und mit den vorgesehenen Schriftgrößen. Die technischen Performanceziele werden eingehalten. Bestehende Spielmechaniken und Spielstände bleiben kompatibel. Das übergeordnete Ziel ist eine Fabrik, die der Spieler gerne beobachtet, gerne erweitert und auf deren Entwicklung er stolz ist.

The work-order paragraph (ARBEITSWEISE: critical analysis with the independent roles, three mockup variants A "refined R1", B "living industrial world", C "high-quality industrial miniature world" on the real R1 screenshots, a local HTML decision page, R1.1 kept apart from new product ideas, no implementation of the further ideas before the owner picks and approves the direction) is carried out by T689 and T690.

### Consequences

- **Verdict: adjust (option 2).** R1 stays the design basis. It is not yet confirmed: final approval comes only after R1.1 and a re-evaluation (T699). SC-002 still fails on R1 (D2, D4, D5, D6, D8 at 2); no exception is recorded.
- **Accepted improvements**: all of a–g from the evaluation page (a cables outshine the warning; b weak upgrade plate; c empty lower third in portrait; d sky above the factory with the card open; e lockstep animation of identical machines; f materials; g hitches), plus the owner's R1.1 sections 1–5 above.
- **Taste questions**: 1 → B (half build-out shown larger, machine-area factor ≥ 2.0 also at half build-out); 2 → B (2–3 visible main cable runs in muted matte copper); 3 → B (the beige 2×2 loading area gives way to subtle industrial floor markings); 4 → A (640 × 360 at 200 % text keeps the whole factory in the default view with the location hit height near 39 pt; zoom still reaches ≥ 44 pt; this is now an explicit owner-approved exception that R1.1 verifies by test).
- **New tasks** (T665 "adjust" rule): T689 (R1.1 mockup round, parent), T690 (owner picks the R1.1 variant), T691–T697 (story Issue "R1.1 adaptation"), T698 (R1.1 re-evaluation), T699 (owner R1.1 verdict on the Pixel; the confirmation that T665 would have given). T666–T668 and T670–T671 now wait for T699 "confirm".
- **R1.2+ ideas A–G** are proposals only. They get no build task in F007; each needs the owner's approval and, where it adds mechanics or save data, its own Spec Kit feature (`spec.md`, "Future feature candidates").
- **Acceptance criteria above** become the bar for T698 and T699 (SC-002 ≥ 4 in all eight dimensions, SC-003 40/40, SC-005 ≥ 8/10, an upgrade-affordance blind test, warnings understood without explanation, the performance targets of section 5).

## T690 interim: direction D accepted, visual reference not yet approved (2026-12-16)

The owner's answer on `mockups/r1-1/variant-d.html`, summarised from the owner's German message (verbatim points in quotes):

- "Variante D ist die bevorzugte langfristige Richtung." The proposed split between R1.1, later F007 work (M5 families) and future features is accepted in principle.
- "Die Maschinen dürfen ausdrücklich in ihrer Form verändert werden." The existing machine models are no fixed design constraint. Before the large production of new models, the owner wants to judge the new shapes and stages visually.
- The concrete visuals of `variant-d.html` are **not approved** as the reference. Criticism: still reads as a board with 12 positions framed by a foundation and walkway; dark square bases dominate; the environment is flatter than the machines; pipe bridge, tanks, pallets, walkways and masts look like placeholders; too grey and monotone; perspectives and quality levels inconsistent; little character in the lower area; `D-stages.png` not impressive (not just lamps, railings and plaques); the mockups do not reach the concept's ambition.
- Requested: iteration **D2 "Industrial Diorama Refinement"** (no new direction): redesigned Miner (drill tower), Smelter (furnace with chamber, feed, heat), Press (portal kept, real mechanics), Assembler (grippers, tool heads), Depot (own storage plant, fill readable and true to the game state); stages at levels 10/25/50 as visibly more impressive plants (geometry, frames, functional parts), footprint, hit areas and rules unchanged; prestige finish by material, workmanship and selected geometry; the grid stays technically but recedes visually; occupied bays may merge with the architecture while free, locked and occupied stay unambiguous; environment in the same visual language, perspective and quality as the machines, with pre-rendered 3D environment sprites considered; warmer colour and light composition (cool steel, warm concrete, industrial teal, copper, dark steel, warm lights), dusk kept, warning cues stay on top, only renderer-feasible effects.
- Required images: old vs new machine forms; the four stages of every machine; prestige finish comparison; early, mid and full factory views; card open; a view without HUD and cues. Plus a small Unity prototype or limited feasibility study if the approval rules allow it; no full asset production. Every image labelled concept, Blender render, paint-over or Unity render.
- Existing gameplay, performance and accessibility requirements, F007 owner decisions, Art Bible, World Bible, FR-024 and the stage and finish-tier rules stay binding. (The owner's message was cut off after "Maschinen-Ausbaustufen und Prestige-Finish-T…"; the remaining list items are assumed to repeat already binding requirements.)

Consequence: T690 stays open until the owner approves a D2 visual reference. T691–T697 keep waiting. Silhouette changes are allowed, which T667 (Art Bible v2) will record.

## T690 interim 2: D2 is the design basis; final approval after a Unity prototype (2026-12-16)

The owner's answer on `mockups/d2/index.html`, summarised from the owner's German message (verbatim points in quotes):

- "D2 ist die bevorzugte gestalterische Grundlage." No further design direction and no restart of the art direction.
- The new machine shapes are accepted in principle, and the four visible stages stay.
- The larger spacing between positions is accepted in principle, provided the camera, layout and accessibility requirements are met.
- The R1.1 / later F007 / future split stays.
- "Die endgültige visuelle und technische Freigabe erfolgt nach einem repräsentativen Unity-Prototyp."
- **Machines:**
  - Miner: keep the tower, but the drilling and the mechanics must read.
  - Smelter: better steel, stone and heat surfaces, with subtle warm light accents.
  - Press: later stages must differ more (more massive frames, visible hydraulics, reinforcement, a convincing press stroke).
  - Assembler: credible, time-offset robot motion and a visible production process.
  - Depot: should become an automated storage plant (depth, material intake, visible pallets, an automatic stacker crane, a fill display that stays exact to the game state, high-quality prestige finishes).
- **Materials:** "Stylized Industrial 3D – hochwertige industrielle Miniaturwelt": chamfered edges, differentiated steel, iron, copper and concrete, subtle wear, mechanical detail, controlled highlights, contact shadow. No photorealism, no high-resolution textures without visible benefit; prefer the existing toon pipeline.
- **Lower area:** the sawtooth roof is too dominant and repetitive. Wanted: varied, asymmetric industrial architecture, credible technical structures, a spatial link to the depot and the site, and no large unrelated surfaces; World Bible rules apply.
- **Growth:** the environment must grow visibly from early to late ("eine Fabrik aufbauen"): foundations, workshop buildings, storage, channels, pipe bridges, maintenance areas, lighting and prestige refinements. Each change is tied to existing game states, with no gameplay bonuses, no new save fields and no fictitious production.
- **Atmosphere:** keep the dusk; improve the sky gradient, the warm and cool mix, the layer separation, the machine-to-environment link and the light; avoid regular, symmetric layouts. The warning cues stay on top, and the gameplay grid does not change.
- **Unity prototype**, the next focus, in the real render pipeline and without affecting production states. It must contain:
  - the Miner early and late, the Smelter early and late, and at least one more machine;
  - a section of the new architecture;
  - contact shadows and materials;
  - the existing warning and upgrade cues;
  - at least one functional animation;
  - a first pre-rendered environment asset.
- **Validation:**
  - Measured on the physical Pixel: the GPU margin (about 0.53 ms), budgets, frame time and hitches, draw and SetPass calls, overdraw, memory, animation, stage and tier switches.
  - Layout sizes, portrait and landscape, 200 % text, reduced motion.
  - Blender numbers are no proof.
  - Investigate or fix the known hitches per the F007 plan.
- **Result** is a compact decision page with:
  1. D2 vs the improvements;
  2. real Unity screenshots;
  3. animation clips or GIFs;
  4. early, mid and late growth;
  5. stage comparison;
  6. measured performance;
  7. open risks;
  8. a concrete implementation recommendation within F007.
  
  Plus independent Art Direction, Technical Art, Mobile UX and Game Design reviews of the actual rendered results. No duplicate work packages and no unnecessary new features.

Consequence: T690 stays open until the owner approves after the Unity prototype. The prototype is a DevTools spike (no production scene, prefab or `Prototype/C` change). Hitch work follows T696's scope and record.

## T690 decision: D2 approved with conditions; Gate A studies next (2026-12-17)

The owner answered the D2 decision page (`mockups/d2/entscheidung.html`) with a written brief. It was pasted into the #904 session and forwarded verbatim. Key quotes:

- "The owner approves the D2 Industrial Diorama Refinement direction as the binding visual foundation for F007, subject to the additional conditions described below."
- "Do not restart the visual redesign or introduce an unrelated D3 direction."
- "Machine geometry is approved. Its current presentation is not yet considered final."

The conditions, as summarised from the owner's brief:

- **V01 Lighting, colour and material presentation.** Three comparable Unity lighting studies: A Industrial Daylight, B Warm Industrial (the preferred direction to explore), C Refined Dusk. Use identical framing, layout and stages for all three; no geometry change to compensate for lighting; no photorealism, excess bloom or shader complexity.
- **V02 Camera composition.** The active factory becomes dominant; about 65 % coverage as an exploratory target. Covers row spacing for S3, HUD-safe framing, portrait and landscape, and side-by-side comparisons of the current and proposed compositions.
- **V03 Living factory.** Production activity readable at the default zoom and tied to the real game state; running, stopped, blocked and idle distinguishable; no fake logistics; reduced motion kept.
- **V04 Utility infrastructure.** The channels must not read as conveyors: covered trenches, grating, ducts, no rollers or directional movement. FR-024 and the global inventory semantics apply.
- **V05 Local lighting.** Warm local light at running machines within the 4-light maximum (or cheaper alternatives); cost measured on the device.
- **V06 Environment refinement.** Selected details (platforms, ventilation, pipes and trays, railings and stairs, floor markings, storage, structure, foreground layering); no clutter; baked where possible; deterministic exports.
- **V07 Prestige identity.** Family-specific geometric progression, especially from T2 to T3, readable at phone zoom and kept distinct from stages.
- **V08 UI consistency.** Cues, icon style, colour semantics, anchoring, touch targets, contrast, HUD and world composition, within F007 scope; other proposals are documented separately.
- **Production architecture** must address the review findings:
  - AO folded into the production toon shader; queues and SRP Batcher compatibility;
  - atlas bleeding and compression;
  - camera, plate and light consistency;
  - runtime grid overlays and bay-based selection;
  - moving-part AO;
  - landscape plates;
  - allocation-free depot switching;
  - reproducible generation.
  
  Spike shortcuts may not be promoted without evaluation, and the simulation, save and progression semantics stay as they are.
- **Performance:** three separate approvals (visual direction, production implementation, final technical acceptance). Re-measure on the Pixel across the listed scenarios (early, mid, full, worst-case S3, highest prestige, full depot, animations, reduced motion, local lights, full HUD, cues, switching, portrait and landscape) for GPU, CPU, percentiles, pacing, memory, GC, draw and SetPass calls, overdraw and thermals. Investigate the long frames with profiling evidence.
- **Evidence** must be actual Unity and device captures, labelled; a concept is never presented as proof.
- **Gates:**
  - A: Unity lighting and camera studies on the existing decision page, then owner approval before locking.
  - B: production integration in the existing dependency order, updating specs, tasks, acceptance criteria and the Art Bible.
  - C: independent AD, Technical Art, Mobile UX, Game Design and Performance/Rendering reviews.
  - D: the final decision package. F007 is not complete while mandatory criteria are unverified.

**Consequences:**
- T690 is decided: D2 is the binding visual foundation.
- Gate A runs next (lighting studies A/B/C, camera studies, the V04 channel redesign shown in them), on the D2 decision page.
- The lighting and framing decisions are not locked before the owner approves them.
- Gate B folds V01–V08 and the review conditions into the existing tasks (T691–T699, T667, T670–T679), with no redundant new tasks.

## Owner decision: portrait only (2026-12-17, brief F007-X3 §2 and §13)

Source: the owner brief "F007-X3 – Premium Industrial Art Direction & Portrait-Only Player Experience" (2026-12-17), relayed by the X3 session (`mockups/x3/plan.md` §1 on `claude/f007-x-holistic-exploration`, 412d1f07).

- **The game is portrait only, and this is binding.** Tablets stay supported as a wider portrait class. There is no landscape anywhere in the player experience. The editor, desktop and the Windows test player may stay flexible.
- Landscape-specific requirements, tasks, tests and acceptance criteria are removed, not carried forward; the superseded requirements are documented explicitly.

Consequence (workstream W3, this session): `spec.md` Session 2026-12-17, FR-011b and "Superseded requirements"; FR-011a, the mobile-landscape capture class, the 640 × 360 class and its T665 Q4 exception are superseded. In `tasks.md`, T693, T697, T682, T687 and T667 now use the portrait classes emuP, tabP and phoneP-card. The new story T700 (WU70) removes the auto-rotation setting, the landscape code branches and the landscape tests. In the Gate A page, the landscape framing F1L is withdrawn. Art Bible v1 stays frozen; v2 (T667) drops its landscape rules.

## Owner feedback on the finale: basic direction accepted, ten points before the final acceptance (2026-12-22)

Source: the owner's message in the finalization session (PR #914). Verbatim:

> Die visuelle Grundrichtung von F007 gefällt mir und wird grundsätzlich akzeptiert. Behalte Variante C, die aktuelle Farbwelt, die diagonale Maschinenausrichtung und die gebündelten Kupferleitungen bei. Die abweichende Drehung der Montagemaschine akzeptiere ich. Das Texturbudget von 16 MB ist vorbehaltlich der Gerätemessung in Ordnung. Bitte vor der finalen Abnahme noch folgende Punkte bearbeiten:
>
> 1. Upgrade-Symbole optisch beruhigen, ohne die nachgewiesene Lesbarkeit und Touch-Fläche zu verschlechtern.
> 2. Überdeckung der Gießpfanne durch das Warnsymbol beheben.
> 3. Symbolabstände bei geöffneter Maschinenkarte verbessern.
> 4. Überlappungen bei 200 % Schriftgröße beseitigen.
> 5. Überdeckung der Ladefläche auf Tablets korrigieren.
> 6. Die vier bekannten automatisierten Testlücken schließen.
> 7. Vollständige Testergebnisse und Release-Build-Nachweise ergänzen.
> 8. Die HTML-Abnahme vollständig fertigstellen und sämtliche Platzhalter ersetzen.
> 9. Die Pixel-Messung vorbereiten und dafür meine Freigabe abwarten.
> 10. Anschließend den finalen Stand erneut unabhängig prüfen lassen.
>
> Keine weitere grundlegende Überarbeitung der Maschinenmodelle. Keine Erweiterung des vereinbarten Featureumfangs. Die finale Abnahme und der Merge bleiben offen.

What this decides:

- Accepted in principle: the visual direction. Kept: Variant C (row pitch 3.6), the colours, the diagonal machine orientation, the bundled copper lines.
- Accepted: the different turn of the Assembler (a quarter turn against the reference, for a silhouette apart from the Press).
- Accepted subject to the device measurement: the 16 MB texture budget (`budget-set-v2.md`). Without that measurement it is not final.
- Not decided, still with the owner: the final visual acceptance, the time slot for the Pixel measurement, the merge of PR #914, the human ratings, and the signatures under T669.
## Owner order: finish F007 with the additions that still make sense (2026-12-23)

Source: the owner's message in the finalization session (PR #914), after the agent had listed what it still considered worth doing. Verbatim:

> Nein, f008 arbeite ich morgen weiter aus. Was ich von dir brauche ist, dass du f007 komplett abschließt. Inklusive deiner noch sinnvollen Ergänzungen. Arbeite dafür bis heute früh 10 Uhr weiter. Wenn token Limit erreicht wird, warte den refresh ab und arbeite dann weiter. Ich wünsche dir viel Erfolg und freue mich auf dein Ergebnis morgen. Nur Pixel Tests bitte nicht machen . Im Idealfall gast du eine HTML Seite am Ende für mich, die ich analog wie alle anderen reviewen kann.

What this decides:

- The agent's own additions belong to F007. The agent reads them as the five it had listed (T707-T711 in `tasks.md`): Press signs clear of its parts, more space between two warnings, a moment when a machine reaches its next stage, sparing steam and glow, a livelier depot with goods on the loading bay. They widen the scope that the message of 2026-12-22 had closed, and nothing else does. The owner can reject each one alone; T707 and T708 share a commit, and T709 uses the mesh of T710, so taking one out is a small change with a test run, not always a bare revert.
- Not part of it: calmer warnings for a material shortage and every change of the interface. They wait for F008, which the owner works out.
- No run on the Pixel phone.
- Not decided by it, still with the owner: the final visual acceptance (now with the additions), the Pixel measurement, the human ratings, the signatures under T669, the merge of PR #914.

## Owner acceptance in principle and seven last points; phone measurement released (2026-12-23)

Source: the owner's message in the finalization session (PR #914). Verbatim:

> Die visuelle Umsetzung von F007 gefällt mir inzwischen sehr gut.
> Die grundsätzliche visuelle Richtung und alle fünf Ergänzungen
> können beibehalten werden.
>
> Keine weitere grundlegende Überarbeitung der Maschinenmodelle,
> der Perspektive oder der Fabrikumgebung.
>
> Vor dem Abschluss bitte noch folgende Punkte bearbeiten:
>
> 1. Prüfe die Verständlichkeit der Produktionszustände.
>
> Im Video zum Stufenwechsel sind insbesondere zwischen
> 1,8 und 2,8 Sekunden Schmelzöfen sichtbar, die gleichzeitig
> glühen, dampfen und eine rote Warnung anzeigen.
>
> Prüfe das Zusammenspiel aus tatsächlichem Produktionszustand,
> Animation und bewusst verzögerter Warnungsanzeige.
>
> Dokumentiere, ob Spieler eindeutig erkennen können, welche
> Maschinen produzieren und welche tatsächlich stillstehen.
> Führe dafür den vorgesehenen Schnelltest durch beziehungsweise
> bereite ihn zur unabhängigen menschlichen Bewertung vor.
>
> 2. Vermeide die widersprüchliche Anzeige eines belegten Lagers
> mit sichtbaren Kisten und gleichzeitig 0 % Füllstand.
> Bei positivem Füllstand unter einem Prozent bitte <1 % anzeigen,
> sofern dies mit den bestehenden UI-Vorgaben vereinbar ist.
>
> 3. Korrigiere im Abnahmedokument die Beschreibung der visuellen
> Mindestbewertung entsprechend der verbindlichen Spezifikation.
> Alle acht Dimensionen müssen die geforderte Mindestbewertung
> erreichen.
>
> 4. Untersuche bei der Pixel-Messung insbesondere die GPU-Zeit,
> Frame Times, Speicherallokationen, Wärmeentwicklung und
> Langzeitstabilität.
>
> Falls die GPU-Grenze überschritten wird, führe reproduzierbare
> Vergleichsmessungen mit und ohne Dampf und Glut durch.
> Entferne die Effekte nicht vorsorglich.
> Optimiere zuerst die tatsächlich gemessenen Engpässe.
>
> 5. Prüfe die vollständige Touch-Bedienbarkeit mit geöffneter
> Maschinenkarte und bei maximaler Schriftgröße.
>
> 6. Schließe die vorgesehenen unabhängigen Endbewertungen,
> Erkennbarkeitstests und den Farbsehtest entsprechend der
> Spezifikation ab. Menschliche Bewertungen dürfen nicht durch
> Agentenbewertungen ersetzt werden.
>
> 7. Aktualisiere anschließend die Abnahmedokumentation mit den
> tatsächlichen Ergebnissen und einer eindeutigen Merge-Empfehlung.
>
> Die weitergehende Überarbeitung der Benutzeroberfläche,
> der Warnungsgestaltung und zusätzliche dekorative Elemente
> bleiben für F008 beziehungsweise spätere Features vorgesehen.
>
> Keine weitere Scope-Erweiterung innerhalb von F007.
>
> Die Freigabe zur Messung auf meinem Pixel und die endgültige
> Merge-Freigabe erfolgen separat.
>
> Den Pixeltest kansnt du starten. Port […]

(The port number was left out by the agent; the rest is word for word.)

What this decides:

- The look and all five additions (T707-T711) stay. No further basic rework of machines, perspective or environment.
- The measurement on the owner's phone is released (last line). The merge is not.
- Human ratings stay open until people gave them. Agents may only prepare them.
- Interface, warning design and further decoration wait for F008.

## Owner decision: graded GPU limit, power and heat (2026-12-23, during the phone measurement)

Source: the owner's message in the finalization session (PR #914). Verbatim:

> Die GPU-Grenze von 3,5 ms bleibt unser bevorzugtes Performanceziel.
>
> Überprüfe zunächst die bisherigen Messwerte. Im ursprünglichen performance-r1.md sind die 3,82 ms als P95 dokumentiert. Der GPU-Mittelwert beträgt dort 2,98 ms. Korrigiere gegebenenfalls die darauf basierenden Aussagen im Abnahmedokument und im Leistungsbudget.
>
> Für die finale Bewertung gilt:
>
> - GPU-Mittelwert bis 3,5 ms: Ziel erreicht.
> - Zwischen 3,5 und 4,5 ms: akzeptabel, sofern alle übrigen Performance- und Qualitätsziele erreicht werden.
> - Über 4,5 ms: Ursachen untersuchen und nach Möglichkeit optimieren.
>
> Die bestehenden Anforderungen an stabile 60 FPS, Frame Pacing, Speicherverbrauch und thermische Stabilität bleiben erhalten.
>
> Beurteile zusätzlich die Leistungsaufnahme und Wärmeentwicklung bei längerer Spielzeit.
>
> Entferne keine visuellen Features ausschließlich aufgrund einer geringfügigen Überschreitung des GPU-Zielwerts.
>
> Bei notwendigen Optimierungen haben technische Verbesserungen Vorrang vor einer Reduzierung der visuellen Qualität.
>
> Dokumentiere die Anpassung des Performancebudgets und die tatsächlichen Messergebnisse transparent.

What this decides:

- The GPU mean on the phone has three grades (`budget-set-v2.md`). The message names the mean only; the p99 limit of 6 ms is not mentioned and stays as it was.
- Between 3.5 and 4.5 ms the result counts as acceptable only when every other limit holds.
- Power and heat over a longer session are part of the assessment. No limit for power was set; the F006 look on the same phone is the comparison.
- No visual feature goes because of a small excess.

## Owner decision: memory budget and release of F007 (2026-12-23, evening)

Source: the owner's message in the finalization session (PR #914), in answer to the second phone report (+51 MB against a limit of 20 MB). Verbatim:

> Als neues vorläufiges Speicherbudget gelten:
>
> - Zielwert maximal 40 MB zusätzlicher Prozessspeicher.
> - Bis 60 MB tolerierbar, sofern technisch nachvollziehbar,
>   kein fortlaufendes Speicherwachstum besteht und keine
>   relevanten Nachteile für die unterstützten Geräte entstehen.
>
> Dokumentiere verbleibende Unsicherheiten ausdrücklich.
>
> Damit kannst du F007 abschließen. Ich gebe die Friegabe

What this decides:

- The memory limit of +20 MB is replaced by a provisional one: goal +40 MB, tolerable up to +60 MB under three conditions (`budget-set-v2.md`; checked in `performance-final.md`, section 10).
- F007 may be closed. The agent reads this as the separate merge release for PR #914 that the earlier orders reserved.

What it does **not** say, so nothing is claimed:

- The human trials have not taken place. SC-002, SC-008 and SC-009 are not passed; the owner released the feature with this point open and listed.
- The new way to count the slowest percent of the GPU time was not mentioned.
- Art Bible v2, World Bible v0.4 and budget set v2 were not named one by one. They stay drafts until the owner signs them (T669); only the memory and GPU limits in the budget are the owner's words.
