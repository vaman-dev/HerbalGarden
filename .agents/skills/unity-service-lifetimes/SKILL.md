---
name: unity-service-lifetimes
description: "Design service ownership, scoped dependencies and Singleton safely."
---

# Unity Service Lifetimes

Read nearest AGENTS.md and AgentPack/PRODUCTION_STANDARD.md if installed. Confirm actual Unity version, packages and task scope.

## Workflow
Default explicit constructor/Initialize/serialized references from composition root. Distinguish application, scene/session, entity and request lifetimes. A single instance is not necessarily global Singleton access. Only justify Singleton.Instance for real cross-scene unique services; document bootstrap, duplicate policy, teardown, scene reload and domain reload reset. No hidden service locator or lazy GameObject creation during shutdown. Avoid persistent scene references. Test two sessions and repeated play with reload settings. Do not change project lifecycle settings without approval.

## Evidence
Return decisions, actual files/commands, observed results, limitations and next action. Consult version-matched official docs. Do not claim unexecuted verification.
