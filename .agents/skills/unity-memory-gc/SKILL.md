---
name: unity-memory-gc
description: "Investigate managed allocations, native/GPU memory and leaks."
---

# Unity Memory Gc

Read nearest AGENTS.md and AgentPack/PRODUCTION_STANDARD.md if installed. Confirm actual Unity version, packages and task scope.

## Workflow
Capture GC.Alloc call stacks, managed/native counters and Memory Profiler snapshots at equivalent lifecycle points. Track peak resident memory/platform metric, texture/mesh/audio and pool retention; reserved != used != OS resident. Compare after repeated restart/load/unload and settle, identify retained owners/static refs/events/handles. Reuse buffers in measured hot paths, avoid boxing/LINQ/temporary strings only where meaningful. Incremental GC tradeoff; no disabling GC as default. Report baseline/after, platform memory budget and unknowns. Snapshot overhead separate from frame timing.

## Evidence
Return decisions, actual files/commands, observed results, limitations and next action. Consult version-matched official docs. Do not claim unexecuted verification.
