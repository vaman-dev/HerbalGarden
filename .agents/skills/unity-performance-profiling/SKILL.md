---
name: unity-performance-profiling
description: "Create reproducible target-device CPU/GPU/frame-time baselines and diagnoses."
---

# Unity Performance Profiling

Read nearest AGENTS.md and AgentPack/PRODUCTION_STANDARD.md if installed. Confirm actual Unity version, packages and task scope.

## Workflow
Read PERFORMANCE_PROTOCOL.md and project profile. Inventory target device/OS, Unity/backend, quality, resolution, graphics API, refresh/cap, build type, instrumentation, thermal/power state. Capture warm-up then repeat fixed workload; cold startup separate. Inspect Timeline, GPU, GC, waits and frame cadence, distinguish present/VSync wait from actual cost. ProfilerRecorder counters may vary, verify validity/units and dispose; FrameTimingManager may be delayed/unavailable; missing is unknown. Deep Profile only for narrow diagnosis; release-like check for final claims. Save artifacts and samples. Compare like-for-like, record p50/p95/p99, missed deadlines and worst frame; no device claims from Editor.

## Evidence
Return decisions, actual files/commands, observed results, limitations and next action. Consult version-matched official docs. Do not claim unexecuted verification.
