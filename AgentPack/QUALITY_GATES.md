# Quality gates

For each substantial change produce explicit PASS, FAIL, BLOCKED or NOT APPLICABLE with reason/artifact. Missing evidence is BLOCKED, not pass. Small changes use proportional subset but never skip relevant regressions silently.

| Gate | Required evidence |
|---|---|
| G0 Intake | version/packages, scope, current state, acceptance cases, platform/device targets, ownership |
| G1 Design | existing contracts, pattern justification, lifecycle/authority, integration plan |
| G2 Implementation | focused diff, correct compilation, no missing refs or unrelated edits |
| G3 Functional | baseline + relevant EditMode/PlayMode, XML/logs; counts and failed/skipped reasons; failing reproduction when feasible |
| G4 Integration | shared prefab/scene wiring, actual gym/production behavior, restart/teardown, input/UI/visual evidence |
| G5 Performance | matched baseline and after capture for performance-sensitive work; agreed budget, device metadata, frame distribution, GC/memory/thermal where applicable |
| G6 Review | independent findings file:line, fix critical/high findings or documented approved exception, rerun checks |
| G7 Release | only authorized builds; approved device tiers and shipping-like smoke/soak, scene list, logs, manifest, no blocked required gate |

CI: use existing version-pinned runner; separate results/logs for suites. Fail zero or missing executed tests; skipped required tests block. Do not disable tests to green CI. Save performance data on controlled devices, not heterogeneous hosted CPU timing. Release checks require actual shipping configuration (or explicitly documented equivalent), no Editor-only or simulator-only evidence.

## Executable evidence checks
Testing engineer: obtain fresh Unity NUnit3 XML and logs from the actual configured runner; verify timestamp, exit code, test filters and suite identity, then run (paths illustrative):
```sh
python AgentPack/check_test_results.py Evidence/EditMode.xml --min-executed 1
python AgentPack/check_test_results.py Evidence/PlayMode.xml --min-executed 1
```
Set expected minimum counts from the actual baseline. Required tests must be included, not merely any passing test. Do not use --allow-skips unless skips are reviewed and explicitly approved. The script is a result gate, not a Unity runner; unknown XML formats block. Performance QA: invoke compare_performance.py as documented in PERFORMANCE_PROTOCOL.md, retain raw captures and gate JSON. Architect: run audit_asmdefs.py --project . for advisory checks and inspect unresolved references. Parent must interpret results and independently verify gate evidence. Use exit codes 0/1/2 for pass/fail/blocked in the test and performance gates.
