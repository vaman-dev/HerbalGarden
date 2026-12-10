---
name: unity-ui-performance
description: "Measure uGUI or UI Toolkit layout, rebuild and rendering costs."
---

# Unity Ui Performance

Read nearest AGENTS.md and AgentPack/PRODUCTION_STANDARD.md if installed. Confirm actual Unity version, packages and task scope.

## Workflow
Use UI/CPU/Rendering profiling for dirty/layout/rebuild, text mesh, batch and overdraw. Update on data changes; partition frequently changing UI only when measured, reuse list cells/virtualize long lists, cache strings where reasonable, disable unused raycast targets, avoid layout thrash. UI Toolkit and uGUI differ; check installed version. Preserve input, focus, localization and safe area; measure visual regression and device timings.

## Evidence
Return decisions, actual files/commands, observed results, limitations and next action. Consult version-matched official docs. Do not claim unexecuted verification.
