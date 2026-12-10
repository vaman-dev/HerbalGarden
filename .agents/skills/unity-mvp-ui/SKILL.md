---
name: unity-mvp-ui
description: "Implement testable Model View Presenter for game UI."
---

# Unity Mvp Ui

Read nearest AGENTS.md and AgentPack/PRODUCTION_STANDARD.md if installed. Confirm actual Unity version, packages and task scope.

## Workflow
Model owns gameplay/authoritative state, view renders provided display data and exposes intents, presenter translates intent into commands and maps snapshots/events to view updates. Bind initial snapshot then changes; detach listeners on rebind/disposal. Never use UI text as state. Prefer simple direct binding for trivial widgets. Check safe areas, localization, focus/input, aspect ratios, canvas ordering, accessibility. Measure layout rebuilds and allocations; avoid refresh-every-frame if data unchanged. Test presenter with fake view, PlayMode wiring and visual proof.

## Evidence
Return decisions, actual files/commands, observed results, limitations and next action. Consult version-matched official docs. Do not claim unexecuted verification.
