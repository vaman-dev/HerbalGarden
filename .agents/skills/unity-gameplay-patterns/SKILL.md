---
name: unity-gameplay-patterns
description: "Select appropriate state, command, strategy, factory and composition patterns."
---

# Unity Gameplay Patterns

Read nearest AGENTS.md and AgentPack/PRODUCTION_STANDARD.md if installed. Confirm actual Unity version, packages and task scope.

## Workflow
Use state machines for mutually exclusive modes and explicit transition guards; independent dimensions may need separate state. Command for replayable input when useful; Strategy for actual interchangeable policies; Factory for variable configured creation; Adapter for external APIs; composition over deep inheritance. Use plain methods when enough. Each proposed pattern must explain problem, alternative, cost, ownership, test. Never require Singleton, ECS or a DI container across all projects.

## Evidence
Return decisions, actual files/commands, observed results, limitations and next action. Consult version-matched official docs. Do not claim unexecuted verification.
