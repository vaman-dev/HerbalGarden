import sys, tempfile, unittest, json, csv
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
import compare_performance as perf
import check_test_results as results
import audit_asmdefs

class Performance(unittest.TestCase):
    def setUp(self):
        self.tmp=tempfile.TemporaryDirectory(); self.addCleanup(self.tmp.cleanup)
        self.root=Path(self.tmp.name)
        self.before=self.root/'before.csv';self.after=self.root/'after.csv'
        self.meta={k:'synthetic' for k in (*perf.MATCH,'commit','build_id','run_id')}
        self.meta.update(device='Synthetic fixture',target_fps=60,refresh_hz=60,warmup_seconds=10,build_type='Player')
        self.budget={'approved':True,'target_fps':60,'deadline_ms':17.5,'min_frames':100,'limits':{'p95_ms':17.5,'p99_ms':20,'late_fraction':.05},'max_regression_pct':{'p95_ms':5},'required_metrics':[],'optional_limits':{}}
        self.write(self.before,[16]*100);self.write(self.after,[16]*100)
    def write(self,path,values,gpu=None):
        with path.open('w',newline='') as f:
            w=csv.writer(f);w.writerow(['frame_ms','gpu_ms']);w.writerows([[v,'' if gpu is None else gpu] for v in values])
    def eval(self):return perf.evaluate(self.before,self.after,self.meta,{**self.meta,'run_id':'candidate'},self.budget)
    def test_pass(self):self.assertEqual(self.eval()['status'],'PASS')
    def test_absolute_failure(self):
        self.write(self.after,[30]*100);self.assertEqual(self.eval()['status'],'FAIL')
    def test_regression_under_absolute_limit(self):
        self.write(self.before,[10]*100);self.write(self.after,[12]*100);self.assertEqual(self.eval()['status'],'FAIL')
    def test_stutter_p99(self):
        self.write(self.after,[16]*98+[80]*2);self.assertEqual(self.eval()['status'],'FAIL')
    def test_missing_required_gpu(self):
        self.budget['required_metrics']=['gpu_ms'];self.assertRaises(ValueError,self.eval)
    def test_zero_gpu_unknown(self):
        self.write(self.before,[16]*100,0);self.write(self.after,[16]*100,0);self.budget['required_metrics']=['gpu_ms'];self.assertRaises(ValueError,self.eval)
    def test_optional_limit(self):
        self.write(self.before,[16]*100,10);self.write(self.after,[16]*100,14);self.budget['optional_limits']={'gpu_ms':{'p95':13}};self.assertEqual(self.eval()['status'],'FAIL')
    def test_mismatch(self):
        self.assertRaises(ValueError,perf.evaluate,self.before,self.after,self.meta,{**self.meta,'device':'different'},self.budget)
    def test_short(self):
        self.write(self.after,[16]*99);self.assertRaises(ValueError,self.eval)
    def test_nonfinite(self):
        self.write(self.after,[16]*99+[float('nan')]);self.assertRaises(ValueError,self.eval)
    def test_not_approved(self):
        self.budget['approved']=False;self.assertRaises(ValueError,self.eval)
    def test_editor(self):
        self.meta['build_type']='Editor';self.assertRaises(ValueError,self.eval)
    def test_placeholder(self):
        self.meta['device']='REPLACE';self.assertRaises(ValueError,self.eval)

class NUnit(unittest.TestCase):
    def setUp(self):
        self.tmp=tempfile.TemporaryDirectory();self.addCleanup(self.tmp.cleanup);self.path=Path(self.tmp.name)/'test.xml'
    def xml(self,items,result='Passed'):
        counts={k:items.count(k) for k in ('Passed','Failed','Skipped','Inconclusive')}
        self.path.write_text(f'<test-run total="{len(items)}" passed="{counts["Passed"]}" failed="{counts["Failed"]}" skipped="{counts["Skipped"]}" inconclusive="{counts["Inconclusive"]}" result="{result}">'+''.join(f'<test-case result="{i}"/>' for i in items)+'</test-run>')
    def test_pass(self):self.xml(['Passed']);self.assertEqual(results.evaluate(self.path)['status'],'PASS')
    def test_fail(self):self.xml(['Passed','Failed'],'Failed');self.assertEqual(results.evaluate(self.path)['status'],'FAIL')
    def test_skipped(self):
        self.xml(['Passed','Skipped']);self.assertEqual(results.evaluate(self.path)['status'],'FAIL');self.assertEqual(results.evaluate(self.path,allow_skips=True)['status'],'PASS')
    def test_zero(self):self.xml([]);self.assertRaises(ValueError,results.evaluate,self.path)
    def test_insufficient(self):self.xml(['Passed']);self.assertEqual(results.evaluate(self.path,2)['status'],'FAIL')
    def test_bad_counts(self):self.path.write_text('<test-run total="99" passed="1" failed="0" skipped="0" inconclusive="0" result="Passed"><test-case result="Passed"/></test-run>');self.assertRaises(ValueError,results.evaluate,self.path)
    def test_failed_suite(self):self.xml(['Passed'],'Failed');self.assertEqual(results.evaluate(self.path)['status'],'FAIL')

class Assembly(unittest.TestCase):
    def test_graph(self):audit_asmdefs.self_test()
