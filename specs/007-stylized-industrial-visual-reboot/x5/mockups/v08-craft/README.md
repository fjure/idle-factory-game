# F007-X5 V08 · "Industrial Craft" (hybrid of A "Armatur" and C "Ton")

Round 2 of the V08 UI/UX redesign, following the owner's binding decision in `x5/owner-feedback-interim-2026-12-18.md` (section "UI/UX decision"). Round 1 (`../v08/`) is unchanged.

**Status: mockup, presentation only. Nothing here is implemented, and the fake JS model is not the real economy.** Copy is German (as in the earlier X3.1 mockups); the real Unity UI copy is currently English.

## Files

| File | Purpose |
|---|---|
| `index.html` | German owner page: language, HUD numbers, all screens, the four eras, open questions. Every picture is a frozen embed of `prototype.html`, so page and prototype cannot drift apart. |
| `prototype.html` | The clickable prototype (one file, vanilla JS, no libraries, no network). Seven flows, 100 %/200 % text toggle, reduced-motion toggle, self-test. |
| `img/bg-render-soft.webp` | Unmodified copy of `mockups/x4/renders/phone-after-x4-soft.webp` (the X4 world render). |
| `provenance.json` | Authoring, tools, source image hash. |

## The design in short

One system, not a layout with a button stuck on:

- **Dark frame, warm paper.** The frame (umber `#2A211B`) holds navigation and sheets. Everything that is read sits on warm paper cards (`#F4ECDD`, ink `#2B2019`). From A: the industrial identity and warm palette. From C: soft shapes, humanist type with Bahnschrift numerals, large comfortable targets.
- **Brass only as a hairline.** A 1 px accent line on the nav and on selected items, a thin ring on the machine tab, never a thick gold border.
- **Flat, no gloss.** The primary action is a copper-amber pill (`#E8A35F`, ink `#2B1A0E`, 7.8:1) with a flat 3 px darker underside. No gradients except the progress ring and the hold fill.
- **One signature.** The hold-to-buy button fills from the left as you hold; a thin conic ring shows storage and goal progress.
- **State by glyph and shape.** Locked = lock glyph + hatching; estimated values = dashed outline + "≈" + the word "geschätzt"; missing input = gap-arrow glyph in a ringed badge; storage full = box glyph. Colour is never the only carrier.

## Findings X5-01 to X5-08

| ID | Finding | How addressed | Evidence |
|---|---|---|---|
| X5-01 | Restore the x25 purchase option | Chips x1 / x10 / x25 / Max above one big buy button; the button shows quantity, level jump and cost; unaffordable amounts show a lock glyph + hatching and a missing-amount line. Hold repeats the selected quantity. **Grounding:** x25 is a documented proposal, not an implemented feature (see below). | `index.html` section 2; prototype flow 3; self-test "3 kaufen 1/10/25/max" |
| X5-02 | Smaller permanent HUD | Permanent HUD is Kasse, an estimated-production chip, two 44 pt round buttons (inventory with a storage ring, settings) and a small goal chip. With a machine selected only the cash pill remains and the nav is replaced by the dock. | Table below |
| X5-03 | Clear access to the global inventory | Two always-visible entries: the inventory round button in the HUD (shows storage fill) and "Lager" in the nav; the "≈ Produktion" chip opens it too. The Lager screen holds goods (ore, bars, plates; gear shown locked), net rates, sale price, sell 1/10/100/all, auto-sell per good, and an items tab. | `index.html` section 3 |
| X5-04 | Estimated production value vs realised cash income | Two visibly different kinds of value. **Kasse / "Eingenommen"**: realised, solid outline, tag "echt". **Produktion ≈ and Lagerwert ≈**: dashed outline, "≈" and the tag "geschätzt". The inventory screen also splits recent realised income into sales, auto-sales and contracts. See the semantics below. | `index.html` section 3; prototype Lager |
| X5-05 | Identity across the four eras | One skin system (`data-era`), only a handful of tokens change: frame tone, hairline colour, signal lamp, a barely visible surface texture. Paper, type, shape and layout are identical in all four eras. Shown for main screen, Lager and machine dock. | `index.html` section 6 |
| X5-06 | 200 % text, less scrolling | At 200 % the nav becomes a 3x2 grid, the HUD wraps, details merge into the state card, the buy row (chips + button) is fixed outside the scroll area. | Table below |
| X5-07 | Research dependency visualisation | **Case applies: real prerequisites exist.** Dependency lines are drawn, and the prerequisite also appears as text ("Braucht: ..."). At 200 % the tree switches to a list because lines do not survive large text. | Citations below; `index.html` section 4 |
| X5-08 | One clickable prototype | `prototype.html`, vanilla JS, no libraries. Seven flows with an auto-ticking checklist, 100 %/200 % toggle, reduced-motion toggle, mockup time x1/x10/x60, restart, demo shortcuts. A built-in self-test drives the same action code as the buttons (title shows `SELFTEST OK`). | `prototype.html` (button "Selbsttest", or open with `#selftest=1`) |

### X5-02 and X5-06 numbers (measured)

Method: headless Chrome, 390x844 viewport; the area of the union of all permanent HUD elements (resp. the nav bar) divided by 390x844; for scroll distance `scrollHeight - clientHeight` of the scrolling info area of the machine dock at 200 % text. A and C were measured from the round-1 files, Craft from `prototype.html` with the same script. Short toasts are excluded.

| | Permanent HUD | Navigation | Together | 200 % machine dock scroll distance |
|---|---|---|---|---|
| A "Armatur" (before) | 22.1 % | 11.4 % | 33.5 % | 941 px |
| C "Ton" (before) | 21.0 % | 7.6 % | 28.6 % | 868 px |
| **Industrial Craft** 100 % | **7.0 %** | **6.7 %** | **13.7 %** | n/a |
| Craft, machine selected | 1.2 % (cash only) | 0 % (dock replaces nav) | 1.2 % | n/a |
| Craft 200 % main view | 15.0 % | 12.9 % | 27.9 % | n/a |
| **Craft 200 %, machine dock** | 3.3 % | 0 % | 3.3 % | **149 px** (blocked state, worst case); 78 px (running, miner) |

At 200 % the main view is roughly as large as A/C at 100 %, which is expected for doubled text; the dock, where the work happens, is the case that matters. Inventory and research screens scroll more at 200 % (inventory 1399 px, research list 1984 px) because they are long lists by nature; the key figures (cash, rates, sell) are at the top.

### X5-01 grounding: buy-amount options

- **Production UI today:** no bulk-upgrade control. `Assets/IdleFactory/Unity/UI/` was searched for x25 / bulk upgrade controls: none. The only quantity steps are the dev time scale `Unity/UI/DevTools/DevTimeScale.cs:8` (x1/x10/x60/x600/Max, unrelated) and the **sell** steps `Assets/IdleFactory/Content/Iron/iron-factory-content.json:15` (`sellSteps` 1, 10, 100, all). Machine upgrades are one level at a time.
- **Spec:** the 007 `spec.md` has no bulk requirement (searched for bulk / x10).
- **Where x10/x25/Max is documented:** `specs/007-stylized-industrial-visual-reboot/mockups/x/decision-brief.md:54` (idea: machine bottom sheet with x1/x10/x25/Max) and `:121` ("The game has no bulk purchase today ... new player feature with its own command and tests"); `mockups/x/reviews.md:66` (bulk buying is a new application feature, no bulk-buy command today); `mockups/x2/plan.md:14` and `:33` (folded into F007; U4 mockup covers x1/x10/x25/Max); `mockups/x3-1/plan.md:26` (X3-05: hold-to-buy vs x10/x25/Max); `x5/brief-x5-integrated-production-experience.md:325,346,397,416` (bulk buying and feedback coalescing).
- **Conclusion:** x25 is a proposal, restored here as design. It needs a new application command plus Edit Mode tests (gameplay proposal, below). The prototype model buys n levels with a summed price; the price formula is a mock.

### X5-04 grounding: estimate vs realised

All paths under `Assets/IdleFactory/` of worktree `w/t700`.

- **Realised:** cash changes only through sales, auto-sell and contract rewards. `Core/Run/Application/FactoryValuation.cs:13-83` defines the factory value breakdown: Cash, **StockValue ("the income of selling that stock now", an estimate)**, invested machine / storage / factory cost; "RP, Research, contract rewards and spent Items are not part of the value". Sale price: `Core/Run/Application/RunSnapshots.Economy.cs:45-60` (`SalePricePpm`; floored once per sale). Wiki `wiki/pages/f005-batch-a-economy-and-contracts.md:15` (`SalePricing.Value`; auto-sell and Factory Value route through it), `:16` (Sell / SellAll return a result with the cash earned), `:23` (contract reward: cash from `SalePricing.Value`, one ratio floor); `wiki/pages/f005-batch-b-auto-deliver-and-production.md:14,24` (auto-deliver; reserve keeps contract stock out of auto-sell).
- **Rates:** `Core/Run/Application/RunSnapshots.cs:219-246`: per resource `ProductionPerMinuteMicro`, `ConsumptionPerMinuteMicro`, `NetPerMinuteMicro` ("net before auto-sales"), `AutoSold` at `:225`. These are **per minute units**; no per-second income field exists.
- **Existing inventory panel:** `Unity/UI/Panels/InventoryRatesPanel.cs:11-16` shows per unlocked resource stock, net rate per minute, sale price and the auto-sell toggle.
- **No invented rule:** the Core has no "income per second". The mockup's "≈ Produktion +X €/min" is therefore a presentation-side derivation (sum of net units per minute x sale price), labelled "geschätzt" and flagged as an open question. "Kasse" and "Eingenommen zuletzt (60 s): Verkauf / Auto-Verkauf / Aufträge" are realised money.

### X5-03 grounding: inventory and item types

- Inventory surface: `Unity/UI/Panels/InventoryRatesPanel.cs:11-16`; hub entries `Unity/UI/HubPanel.cs:45-51,449-450` (Market / inventory, Contracts, Items, Research which hosts Industry, Prestige). Items are a separate panel today (`Unity/UI/Panels/ItemsPanel.cs`).
- Item types, from `Content/Iron/iron-factory-content.json` (items around lines 522, 539, 557): `item.diamond-drill-head` (tier 1, 60 s, miner output x2), `item.flux-catalyst` (tier 2, 90 s, press + smelter speed x1.4), `item.overclock-core` (tier 3, 90 s, factory speed x1.2).
- Resources (lines ~36-65): iron.ore (price 1, always), iron.bar (3, after ore produced), iron.plate (8, factory level >= 2), iron.gear (24, factory level >= 3). The mockup shows ore, bar, plate and a locked gear row; the unlock rules for plate and gear are mock.

### X5-07 grounding: research structure

`Content/Iron/iron-factory-content.json` research entries (ids at lines 573, 597, 615, 639, 663, 682, 706, 730, 753; `prerequisites` at 581, 605, 623, 647, 671, 690, 714, 738, 761; `rpCost` at 576, 600, 618, 642, 666, 685, 709, 733, 756). It is a **prerequisite DAG**:

- miner-tuning -> smelter-tuning (needs miner Lv 2) -> press-tuning (smelter Lv 2) -> assembler-tuning (press Lv 2)
- miner-tuning -> tool-discount (miner Lv 1) -> warehouse-planning (tool Lv 2)
- miner-tuning -> deep-veins (miner Lv 3; machine output x2)
- bargaining -> market-analysis (bargaining Lv 2; gear price)

Roots: miner-tuning and bargaining. The tree in the prototype draws exactly these edges (as elbow lines; solid green when met, dashed when open). Research costs are RP with `rpCost` base and growth (1.5; market 1.6). Effect values (`valuePerLevelPpm` 1050000 etc.) are read here as x1.05 per level; that interpretation is an open question. The mockup also does not show the assembler, warehouse expansion and gear market effects (no machine / feature for them in the mock), but the nodes and their lines exist.

### Reset list for "Neu gründen"

`Core/Run/Application/PrestigeTransition.cs:186-206`: reset = cash, stock, machines, priorities, auto-sell, expansion, contracts, research, research points, active effects, overdrive, unlocks; preserved = influence points, industry upgrades, items. Preview shape (factory value, threshold, missing value): `:94-165`; build: `:221-253`. The prestige threshold and influence-point formula in the prototype are mock values.

## Prototype flows (X5-08)

1. **New factory.** Welcome card, "Fabrik starten", start cash 37 (real `startingCash`, content line 5).
2. **Select a machine.** Tap the miner or smelter in the world, or a pin (pins appear only for states: missing input / storage full). The world shifts up so the machine stays visible above the dock.
3. **Buy x1, x10, x25, Max with hold-to-buy.** Tap a chip, then the big button: one tap = one step on release; hold > 0.45 s repeats the selected amount about every 0.3 s; release stops; dragging off the button cancels further steps (already bought steps stay and are summarised in a toast). Keyboard: Enter/Space = one step.
4. **Resolve a shortage.** Build the smelter (50 EUR, shown as a blurred "ghost" preview in the world); with a weak miner it stops with "Steht: Erz fehlt"; the state card offers "Förderanlage ausbauen".
5. **Open the inventory.** HUD round button, "Lager" in the nav, or the "≈ Produktion" chip. Sell, toggle auto-sell, switch to Gegenstände and activate an item.
6. **Buy research, see the effect.** Tap a node, see "Jetzt -> Nach Kauf", buy with RP (demo shortcut "+10 FP"). Locked nodes explain what is missing.
7. **Prestige with confirmation, then the new era.** Industrie -> "Neu gründen" -> confirmation listing what stays / what resets -> new era splash. With the shortcut "+5.000 EUR" the threshold is reached quickly. The era follows `min(prestige count, 3)`; the cycle counter keeps counting (proposal, not a Core rule).

Toolbar: text 100 %/200 %, reduced motion (initially follows the OS setting), mockup time x1/x10/x60, restart, safe-area guides, "Selbsttest".

URL hash presets (used by `index.html`): `#embed=1&frozen=1&preset=mid&screen=inv|research|industry&sel=smelter&bulk=25&ts=2&era=0..3&itab=items&rsel=<id>&confirm=1`.

## Accessibility

- Touch targets: every control is >= 44 pt (nav 52, chips 46, round buttons 44, buy button >= 62, research nodes 112x92). At 200 % text the nav buttons are 68 pt.
- Contrast (WCAG), computed for all four eras: text on frame 12.5-13.7:1, secondary text on frame >= 8.6:1, ink on paper 13.5:1, secondary ink on paper >= 6.2:1, button ink on copper-amber 7.7-8.9:1, warning red on paper 5.5:1. Non-text: hairline vs frame 5.0-11.0:1, lamp vs frame 7.4-11.5:1.
- State is never colour only: glyph + shape + word (see above). Estimated values are dashed + "≈" + "geschätzt".
- Reduced motion: the toggle (and the OS preference at start) removes the camera shift, pin pulse and hold-fill transitions. Hold progress stays visible as a static fill.
- Screen reader names on all icon-only controls (`aria-label`); toasts are `role="status"`; the confirmation is `role="alertdialog"`; dock is a labelled section.
- 200 % text: no truncation of the nav labels (3x2 grid); research switches to a list; buy row fixed.
- Portrait only; safe areas 47 pt top / 34 pt bottom, shown by dashed guides (toggle).

## Gameplay proposals and open questions (not decided here)

1. **x25 / x10 / Max bulk buy is not implemented.** Needs a new application command with Edit Mode tests (see X5-01).
2. **"Produktion ≈ EUR/min"** is derived on the presentation side from net units per minute x sale price. No Core field exists. Allowed to ship, or should the Core expose it?
3. **Hold-to-buy semantics** (tap = one step, hold repeats, drag away stops) and the coalescing of its feedback are a proposal.
4. **Items in the inventory screen** (tab "Gegenstände") instead of the separate `ItemsPanel` of the real UI.
5. **Research effect reading:** `valuePerLevelPpm 1050000` as a compounding x1.05 per level, and the rpCost growth formula.
6. **Pause action** ("Pausiert" in the earlier mock state set) is not a rule in the game; the prototype has no pause.
7. **Plate / gear visibility** in the HUD and their unlock rules are mock (real: factory level 2 / 3).
8. **Era mapping** (era = number of prestiges, capped at the fourth look, cycles keep counting) is a presentation proposal.
9. **Prestige threshold, influence-point formula and all prices, rates and costs** are mock numbers.
10. **Auto-sell vs machine input priority** (what happens to a good that is both consumed and auto-sold) is not shown and needs a rule.

## Unity work implied (for a later plan, not now)

A shared design-token set (frame / paper / accent per era); a UI Toolkit dock with chip group and hold-to-buy; a HUD of four elements; the inventory with a values split; the research tree view (nodes + elbow connectors) next to the existing list; era skins as a USS theme switch. Gameplay: bulk-buy command (open question 1).

## How it was checked

- `prototype.html` self-test (17 checks, all OK): start; select; buy x1 / x10 / x25 / Max (level jumps match the quantity); a hold of several steps; shortage then fix; inventory content; a sale books real cash; research effect; locked node is refused; prestige confirmation; new era with items kept and research reset; era capped at the fourth look.
- Rendered offline in headless Chrome (`--headless=new`) at 390x844 for every screen in `index.html` (100 % and 200 %, four eras); the page was also rendered at 1300 px wide.
- Contrast computed per era with the WCAG formula; touch targets and HUD / scroll numbers measured with an injected script (method above).
- Not checked: real devices, real fonts on iOS / Android (system fonts and Bahnschrift are Windows; Unity will use bundled font assets), screen readers.
