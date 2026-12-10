# HerbalGarden Unity project context

Last inspected: 2026-12-10. This is a read-only audit snapshot; recheck live state before implementation.

## Confirmed environment

- Unity Editor: `6000.3.30f1` (`ProjectSettings/ProjectVersion.txt`).
- Render pipeline: Universal Render Pipeline package `17.3.0` (`Packages/manifest.json`). Project settings reference a custom render pipeline asset. Quality and platform profiles select different renderer configurations.
- Input/XR: Input System `1.20.1`, XR Interaction Toolkit `3.5.1`, OpenXR `1.17.1`, XR Hands `1.8.1`, XR Management `4.6.1`, AR Foundation `6.5.0`, and Android XR OpenXR `1.3.1` are present in the package manifest/lock.
- Active Unity Editor: connected, ready, play mode stopped. `Assets/Scenes/Mech_GYM.unity` is the only loaded scene and is active; it was not dirty in the Editor query.
- Build configuration: active target `StandaloneWindows64`; only `Assets/Scenes/SampleScene.unity` is enabled in Build Settings. Windows x64 and Android build support are installed. The intended shipping scene and platform remain unconfirmed.
- Quality settings: current editor quality index is `1` (Low). Android maps to index 1 and Standalone to index 5 (Ultra). Per-device target refresh and shipping quality have not been selected.

## Architecture and content

- No project-owned `.asmdef` or `.asmref` was found. First-party scripts therefore compile in the predefined assembly. Existing asmdefs are under XR sample content.
- No first-party HerbalGarden domain/gameplay C# layer was identified. `Assets/VRTemplateAssets/Scripts/` contains XR template interaction/presentation helpers; `Assets/TutorialInfo/` contains tutorial scripts. The intended product loop is unknown.
- Scenes under `Assets/Scenes/` include `SampleScene`, `Main_Scene`, `Terrain_Scene`, `Lightning_GYM`, and `Mech_GYM`; only `SampleScene` is currently enabled for build. Keep build entry scene and current Editor scene distinct in analysis.
- No Addressables dependency or project code use of Addressables, `Resources.Load`, AssetBundles, async scene loading, or `UnloadUnusedAssets` was found in the audited first-party source.

## Tests, profiling, devices, and CI

- Unity Test Framework and performance test framework are present transitively in `Packages/packages-lock.json`; no project-authored Unity test suite, test assembly, CI workflow, NUnit XML result, or project performance regression capture was found.
- `AgentPack/check_test_results.py` gates existing NUnit XML; `AgentPack/compare_performance.py` compares normalized frame CSVs and is not a Unity capture tool. Pack fixture tests are synthetic and do not establish game behavior.
- `ProfilerCaptures/` had no usable capture. Unity Profiler exposed the Editor only; no Development Player was connected. `adb` is unavailable on PATH, so Android device connectivity was not verified. Physical device inventory is unknown.
- Unity CLI `1.0.1` is available. The project's Unity Pipeline package is already installed at `1.0.1`; the CLI reported its Pipeline server as unreachable. No package was installed or upgraded for this audit.

## Constraints and open decisions

- Confirm the shipping scene, supported target tiers, minimum device, XR headset/runtime refresh, resolution, quality level, and application identifiers before release or performance gating.
- Preserve the existing dirty `Assets/Scenes/Mech_GYM.unity` and untracked `.agents/`, `.codex/`, and `AgentPack/` content observed at audit start.
- A proposed 60 FPS non-XR desktop budget is recorded separately and remains unapproved. XR needs a refresh-specific budget and physical-device evidence.
