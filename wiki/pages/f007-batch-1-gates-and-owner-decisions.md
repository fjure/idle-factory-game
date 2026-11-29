---
title: F007 batch B1 gates, owner decisions and carry-overs
type: decision
sources: [S065, S066]
updated: 2026-11-29
---

# F007 B1: owner decisions and review carry-overs

Batch B1 merged T609 #805 (PR #836), T613 #809 (#837), T610 #806 (#838), T611 #807 (#839), T612 #808 (#840) and T615 #811 (#841); main is 16a49455. Details: [look profile and layout](./f007-batch-1-look-profile-and-layout.md), [indicators and build-out](./f007-batch-1-indicators-and-buildout.md), [pipeline v2 and release check](./f007-batch-1-art-pipeline-v2-and-release-check.md). (S065)

## Owner decisions
- 2026-11-27, T603 #800 accepted as merged (PR #834, head 9f62c165, merge befda808) despite QA FAIL #3, which stays on record. Editor Play Mode is the accepted route for classes larger than the display; the residual framing/job-order risk (about 41 px) is accepted. Later visual comparisons must keep that caveat or re-capture with per-job framing reset. See [baseline capture lessons](./f007-baseline-capture-lessons.md). (S065)
- 2026-11-27, T609: LookProfile exemption in `JsonContentAuthorityTests` with a reflective no-simulation-type guard. (S065)
- 2026-11-27, overhang UX-4 option (b) "depth decides", moved to T645. (S065)
- 2026-11-28, T612: SO tuning assets plus pure C# logic. (S065)

## Carry-overs by owner task
- T645: architect F1-F4 context and the UX-4 rule; delivered in B2, see [F007 B2 overhang depth selection](./f007-batch-2-overhang-depth-selection.md). (S065, S066)
- T617 and later: indicator wiring, silhouette IoU, C 128 PPU shimmer, AgX comparison. (S065)
- T639 (Art Bible checkpoint): `cue_ok` amendment, artBibleVersion and brief placeholders, rig-v3 conformance. (S065)
- M2 reviews: plate salience (C1), SC-008 arrow pair (C4), hourglass waiver (C2). (S065)

## Batch-level status and workstation lessons
Per-Issue QA passes are independent; the batch-level Windows player suite and release check were outstanding at the time of the QA comments. Workstation lessons live in [workstation pitfalls](../../docs/agents/workstation-pitfalls.md) and are not duplicated: subagent write guard (worktrees under `w/<n>`), MAX_PATH up to 100 characters (broke the urtshader imports and caused the fatal LogError cascade), stale `.unity-test-runner.lock`, `-CheckTestIds` running full suites, venv launcher breaking after a move, a busy reviewer process holding a worktree. (S065)
