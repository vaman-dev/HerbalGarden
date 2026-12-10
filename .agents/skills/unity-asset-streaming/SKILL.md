---
name: unity-asset-streaming
description: "Design asset loading, Addressables ownership and memory budgets."
---

# Unity Asset Streaming

Read nearest AGENTS.md and AgentPack/PRODUCTION_STANDARD.md if installed. Confirm actual Unity version, packages and task scope.

## Workflow
Inspect current direct refs/resources/addressables; no migration without need. Each async load/instantiate has owner and matching Release/ReleaseInstance; handle failures, cancellation, duplicate requests and scene teardown. Use dependency-aware bundles and profiling; avoid blocking load in gameplay. Verify cold/warm load, low memory, missing/remote content, catalog/build match. Measure peak memory and stalls. No network or package changes without approval.

## Evidence
Return decisions, actual files/commands, observed results, limitations and next action. Consult version-matched official docs. Do not claim unexecuted verification.
