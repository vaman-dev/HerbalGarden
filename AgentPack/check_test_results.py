#!/usr/bin/env python3
"""Gate actual Unity NUnit3 XML. Missing/zero/failed tests or unapproved skips fail closed."""
import argparse, json, sys, xml.etree.ElementTree as ET

def evaluate(path,minimum=1,allow_skips=False):
    if type(minimum)!=int or minimum<1: raise ValueError('min executed must be positive')
    root=ET.parse(path).getroot()
    if root.tag!='test-run': raise ValueError('expected NUnit3 test-run root')
    cases=list(root.iter('test-case'))
    if not cases: raise ValueError('no test-case elements')
    counts={k:0 for k in ('Passed','Failed','Skipped','Inconclusive')}
    for c in cases:
        r=c.attrib.get('result')
        if r not in counts: raise ValueError(f'unknown result {r!r}')
        counts[r]+=1
    executed=counts['Passed']+counts['Failed']+counts['Inconclusive']
    for key,actual in [('total',len(cases)),('passed',counts['Passed']),('failed',counts['Failed']),('skipped',counts['Skipped']),('inconclusive',counts['Inconclusive'])]:
        if key not in root.attrib or int(root.attrib[key])!=actual: raise ValueError('missing/inconsistent root '+key)
    failures=[]
    if executed<minimum or not counts['Passed']: failures.append('insufficient executed/passed tests')
    if counts['Failed'] or counts['Inconclusive'] or root.attrib.get('result')!='Passed': failures.append('test or suite failure/non-pass')
    if counts['Skipped'] and not allow_skips: failures.append('unapproved skipped tests')
    for suite in root.iter('test-suite'):
        if suite.attrib.get('result') in ('Failed','Inconclusive'): failures.append('failed/inconclusive suite: '+suite.attrib.get('fullname','unknown'))
    return {'status':'FAIL' if failures else 'PASS','path':str(path),'reported_cases':len(cases),'executed':executed,'counts':counts,'failures':failures,'scope':'XML gate only; confirm suite selection, fresh timestamp, command exit, log and required coverage separately'}
def main():
    p=argparse.ArgumentParser(description=__doc__); p.add_argument('xml'); p.add_argument('--min-executed',type=int,default=1); p.add_argument('--allow-skips',action='store_true',help='only after project approval and verifying skips are not required tests'); a=p.parse_args()
    try:
        r=evaluate(a.xml,a.min_executed,a.allow_skips); code=0 if r['status']=='PASS' else 1
    except (OSError,ValueError,ET.ParseError) as e: r={'status':'BLOCKED','reason':str(e)}; code=2
    print(json.dumps(r,indent=2)); return code
if __name__=='__main__': sys.exit(main())
