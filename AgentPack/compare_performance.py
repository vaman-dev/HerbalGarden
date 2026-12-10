#!/usr/bin/env python3
"""Compare normalized, matched single-run timing samples. Stdlib Python 3.11+."""
import argparse, csv, json, math, statistics, sys
from pathlib import Path

OPTIONAL = ('cpu_main_ms','gpu_ms','gc_alloc_bytes','resident_mb')
MATCH = ('device','os','unity_version','backend','graphics_api','quality','resolution','refresh_hz','target_fps','build_type','scenario','seed','capture_method','instrumentation','thermal_state','warmup_seconds')
LIMITS = ('p50_ms','p95_ms','p99_ms','worst_ms','late_fraction','mean_ms')
def load(path):
    with open(path,encoding='utf-8') as f: return json.load(f)
def number(x,label,minimum=0,strict=False):
    if isinstance(x,bool) or not isinstance(x,(int,float)) or not math.isfinite(x) or x<minimum or (strict and x==minimum): raise ValueError(f'invalid {label}: {x!r}')
    return float(x)
def quantile(a,p):
    # nearest-rank, explicit and reproducible
    s=sorted(a); return s[max(0,math.ceil(len(s)*p)-1)]
def read_capture(path, minimum,deadline):
    vals={k:[] for k in ('frame_ms',*OPTIONAL)}
    with open(path,newline='',encoding='utf-8-sig') as f:
        r=csv.DictReader(f)
        if not r.fieldnames or 'frame_ms' not in r.fieldnames or len(set(r.fieldnames))!=len(r.fieldnames): raise ValueError(f'{path}: missing/duplicate headers')
        for i,row in enumerate(r,2):
            if None in row: raise ValueError(f'{path}:{i}: extra columns')
            for k in vals:
                v=(row.get(k) or '').strip()
                if not v:
                    if k=='frame_ms': raise ValueError(f'{path}:{i}: missing frame_ms')
                    vals[k].append(None); continue
                x=number(float(v),f'{path}:{i}:{k}',strict=k=='frame_ms')
                # zero timing does not prove no CPU/GPU work; treat as unsupported
                vals[k].append(None if k in ('cpu_main_ms','gpu_ms') and x==0 else x)
    a=vals['frame_ms']; n=len(a)
    if n<minimum: raise ValueError(f'{path}: only {n} samples; need {minimum}')
    out={'frames':n,'mean_ms':statistics.fmean(a),'p50_ms':quantile(a,.5),'p95_ms':quantile(a,.95),'p99_ms':quantile(a,.99),'worst_ms':max(a),'late_fraction':sum(x>deadline for x in a)/n,'throughput_fps':1000/statistics.fmean(a),'sample_seconds':sum(a)/1000,'optional':{}}
    for k in OPTIONAL:
        present=[v for v in vals[k] if v is not None]
        # Partial coverage does not silently pass an optional gate.
        out['optional'][k]={'coverage':len(present)/n,'p95':quantile(present,.95),'max':max(present),'mean':statistics.fmean(present)} if len(present)==n else {'coverage':len(present)/n,'status':'missing_or_partial'}
    return out

def evaluate(before,after,bmeta,ameta,budget):
    if budget.get('approved') is not True: raise ValueError('budget not approved; edit project budget after review')
    for meta in (bmeta,ameta):
        for k in (*MATCH,'commit','build_id','run_id'):
            v=meta.get(k)
            if v is None or isinstance(v,str) and (not v.strip() or v.strip().upper().startswith('REPLACE')): raise ValueError(f'metadata missing/placeholder: {k}')
        if not isinstance(meta['device'],str) or 'editor' in str(meta['build_type']).lower() or 'simulator' in str(meta['device']).lower(): raise ValueError('device player captures required, not Editor/simulator')
        number(meta['refresh_hz'],'refresh_hz',strict=True); number(meta['target_fps'],'target_fps',strict=True); number(meta['warmup_seconds'],'warmup_seconds')
    if bmeta['run_id']==ameta['run_id'] or Path(before).resolve()==Path(after).resolve(): raise ValueError('baseline and candidate must be separate captures with distinct run IDs')
    mismatch=[k for k in MATCH if bmeta[k]!=ameta[k]]
    if mismatch: raise ValueError('non-comparable metadata: '+', '.join(mismatch))
    fps=number(budget['target_fps'],'target_fps',strict=True)
    if fps!=bmeta['target_fps']: raise ValueError('budget FPS differs from capture')
    deadline=number(budget['deadline_ms'],'deadline_ms',strict=True)
    minimum=budget['min_frames']; number(minimum,'min_frames',strict=True)
    if type(minimum)!=int: raise ValueError('min_frames must be integer')
    limits=budget['limits']; regress=budget['max_regression_pct']
    if not isinstance(limits,dict) or not {'p95_ms','p99_ms','late_fraction'}<=limits.keys(): raise ValueError('p95_ms, p99_ms and late_fraction limits required')
    if not isinstance(regress,dict) or not regress: raise ValueError('at least one regression metric required')
    required=budget.get('required_metrics',[]); opt=budget.get('optional_limits',{})
    if not isinstance(required,list) or not isinstance(opt,dict): raise ValueError('invalid optional configuration')
    if set(required)-set(OPTIONAL) or set(opt)-set(OPTIONAL): raise ValueError('unknown optional metric')
    for k,v in limits.items():
        if k not in LIMITS: raise ValueError('unknown limit '+k)
        number(v,k)
        if k=='late_fraction' and v>1: raise ValueError('late_fraction must be <=1')
    for k,v in regress.items():
        if k not in LIMITS: raise ValueError('unknown regression '+k)
        number(v,k)
    for k,v in opt.items():
        if not isinstance(v,dict) or not v or set(v)-{'p95','max','mean'}: raise ValueError('invalid optional limit '+k)
        for m,l in v.items(): number(l,k+'.'+m)
    a=read_capture(before,minimum,deadline); b=read_capture(after,minimum,deadline)
    for k in set(required)|set(opt):
        if a['optional'][k]['coverage']!=1 or b['optional'][k]['coverage']!=1: raise ValueError('required metric missing/partial: '+k)
    failures=[]; changes={}
    for k,lim in limits.items():
        if b[k]>lim: failures.append(f'{k}: {b[k]:.6g} > {lim}')
    for k,pct in regress.items():
        limit=a[k]*(1+pct/100)
        changes[k]=None if a[k]==0 else (b[k]/a[k]-1)*100
        if b[k]>limit+1e-12: failures.append(f'{k} regression: {b[k]:.6g} > {limit:.6g}')
    for k,ls in opt.items():
        for m,lim in ls.items():
            if b['optional'][k][m]>lim: failures.append(f'{k}.{m}: exceeds {lim}')
    return {'status':'FAIL' if failures else 'PASS','scope':'single matched numerical timing gate; not device or release certification','nominal_interval_ms':1000/fps,'deadline_ms':deadline,'baseline_metadata':bmeta,'candidate_metadata':ameta,'before':a,'after':b,'regression_pct':changes,'failures':failures}

def main():
    p=argparse.ArgumentParser(description=__doc__)
    for x in ('before','after','before-meta','after-meta','budget'): p.add_argument('--'+x,required=True)
    p.add_argument('--out',help='new JSON evidence path (must not exist)'); a=p.parse_args()
    try:
        report=evaluate(a.before,a.after,load(a.before_meta),load(a.after_meta),load(a.budget)); code=0 if report['status']=='PASS' else 1
    except (ValueError,KeyError,TypeError,AttributeError,OverflowError,OSError) as e:
        report={'status':'BLOCKED','reason':str(e)}; code=2
    s=json.dumps(report,indent=2,allow_nan=False)+'\n'
    if a.out:
        try:
            with open(a.out,'x',encoding='utf-8') as f: f.write(s)
        except OSError as e: print(f'Cannot write evidence: {e}',file=sys.stderr); return 2
    print(s,end=''); return code
if __name__=='__main__': sys.exit(main())
