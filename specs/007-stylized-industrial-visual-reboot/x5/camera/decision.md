# Camera decision record, 2026-12-18

Source: `x5/owner-feedback-interim-2026-12-18.md`, "Camera decision" (binding).

## Owner decision
- Variant C: close, production-focused framing with an optional factory overview. Machine readability and animation visibility first.
- Pinch zoom, pan, accessible alternative controls, selection-aware framing, restoration of the previous view after contextual controls close.
- The player's camera preference is preserved across app restarts where the current factory structure permits it.
- No unsolicited camera movement.
- Validate the complete twelve-machine factory with maximum-size machine variants and the final UI. Portrait only.

## What changed in `concept.md`
- New "Decision 2026-12-18" section at the top; C parameters (body floor 56 pt, cap 100 pt, overview button) are now the plan, A and B are no longer candidates.
- Persistence (§4.1) replaces the session-only default: a layout-relative zoom level and focus anchor, stored in a separate `camera-v1.json` beside `display-v2.json` using the `DisplayPreferencesStore` file seam and atomic write (`DisplayPreferencesStore.cs:75-139, 160-166, 296-303`), never in the gameplay save. Invalidated on layout growth or shrink, prestige, missing anchor slot, reset or parse failure; fallback is the default framing.
- Exact restore of the previous view after a card closes, unless the player moved the camera (§5).
- Controls (§5a): pinch, drag, +/- buttons, overview toggle, reset, one-finger double-tap on empty ground (shortcut only), keyboard and pointer equivalents, 44 pt targets.
- Closed list of camera-move triggers and an explicit non-trigger list with a guard test (§5b).
- Work packages gain WP3b (camera preference store) and tests for exact restore and non-triggers; new §9a plans the 12-machine validation (maximum-size variants, final UI, 100 and 200 % text, four portrait device classes, measures listed).
- Agent-decided defaults and risks updated.
