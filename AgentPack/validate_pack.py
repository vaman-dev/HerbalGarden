#!/usr/bin/env python3
"""Static validation of local agent/skill bundle; not actual Codex execution."""
from pathlib import Path
import re, tomllib, sys
R=Path(__file__).resolve().parent.parent
skills={}
for f in sorted((R/'.agents/skills').glob('*/SKILL.md')):
    text=f.read_text(encoding='utf-8'); parts=text.split('---',2)
    assert len(parts)==3 and not parts[0].strip(),f
    name=re.search(r'^name: ([a-z0-9-]+)$',parts[1],re.M); desc=re.search(r'^description: "([^"\n]+)"$',parts[1],re.M)
    assert name and desc and name[1]==f.parent.name and name[1] not in skills and parts[2].strip(),f
    skills[name[1]]=f
agents={}; routing=(R/'AgentPack/ROUTING.md').read_text()
for f in sorted((R/'.codex/agents').glob('*.toml')):
    data=tomllib.loads(f.read_text(encoding='utf-8')); name=data['name']; ins=data['developer_instructions']
    assert name==f.stem and name not in agents and data['description'].strip(),f
    refs=re.findall(r'^- (unity-[a-z0-9-]+)$',ins,re.M); assert refs and set(refs)<=skills.keys(),(f,refs)
    line=next((l for l in routing.splitlines() if l.startswith(f'| `{name}` |')),None)
    assert line and all(f'`{s}`' in line for s in refs),f
    agents[name]=f
assert len(agents)>=15 and len(skills)>=38
assert 'unity-testing-engineer' in agents and 'unity-performance-qa' in agents
assert all((R/'AgentPack'/f).is_file() for f in ['AGENTS.merge.md','PRODUCTION_STANDARD.md','QUALITY_GATES.md','PERFORMANCE_PROTOCOL.md','START_HERE.md','RESEARCH.md','compare_performance.py','check_test_results.py','audit_asmdefs.py'])
print(f'PASS: {len(agents)} TOML profiles, {len(skills)} skill manifests, routing references and required files. Static validation only.')
