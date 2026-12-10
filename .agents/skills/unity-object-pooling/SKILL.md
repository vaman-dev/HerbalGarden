---
name: unity-object-pooling
description: "Implement bounded resettable pools for frequently reused objects."
---

# Unity Object Pooling

Read nearest AGENTS.md and AgentPack/PRODUCTION_STANDARD.md if installed. Confirm actual Unity version, packages and task scope.

## Workflow
Profile allocation/native creation before deciding. Use UnityEngine.Pool.ObjectPool<T> when compatible or existing pool. Owner controls create/get/release/destroy, prewarm within memory budget, active/inactive cap and exhaustion policy. maxSize limits retained inactive items, not concurrent leases; enforce active cap separately if needed. On release reset transforms, physics velocity, animator, particles, timers, callbacks, subscriptions and transient state; lease generation prevents stale completion returning reused objects. No double release; main-thread Unity object use. Test exhaustion, scene unload, repeated get/release and memory retention. Compare actual device benefit against simpler Instantiate/Destroy.

## Evidence
Return decisions, actual files/commands, observed results, limitations and next action. Consult version-matched official docs. Do not claim unexecuted verification.
