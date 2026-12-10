---
name: unity-code-review
description: "Independently review Unity code and evidence without modifying files."
---

# Unity Code Review

Read nearest AGENTS.md and AgentPack/PRODUCTION_STANDARD.md if installed. Confirm actual Unity version, packages and task scope.

## Workflow
Inspect diff vs intended behavior, existing conventions and tests. Rank P0 critical, P1 high, P2 medium, P3 low with path/line, reproducible failure, impact and remedy. Review authority, event/lifetime, serialization, allocation/threading, platform compatibility and performance claims. Reject invented evidence, broad unrelated refactor, weak tests. Check gate records and unmeasured risks. If no findings say so with residual scope; never approve unexecuted checks as passed.

## Evidence
Return decisions, actual files/commands, observed results, limitations and next action. Consult version-matched official docs. Do not claim unexecuted verification.
