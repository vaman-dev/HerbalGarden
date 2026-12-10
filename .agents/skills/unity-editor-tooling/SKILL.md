---
name: unity-editor-tooling
description: "Develop safe Unity Editor windows, validators and authoring tools."
---

# Unity Editor Tooling

Read nearest AGENTS.md and AgentPack/PRODUCTION_STANDARD.md if installed. Confirm actual Unity version, packages and task scope.

## Workflow
Keep Editor-only asmdefs and APIs out of runtime; use SerializedObject/Undo, prefab APIs, AssetDatabase and explicit dirty/save behavior. Preview/dry-run bulk operations, confirm destructive changes, validate authored data. No global import loops or OnValidate heavy work. Test undo/redo, multi-object where relevant, asset reload, invalid selection and batch/headless compatibility. Preserve meta files.

## Evidence
Return decisions, actual files/commands, observed results, limitations and next action. Consult version-matched official docs. Do not claim unexecuted verification.
