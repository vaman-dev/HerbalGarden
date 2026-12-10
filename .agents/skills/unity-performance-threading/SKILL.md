---
name: unity-performance-threading
description: "Optimize measured CPU hot paths, scheduling and threading."
---

# Unity Performance Threading

Read nearest AGENTS.md and AgentPack/PRODUCTION_STANDARD.md if installed. Confirm actual Unity version, packages and task scope.

## Workflow
Start with Timeline and Profile Analyzer comparison of representative player captures; identify main thread, render thread, workers, waiting, physics, animation or scripts. Instrument coarse ProfilerMarkers outside deep profiling; use call stacks for allocations. Optimize algorithm/data layout before micro-tuning; reduce unnecessary work, cache repeated queries only when useful. Jobs/Burst only for measured CPU workloads; schedule dependency and Complete cost, native lifetime, cancellation; Unity APIs main-thread unless documented. No unbounded Task.Run or busy-wait. Test behavior and compare same workload.

## Evidence
Return decisions, actual files/commands, observed results, limitations and next action. Consult version-matched official docs. Do not claim unexecuted verification.
