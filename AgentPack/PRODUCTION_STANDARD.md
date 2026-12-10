# Unity production engineering standard v5

Engine-general within Unity, not a mandatory architecture migration. Read actual version, manifest/lock, renderer, platform and project rules before using APIs. Preserve valid existing conventions. Use minimal complexity, testable ownership, explicit dependencies and measurable performance.

## Architecture decisions
| Pattern | Appropriate use | Avoid |
|---|---|---|
| Composition root / DI | Construct and bind dependencies at known lifetimes | global service locator or framework without need |
| Singleton | genuinely unique app service with duplicate/teardown policy | global gameplay state and hidden dependencies |
| MVP | nontrivial UI intents, snapshots and presentation | forcing interfaces onto trivial labels |
| Instance events / Observer | post-commit facts to UI, audio, analytics | static bus, hidden mutation, subscription leaks |
| State | explicit transitions and exclusive modes | huge enum encoding unrelated dimensions |
| Command | replayable inputs, undo where required | allocation per frame without reason |
| Factory / Strategy / Adapter | variable creation/policy/external boundary | speculative hierarchy |
| Data oriented | compact hot data, index-based traversal | ECS rewrite for small workloads |
| Pooling | measured repeated spawn/retire cost | retaining unnecessary objects |

Use pure C# for engine-independent rules where beneficial. Unity components adapt input, rendering, physics and lifecycle. One writer for authoritative data/transform. No duplicate movement authorities. Keep asset config separate from runtime state. For layered design: Bootstrap -> adapters/Application -> Core; actual module boundaries may differ by project. Use asmdefs where helpful, no cycles or runtime Editor dependency. See relevant skills for specifics.

## Engineering practice
- Prefer cohesive components, private fields, explicit initialization, meaningful validation, clear names; no dead code, swallowed exceptions, unexplained allocations or premature abstractions.
- Unity destroyed objects have special null behavior; do not assume null-conditional access checks native lifetime. Preserve serialized names/refs; migration tests for refactors.
- Event publication after committed state; define cancellation, reentrancy, exception and ordering policy. Reset static state deliberately when domain reload disabled.
- Worker jobs operate on isolated data; Unity object APIs on main thread unless documented safe; cancel/dispose resources at lifetime boundaries.
- Develop feature in isolated fixture/gym if needed; use shared prefabs/components in integration and production. No copied controllers; no test scenes in shipping profile.
- Profile first; measure before and after. Prefer algorithm/workload reductions over micro-optimizations; no forced DOTS, pooling, threading, singleton or dependency.
- Performance, correctness, visual quality, accessibility and memory are joint requirements. Do not improve one by silently changing another.

## Proof
Follow QUALITY_GATES and PERFORMANCE_PROTOCOL. Record device and build evidence, test results and limitations. Feature readiness is scoped to tested requirements; production/release readiness requires approved platform-specific budgets and device evidence. No 60 FPS guarantee for unknown hardware.
