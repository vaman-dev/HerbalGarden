---
name: unity-serialization-safety
description: "Preserve prefab, scene, asset and serialized reference integrity."
---

# Unity Serialization Safety

Read nearest AGENTS.md and AgentPack/PRODUCTION_STANDARD.md if installed. Confirm actual Unity version, packages and task scope.

## Workflow
Use Unity Editor/MCP APIs or supported serialization workflows, not blind scene YAML rewrites. Preserve .meta files/GUIDs; move via AssetDatabase where possible. Use FormerlySerializedAs for compatible field rename; plan data migration for type changes. ScriptableObjects are authored data, not shared mutable session state. Avoid Unity API in serialized constructors/field initializers; inspect OnValidate side effects. Test prefab variants, missing scripts, scene reload, references and build serialization. Never delete assets solely by filename similarity.

## Evidence
Return decisions, actual files/commands, observed results, limitations and next action. Consult version-matched official docs. Do not claim unexecuted verification.
