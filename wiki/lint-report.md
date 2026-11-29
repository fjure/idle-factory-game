# Wiki Lint Report — 2026-11-29 (full pass, after F007 batch B3 ingest)

Scope: full pass after the F007 batch B3 ingest (S067, T646, commit 5b67f9cb). Config: stale_after_days 90, auto_fix index-and-links. Corpus: 145 pages, 67 sources (S001-S067). Stale cutoff: 2026-08-31.

Mechanical checks: index-drift 0 (all 144 pages listed in INDEX.md once, no dead index lines; INDEX.md already in sync, so it was not rewritten), links 0 (the `BLAST` target in android-emulator-profiling.md line 26 sits inside a double-backtick code span, so it is text, not a link; no edit), orphans 0 (every page has an inbound link), unknown source IDs 0, frontmatter complete on all pages, every page cites at least one source ID. Contradictions: 0 unresolved `> ⚠ conflict:` markers; shared-source conflict pairs were not assessed in prose, only the marker check was run mechanically. Stale over 90 days: 0. Source re-ingested after page update: 30 pages (rows 1 to 30; the B2 pages from S066 are current). Citations: heuristic only (see rows 31 to 38). Mechanical fixes applied: 0. Suggested fixes: 38 (30 stale, 8 citation). Not a lint check, noted only: 28 pages exceed the 600-word split rule in SCHEMA.md; not actioned.

| # | Check | Severity | Page | Finding | Suggested fix |
|---|-------|----------|------|---------|---------------|
| 1 | stale | semantic | f004-b1-builtin-baseline.md | Cites S038, last ingested 2026-11-05; page `updated` is 2026-10-28 | re-read S038 against the page; if still accurate, bump `updated`, else edit the claim |
| 2 | stale | semantic | run-panel-conventions.md | Cites S038, last ingested 2026-11-05; page `updated` is 2026-10-29 | re-read S038 against the page; bump `updated` if still accurate |
| 3 | stale | semantic | f004-s1-spike-assets.md | Cites S038, last ingested 2026-11-05; page `updated` is 2026-10-29 | re-read S038 against the page; bump `updated` if still accurate |
| 4 | stale | semantic | f004-urp-phase0-results.md | Cites S038, last ingested 2026-11-05; page `updated` is 2026-10-29 | re-read S038 against the page; bump `updated` if still accurate |
| 5 | stale | semantic | f004-us8-polish-review.md | Cites S038, last ingested 2026-11-05; page `updated` is 2026-10-29 | re-read S038 against the page; bump `updated` if still accurate |
| 6 | stale | semantic | f004-batch-7-workflow-pitfalls.md | Cites S038, last ingested 2026-11-05; page `updated` is 2026-10-29 | re-read S038 against the page; bump `updated` if still accurate |
| 7 | stale | semantic | f004-batch-9-pipeline-camera-catalog-import.md | Cites S038, last ingested 2026-11-05; page `updated` is 2026-11-03 | re-read S038 against the page; bump `updated` if still accurate |
| 8 | stale | semantic | f006-world-presentation-design.md | Cites S056, last ingested 2026-11-26; page `updated` is 2026-11-19 | re-read S056 against the page; bump `updated` if still accurate |
| 9 | stale | semantic | future-free-building-vision.md | Cites S056, last ingested 2026-11-26; page `updated` is 2026-11-11 | re-read S056 against the page; bump `updated` if still accurate |
| 10 | stale | semantic | run-shell-and-panels.md | Cites S056, last ingested 2026-11-26; page `updated` is 2026-11-11 | re-read S056 against the page; bump `updated` if still accurate |
| 11 | stale | semantic | unity-presentation-boundary.md | Cites S056, last ingested 2026-11-26; page `updated` is 2026-11-11 | re-read S056 against the page; bump `updated` if still accurate |
| 12 | stale | semantic | f006-p0-baseline.md | Cites S056, last ingested 2026-11-26; page `updated` is 2026-11-11 | re-read S056 against the page; bump `updated` if still accurate |
| 13 | stale | semantic | f006-p0-direction-decision.md | Cites S056, last ingested 2026-11-26; page `updated` is 2026-11-11 | re-read S056 against the page; bump `updated` if still accurate |
| 14 | stale | semantic | f006-p0-art-tooling.md | Cites S056, last ingested 2026-11-26; page `updated` is 2026-11-11 | re-read S056 against the page; bump `updated` if still accurate |
| 15 | stale | semantic | f006-batch-p0-workflow-pitfalls.md | Cites S056, last ingested 2026-11-26; page `updated` is 2026-11-11 | re-read S056 against the page; bump `updated` if still accurate |
| 16 | stale | semantic | f006-batch-p1-enabling-refactor.md | Cites S056, last ingested 2026-11-26; page `updated` is 2026-11-12 | re-read S056 against the page; bump `updated` if still accurate |
| 17 | stale | semantic | f006-batch-p1-workflow-pitfalls.md | Cites S056, last ingested 2026-11-26; page `updated` is 2026-11-12 | re-read S056 against the page; bump `updated` if still accurate |
| 18 | stale | semantic | f006-batch-p2-art-and-presentation.md | Cites S056, last ingested 2026-11-26; page `updated` is 2026-11-13 | re-read S056 against the page; bump `updated` if still accurate |
| 19 | stale | semantic | f006-batch-p2-workflow-pitfalls.md | Cites S056, last ingested 2026-11-26; page `updated` is 2026-11-13 | re-read S056 against the page; bump `updated` if still accurate |
| 20 | stale | semantic | f007-batch-0-gates-and-tooling.md | Cites S064, re-ingested 2026-11-29 (B2); page `updated` is 2026-11-28 | re-read the S064 sections on this topic; bump `updated` if still accurate |
| 21 | stale | semantic | f007-baseline-capture-lessons.md | Cites S064, re-ingested 2026-11-29 (B2); page `updated` is 2026-11-28 | re-read the S064 sections on this topic; bump `updated` if still accurate |
| 22 | stale | semantic | f007-plan-overview.md | Cites S064, re-ingested 2026-11-29 (B2); page `updated` is 2026-11-28 | re-read the S064 sections on this topic; bump `updated` if still accurate |
| 23 | stale | semantic | f007-directions-and-measurement-plan.md | Cites S064, re-ingested 2026-11-29 (B2); page `updated` is 2026-11-27 | re-read the S064 sections on this topic; bump `updated` if still accurate |
| 24 | stale | semantic | visual-identity-art-direction.md | Cites S064, re-ingested 2026-11-29 (B2); page `updated` is 2026-11-27 | re-read the S064 sections on this topic; bump `updated` if still accurate |
| 25 | stale | semantic | art-production-pipeline.md | Cites S064, re-ingested 2026-11-29 (B2); page `updated` is 2026-11-27 | re-read the S064 sections on this topic; bump `updated` if still accurate |
| 26 | stale | semantic | f006-android-load-hang-atlas-page-cap.md | Cites S064, re-ingested 2026-11-29 (B2); page `updated` is 2026-11-27 | re-read the S064 sections on this topic; bump `updated` if still accurate |
| 27 | stale | semantic | pixel-camera-scale.md | Cites S064, re-ingested 2026-11-29 (B2); page `updated` is 2026-11-27 | re-read the S064 sections on this topic; bump `updated` if still accurate |
| 28 | stale | semantic | android-emulator-validation.md | Cites S064, re-ingested 2026-11-29 (B2); page `updated` is 2026-11-27 | re-read the S064 sections on this topic; bump `updated` if still accurate |
| 29 | stale | semantic | f007-batch-1-indicators-and-buildout.md | Cites S064, re-ingested 2026-11-29 (B2); page `updated` is 2026-11-28 | re-read the S064 sections on this topic; bump `updated` if still accurate |
| 30 | stale | semantic | f007-batch-1-art-pipeline-v2-and-release-check.md | Cites S064, re-ingested 2026-11-29 (B2); page `updated` is 2026-11-28 | re-read the S064 sections on this topic; bump `updated` if still accurate |
| 31 | citations | semantic | f005-plan-overview.md | Heuristic: 15 prose lines of 8+ words with no S-id (verify by reading) | add the source ID to each synthesized claim, or confirm the lines are not claims |
| 32 | citations | semantic | f006-plan-overview.md | Heuristic: 11 prose lines of 8+ words with no S-id | add the source ID to each synthesized claim, or confirm the lines are not claims |
| 33 | citations | semantic | f004-s3-s4-cue-and-lighting-decision.md | Heuristic: 10 prose lines of 8+ words with no S-id | add the source ID to each synthesized claim, or confirm the lines are not claims |
| 34 | citations | semantic | android-emulator-validation.md | Heuristic: 9 prose lines of 8+ words with no S-id | add the source ID to each synthesized claim, or confirm the lines are not claims |
| 35 | citations | semantic | f006-world-presentation-design.md | Heuristic: 8 prose lines of 8+ words with no S-id | add the source ID to each synthesized claim, or confirm the lines are not claims |
| 36 | citations | semantic | f007-plan-overview.md | Heuristic: 8 prose lines of 8+ words with no S-id | add the source ID to each synthesized claim, or confirm the lines are not claims |
| 37 | citations | semantic | run-economy-and-prestige.md | Heuristic: 7 prose lines of 8+ words with no S-id | add the source ID to each synthesized claim, or confirm the lines are not claims |
| 38 | citations | semantic | unity-test-and-maqa-readiness.md | Heuristic: 7 prose lines of 8+ words with no S-id | add the source ID to each synthesized claim, or confirm the lines are not claims |


## B3 pass (S067)

Mechanical checks on 145 pages: index-drift 0 (new page f007-batch-3-four-buildout-looks.md listed once), dead index lines 0, broken links 0, orphans 0, unknown source IDs 0, frontmatter complete, every page cites a source. New page is 469 words (under 600). Two intentional `> ⚠ conflict:` markers were added where OD7-16 (S067) supersedes earlier claims: f007-batch-1-indicators-and-buildout.md (stages 0-2 at 10/25) and f007-plan-overview.md (second threshold may move to 50). Both point to the B3 page, which is current. Findings 20-30 above that cite S064 are unchanged and still suggested, not actioned. Mechanical fixes applied: 0.
