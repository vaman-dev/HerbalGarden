---
name: unity-iap-entitlements
description: "Integrate purchases, restoration and entitlement safety."
---

# Unity Iap Entitlements

Read nearest AGENTS.md and AgentPack/PRODUCTION_STANDARD.md if installed. Confirm actual Unity version, packages and task scope.

## Workflow
Use supported SDK/version and sandbox; explicit transaction state, idempotent fulfillment, receipt/server validation where appropriate, restore and pending purchase handling. Persist entitlement reliably and reconcile failure/restart. Do not grant on button click. No real purchase or store publish without approval. Test duplicate/cancel/refund/recovery paths.

## Evidence
Return decisions, actual files/commands, observed results, limitations and next action. Consult version-matched official docs. Do not claim unexecuted verification.
