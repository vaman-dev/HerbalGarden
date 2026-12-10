---
name: unity-event-lifecycle
description: "Use typed instance events and predictable publisher/subscriber lifetimes."
---

# Unity Event Lifecycle

Read nearest AGENTS.md and AgentPack/PRODUCTION_STANDARD.md if installed. Confirm actual Unity version, packages and task scope.

## Workflow
Publisher declares event Action<T> or EventHandler<T>, raises via ?.Invoke only after successful authoritative commit. Subscribers observe facts, not mutate source state invisibly. Subscribe once after dependency binding; unsubscribe exact handler on disable/dispose/rebind. Avoid anonymous delegate leaks, static bus by default and hidden reentrant command execution. Decide exception policy: synchronous event exceptions can stop later subscribers; isolate noncritical observers deliberately or queue dispatch after commit. Define ordering, snapshot/rebind, cancellation and main-thread handoff. Test disable/enable, reload, duplicate subscription, rejected commands and stale callbacks.

## Evidence
Return decisions, actual files/commands, observed results, limitations and next action. Consult version-matched official docs. Do not claim unexecuted verification.
