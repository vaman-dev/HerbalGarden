---
name: unity-data-oriented-design
description: "Design compact gameplay data and select Jobs/Burst/ECS by measurement."
---

# Unity Data Oriented Design

Read nearest AGENTS.md and AgentPack/PRODUCTION_STANDARD.md if installed. Confirm actual Unity version, packages and task scope.

## Workflow
Start with data access patterns and workload, e.g. contiguous arrays, indexed IDs, sparse active sets, reusable buffers. Separate hot data from cold presentation. Preserve correctness, deterministic ordering where needed and ownership. Do not convert small systems to ECS by default. Benchmark managed baseline against Jobs/Burst or ECS including schedule/complete/copy overhead. Check supported Burst subset, package/version, NativeContainer allocator and job dependencies; complete before dispose; no Unity object calls in workers. Verify on target build and compare complexity. No global requirement for zero allocations outside measured paths.

## Evidence
Return decisions, actual files/commands, observed results, limitations and next action. Consult version-matched official docs. Do not claim unexecuted verification.
