from pathlib import Path
import json,re,hashlib,zipfile
root=Path(__file__).resolve().parents[2]
h=lambda p:hashlib.sha256(p.read_bytes()).hexdigest().upper()
read=lambda p:p.read_text(encoding='utf-8-sig')
log=root/'logs/IV'
rel=root/'releases'
report=read(root/'docs/STAGE_4_REPORT_LT.md')
links=0
for path in (root/'docs').glob('STAGE_4*'):
 for link in re.findall(r'(?:href="|src="|\]\()([^")]+)',read(path)):
    if link.startswith('#'):continue
    p=path.parent/link
    assert p.is_file() or (link in ['../assets/icons/ores/runtime/256','../assets/icons/ores/runtime/512'] and len(list(p.glob('*.png')))==11),(path,link)
    links+=1
print('Resolved',links,'relative links')
data=json.loads(read(log/'evidence.json'))
assert len(data['frames'])==49
for name,rec in data['frames'].items():
 assert h(root/'assets/renders/unity/v0.4.0-dev.1'/name)==rec['sha256']==h(root/rec['file'])
print('Verified 49/49 original GPU capture copies')
for ver in ['0.4.0-dev.1','0.3.0-dev.5']:
 a=rel/('v'+ver)
 b=rel/'testing'/('v'+ver)
 assert sorted(x.name for x in a.iterdir())==sorted(x.name for x in b.iterdir())
 for f in a.iterdir(): assert h(f)==h(b/f.name)
 for line in read(b/'SHA256SUMS.txt').splitlines():
    sha,name=line.split('  ')
    assert h(b/name)==sha
 p=b/('Ridas.OreMonitor-'+ver+'.zip')
 assert h(p) in report
 with zipfile.ZipFile(p) as z:
    assert not z.testzip()
    if ver=='0.4.0-dev.1':
        assert len(z.namelist())==21
        for name in z.namelist():assert z.read(name)==(root/'build/IV/unpacked'/name).read_bytes()
        assert read(b/'OWNER_INSTRUCTIONS_LT.md').strip() in report
 print(ver,'both manifests + CRC + mirrors PASS')
scores=[]
for suite in ['native','core','field','audio','mount','fade','leak','perf']:
 s=read(log/(suite+'-zip.log'))
 scores.append(int(re.search(r'RESULT (\d+) passed, 0 failed',s)[1]))
 if len(scores)>2:assert 'LAB COMPLETE' in s and data['plugin'] in s and 'LAB FAIL' not in s
print('Verified native',scores[0],'simulated',scores[1],'Unity',sum(scores[2:]))
assert data['plugin']==h(root/'build/IV/repro/Ridas.OreMonitor.dll')
assert not any('DEMO' in read(p) for p in (root/'src').glob('*.cs'))
print('All checks passed')
