# Routing and handoffs

Parent Codex session is the coordinator. Choose minimum agents; one owner per file and one live Editor/device operator. Run independent read-only audits concurrently, dependent changes sequentially. Wait for outputs; parent adjudicates and reruns affected tests. No recursion by default. Agents do not run merely because files exist. If unavailable use sequential role workflow and disclose. All roles read project rules, standard and gates. Read-only modes below are behavioral instructions, not a permission sandbox.

| Agent | Mode | Eligible skills (load relevant subset) |
|---|---|---|
| `unity-technical-lead` | coordinate | `unity-agent-coordination`, `unity-feature-workflow`, `unity-assembly-architecture`, `unity-git-ci-docs`, `unity-feature-gym-integration`, `unity-performance-profiling` |
| `unity-software-architect` | review | `unity-assembly-architecture`, `unity-gameplay-patterns`, `unity-service-lifetimes`, `unity-event-lifecycle`, `unity-data-oriented-design`, `unity-mvp-ui`, `unity-feature-gym-integration` |
| `unity-csharp-developer` | write | `unity-csharp-engineering`, `unity-gameplay-patterns`, `unity-service-lifetimes`, `unity-event-lifecycle`, `unity-serialization-safety`, `unity-object-pooling`, `unity-feature-workflow` |
| `unity-gameplay-engineer` | write | `unity-gameplay-simulation`, `unity-grid-board`, `unity-replay-and-validation`, `unity-csharp-engineering`, `unity-data-oriented-design`, `unity-gameplay-patterns`, `unity-event-lifecycle`, `unity-feature-gym-integration` |
| `unity-presentation-engineer` | write | `unity-2d-presentation`, `unity-mvp-ui`, `unity-ui-performance`, `unity-rendering-debug`, `unity-serialization-safety`, `unity-event-lifecycle`, `unity-feature-gym-integration` |
| `unity-animation-engineer` | write | `unity-procedural-animation`, `unity-object-pooling`, `unity-event-lifecycle`, `unity-rendering-performance`, `unity-performance-threading` |
| `unity-editor-tools-engineer` | write | `unity-editor-tooling`, `unity-ai-sprite-pipeline`, `unity-level-authoring`, `unity-serialization-safety`, `unity-replay-and-validation` |
| `unity-testing-engineer` | test | `unity-test-regression`, `unity-replay-and-validation`, `unity-feature-gym-integration`, `unity-event-lifecycle`, `unity-object-pooling`, `unity-device-validation` |
| `unity-code-reviewer` | review | `unity-code-review`, `unity-csharp-engineering`, `unity-assembly-architecture`, `unity-test-regression`, `unity-performance-regression`, `unity-serialization-safety` |
| `unity-performance-engineer` | diagnose | `unity-performance-profiling`, `unity-performance-threading`, `unity-frame-pacing`, `unity-data-oriented-design`, `unity-performance-regression` |
| `unity-rendering-engineer` | diagnose | `unity-rendering-performance`, `unity-rendering-debug`, `unity-ui-performance`, `unity-performance-profiling`, `unity-frame-pacing` |
| `unity-memory-engineer` | diagnose | `unity-memory-gc`, `unity-object-pooling`, `unity-asset-streaming`, `unity-event-lifecycle`, `unity-performance-profiling` |
| `unity-performance-qa` | test | `unity-performance-regression`, `unity-performance-profiling`, `unity-frame-pacing`, `unity-device-validation`, `unity-test-regression` |
| `unity-build-release-engineer` | write | `unity-git-ci-docs`, `unity-platform-release`, `unity-device-validation`, `unity-test-regression`, `unity-performance-regression` |
| `unity-commercial-engineer` | write | `unity-economy`, `unity-analytics-persistence`, `unity-rewarded-ads`, `unity-iap-entitlements`, `unity-service-lifetimes`, `unity-test-regression` |

## Routing cases
- Small bug: parent or C# developer, reproduce and run focused regression. No mandatory swarm.
- Feature: architect if contract changes → gameplay/C# owner → presentation integration → testing → independent reviewer.
- Performance: performance engineer reads baseline; rendering/memory specialists examine relevant evidence in parallel without live writes. Owner implements one justified fix. Performance QA reruns matched benchmark; testing verifies behavior; reviewer validates diff and evidence.
- UI: presentation engineer with MVP/UI performance; animation if required; tests and review.
- Tool/content: Editor engineer; test undo and references; review; no bulk edits without approval.
- Release: build/release + testing + performance QA; require approved device tiers, artifacts and unblocked release gates.

## Task envelope
Provide goal, current commit/dirty files, relevant contracts, owned paths, forbidden changes, selected skills, available tools, baseline, acceptance tests, evidence destination and stop condition. Subagents return status PASS/FAIL/BLOCKED/NOT APPLICABLE per gate, exact files/lines, commands, result artifacts, unknowns and next dependency. Parent reports actual named invocations, not simulated roles.
