# Repository guidance

Use `AgentPack/PRODUCTION_STANDARD.md`, `AgentPack/QUALITY_GATES.md`, `AgentPack/ROUTING.md`, and `AgentPack/PERFORMANCE_PROTOCOL.md` for substantial Unity work. Apply these alongside project-specific decisions; surface conflicts rather than overwriting existing conventions.

Before implementation, confirm the Unity version, package manifest and lock, active render pipeline, target platforms, current Git changes, and relevant tests. Preserve unrelated edits, serialized references, GUIDs, and established dependencies. Keep gameplay authority separate from presentation and choose patterns only when the feature needs them.

For complex independent work, use the relevant custom agents listed in `.codex/agents/` and skills in `.agents/skills/`. Give each agent a bounded read/write scope. Keep one owner per file and one live Unity Editor/device operator, including profiling and test runs. Do not delegate recursively unless the task requires it.

Before performance work, define the intended workload, target device, and proposed budget; capture a comparable player baseline before making changes. Treat 60 FPS as a proposed target only for suitable 60 Hz devices. XR budgets must follow the selected headset's supported refresh and runtime cadence. Never claim a target has been achieved without actual device evidence.

Use the quality gates to report `PASS`, `FAIL`, `BLOCKED`, or `NOT APPLICABLE` with evidence paths. Missing evidence is `BLOCKED`, not a pass. A static review or compile does not establish runtime behavior. No package installation, project restructure, destructive asset action, build/deployment, commit, or push without explicit authorization.
