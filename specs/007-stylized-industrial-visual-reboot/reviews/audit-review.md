# T606 — Independent review of the T605 audit

**Task**: T606 (*parent*), constitution IX. **Subject**: `reviews/audit-f007.md`, T605, Issue fjure/idle-factory-game#802.
**Reviewed commit**: `f6d11b41f3c53e197e9bdd6d0a80c9c897ed0e8c` on `maqa/issue-802-t605-audit`. This commit already includes the Technical Artist and UI/UX co-sign corrections (C1–C6, U1–U10) applied to the first draft `8fb8e3ac`.
**Date**: 2026-11-29. **Mode**: all reviewers read-only, fresh sessions, none of them the author or a co-signer.

## Reviewers

| Lens | Session | Tier | Verdict |
|---|---|---|---|
| Art Director (second session) | independent | Medium (sonnet) | PASS WITH FINDINGS. AD2-1 to AD2-5 must be fixed before sign-off. |
| UI/UX Reviewer | independent of the UI/UX co-signer | Medium (sonnet) | PASS WITH FINDINGS, no blocking finding |
| Technical Artist | combined with Performance in one session | Medium (sonnet) | PASS WITH FINDINGS, no blocking finding |
| Performance Engineer | combined with Technical Artist | Medium (sonnet) | PASS WITH FINDINGS, no blocking finding |

Technical Artist and Performance shared one session. AGENTS.md allows compatible read-only lenses to share a review when independence is kept. Both lenses are judged separately above. No reviewer edited the document.

## Verified without finding

- **Render inventory**: matches `Assets/IdleFactory/Rendering/` and `ProjectSettings/`:
  - URP 2D, one renderer;
  - HDR, MSAA and post off;
  - Gamma;
  - the managed `m_Strip2DUnusedVariants: 1` governs;
  - the camera clear colour is about `#090C0E`.
- **Atlases**: all six atlas metas are 512 px max, RGBA32, point filtered, without mipmaps, padding 2.
- **Device numbers**: they match the raw tables of `baseline-device.md`, `page-cap-astc.md` and `performance-b4.md`.
- **Problem register**: it contains all six spec problems, PR-AD-1, PR-AD-4 and PR-AD-7, and F006-AD-1, F006-AD-4 and F006-AD-7. Every problem links evidence.
- **Captures**: spot checks on `F006-same-emuP-t100-dense.png` and `f01-grid12-p100.png` confirm PROB-01 to PROB-04.
- **Budget dispositions**: the dispositions for Light2D, the C1 second URP asset and the page plans match research R04, R05, R06 and R13 and `contracts/art-pipeline-v2.md`.

## Findings

Severity: **M** = major, **m** = minor.

### Art Director (second session)

| Id | Sev | Location | Finding | Required fix |
|---|---|---|---|---|
| AD2-1 | M | §5.1 "2.2 6 and 7", "2.2a Texture" (A) | Calls A "still inside" although 4× the texels gives about 14 MiB, which is over the 8 MB budget. B gets the same arithmetic with the opposite conclusion. | Restate the figure as derived and code A consistently with B. |
| AD2-2 | M | §5.1 "2.1 Shadows…" (B) | B is coded P although it bakes a soft shadow sprite, which bible 6.2/6.3 forbid. C's contact blob is coded X. | Code B and C consistently. |
| AD2-3 | M | §5.1 "2.2 11 shader variants" (B) | P without an E or H label. | X with H, or label the P as H. |
| AD2-4 | M | §5.1 "2 Projection" (C) | X on speculative rotation, which weakens C by construction (PR-AD-1). | C = P. |
| AD2-5 | M | Indicator, state-cue and L-3 rows | R10 is look-independent, but the A/BC split is not evidenced. | Code the directions identically, or give the carrier-geometry reason. |
| AD2-6 | m | §5.8 row 16 (A) | "Minor change" is coded R. | X, plus a note on the version class. |
| AD2-7 | m | Preamble | "E:" mixes research definitions with measurements. | Split it into E-def and E-meas. |
| AD2-8 | m | Renderer count, sprite layers (C) | B-side evidence is used for C. | Label the cells H and cite the C1 spike. |
| AD2-9 | m | §1 | Not stated: the captures are editor Play Mode, so US1 scenario 1 is met only partially. | Add a requirement map and the deviation. |
| AD2-10 | m | PROB-03 | Names only the chevrons. | Name all indicator carriers. |
| AD2-11 | m | §6 ranking | No ranking criteria. Process risks are mixed with visual problems. | State the ranking keys and add a sub-table for process risks. |
| AD2-12 | m | §5 / §7 | No integer-scaling row. The self-check proves only that ids are present. | Add the row and extend the check to the A, B and C cells. |

### UI/UX Reviewer

| Id | Sev | Location | Finding | Required fix |
|---|---|---|---|---|
| UX2-1 | M | §1.1 | No F006 baseline of cell, body and badge size in pt per class and text scale. | Add a §1.1a table from the `*-layout.json` files. Badge size is derived, not measured. |
| UX2-2 | M | §5 | The accessibility floors are spread over X/R rows. | Add "5.9 Cross-cutting UX floors" with P/P/P rows: 44 pt, 24 pt, 3:1, 12 pt labels, 100–200 % text, reduced motion, no colour-only state, input. |
| UX2-3 | M | §6 | Not audited: the world loses framing at 640×360 and 200 % text, where the framing rect is 376×263. This is the binding M6 class. | Add a PROB or a note. |
| UX2-4 | m | §6.1 | Evidence limits are missing: card and selection states, `markersHidden`, 200 % only on two classes, key-green clear colour, frozen clock. | Add the L-E rows. |
| UX2-5 | m | PROB-01 | The percentages are read by eye. The horizontal asymmetry is not noted. | Cite `framingRect` and `deadAreaShare`, and add the right-edge margin. |

### Technical Artist and Performance Engineer

| Id | Sev | Location | Finding | Required fix |
|---|---|---|---|---|
| TP-1 | M | §3 build source | Wrongly labelled "Release". The log's "Release" is the editor binary. The player is a development build: IL2CPP, ARM64, GLES3. | Correct the label. |
| TP-2 | M | = AD2-1 | Direction A texture memory. | As AD2-1. |
| TP-3 | M | "2.2 5" allocations | The F006 real-scene baseline is missing: about 15–21 allocations per steady frame, C-68 open. | Add the baseline. |
| TP-4 | m | §1.2 pacing | "4 ABAB runs W005-L" includes 2 control runs. "0 intervals ≥ 50 ms" does not hold for sustained minutes 3 and 9. | Scope both claims. |
| TP-5 | m | Units | kB (KiB), MB and MiB are mixed. | State the unit once per figure. |
| TP-6 | m | §1.2 / L-E2 | The sustained PSS of 427,288 kB is omitted. | Add it, labelled as a hypothesis. |
| TP-7 | m | PROB-09 / L-E1 | The overdraw wording is optimistic. The AGI and gpu.counters limits are missing. | Use the wording from baseline-device 3.3.1 to 3.3.3. |
| TP-8 | m | §1.2 | Method caveats are missing: warm-cache cold load, 1080×2410 rather than native, 1 ms buckets compared with the C gate, and B's R8 shadow and emissive memory. | Add them as limits. |

## Disposition

All findings went back to the T605 author (the same Art Director session) on 2026-11-29. The author fixed every id. Two fixes deviate from the suggested wording, with a stated reason:

- **AD2-1 / TP-2**: the machines-only scaling figure is about 7.2 MiB overall (3.49 − 1.25 + 5), not about 12 MiB. The arithmetic is stated in the audit.
- **AD2-5**: the R10-only rows are now coded identically (R/R/R). The 3.2 overlay, badge and marker rows keep A = X and B/C = R, with the geometry-only reason stated in the intro.

The parent verified the diff scope (one file) and the pushed commits. QA ran on the final commit.

| Step | Commit | Result |
|---|---|---|
| T605 first draft | `8fb8e3ac` | Co-sign by TA and UI/UX: SIGN WITH CORRECTIONS (C1–C6, U1–U10) |
| Co-sign corrections | `f6d11b41` | Reviewed here |
| T606 fixes | `5b9508f3` | All 25 ids fixed. The new §1.1a, §5.9 and PROB-10 went to the UI/UX co-signer for a re-check: SIGN WITH CORRECTIONS (R1–R3). |
| Final co-sign corrections | `feddd61b` | Both co-signature rows final. QA PASS (Issue #802). Merged via PR #854 (`b2375f3d`). |

**T606 result**: complete. All findings are resolved in the merged T605 audit. No code diff.

## Post-merge note

T608 (rubric calibration, 2026-11-29) found that the F006 baseline PNGs do show the state badges. `markersHidden=true` hides only the attention markers. The audit's §1.1a and L-E7 wording ("no badge is drawn"; badge size derived) is therefore too strict: the state badge sizes could be measured from the captures. This is not a blocker for M2. It is carried as a correction to `audit-f007.md` for the next edit of that file, and the derived figures stay valid as upper-bound estimates until then.
