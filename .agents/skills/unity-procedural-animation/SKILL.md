---
name: unity-procedural-animation
description: "Integrate animation, audio, haptics and feedback safely."
---

# Unity Procedural Animation

Read nearest AGENTS.md and AgentPack/PRODUCTION_STANDARD.md if installed. Confirm actual Unity version, packages and task scope.

## Workflow
Consume committed gameplay events; visual-only timelines do not own rules unless explicit root motion authority. Separate visual child transforms, cancel on reset/pool lease, restore scale/color, prevent callbacks after reuse. Keep transition interruption and reduced-motion options. For Animator/IK/motion matching inspect actual packages and profiling; don't require tween library. Test pause/time scale, skipped animations, event ordering, repeated activation and performance. Audio/haptic capability and budget device-specific.

## Evidence
Return decisions, actual files/commands, observed results, limitations and next action. Consult version-matched official docs. Do not claim unexecuted verification.
