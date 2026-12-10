---
name: unity-grid-board
description: "Implement general grid and tile-based game systems."
---

# Unity Grid Board

Read nearest AGENTS.md and AgentPack/PRODUCTION_STANDARD.md if installed. Confirm actual Unity version, packages and task scope.

## Workflow
Define coordinate convention, origin, index mapping and bounds. Use immutable authored layout plus runtime occupancy/state. Separate logical grid from visual placement; use Unity Grid/Tilemap only where appropriate. Test rectangular and sparse layouts, invalid indices, neighbor queries and coordinate conversion. Dirty-cell updates rather than full rebuild; device resize changes view not game rules. Use data-based targeting when suitable; physical queries only for needed collision semantics.

## Evidence
Return decisions, actual files/commands, observed results, limitations and next action. Consult version-matched official docs. Do not claim unexecuted verification.
