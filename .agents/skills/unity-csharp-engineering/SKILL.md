---
name: unity-csharp-engineering
description: "Write maintainable Unity C# and safe lifecycle code."
---

# Unity Csharp Engineering

Read nearest AGENTS.md and AgentPack/PRODUCTION_STANDARD.md if installed. Confirm actual Unity version, packages and task scope.

## Workflow
Follow project editorconfig, analyzer and language/API compatibility. Prefer small cohesive classes, explicit dependencies, private serialized fields, readable names, validated public inputs, meaningful error messages. Avoid catch-and-ignore, magic numbers, async void except required event adapters, runtime reflection in hot paths, speculative interfaces. Unity object null differs from managed null; do not use ?. as destroyed-object test. Cache required references at controlled initialization. Awake/OnEnable ordering across objects is not assumed. Cancel tasks on owner teardown; Unity API on main thread unless documented safe. Validate IL2CPP and stripping implications. Preserve serialized fields/GUIDs. Test failure paths.

## Evidence
Return decisions, actual files/commands, observed results, limitations and next action. Consult version-matched official docs. Do not claim unexecuted verification.
