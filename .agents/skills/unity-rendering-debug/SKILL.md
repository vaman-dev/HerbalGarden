---
name: unity-rendering-debug
description: "Diagnose Unity camera, Canvas and renderer defects."
---

# Unity Rendering Debug

Read nearest AGENTS.md and AgentPack/PRODUCTION_STANDARD.md if installed. Confirm actual Unity version, packages and task scope.

## Workflow
Reproduce scene/game/simulator/player difference. Inspect actual camera stack, projection, viewport, render targets, Canvas mode, transforms, clear flags, renderer features and platform graphics API. Disable one suspect at a time and restore. Use Frame Debugger for draw sequence; GPU capture for timing. No global inversion workaround or cache diagnosis without evidence. Capture before/after with same settings. Test viewport changes and scene reload.

## Evidence
Return decisions, actual files/commands, observed results, limitations and next action. Consult version-matched official docs. Do not claim unexecuted verification.
