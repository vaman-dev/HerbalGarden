---
name: unity-economy
description: "Design testable game economy and rewards when applicable."
---

# Unity Economy

Read nearest AGENTS.md and AgentPack/PRODUCTION_STANDARD.md if installed. Confirm actual Unity version, packages and task scope.

## Workflow
Use authoritative balances and transaction IDs, integer units where appropriate, idempotent grants, reject invalid/negative quantities. Separate data config from runtime; test boundaries, replay, recovery and duplicate callbacks. Never trust UI as authority. Server validation when required by threat model. Do not change pricing/reward rules without product approval.

## Evidence
Return decisions, actual files/commands, observed results, limitations and next action. Consult version-matched official docs. Do not claim unexecuted verification.
