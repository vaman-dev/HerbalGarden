"""Read-only, conservative local asmdef graph audit. Python 3.11+. No Unity launch."""
from pathlib import Path
import argparse
import json
import re
import tempfile


def audit(project):
    roots = [project / 'Assets', project / 'Packages']
    records, guid_to_name, issues, unresolved = {}, {}, [], []
    for folder in roots:
        if not folder.exists():
            continue
        for path in sorted(folder.rglob('*.asmdef')):
            rel = path.relative_to(project).as_posix()
            try:
                data = json.loads(path.read_text(encoding='utf-8-sig'))
                name = data['name']
                if not isinstance(name, str) or not name:
                    raise ValueError('invalid name')
                if name in records:
                    issues.append(f'Duplicate assembly name {name}: {records[name][0]} and {rel}')
                    continue
                records[name] = (rel, data)
                meta = Path(str(path) + '.meta')
                if meta.exists():
                    match = re.search(r'^guid:\s*([0-9a-f]{32})\s*$', meta.read_text(encoding='utf-8-sig'), re.M | re.I)
                    if match:
                        guid = match.group(1).lower()
                        if guid in guid_to_name:
                            issues.append(f'Duplicate asmdef GUID: {rel}')
                        guid_to_name[guid] = name
            except (OSError, ValueError, KeyError, TypeError) as exc:
                issues.append(f'Unreadable asmdef {rel}: {exc}')
    graph = {}
    for name, (rel, data) in records.items():
        graph[name] = []
        refs = data.get('references', [])
        if not isinstance(refs, list):
            issues.append(f'{rel}: references is not an array')
            continue
        for ref in refs:
            if not isinstance(ref, str):
                issues.append(f'{rel}: invalid reference {ref!r}')
                continue
            target = guid_to_name.get(ref[5:].lower()) if ref.startswith('GUID:') else ref
            if target in records:
                graph[name].append(target)
            else:
                unresolved.append(f'{name} -> {ref}')
    # Detect cycles in known local graph; unknown package refs are not presumed errors.
    visiting, visited = set(), set()
    def visit(n, trail):
        if n in visiting:
            start = trail.index(n)
            issues.append('Cycle: ' + ' -> '.join(trail[start:] + [n]))
            return
        if n in visited:
            return
        visiting.add(n)
        for target in graph[n]:
            visit(target, trail + [n])
        visiting.remove(n)
        visited.add(n)
    for n in graph:
        visit(n, [])
    # Only report obvious local Editor-only reference mismatches; project-specific
    # layer rules require explicit review rather than naming assumptions.
    for name, refs in graph.items():
        data = records[name][1]
        src_editor = data.get('includePlatforms') == ['Editor']
        for target in refs:
            td = records[target][1]
            if not src_editor and td.get('includePlatforms') == ['Editor']:
                issues.append(f'Potential runtime-to-Editor reference: {name} -> {target}; verify defines/platform constraints')
            if data.get('noEngineReferences') is True and td.get('noEngineReferences') is not True:
                issues.append(f'Engine-free boundary review: {name} -> {target}; verify actual engine dependency')
    return records, graph, sorted(set(issues)), sorted(set(unresolved))


def self_test():
    with tempfile.TemporaryDirectory() as tmp:
        root = Path(tmp); assets = root / 'Assets'; assets.mkdir()
        def write(name, refs, no_engine=True):
            p = assets / (name + '.asmdef')
            p.write_text(json.dumps({'name':name,'references':refs,'noEngineReferences':no_engine}), encoding='utf-8')
            return p
        p = write('Example.Core', [])
        Path(str(p)+'.meta').write_text('guid: 0123456789abcdef0123456789abcdef\n')
        write('Example.Application', ['GUID:0123456789abcdef0123456789abcdef'])
        write('Example.Presentation', ['Example.Application','Unity.External'], False)
        records, graph, issues, unresolved = audit(root)
        assert len(records)==3 and graph['Example.Application']==['Example.Core'] and not issues
        assert unresolved==['Example.Presentation -> Unity.External']
        write('Example.Core', ['Example.Presentation'], True)
        _, _, issues, _ = audit(root)
        assert any('Cycle:' in x for x in issues) and any('Engine-free boundary' in x for x in issues)
        print('PASS: asmdef audit fixtures (GUID resolution, unresolved external ref, cycle, engine boundary).')


def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--project', type=Path, default=Path('.'))
    parser.add_argument('--self-test', action='store_true')
    args=parser.parse_args()
    if args.self_test:
        self_test(); return 0
    project=args.project.resolve()
    if not (project/'Assets').is_dir() or not (project/'ProjectSettings').is_dir():
        parser.error('Specify a Unity project root containing Assets and ProjectSettings.')
    records, graph, issues, unresolved=audit(project)
    print(f'Local assemblies: {len(records)} (Assets and embedded Packages; no Library/PackageCache scan)')
    for name, refs in sorted(graph.items()):
        print(f'  {name}: {", ".join(refs) or "(no local references)"}')
    for issue in issues: print('REVIEW:',issue)
    for ref in unresolved: print('UNRESOLVED (may be installed package):',ref)
    print('Static heuristic only: no C# parsing, transitive external package resolution, conditional platform evaluation, Unity compile or test execution. Resolve actual refs and review findings manually.')
    return 1 if issues else 0


if __name__=='__main__':
    raise SystemExit(main())
