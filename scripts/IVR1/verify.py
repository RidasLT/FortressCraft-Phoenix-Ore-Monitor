from pathlib import Path
import json,re,hashlib,zipfile,csv
root=Path(__file__).resolve().parents[2]
h=lambda p:hashlib.sha256(p.read_bytes()).hexdigest().upper()
read=lambda p:p.read_text(encoding='utf-8-sig')
log=root/'logs/IVR1'
rel=root/'releases'
report=read(root/'docs/STAGE_4_R1_REPORT_LT.md')
links=0
for path in (root/'docs').glob('STAGE_4_R1*'):
 for link in re.findall(r'(?:href="|src="|\]\()([^")]+)',read(path)):
    if link.startswith('#'):continue
    p=path.parent/link
    assert p.is_file() or (link in ['../assets/icons/ores/runtime/256','../assets/icons/ores/runtime/512'] and len(list(p.glob('*.png')))==11),(path,link)
    links+=1
print('Resolved',links,'relative links')
data=json.loads(read(log/'evidence.json'))
assert len(data['frames'])==62
for name,rec in data['frames'].items():
 assert h(root/'assets/renders/unity/v0.4.0-dev.2'/name)==rec['sha256']==h(root/rec['file'])
print('Verified 62/62 original GPU capture copies')
for ver in ['0.4.0-dev.2','0.4.0-dev.1','0.3.0-dev.5']:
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
    if ver=='0.4.0-dev.2':
        assert len(z.namelist())==22
        for name in z.namelist():assert z.read(name)==(root/'build/IVR1/unpacked'/name).read_bytes()
        assert read(b/'OWNER_INSTRUCTIONS_LT.md').strip() in report
 print(ver,'both manifests + CRC + mirrors PASS')
scores=[]
for suite in ['native','core','field','audio','mount','fade','leak','perf']:
 s=read(log/(suite+'-zip.log'))
 scores.append(int(re.search(r'RESULT (\d+) passed, 0 failed',s)[1]))
 if len(scores)>2:assert 'LAB COMPLETE' in s and data['plugin'] in s and 'LAB FAIL' not in s
print('Verified native',scores[0],'simulated',scores[1],'Unity',sum(scores[2:]))
assert data['plugin']==h(root/'build/IVR1/repro/Ridas.OreMonitor.dll')
assert not any('DEMO' in read(p) for p in (root/'src').glob('*.cs'))
def rows(file):return list(csv.DictReader(read(file).splitlines()))
initial=rows(log/'before.csv')
for row in initial:
 p=Path(row['Path'])
 if p.is_relative_to(root/'src'):
    p=root/'backups/IVR1'/p.relative_to(root)
 if p.is_relative_to(root/'releases/testing'):
    assert h(root/'backups/IVR1'/p.relative_to(root/'releases/testing'))==row['Hash']
 assert h(p)==row['Hash'],p
for row in rows(log/'after.csv'):assert h(Path(row['Path']))==row['Hash']
print('Preserved',len(initial),'prior hashes including source backups, owner files, live mod and previous packages')
design=read(root/'docs/design/STAGE_5_APPROVED_VISUAL_DESIGN.md')
assert design.startswith(read(root/'backups/IVR1/STAGE_5_APPROVED_VISUAL_DESIGN.md'))
assert all(f'### 21.{i} ' in design for i in range(1,11))
print('Original design preserved and all ten sections recorded')
assert 'PASS all 11' in read(log/'measure-zip.log')
assert 'Verified captured PNGs 62' in read(log/'visual-zip.log')
assert 'LAB RESULT 6 passed, 0 failed' in read(log/'perf-vram.log')
assert len(rows(log/'gpu-perf.csv'))==61
sub=Path("Ridas.OreMonitor/1")
pkg=root/'build/IVR1/unpacked'/sub
baseline=root/'build/IVR1/baseline'/sub
different={p.name for p in pkg.rglob('*') if p.is_file() and (not (baseline/p.relative_to(pkg)).is_file() or h(p)!=h(baseline/p.relative_to(pkg)))}
assert different=={'mod.config','plugin_Ridas.OreMonitor.dll','Marks.bin','oremonitor_fade'},different
assert h(pkg/'OreMonitor/oremonitor_fade') in read(root/'src/OreMonitorAssets.cs')
assert h(pkg/'OreMonitor/oremonitor_assets')==h(root/'build/IV/baseline'/sub/'OreMonitor/oremonitor_assets')
for row in read(log/'unpacked.sha256').splitlines():
 sha,name=row.split('  ')
 assert h(root/'build/IVR1/unpacked'/name)==h(root/'build/IVR1/stage/candidate'/name)==sha
print('Verified production bundle, transition shader, staged/extracted files and reproducible plugin')
print('All checks passed')
