# Delegation: model routing and assignment contract

Part of the agent working agreement ([AGENTS.md](../../AGENTS.md)). The parent reads this file before it delegates work to a subagent or a MAQA worker. Moved out of AGENTS.md verbatim during the process slimming of 2026-12-11.

## Token-efficient agent and model routing

Use the least expensive model and reasoning level that safely covers the assignment. Model choice never removes a required review, test, or independence gate.

| Tier | Default reasoning | Codex model | Claude Code model | Appropriate work |
|---|---|---|---|---|
| Low | `low` | `GPT-5.6 Luna` | `haiku` (Haiku 4.5) | Deterministic extraction, issue/worktree reconciliation, narrow documentation changes, checklist validation, test-log summarization, and read-only reviews with explicit criteria and small diffs |
| Medium | `medium` | `GPT-5.6 Sol` | `sonnet` (Sonnet 5) | Default implementation, focused debugging, ordinary Unity/domain/UI work, Test/QA, and bounded specialist reviews |
| High | `high` | `GPT-6 Astra` | `opus` (Opus 5.5) | Cross-boundary architecture, persistence/security/concurrency, ambiguous systemic failures, migrations, or remediation that remains unresolved after Medium at `high` reasoning |

The parent agent uses the model column of its own runtime. Where a runtime cannot set reasoning per delegated agent, the tier's model choice applies and reasoning escalation is recorded in the assignment instead.

The parent orchestrator runs on the High-tier model: it owns scope, sequencing, integration, and final verification. Delegated agents run on their assignment's tier. Delegated agents can inherit the parent's model when none is given (a Claude Code subagent always does), so every spawn sets the tier's model explicitly in the runtime's own form (Claude Code: `model: haiku|sonnet|opus`; Codex: the agent's model and reasoning setting, using the Codex model column), and the assignment names the tier.

- Start at the listed default. Raise Medium to `high` reasoning before moving to the High tier; use High at `xhigh` only when the parent records a concrete unresolved risk. Do not use `max` by default.
- Route by the actual Issue, not by role prestige. A mechanical architecture checklist may use Low; a subtle deterministic-simulation implementation may require Medium at `high`; the High tier remains exception-driven.
- Resume the same worker for bounded QA fixes so it reuses established context. Do not start a fresh high-cost agent unless the prior context is unreliable or independence is required.
- The parent reads shared artifacts once and sends a compact evidence packet: exact task text, relevant requirement/contract sections, changed paths, commands, and known risks. Do not paste whole specs or plans when path-and-section references or short excerpts suffice.
- Review the exact commit and changed contracts first. Expand to surrounding code only when a dependency, public boundary, or finding requires it. Do not ask multiple agents to rediscover the same repository facts.
- Keep Game Designer/Product Owner, Software Architect, and Test/QA verdicts independent. Compatible optional lenses may share one read-only review when independence is preserved, for example Product plus Game Systems on a small economy invariant.
- Use deterministic tools before model reasoning: repository searches, compiler/test output, schema validation, Git ancestry, and MCP inspection. Return concise structured evidence and omit narrative already present in the handoff.
- Escalate model or reasoning only after recording the concrete ambiguity, failed attempt, or risk that the lower tier could not resolve. After the high-risk decision is settled, route bounded implementation and verification back to the Medium or Low tier where appropriate.

## Assignment contract

Every delegated assignment must include:

- role and review lens;
- complexity tier, selected model/reasoning level, and any escalation rationale;
- authoritative issue or work-unit identifier;
- allowed scope and paths;
- allowed tools/MCPs and explicit forbidden tools or mutations, plus applicable Unity plugin skills for Claude Code agents;
- required source artifacts;
- relevant wiki pages as `wiki/pages/<page>.md` paths chosen from `wiki/INDEX.md` for the assignment's domain, or an explicit "none relevant"; pass paths, not page content;
- acceptance criteria and relevant constitution rules;
- dependencies and forbidden overlaps;
- Unity version, target platform/device class, and Edit Mode/Play Mode validation required;
- Art Bible version and structured asset brief for visual work;
- workload, baseline, metric, and target for performance work;
- targeted validation commands;
- for assignments that change `tools/art-pipeline/`, `art-source/` or `Assets/IdleFactory/Art/F004/`, `Art/F006/` or `Art/F007/`: `powershell -NoProfile -File scripts/test-art-pipeline.ps1` among the validation commands. Test/QA re-runs it on the exact commit. Exit 0 is a pass, 1 a test failure, 3 "tooling unavailable" (missing `uv` or offline cache), which is a blocker to report and never a pass. `scripts/test-unity.ps1` chains it automatically when those paths changed against the merge base with `origin/main`, and `scripts/check-after-implement-hooks.ps1` requires its passing report (`test-results/art-pipeline/report.json`) for a batch that changed them;
- expected output format and whether the assignment is read-only or may edit.

Agents return changed paths, tests/checks, evidence against acceptance criteria, unresolved risks, and a clear done/blocked verdict. The parent verifies all results before accepting them.

