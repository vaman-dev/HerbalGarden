---
name: unity-test-regression
description: "Write and execute EditMode, PlayMode and integration regressions."
---

# Unity Test Regression

Read nearest AGENTS.md and AgentPack/PRODUCTION_STANDARD.md if installed. Confirm actual Unity version, packages and task scope.

## Workflow
Reproduce bug first with test that fails for relevant reason when feasible. EditMode for pure rules/serialization; PlayMode for lifecycle, scene, input, physics, UI/prefab wiring. Use deterministic fixtures, isolated teardown, explicit wait conditions/timeouts (not arbitrary sleeps), meaningful assertions, no ordering dependency. Test invalid input, pause/resume, reset, scene reload, duplicate subscription, pool reuse, failure paths and feature-specific interactions. Run baseline suite plus affected tests, keep logs/XML. Report discovered vs executed, passed/failed/skipped, reason; zero tests never pass. No weakening assertions or production edits to hide defects. Run existing Editor or closed-project batch only, one owner.

## Evidence
Return decisions, actual files/commands, observed results, limitations and next action. Consult version-matched official docs. Do not claim unexecuted verification.
