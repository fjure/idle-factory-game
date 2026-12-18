# F007-X5 V08 — "Industrial Command" UI mockups (3 variants)

Owner mockups before planning (AGENTS.md "Mockups before building"). Static HTML/CSS/inline SVG, renders offline, no JS framework, no external fonts or CDNs. Portrait only (390x844 pt phone, 820x1180 pt tablet). Presentation only: no gameplay rule is changed. Binding brief: `../../brief-x5-integrated-production-experience.md` §10 (V08), §11, §12, §6.

## Files

| File | Purpose |
|---|---|
| `index.html` | German owner page: intro, the three variants side by side per screen, "what is different", recommendation, two taste questions |
| `variant-a.html`, `variant-b.html`, `variant-c.html` | One variant each at full size: main view, machine selected (100 %, 200 % top, 200 % scrolled to end), Research panel, icon family, warning pins, type specimen, hold-to-buy anatomy, measured contrast, motion note. Variant A also has the tablet frame |
| `icons-a.svg`, `icons-b.svg`, `icons-c.svg` | The 12-icon family of each variant as a standalone sheet |
| `img/bg-render-soft.webp`, `img/bg-unity-soft.webp` | X4 world backgrounds (copied, unmodified) |
| `provenance.json` | Author, tools, source images with hashes |

Open `index.html` first. The "Safe Areas" checkbox at the top toggles the pink dashed safe-area lines (top 47 pt, bottom 34 pt).

## Shared screen contract (identical in all variants)

- Main view: cash + rate, three stock chips (Eisenerz 0 / "leer", Eisenbarren 220, Teile 38), global storage "262 / 16.000", goal ("Fabrik Stufe 5", 51 %), one notification with a "+1" queue count, bottom navigation (Fabrik, Forschung, Aufträge, Gegenstände, Industrie), settings button top right, a calm state pin on the Schmelzofen, two free build slots (44 pt targets).
- Machine selected (Schmelzofen, Lv 24): the world camera shifts up so the machine and its selection ring stay above the dock; the HUD collapses to the cash line; the dock replaces the navigation while open. Dock content: header, state banner (state, reason, what resolves it), key stats, bulk selector (x1 / x10 disabled "zu teuer" / Max x9), one buy button with cost, hold hint.
- Panel: Research with 6 rows covering every row state (done, buyable, locked with reason, too expensive with shortfall).
- 200 % text: same screen with `--ts: 2`; every text size is `calc(Npx * var(--ts))`.
- Data and effect texts come from the X3.1 U4 mockup (Eisenerz, Eisenbarren, Förderanlage, Schmelzofen, research names and effects) so this stays consistent with the rule set; numbers for costs are mock values.

## Variants

**A — Armatur (recommended).** Dark walnut + brass rims + cream enamel faces. Round forms: icon medallions, a goal dial (conic gauge), pilot-lamp pins with a pointer tail, a three-position slide switch for x1/x10/Max, a brass rail navigation whose active button lights up and gets an underline. Dock = bright enamel control plate with a level dial. Fonts: Bahnschrift/DIN-style condensed, system fallbacks.

**B — Stahlblech.** Dark slate, amber line-art, chamfered corners drawn with `clip-path`, hazard-stripe accents, monospaced numerals. Asymmetric HUD: top bar, a vertical stock rail on the left, a "ticket" goal with a 20-segment bar, slim notification strips. Pins are chamfered tags on a thin leader line with a diamond foot. Dock = spec sheet with a tab carrying the machine name; buy button has a progress strip for hold.

**C — Ton.** Light warm paper, thick rounded shapes with a tactile bottom edge, floating capsules, a floating navigation island, a goal card with a world thumbnail cropped (CSS `background-position`) from the X4 render, speech-bubble pins, a bottom sheet with a grab handle, tile grid and a very large buy pill that fills during hold.

Why three: they differ in layout (centred plate vs left rail + ticket vs floating capsules), material (brass/enamel vs steel vs clay), shape language (round vs chamfered vs soft squircle), nav pattern (rail vs tabs vs island), dock composition and warning anatomy, not only in colour.

## Brief §10, bullet by bullet

| §10 requirement | Where shown |
|---|---|
| Not merely recolour rectangular panels | Each variant has its own shapes: conic dials, medallions, slide switch (A); clip-path chamfers, tags on leader lines, segment bars (B); capsules, island nav, thumbnail card, bottom sheet (C) |
| Resource indicators, production rate | Main view, all variants; rate also in slim HUD and (at 200 %) in the dock's "Fabrik gesamt" row |
| Bottom navigation | Rail (A), tab tray with lifted active tab (B), floating island (C); labels always visible, active state by fill + underline/bar, not colour alone |
| Machine selection / control panels / upgrade / bulk buying | Screen 2 in each variant |
| Inventory, Contracts, Items, Industry/prestige, Settings | Nav entries and icons exist; Settings is the top-right button; inventory is the storage bar plus stock chips. **Only Research is drawn as a panel.** Contracts, Items, Industry/Prestige and Inventory panels are not mocked up here |
| Notifications | Toast ("Schmelzofen steht: Erz fehlt", "+1" queue) in all; B shows a stack with a success strip |
| Goal progression | Dial (A), segmented ticket (B), thumbnail card with bar (C) |
| Warning indicators redesigned | Pins ~28 px visible, hit area 44 pt, sit above/beside the machine (never over its body), tether/tail points at it; no pixel plates. Glyph per state: Eingang fehlt (tray + dashed arrow), Lager voll (full bin + overflow ticks), Pausiert (pause in ring). Legend on every variant page. State = glyph + text, never colour alone |
| Typography | Specimen per variant page; system fonts as stand-ins, final licensed font is an open question |
| Icons | 12 per variant (`icons-*.svg`): Geld, Eisenerz, Eisenbarren, Zahnrad/Teil, Forschung, Industrie/Ära, Auftrag, Gegenstand, Einstellungen, Eingang fehlt, Lager voll, Pausiert. Same motifs and 24-grid, drawn differently per variant (duotone brass / thin miter line / thick soft fill) and framed differently (medallion / chamfer / squircle). Not generic: ore chunk, ingot, factory with chimney, clipboard with check, etc. A final family would be redrawn per chosen variant |
| UI transitions | Motion note on each variant page; world shift 0.45 s, pulse 2.4 s, both off under `prefers-reduced-motion` (the mockup already honours it) |
| Adaptive dock placement | Phone: dock at bottom, camera shifts the selection above it. Tablet (A): the right-hand Ofen is selected, so the dock floats bottom-left. Rule to implement: dock docks on the side away from the selection and the camera auto-scrolls so the selection is never covered |
| Selected machine visible | Screens 2 and 4: ring + machine above the dock at 100 % and 200 % |
| Accessible touch targets | Every button, chip, row action, nav item and pin has min-height/width 44 pt (pins via a 44 pt wrapper) |
| 200 % text, complete information access | `variant-*.html` show 200 % top and scrolled-to-end frames. Dock is a flex column: header fixed, scroll area, buy row fixed. Nothing is `display:none` content: duplicates only (e.g. subtitle moves from header into the scroll area, the hold hint moves from the footer into the scroll area, the slim HUD rate moves into the dock's "Fabrik gesamt"). Title and cost wrap instead of truncating |
| Bulk purchasing, predictable hold-to-buy | x1 / x10 / Max selector; disabled x10 explains itself ("zu teuer"); Max shows its count (x9). Anatomy strip on each variant page: Bereit, Halten (fill grows, each step buys the selected quantity), Zu teuer, Abgebrochen. Rule shown in hint: hold repeats the selected step, release stops, dragging away cancels with nothing bought (carries X3-05) |
| Contextual machine information | State banner names state, reason and recovery; "Alle Maschinen-Daten" has Tempo, Eingang, Ausgang, Lager, Nächster Umbau, Fabrik gesamt. Lager-voll text is in the legend; in-world it is the same pin with the other glyph |
| Commercially polished, not dev tool / dashboard | Subjective: material cues, lit/rim treatments, tactile edges. For the independent UI/UX review |

## Accessibility notes

- Contrast, measured (WCAG relative luminance) on the key text/background pairs. Minimum per variant: A 5.94:1, B 6.19:1, C 5.11:1; all listed pairs are >= 4.5:1. The full per-pair table is in each `variant-*.html`. Text always sits on a panel fill, never directly on the world image (except the system status bar).
- Disabled states (x10 "zu teuer", locked/poor research rows) keep >= 4.5:1 for their text and add a shape change (hatching, dashed border, lock glyph), not only dimming.
- Not colour alone: nav active = fill + underline/bar + bold; pins = glyph + text in notifications and dock; research rows = glyph + text per state; empty Erz chip = "leer" text.
- Reduced motion: no pulse, camera jumps, dock only fades. Independent switches for motion/audio/haptics (brief §12) are Settings content, not drawn here.
- Screen reader: roles/labels are in the markup (`aria-label` on icon buttons and pins, `role=status` on banners/toasts, `aria-pressed`/`aria-disabled` on the bulk selector, `role=progressbar`), as a spec for the Unity accessibility layer.

## Empty/error states

Shown: input missing (pin, toast, dock banner, "leer" chip), unaffordable bulk step, locked research with reason, unaffordable research with shortfall, cancelled hold, free build slot.
Not shown: storage-full on a machine in the scene (icon and legend only), paused machine in the scene, offline-return summary, empty contract/item lists, prestige confirmation, save/load error, notification overflow beyond "+1". These need a follow-up round or are Unity-implementation details to review against the plan.

## Gameplay-change proposals (kept separate, not part of the mockups' scope)

1. "Pausiert" implies a player pause action per machine. The U4 rules have no such action. Either drop that glyph or propose a pause feature to the owner. It is drawn only to complete the icon family.
2. The stock chips show Eisenerz, Eisenbarren and a generic "Teile" count; the rule set also has Eisenplatte and Zahnrad. A decision on what the HUD summarises (all four, top two, or one tappable "Lager") is needed.
3. Showing "Fabrik gesamt" rate in the dock requires the Core to expose the factory-wide rate (it is already needed for the HUD).

## Open risks

- Variant A risks ornament vs. small text at 200 %; mitigation: numbers and text always on flat panel fills.
- Variant B's chamfered clip-path outline is cheap in HTML but needs 9-slice or mesh-based panels in Unity (clip-path has no uGUI equivalent). Variant C's soft tactile shapes are the cheapest to build in uGUI (rounded 9-slice) but the least distinctive.
- Only one render viewpoint was available; the world may change (X4 final composition, camera tiers) and pin anchors must be derived from machine bounds, not fixed pixels.
- 200 % text on a 390 pt screen leaves about 200 pt of scroll area in the dock. That passes the "complete access" rule but is tight; the independent UI/UX review should judge it on device.
- Fonts are placeholders. A licensed condensed face (A/B) or rounded face (C) must be picked and imported as a TextMeshPro asset, with German glyph coverage and tabular numerals.
- Brass gradients, conic dials and drop shadows in CSS are cheap in a browser; in Unity they become baked sprites or shader work (UI draw-call and overdraw budget, brief §13) and must be measured.
- The tablet frame covers one screen of one variant only.

## What becomes Unity work (V08 workstream, own acceptance criteria)

- Theme asset: palette, type scale (11/12/13/14/15/17/20/24/28 pt with a text-scale multiplier), spacing, 9-slice sprites for plates/rims/buttons.
- Components: stock chip, goal card/dial, toast queue, nav bar, dock (header, state banner, details disclosure, bulk selector, hold-to-buy button with cancel logic), research row, state pin (world-space, anchored to machine bounds, 44 pt hit area, screen-space size capped).
- Adaptive dock placement and selection-visible camera shift (the camera rule must not change authoritative state, brief §6).
- Icon set as an SVG-to-sprite atlas for the chosen variant.
- Layout rules for 200 % text, safe areas and tablet portrait (dock side-switching).
- Reduced-motion handling and tests: >= 44 pt targets, no truncation at 200 %, contrast assertions on theme colours, dock never covers the selection.

## How this was checked

Rendered in headless Chrome at 1300 px width; screenshots inspected for each variant page and the index. Contrast values computed with the WCAG formula in the generator. No device or Unity evidence exists for these mockups, and none is claimed.
