---
name: unity-device-validation
description: "Verify representative player builds on mobile, PC and XR devices."
---

# Unity Device Validation

Read nearest AGENTS.md and AgentPack/PRODUCTION_STANDARD.md if installed. Confirm actual Unity version, packages and task scope.

## Workflow
Define minimum/representative/high tiers, OS/API, refresh, backend, quality, resolution and build configuration. Use Development Player for diagnosis; release-like IL2CPP or actual shipping backend for acceptance, device instrumentation overhead documented. Exercise cold start, repeated gameplay, worst content, pause/resume, reconnect, input and lifecycle. Thermal soak on mobile/XR; record power/temperature conditions and throttling. No simulator-only release signoff; label unavailable hardware as blocked. No APK/build unless authorized or task explicitly requires.

## Evidence
Return decisions, actual files/commands, observed results, limitations and next action. Consult version-matched official docs. Do not claim unexecuted verification.
