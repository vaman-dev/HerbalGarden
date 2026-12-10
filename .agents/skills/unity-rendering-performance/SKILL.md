---
name: unity-rendering-performance
description: "Profile and optimize CPU render submission and GPU workload."
---

# Unity Rendering Performance

Read nearest AGENTS.md and AgentPack/PRODUCTION_STANDARD.md if installed. Confirm actual Unity version, packages and task scope.

## Workflow
Classify CPU main/render/GPU/wait via captures. Inspect URP/HDRP/Built-in capabilities and package versions. Frame Debugger shows passes/batches not GPU duration; use supported GPU tools (RenderDoc/AGI/Xcode/vendor). Check resolution scaling, overdraw, shader cost/variants, shadows, lights, postprocessing, particles, texture bandwidth and LOD. For 2D use atlas and material consistency when useful; for 3D evaluate SRP Batcher/instancing/LOD/occlusion with compatibility. Do not blindly reduce draw calls or disable fidelity; compare same scene and visual contract. XR: use device runtime metrics and per-eye requirements. Record GPU unsupported as unknown.

## Evidence
Return decisions, actual files/commands, observed results, limitations and next action. Consult version-matched official docs. Do not claim unexecuted verification.
