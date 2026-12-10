---
name: unity-analytics-persistence
description: "Implement resilient persistence and privacy-aware telemetry."
---

# Unity Analytics Persistence

Read nearest AGENTS.md and AgentPack/PRODUCTION_STANDARD.md if installed. Confirm actual Unity version, packages and task scope.

## Workflow
Version schemas, validate loaded data, use atomic or recoverable writes, preserve prior save on failure. Test missing/corrupt/old save, interrupted write and restart. Telemetry opt-in/consent as applicable, avoid sensitive data, bound queues/retry, do not block gameplay. Use mock providers and scoped lifetimes. Verify platform policies and explicit approval for external data.

## Evidence
Return decisions, actual files/commands, observed results, limitations and next action. Consult version-matched official docs. Do not claim unexecuted verification.
