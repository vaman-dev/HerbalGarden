---
name: unity-assembly-architecture
description: "Design or review assembly boundaries and composition roots."
---

# Unity Assembly Architecture

Read nearest AGENTS.md and AgentPack/PRODUCTION_STANDARD.md if installed. Confirm actual Unity version, packages and task scope.

## Workflow
Inspect asmdefs including GUID refs, platform constraints, predefined assemblies, packages and Editor-only assemblies. Prefer cohesive feature modules; split only where testability, compile isolation or ownership benefits. When using layered design, dependencies point inward; Core pure C# if appropriate, Application orchestrates, Presentation/Infrastructure adapt, Bootstrap wires. Avoid cycles and runtime-to-Editor refs. Existing valid architecture wins over arbitrary folder naming. Test assembly references and scene wiring. Run audit_asmdefs.py as advisory; unresolved external refs need investigation, not deletion.

## Evidence
Return decisions, actual files/commands, observed results, limitations and next action. Consult version-matched official docs. Do not claim unexecuted verification.
