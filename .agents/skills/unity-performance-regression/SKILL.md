---
name: unity-performance-regression
description: "Create repeatable performance tests and compare device baselines."
---

# Unity Performance Regression

Read nearest AGENTS.md and AgentPack/PRODUCTION_STANDARD.md if installed. Confirm actual Unity version, packages and task scope.

## Workflow
Use installed Unity Test Framework performance extension (verify package compatibility, no auto install). Warm up, repeat, separate cold starts and setup. Benchmark algorithm via Measure.Method or supported equivalent, runtime via frame/marker measurements; no absolute Editor timing as release gate. Save raw measurements and metadata. Use compare_performance.py for normalized per-frame samples and agreed budgets; compare on same device/settings/scenario, inspect noisy differences, rerun. Functional correctness before speed. Record p95/p99, late fraction, memory/GC where available; unmeasured metrics are blocked, not pass.

## Evidence
Return decisions, actual files/commands, observed results, limitations and next action. Consult version-matched official docs. Do not claim unexecuted verification.
