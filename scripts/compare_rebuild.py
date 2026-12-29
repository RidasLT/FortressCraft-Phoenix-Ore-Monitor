"""Compare the original and a fresh reproducibility run supplied on the command line."""
import sys,json,hashlib
from pathlib import Path
root=Path(__file__).resolve().parents[1]
sys.path.insert(0,str(root/'tools/python'))
from PIL import Image,ImageChops,ImageStat
test=Path(sys.argv[1]).resolve()
assert test!=root
def digest(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def doc(folder):return json.loads((folder/'docs/validation.json').read_text('utf8'))
a,b=doc(root),doc(test)
assert a['status']==b['status']=='PASS'
out={'copy':test.name,'models':{},'png':{}}
for k,row in a['formats'].items():
    actual=b['formats'][k]
    assert row['objects']==actual['objects'] and row['images']==actual['images']
    out['models'][k]={'object_stats_identical':True,'same_file_bytes':row['sha256']==actual['sha256']}
for f in (root/'assets').rglob('*.png'):
    new=test/f.relative_to(root)
    diff=ImageChops.difference(Image.open(f).convert('RGB'),Image.open(new).convert('RGB'))
    record={'same_file_bytes':digest(f)==digest(new),'mean_abs_rgb_8bit':ImageStat.Stat(diff).mean,'max_rgb_8bit':max(q[1] for q in diff.getextrema())}
    out['png'][f.name]=record
    print(f.name,tuple(round(x,6) for x in record['mean_abs_rgb_8bit']),record['max_rgb_8bit'])
    if f.parent.name!='renders':assert record['same_file_bytes']
out['status']='PASS'
(root/'docs/rebuild.json').write_text(json.dumps(out,indent=2),encoding='utf8')
