from pathlib import Path
import json,hashlib,re,shutil
root=Path(__file__).resolve().parents[2]
log=root/'logs/IVR2'
out=root/'assets/renders/unity/v0.4.0-dev.3'
out.mkdir(exist_ok=True,parents=True)
h=lambda p:hashlib.sha256(p.read_bytes()).hexdigest().upper()
read=lambda p:p.read_text(encoding='utf-8-sig')
ev={'plugin':h(root/'build/IVR2/unpacked/Ridas.OreMonitor/1/plugin_Ridas.OreMonitor.dll'),'frames':{}}
for suite in ('field','fade','range','mount','perf'):
 assert 'LAB COMPLETE' in read(log/(suite+'-zip.log'))
 for p in sorted((log/(suite+'-zip')).glob('*.png')):
    if suite=='range' and p.name[0].isupper():continue
    name=suite+'_'+p.name
    dest=out/name
    if not dest.exists():shutil.copyfile(p,dest)
    assert h(p)==h(dest)
    ev['frames'][name]={'file':p.relative_to(root).as_posix(),'sha256':h(p)}
(log/'evidence.json').write_text(json.dumps(ev,indent=2),encoding='utf-8')
base='../assets/renders/unity/v0.4.0-dev.3/'
def fig(url,title,cls=''):
 return f'<figure><a class="{cls}" href="{url}"><img loading="lazy" src="{url}" alt="{title}"></a><figcaption>{title}</figcaption></figure>'
def grid(items,cls=''):
 return f'<div class="grid {cls}">'+''.join(fig(base+k+'.png',v) for k,v in items)+'</div>'
def fmt(n):return f'{n:.2f}'.replace('.',',')
data={}
for m,d,a,b,c,x,l in re.findall(r'LAB RANGE (on|off) d=([\d.]+) intensity=([\d.]+) blurMM=([\d.]+) measured=([\d.]+) detail=([\d.]+) LED=([\d.]+)',read(log/'range-zip.log')):
 data[m,int(float(d))]=list(map(float,(d,a,b,c,x,l)))
assert len(data)==18
html="""<!doctype html><html lang="lt"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>Ore Monitor · IV.R2 · GPU bandymai</title><style>
*{box-sizing:border-box}body{background:#0c1115;color:#e9f1f5;font:16px/1.55 system-ui,sans-serif;margin:0}main{max-width:1220px;margin:auto;padding:3vw 24px 60px}
a{color:#76ddec;text-underline-offset:4px}h1,h2,h3{letter-spacing:-.035em;line-height:1.15}h1{font-size:clamp(40px,7vw,88px);margin:.25em 0}h2{font-size:clamp(28px,4vw,42px);margin:10px 0}
header,section{padding:32px 0;border-bottom:1px solid #33424a}p,figcaption,small{color:#b7c8d2}p{max-width:86ch}
b,summary{color:#ffa853}nav,.bar{display:flex;gap:12px;flex-wrap:wrap}nav a{margin-right:12px}figure{margin:0;background:#19232b;border-radius:8px;overflow:hidden}img{display:block;width:100%}
figcaption{padding:9px 12px;font-size:14px}.grid,.ores{display:grid;grid-template-columns:repeat(3,minmax(0,1fr));gap:14px;margin:18px 0}
.two,.ores{grid-template-columns:repeat(2,minmax(0,1fr))}button{border:1px solid #536875;background:#16232d;color:#d3e7f2;font:inherit;padding:6px 12px;border-radius:5px;cursor:pointer}
button[aria-pressed=true],button:hover{background:#ffa853;color:#161e21}table{width:100%;white-space:nowrap;font-variant-numeric:tabular-nums;border-collapse:collapse}
th,td{text-align:right;padding:8px;border-bottom:1px solid #2b3b44}th{color:#91aab8;font-size:14px}td:first-child,th:first-child{text-align:left}
tr.sel{background:#26323b}summary{cursor:pointer;margin:12px 0}.ores article{background:#172129;padding:14px;border-radius:8px}.ores h3{margin:0 0 10px}
.trio{display:grid;grid-template-columns:repeat(3,minmax(0,1fr));gap:5px}.trio figure{background:#10161b;text-align:center}
.crop{display:block;aspect-ratio:1;position:relative;overflow:hidden}.crop img{position:absolute;width:911.392405%;left:-206.962025%;top:-218.35443%}
.trio figcaption{padding:6px 0}.ores small{display:block;margin-top:10px}[hidden]{display:none}footer{margin-top:36px}
@media(max-width:800px){.grid,.ores{grid-template-columns:1fr}main{padding:16px}.bar{gap:6px}}
</style><main><header><b>RIDAS &nbsp; / &nbsp; IV.R2 &nbsp; / &nbsp; 0.4.0-dev.3</b><h1>Ore Monitor</h1>
<p>„Unity“ GPU bandymai iš išskleisto ZIP. HDRP 17.2.0 · Direct3D 12 · RTX 4090. Žaidime dev.3 dar nebandyta. Spustelėję vaizdą atversite originalų kadrą.</p>
<nav><a href="#range">Atstumas</a><a href="#boot">Paleidimas</a><a href="#ores">11 rūdų</a><a href="#numbers">Skaitmenys</a><a href="#body">Korpusas</a><a href="STAGE_4_R2_REPORT_LT.md">Ataskaita</a></nav></header>
<section id="range"><b>01 / EKRANAS</b><h2>Kas matoma už 40 metrų?</h2>
<p>Ta pati alavo būsena, pastovus apšvietimas ir kintamas objektyvo kampas, kad visais atstumais prietaisas užimtų vienodą kadro dalį. GRD reiškia „GPU Resident Drawer“.</p>"""
ds=list(range(5,46,5))
html+='<div class="bar">'+''.join(f'<button data-d="{d}" aria-pressed="false">{d} m</button>' for d in ds)+'</div>'
for d in ds:
 html+=f'<div id="d{d}">'+grid([(f'range_{m}{d}',f'{d} m · GRD {label}') for m,label in [('on','įjungtas'),('off','išjungtas')]],'two')+'</div>'
html+='<div style="overflow:auto"><table><thead><tr><th>Atstumas</th><th>Emisijos dalis</th><th>Liejimas</th><th>GRD įjungtas</th><th>GRD išjungtas</th><th>LED</th></tr></thead><tbody>'
for d in ds:
 a,b,c,v,x,l=data['on',d]
 html+=f'<tr id="r{d}"><td>{fmt(a)} m</td><td>{fmt(b*100)} %</td><td>{fmt(c)} mm</td><td>{fmt(v*100)} %</td><td>{fmt(data["off",d][3]*100)} %</td><td>{fmt(l)}</td></tr>'
html+='''</tbody></table></div><p>Emisijos dalis ir liejimo plotis apskaičiuoti pagal shader parametrus. GRD stulpeliuose pateiktas išmatuotas 8 bitų kadro ekrano skaistis, atėmus juodo ekrano foną ir palyginus su 5 m. LED stulpelyje pateiktas vieno juostos taško tiesinis skaistis. Atskiras slankiojo kablelio matavimas ties 40 m parodė nulinį skirtumą nuo išjungtos emisijos.</p>
<details><summary>Grįžimas, papildoma kamera ir 4K vaizdas</summary>'''
html+=grid([('range_onback','Grįžus iki 5 m · GRD įjungtas'),('range_offback','Grįžus iki 5 m · GRD išjungtas'),('range_onsecondary','Antra kamera arti, žaidėjas už 45 m')])
html+=grid([(f'fade_d{d:02d}_fov{fov}',f'{d} m · {fov}°') for d in [5,10,20,30,40] for fov in [80,20]],'two')+'</details></section>'
html+='<section id="boot"><b>02 / PIRMOSIOS SEKUNDĖS</b><h2>Pradinis nuskaitymas</h2><p>Duomenys paruošti iškart. Keturios baltos juostos mirksi vienu ritmu. Ties 10 s patvirtintas sustojimas įjungia PAUSED. Laiko taškai nustatyti bandymo laikrodžiu.</p>'
html+=grid([(f'field_scan{t}',f'{t} s · '+('PAUSED' if t==10 else 'SCANNING')) for t in [0,1,10]])
html+='<details><summary>Visi keturi LED nuo 2 iki 9 s</summary>'+grid([(f'field_scan{i}',f'{i} s') for i in range(2,10)])+'</details></section>'
html+='<section id="ores"><b>03 / PIKTOGRAMOS</b><h2>Šaltinis, rinkinys ir GPU</h2><p>Kairėje Rido originalas, viduryje tiesiogiai iš „AssetBundle“ išgautas PNG, dešinėje monitoriaus kadro sritis. Paspauskite dešinįjį vaizdą, kad pamatytumėte visą ekraną. Raidė r žymi pikselių koreliaciją. Kiekvienas kadras lygintas su visais 11 variantų.</p><div class="ores">'
score=read(log/'pixels-zip.log')
for i,(id,k,label) in enumerate(zip([88,84,86,87,89,85,90,91,150,151,152],'Copper Iron Gold Coal Tin Lithium Chromium Molybdenum Nickel Titanium Diamond'.split(),'Varis Geležis Auksas Anglis Alavas Litis Chromas Molibdenas Nikelis Titanas „Crystal_Deposit“'.split())):
 src='../assets/icons/ores/enhanced/'+k+'.webp'
 png='../logs/IVR2/range-zip/'+k+'.png'
 shot=base+f'field_ore{i:02d}.png'
 r=re.search(k+' '+k+r' runner-up / winner \[.*? ([.0-9]+)\]',score)[1]
 html+=f'<article><h3>{label.replace("_"," ")} · {id}</h3><div class="trio">'
 html+=fig(src,'Originalas')+fig(png,'256 px')+fig(shot,'GPU','crop')
 html+=f'</div><small>{k}.png &nbsp; · &nbsp; r = {r.replace(".",",")}</small></article>'
html+='</div></section><section id="numbers"><b>04 / RODMENYS</b><h2>150 ms skaitmenų kaita</h2>'
html+=grid([(f'field_step{t}',f'{t} ms') for t in [0,40,70,80,110,150]])
html+=grid([('range_on'+k,'25 m · '+label) for k,label in [('pre','prieš'),('mid','70 ms'),('post','151 ms')]])
html+=grid([('field_instantStop','Sustojimas'),('field_instantEmpty','Išsekimas'),('field_precision','Procentų tikslumas')])
html+='</section><section id="body"><b>05 / MONTAVIMAS IR APKROVA</b><h2>Šešios pusės ir 100 prietaisų</h2>'
html+=grid([('mount_face_'+key,label) for key,label in zip('top bottom left right front back'.split(),'Viršus Apačia Kairė Dešinė Priekis Galas'.split())])
html+=grid([('perf_wall_drawer','4K · GRD įjungtas'),('perf_wall_classic','4K · GRD išjungtas')],'two')
html+='''</section><footer><nav><a href="../logs/IVR2/evidence.json">Kadrų SHA-256</a><a href="../logs/IVR2/range-zip.log">Atstumai</a><a href="../logs/IVR2/fade-zip.log">185 taškai</a><a href="../logs/IVR2/pixels-zip.log">Pikseliai</a><a href="STAGE_4_R2_PERFORMANCE.md">Našumas</a></nav></footer></main>
<script>
const buttons=document.querySelectorAll('[data-d]');
function select(d){for(const b of buttons){const match=b.dataset.d===d; b.setAttribute('aria-pressed',String(match));document.getElementById('d'+b.dataset.d).hidden=!match;document.getElementById('r'+b.dataset.d).classList.toggle('sel',match)}}
for(const b of buttons)b.onclick=()=>select(b.dataset.d);
select('20');
</script></html>'''
(root/'docs/STAGE_4_R2_GALLERY.html').write_text(html,encoding='utf-8')
print(len(ev['frames']),'original captures')
