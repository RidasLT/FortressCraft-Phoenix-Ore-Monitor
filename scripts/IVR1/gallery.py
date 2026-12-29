from pathlib import Path
from html import escape
import json
root=Path(__file__).resolve().parents[2]
frames=json.loads((root/'logs/IVR1/evidence.json').read_text())['frames']
seen=set()
def pic(name,title,eager=False):
    file=name+'.png'
    w,h=frames[file]['resolution']
    seen.add(file)
    path='../assets/renders/unity/v0.4.0-dev.2/'+file
    alt=escape(title)
    return f'<figure><a href="{path}"><img width="{w}" height="{h}" loading="{"eager" if eager else "lazy"}" alt="{alt}" src="{path}"></a><figcaption>{alt}</figcaption></figure>'
html="""<!doctype html>
<html lang="lt"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>Ore Monitor · IV.R1 GPU kadrai</title>
<style>
:root{color-scheme:dark;--ink:#edf1f0;--dim:#b2bebe;--gold:#f2a547;--line:#36414a;--sea:#72dbce}
*{box-sizing:border-box}body{margin:0;background:#0c1218;color:var(--ink);font:17px/1.5 Bahnschrift,system-ui,sans-serif}
main,footer,header,nav{max-width:1450px;margin:auto;padding-inline:clamp(18px,4vw,68px)}
header{display:grid;grid-template-columns:2fr 3fr;gap:3vw;align-items:center;padding-block:50px}
h1,h2,p{margin:0 0 16px}h1{font-size:clamp(60px,7vw,110px);line-height:.93;letter-spacing:-.04em}
h2{font-size:clamp(32px,4vw,51px);line-height:1.05}
small{color:var(--gold);display:block;letter-spacing:.12em;font-weight:600;margin-bottom:20px}
p{color:var(--dim);max-width:80ch}a{color:var(--sea);text-underline-offset:4px}
nav{display:flex;gap:12px 24px;flex-wrap:wrap;padding-block:16px;border-block:1px solid var(--line)}
section,footer{padding-block:40px;border-bottom:1px solid var(--line)}
figure{padding:0;margin:0;min-width:0}img{width:100%;height:auto;display:block;background:#080e14}
figcaption{color:#c8d2d5;font-size:16px;padding:8px 0 10px}
.grid{display:grid;grid-template-columns:repeat(3,1fr);gap:16px}
.two{grid-template-columns:repeat(2,1fr)}
.grid a:hover img,a:focus-visible img{outline:2px solid var(--gold)}
strong{color:var(--ink)}.bar{display:flex;gap:12px;flex-wrap:wrap;margin:20px 0}
button{font:inherit;background:#15222c;border:1px solid #50616f;color:var(--ink);padding:6px 14px;cursor:pointer}
button[aria-pressed=true]{color:#0c1218;background:var(--gold)}
[hidden]{display:none!important}
@media(max-width:920px){header{grid-template-columns:1fr}.grid{grid-template-columns:repeat(2,1fr)}}
@media(max-width:560px){.grid{grid-template-columns:1fr}header{padding-block:28px}}
</style><header><div><small>RIDAS · IV.R1 · 0.4.0-dev.2</small>
<h1>Ore<br>Monitor</h1>
<p><strong>62 „Unity“ laboratorijos kadrai.</strong> Tikras išskleisto ZIP įskiepis ir Rido modelis. Telkiniai sukurti bandymo programoje. Perėjimams ir tikslumui naudotos nustatytos bandomosios reikšmės. Žaidimas nepaleistas.</p>
<p>6000.2.7f2 · HDRP · D3D12 · RTX 4090</p>
<a href="STAGE_4_R1_REPORT_LT.md">Ataskaita</a> &nbsp; <a href="../releases/testing/v0.4.0-dev.2/OWNER_INSTRUCTIONS_LT.md">Bandymo instrukcija</a></div>"""
html+=pic('field_ore00','Varis · du stebimi blokai · 600 prarastų vienetų per minutę',True)
html+='</header><nav>'+''.join(f'<a href="#{k}">{v}</a>' for k,v in [('start','Paleidimas'),('fade','150 ms'),('states','Būsenos'),('ores','Rūdos'),('range','Atstumas'),('mount','Tvirtinimas'),('grd','Piešimo režimai'),('wall','100 ekranų')])+'</nav><main>'
def section(key,label,info,pictures,cls=''):
    return f'<section id="{key}"><h2>{label}</h2><p>{info}</p><div class="grid {cls}">'+''.join(pic(*item) for item in pictures)+'</div></section>'
html+=section('start','SCANNING · alavas','Tas pats įskiepis ir laikrodis trijuose nurodytuose fazės taškuose. Visos juostos persijungia kartu. Kai duomenų jau pakanka, papildomai nelaukiama.',[(f'field_scan{i}',label) for i,label in enumerate(['0 s · balta','1 s · išjungta','2 s · balta'])])
html+=section('fade','Kaip pasikeičia rodmuo','Kontroliniame pavyzdyje sąmoningai pakeisti visi penki laukai, įskaitant BASE. Žaidime telkinio pradinė suma išlieka. Iki 75 ms rodomi ankstesni skaitmenys, paskui nauji. Juosta tolygiai trumpėja. Pasirink kadrą, kad matytum visą raišką.',[('field_step'+str(ms),str(ms)+' ms') for ms in [0,40,70,80,110,150]])
html+='<div class="grid two">'+pic('field_before','Prieš atnaujinimą · 90.00 %')+pic('field_precision','Rido pavyzdys · 2 691 097 iš 2 691 716 · 99.98 %')+pic('field_instantStop','Pirmas sustojimo kadras · 0 ir ∞')+pic('field_instantEmpty','Pirmas išsekimo kadras · tuščia juosta ir 0 min')+'</div>'
html+=section('states','Veikla ir duomenų patikimumas','Paspaudus kadrą atsiveria originalas. LED ir ekraną valdo tas pats apskaičiuotas rodmuo.',[
('field_ore01','PAUSED · geležis · patikimas nulis, likęs laikas ∞'),
('field_ore10','LOW RESOURCE · Crystal Deposit · likę 5 %, gavyba tęsiasi'),
('field_ore03','DEPLETED · anglis · du pilni nuliniai stebėjimai'),
('field_ore12','STALE · paskutinė suma išsaugota, greitis nežinomas, LED ir garsas išjungti')],'two')
names=['Copper','Iron','Gold','Coal','Tin','Lithium','Chromium','Molybdenum','Nickel','Titanium','Diamond','Biomass']
ids=[88,84,86,87,89,85,90,91,150,151,152,153]
html+=section('ores','Vienuolika Rido mineralų','152 bloko pavadinimas yra Crystal Deposit, o vietinė piktograma vadinasi Diamond Ore. Biomass parodo neutralaus ženklo atvejį.',[(f'field_ore{i:02d}',f'{ids[i]} · '+('Biomass · nėra savo paveikslo' if i==11 else n+'.png')) for i,n in enumerate(names)])
html+='<section id="range"><h2>Atstumas iki stiklo</h2><p>Kairėje arba viršuje pateikti vienodo dydžio vaizdai pro ilgą objektyvą. 80° ir 20° kadrai rodo vaizdą 4K raiška. Procentai gauti matuojant ekrano šviesumą.</p><div class="bar">'
for d in [5,10,20,30,40]:
    html+=f'<button data-m="{d}" aria-pressed="{str(d==10).lower()}">{d} m</button>'
html+='</div>'
for d,b in [(5,'100'),(10,'100'),(20,'65,7'),(30,'14,9'),(40,'0')]:
    html+=f'<div class="grid" id="d{d}">'+''.join(pic(f'fade_d{d:02d}_{s}',f'{d} m · {label}') for s,label in [('panel',b+' %'),('fov80','80°'),('fov20','20°')])+'</div>'
html+='<details><summary>Atskira tolinimo ir grįžimo seka</summary><div class="grid">'+''.join(pic('field_distance'+str(d),str(d)+' m') for d in [5,10,20,30,40,45,2])+'</div></details></section>'
html+=section('mount','Šešios tvirtinimo pusės','Imituotas rūdos blokas. 24 orientacijos, didžiausias išmatuotas tarpas 0,000 mm.',[('mount_'+s,t) for s,t in [('six_a','Viršutinės pusės'),('six_b','Apatinės pusės'),('contact_edge','Kontaktas su atrama'),('face_top','Viršus'),('face_bottom','Apačia'),('face_front','Priekis'),('face_left','Kairė'),('face_right','Dešinė'),('face_back','Galas'),('glow_reference','Orientacijos etalonas tamsoje')]])
html+=section('grd','GPU Resident Drawer','Abiejuose kadruose išmatuotas tas pats 989 853 taškų plotas.',[('field_drawer','Įjungtas'),('field_classic','Išjungtas')],'two')
html+=section('wall','Šimtas ekranų','Kiekvienam paruošta atskira rodmenų tekstūra. Žemiau pateikta pastovaus kadro kaina. Papildoma rodmenų atnaujinimo kaina išmatuota atskirai.',[('perf_wall_drawer','Įjungtas · +0,53 ms'),('perf_wall_classic','Išjungtas · +0,84 ms')],'two')
html+='''</main><footer><a href="../logs/IVR1/evidence.json">Kadrų šaltiniai ir SHA-256</a> · <a href="../logs/IVR1/visual-zip.log">LED ir kontrasto patikra</a> · <a href="../logs/IVR1/measure-zip.log">Skaitmenys ir piktogramos</a></footer>
<script>
const buttons=document.querySelectorAll('button[data-m]');
function draw(m){for(const b of buttons){const active=b.dataset.m===m;b.setAttribute('aria-pressed',active);document.getElementById('d'+b.dataset.m).hidden=!active}}
for(const b of buttons)b.onclick=()=>draw(b.dataset.m);
draw('10');
</script></html>'''
assert seen==frames.keys()
(root/'docs/STAGE_4_R1_GALLERY.html').write_text(html,encoding='utf8')
print('Linked',len(seen),'verified pictures')
