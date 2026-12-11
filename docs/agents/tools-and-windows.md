# Tools, MCPs and Windows compatibility

Part of the agent working agreement ([AGENTS.md](../../AGENTS.md)). Read it before using Unity MCP, ComfyUI, Blender or the Unity plugin skills, and before running Spec Kit or GitHub commands on the Windows host. Moved out of AGENTS.md verbatim during the process slimming of 2026-12-11.

## Tool and permission boundaries

Grant each assignment the smallest useful tool and write scope. Installing a Unity package does not prove that its MCP server is connected to the active agent runtime; verify tool availability before dispatch and record the fallback command when it is unavailable.

Local Unity, ComfyUI, and Blender readiness is tracked in `docs/integrations/mcp-readiness.md`. Before assigning work that names one of these MCPs, verify a real tool call in the target agent's current session. When Unity MCP is available, prefer its focused scene, hierarchy, serialized-object, importer, test-status, and console inspection tools over broad file/log ingestion; this is both more authoritative and more token-efficient. Use the repository-owned CLI for complete reproducible suites and as the explicit fallback when the current session lacks Unity tool bindings. ComfyUI and Blender are required gates for assignments whose approved asset brief selects those workflows; do not silently replace them with another generator. Their absence does not block unrelated gameplay/domain work.

Per-role normal tools and prohibitions are listed in the roles file above.

ComfyUI, Blender, hosted audio generation, and other external providers are optional capabilities, not project prerequisites. Use them only after the relevant workflow, model/provider, license/provenance rule, cost boundary, and output path are approved. Never expose repository secrets or grant every agent every available MCP.

### Unity plugin skills (Claude Code only)

The Unity plugin adds optional `unity:*` skills for Claude Code agents. They are domain knowledge, not workflow steps or gates; Codex does not have them, so no assignment may depend on them. Before a Claude Code agent uses one, or when the parent names applicable skills in an assignment, read [docs/agents/unity-plugin-skills.md](unity-plugin-skills.md), which is part of this agreement. Its guardrails bind: tests and builds still run through `scripts/test-unity.ps1` under the resource leases, package changes need a plan decision, and the render pipeline changes only through F004.

## Unity CLI under the Codex sandbox

On this Windows Codex host, Unity CLI starts in the normal sandbox have repeatedly failed before test discovery with a UPM database-open error and local Package Manager IPC timeout; the same runner passed with local IPC access after a narrowly approved, per-command sandbox escalation. A process-scoped `UPM_CACHE_ROOT` did not resolve the restricted-sandbox failure. For Unity CLI tests/builds that need UPM, complete the usual checkout/editor ownership preflight and request the narrow command-level escalation on the first invocation instead of retrying once in the restricted sandbox. Keep the general sandbox enabled; do not reset or rewrite UPM caches as a workaround. This execution escalation is distinct from the Windows sandbox implementation setting `elevated`/`unelevated`. If escalation is unavailable, use Unity MCP only after verifying it is connected to the exact target checkout, or report the blocker; do not describe a pre-discovery startup failure as a test failure.

## Windows compatibility rules

- GitHub CLI and GitHub Git operations must use direct access when the agent shell inherits the failing `http://127.0.0.1:9` proxy. Follow [`docs/integrations/github-cli.md`](../integrations/github-cli.md); clear proxy variables only for the command process and verify `origin` before MAQA operations.
- Always pass the explicit `specs/<feature>/tasks.md` path to the orchestration prepare and validate skills. Their no-argument fallback points to a Bash script not installed in this PowerShell project.
- When `$speckit-maqa-sync` references the missing `.specify/extensions/maqa/scripts/powershell/check-prerequisites.ps1`, use the equivalent installed core script `.specify/scripts/powershell/check-prerequisites.ps1` with `-Json -RequireTasks -IncludeTasks`.
- Atlas scripts live under `.specify/extensions/atlas/skill/scripts/` and must run through `uv` with the dependencies declared by the Atlas skill.

