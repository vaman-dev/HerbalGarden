# Research and provenance (2026-12-10)

Exa research plus web verification; official sources determine API behavior, community reports suggest investigation paths, never universal thresholds. Match documentation to installed Unity/package version. All pack instructions are original synthesis; no third-party skill files or code imported.

## Official
- Unity patterns: https://unity.com/blog/game-programming-patterns-update-ebook — pattern selection, MVP, Observer, pool, Singleton tradeoffs.
- Player profiling: https://docs.unity3d.com/6/Documentation/Manual/profiler-profiling-applications.html — actual player/device.
- Markers: https://docs.unity3d.com/6/Documentation/Manual/profiler-markers.html — interpret waits in context.
- Frame timing: https://docs.unity3d.com/6/Documentation/ScriptReference/FrameTimingManager.html and https://docs.unity3d.com/6/Documentation/Manual/frame-timing-manager-record-timing-data.html — support, delay, recorder metrics.
- Frame rate: https://docs.unity3d.com/6/Documentation/ScriptReference/Application-targetFrameRate.html and https://docs.unity3d.com/6/Documentation/ScriptReference/QualitySettings-vSyncCount.html — platform differences.
- Memory: https://docs.unity3d.com/6/Documentation/Manual/ProfilerMemory.html and https://docs.unity3d.com/Manual/performance-track-garbage-collection.html — allocations vs retained memory.
- Pooling: https://docs.unity3d.com/Manual/performance-reusable-code.html — reuse tradeoffs.
- Rendering: https://docs.unity3d.com/6/Documentation/Manual/optimizing-draw-calls-choose-method.html — compatible rendering methods.
- Burst: https://docs.unity3d.com/6/Documentation/Manual/script-compilation-burst.html — supported C# and compilation.
- Jobs: https://docs.unity3d.com/Manual/job-system-overview.html — job constraints.
- Asset management: https://docs.unity3d.com/6/Documentation/Manual/assets-managing-introduction.html — loading/lifetimes.
- Tests: https://docs.unity3d.com/6000.4/Documentation/Manual/test-framework/test-framework-introduction.html ; performance extension https://docs.unity.com/en-us/engine/6000.3/manual/packages-list/packages-all/pack-safe/com-unity-test-framework-performance ; https://unity.com/blog/engine-platform/performance-benchmarking-in-unity-how-to-get-started — reproducible benchmarking.
- C# events: https://learn.microsoft.com/en-us/dotnet/csharp/events-overview — publisher/subscriber semantics.
- Codex: https://developers.openai.com/codex/subagents ; https://developers.openai.com/codex/skills — reusable TOML roles and skills.

## Community (anecdotal)
- https://www.reddit.com/r/Unity3D/comments/1ipxnyk — developers discuss profiler on player and identifying CPU/GPU bottleneck.
- https://www.reddit.com/r/gamedev/comments/1v1709m/what_should_i_pay_attention_to_for_optimization/ — use markers and separate profiler from target workload.
- https://www.reddit.com/r/Unity3D/comments/1e2xwm2 — pooling benchmark discussion; inspect GC cost, not just counts.
- https://www.reddit.com/r/Unity3D/comments/1y8gghg/can_someone_explains_for_me_what_each_term_mean/ — packaged device and CPU/GPU comparison; batch count alone insufficient.
- https://discussions.unity.com/t/my-experiments-with-object-pooling-versus-instantiate-destroy/544681 — device/workload-specific pooling tradeoffs.

## Public tooling references, not bundled dependencies
- https://github.com/scenario-labs/skills/tree/main/skills/game-engines/unity — community skill organization.
- https://github.com/nowsprinting/unity-coding-skills/blob/master/skills/run-tests/SKILL.md — test runner workflow.
- https://github.com/Unity-Technologies/skills — official Unity agent workflows; check version and tooling before adoption.
