# Unity Production Engineering Pack v5

Reusable Codex agents/skills for any Unity project (2D/3D/mobile/PC/XR with project-specific settings). This is a workflow and validation kit, not a runtime framework. It does not install packages, edit Unity scenes, change frame settings or guarantee FPS.

## Install
Extract to staging; review diff. Merge `.codex/agents/`, `.agents/skills/` and `AgentPack/` into repo root. Merge AGENTS.merge.md into root AGENTS.md; don't overwrite local guidance. For V4 users review old files; same-name roles/skills are upgraded. Retain `dabba-*` skills only in Dabba project, not generic repos; if desired move existing ones into a project-local extension and add routing. Do not duplicate same skill name. Old Dabba-specific rules in AGENTS.md remain only in that project. No automatic deletion. Restart Codex if discovery fails. CLI `/skills` or `$skill-name`; explicitly ask to spawn named custom agents; `/subagents` for threads where supported. Read-only roles are prompt instructions, not enforced sandbox restrictions; parent must check permissions and MCP. No config or MCP overwrite. No hard-coded model.

## Verify
Python 3.11+ (stdlib only): `python AgentPack/validate_pack.py` and `python -m unittest discover -s AgentPack/tests -v` from root. Use `python AgentPack/audit_asmdefs.py --project .` for advisory audit. `python AgentPack/compare_performance.py --help` for measurement gate. `python AgentPack/check_test_results.py --help` for NUnit XML gate. See START_HERE and example templates. Examples are synthetic, not player evidence.

## Adoption
Start with read-only audit and profile setup. No whole-project refactor by default. Establish approved targets and test coverage before optimizing. See RESEARCH.md for official sources/community anecdotes; all guidance is original synthesis. Local Unity/Codex compatibility and real performance require verification.

## Regression automation
The functional XML and performance CSV gates are offline utilities; they require actual results from the project's Unity test runner and device capture workflow. They do not launch Unity, collect profiler data, or configure CI automatically. Connect them to the existing CI/device workflow only with approval. Unit fixtures exercise valid and invalid synthetic inputs; they are not game tests. Read QUALITY_GATES.md and PERFORMANCE_PROTOCOL.md for command examples.
