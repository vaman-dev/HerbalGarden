---
name: unity-frame-pacing
description: "Configure platform-appropriate frame targets, pacing and timing."
---

# Unity Frame Pacing

Read nearest AGENTS.md and AgentPack/PRODUCTION_STANDARD.md if installed. Confirm actual Unity version, packages and task scope.

## Workflow
60 FPS nominal 16.67 ms; CPU/GPU overlap and waits are not additive. Desktop vSync may override targetFrameRate; mobile uses targetFrameRate and display divisor, verify supported refresh; XR runtime controls cadence and reprojection. Do not force 60 globally. Set project-approved tiers, quality profiles and simulation timing separately. Test frame jitter, long frames, input response, pause/resume and thermal soak. Use presentation timing/device compositor when available; Update delta is proxy not display proof. Never hide stutter with lower quality or changed gameplay without approval.

## Evidence
Return decisions, actual files/commands, observed results, limitations and next action. Consult version-matched official docs. Do not claim unexecuted verification.
