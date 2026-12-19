# F007 M3 direction decision (T636)

DirectionDecisionRecord per `data-model.md`. The owner decides; the parent records. The owner's words are quoted verbatim below. The parent wrote everything outside those quotes.

- **date**: 2026-12-11
- **decider**: owner
- **basis**: `reviews/direction-brief.md` (T635, Issue #831, PR #898, merged as ac8370ed), §6.1 questions Q1–Q3. The owner was also sent `reviews/comparison/sheets/sheet-emuP-t100-dense.png`, `reviews/comparison/context/A-whole-site-context-stage2-dense.png` and `reviews/comparison/context/C-whole-site-context-stage2-dense.png`.

## Owner's answers (verbatim)

The parent asked the three questions in German, with the options of brief §6.1. The owner's answers:

| Question (as asked) | Owner answer, verbatim |
|---|---|
| Q1 "Welchen Look sollen wir für die Fabrikwelt bauen?" | "Mix A+C (Recommended)" |
| Q2 "Soll die normale Ansicht immer die ganze Fabrik zeigen, von der Erzader bis zum Lager?" | "1, aber orientiere duch grundsätzlich mehr an der Optik/Aufmachung von idle Obelisk miner. Da finde ich es als Spieler super ." |
| Q3 "Item-Icons (Erz, Barren, Teile) und gemütliche Details – wann?" | "Nächstes Feature (Recommended)" |

The Q1 option read: "Formen, Licht und Bewegung von C mit den Farben von A. Zuerst 2–3 umgefärbte Standbilder zur Auswahl, dann einmal ins Spiel bauen und auf dem Handy ansehen." Option "1" in Q2 was "Immer ganze Schleife": the vein, all locations and the depot always visible, with machines still at least twice today's size.

## Owner clarification of the reference (verbatim, 2026-12-11)

The parent asked which qualities of the reference are meant. The owner's answer, verbatim:

> Kräftige, satte, Farbevielfalt
> Einfaches/großes ui, aber nicht zu aufdringliche Nebenelemente (wie die badges)
> Animationen ja, Dopamin Rausch, aber evtl Animationen etwas langsamer?
> Menüs sahen jetzt schon besser aus, bin gespannt wie das alles mit Icons aussieht. Bedeutet überall sollten Icons eingeführt werden, da bisher zu viel Text ist. Bspw beim sjikltree ist eine wall of Text. Ich sehe da eher Icons + Skill Name wie bei idle Obelisk miner und durch Anklicken sehe ich die Beschreibung.

Parent reading. These are generic qualities and become Art Bible v2 and mockup inputs. Nothing from the reference game is copied.

- For F007 (R1 mockups and Art Bible v2):
  - strong, saturated colours and a wide palette, which supports A's colours on C's shapes;
  - simple, large UI, with secondary elements such as badges kept unobtrusive (FR-029 condition 1);
  - animation that is lively and rewarding but somewhat slower in pace. The reduced-motion rule (SC-010) still applies.
- For the next feature (owner Q3: icons deferred): icons replace text everywhere they can. The upgrade/skill tree shows an icon plus the skill name, and tapping it opens the description, instead of a wall of text.

## Record

- **chosen**: Revise R1, "C shapes and light, A colours" (brief §2.4). That means C's meshes, silhouettes, lighting, movement and renderer, recoloured with A's per-material palette. The work starts with 2–3 still recolour mockups for the owner to choose from. One in-engine batch follows, with a look on the phone before M4 production scales.
- **conditions** (brief §3.3, all binding on R1):
  1. Smaller, calmer state indicators (FR-029).
  2. The machine card does not jump: the "storage is full" line keeps its space when hidden.
  3. A storage-full glyph that is distinct from the upgrade chevron, re-trialled under SC-008.
  4. Trunks drawn per World Bible v0.3 s1 (W-01).
  5. An empty location shows a "build here" mark.
  6. The whole loop is in view at the default framing: the vein, all 12 locations and the depot (owner Q2).
- **owner reference added (Q2)**: the owner wants the look and presentation oriented more strongly towards the game "Idle Obelisk Miner", which the owner likes as a player. Parent note: this is a reference for qualities, not a template. F007 does not copy that game's art, characters, layout or branding. In the R1 mockup round (first step of T637's follow-up tasks), the parent asks the owner, in plain language, which qualities are meant. The Art Director translates them into generic Art Bible v2 rules, and the mockups show them. No F007 rule names or imitates another game.
- **rejected**:
  - B, Stylized 3D-to-2D: the owner rejected it in T644 as "too hyper realistic" (`owner-checkpoints.md` T644).
  - A as is: world art 15.1 MB against the 8 MB budget. Its camera is integer-scale only, with no clean fit at 640 x 360, and it fails SC-002 (brief §2.1).
  - C as is: it lacks colour (owner, T644); R1 adds A's palette.
  - R2, a new concept round: not needed, because the owner chose R1.
- **deferred**: item icons (ore, bars, parts) and cosy details move to the feature after F007 (owner Q3). The F007 scope stays the factory world. The cross-look conditions above still apply in F007.
- **geometry** (FR-005): pitch 70 x 54 art px, the F006 lattice, with no bays or grouping. 3 columns in portrait, 4 in landscape. The default fit view shows the vein, all 12 locations and the depot on every required class, including 640 x 360, with each location's hit area at least 44 pt (brief §5).
- **machineAreaFactor**: 2.0, the median body area at the default framing against F006, on phone portrait and tablet (SC-004, ≥ 1.5). If the M4 measurement on tablet falls below 2.0 but stays at or above 1.5, the M4 record reports it to the owner, and the loop is not cropped (brief §5).
- **agent-decided defaults**: brief §6.2, adopted as written. The owner did not veto any line, and may still veto any of them later.
- **evidenceLinks**: `reviews/direction-brief.md`, `reviews/owner-checkpoints.md` (T644), `reviews/performance-m2.md`, `reviews/trials-f007.md`, `rubric/result.md`, `reviews/uiux-f007-m2.md`, `reviews/playtest-f007-m2.md`, `reviews/po-f007-m2.md`, `reviews/world-conformance-f007-m2.md`, `reviews/ux8-per-profile-f007-m2.md`.
- **nextGates**:
  1. T637 (parent): the cleanup plan, regenerating tasks.md for M4–M6 with the R1 mockup round first, analyze, the ledger and the sync.
  2. The R1 mockup round with the owner's choice, including the Idle Obelisk Miner qualities clarified as above.
  3. Art Bible v2 (major version, brief §4.1) and World Bible v0.4 clarifications (brief §4.2).
  4. Budget set v2, after the 10-minute Pixel soak, the release-build check and an allocation attribution run on the chosen look.
  5. Re-scoring SC-002, SC-005 and SC-008 on R1.
- **SC-013**: this record is committed before any M5 Issue exists.

## Confirmation (T665, 2026-12-16): adjust, not yet confirmed

- **Owner verdict**: option 2, "R1 anpassen" (adjust R1). Verbatim words in `owner-checkpoints.md`, section "R1 verdict (T665)".
- **What holds**: **chosen** stays R1 ("C shapes and light, A colours", with the T654 mockup pick). The six conditions, the geometry and the machine-area factor 2.0 stay binding; the factor now applies at half build-out too (taste question 1).
- **What changes**: items a–g and the owner's R1.1 sections 1–5 are built as R1.1 (T689–T697), re-scored (T698), and confirmed or not by the owner on the Pixel (T699). The 640 × 360 / 200 % text hit height below 44 pt (about 39 pt) is now an owner-approved exception to the geometry line, with zoom to ≥ 44 pt kept and tested.
- **Not yet**: the cleanup (T666) and the rule freeze (T667, T668, T670, T671) wait for T699 "confirm". A T699 "reject" falls back to T640.
