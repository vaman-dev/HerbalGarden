---
name: unity-replay-and-validation
description: "Test deterministic rules, replays, procedural generation and solvers."
---

# Unity Replay And Validation

Read nearest AGENTS.md and AgentPack/PRODUCTION_STANDARD.md if installed. Confirm actual Unity version, packages and task scope.

## Workflow
Use seeded RNG with explicit owner; log version, input/tick order and state hashes if replay needed. Test invariants and rejected inputs, randomized reproducible cases, known golden fixtures, budgets/timeouts and invalid data. Do not label heuristic solver failure as impossible without proof. Off-thread analysis uses isolated data and cancellation. Report scope of determinism; no assumption of cross-platform physics determinism.

## Evidence
Return decisions, actual files/commands, observed results, limitations and next action. Consult version-matched official docs. Do not claim unexecuted verification.
