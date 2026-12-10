---
name: unity-gameplay-simulation
description: "Implement gameplay rules, input, timing, physics interaction and state ownership."
---

# Unity Gameplay Simulation

Read nearest AGENTS.md and AgentPack/PRODUCTION_STANDARD.md if installed. Confirm actual Unity version, packages and task scope.

## Workflow
Establish one authoritative writer per state or transform; define input sampling, simulation time step, command ordering and interpolation. Fixed timestep for physics/deterministic needs, variable updates for appropriate presentation; no blanket FixedUpdate rule. Avoid frame-dependent speed, multiple movement authorities and gameplay driven by animation callbacks without contract. Test low/high frame rates, pause/restart, boundary cases, cancellation and simultaneous actions. Deterministic replay only promise within supported platform/version conditions; Unity physics not universally deterministic.

## Evidence
Return decisions, actual files/commands, observed results, limitations and next action. Consult version-matched official docs. Do not claim unexecuted verification.
