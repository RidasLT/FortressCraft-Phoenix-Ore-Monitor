"""Assemble the local evidence index and side-by-side proof from the untouched PNGs."""
import sys,json,hashlib
from pathlib import Path
ROOT=Path(__file__).resolve().parents[1]
sys.path.insert(0,str(ROOT/'tools/python'))
from PIL import Image,ImageDraw,ImageFont,ImageOps
r=ROOT/'assets/renders';docs=ROOT/'docs'
black='#0a0e13';slate='#161d26';accent='#ff9c37';white='#f0f3f7';gray='#acbbcc'
titles=['Perspektyva','Priekis','Profilis','Tvirtinimo plokštuma','Ekranas ir mechanika','Išskaidytas modelis','Tamsoje','Ant grindų','Ant sienos','Ant lubų','Žalia · vyksta gavyba','Geltona · gavyba sustabdyta','Raudona · liko 5 %','Balta · išsekę']
pics={i:next(r.glob(f'{i:02d}_*.png')) for i in range(1,15)}
pics[17]=r/'17_WallDetail.png'
inventory={}
for idx,path in pics.items():
    with Image.open(path) as im:
        assert min(im.size)>=1600 and im.format=='PNG'
        inventory[path.name]={'px':list(im.size),'bytes':path.stat().st_size,'sha256':hashlib.sha256(path.read_bytes()).hexdigest()}
        im.verify()
assert len(set(a['sha256'] for a in inventory.values()))==15
(docs/'renders.json').write_text(json.dumps(inventory,indent=2),encoding='utf8')
def label(im,xy,text,size,color=white,weight=630,anchor='lt'):
    font=ImageFont.truetype('C:/Windows/Fonts/bahnschrift.ttf',size)
    font.set_variation_by_axes([weight,100])
    ImageDraw.Draw(im).text(xy,text,fill=color,font=font,anchor=anchor)
def put(im,src,box):
    x,y,w,h=box
    a=ImageOps.contain(src.convert('RGB'),(w,h),Image.Resampling.LANCZOS)
    im.paste(a,(x+(w-a.width)//2,y+(h-a.height)//2))
comp=Image.new('RGB',(3104,1296),black)
label(comp,(44,43),'ORE MONITOR',58)
label(comp,(3060,53),'01    /    FORMOS IR DETALIŲ PALYGINIMAS',31,accent,560,'rt')
ref=Image.open(ROOT/'assets/reference/OreMonitor_Reference.png')
put(comp,ref.crop((0,88,805,630)),(40,145,1500,1000))
put(comp,Image.open(pics[17]),(1564,145,1500,1000))
for x,side,subtitle in [(44,'Patvirtintas etalonas','Pagrindinio vaizdo ištrauka'),(1566,'Sukurtas 3D modelis','„Blender Cycles“  /  tvirtinimas prie sienos')]:
    label(comp,(x,1180),side,39)
    label(comp,(x,1240),subtitle,26,gray,420)
comp.save(r/'15_Comparison.png')
board=Image.new('RGB',(3304,3180),black)
label(board,(44,40),'ORE MONITOR',68)
label(board,(3260,59),'I ETAPAS    /    14 VAIZDŲ    /    BLENDER CYCLES',32,accent,580,'rt')
def frame(index,x,y,w,h):
    ImageDraw.Draw(board).rectangle((x,y,x+w,y+h),slate)
    put(board,Image.open(pics[index]),(x,y,w,h))
    label(board,(x+2,y+h+22),f'{index:02d}',33,accent)
    label(board,(x+68,y+h+22),titles[index-1],33)
for i,idx in enumerate([1,9]):frame(idx,44+1620*i,152,1596,1080)
for j,idx in enumerate([2,3,4,5,6,7,8,10,11,12,13,14]):frame(idx,44+810*(j%4),1325+(j//4)*612,786,524)
board.save(r/'16_Overview.png')
# Relative links only. No script, CDN or external viewer.
def card(k,label):
    path=pics[k].name if k in pics else '15_Comparison.png'
    size=Image.open(r/path).size
    return f'<figure><a href="../assets/renders/{path}"><img alt="{label}" src="../assets/renders/{path}"></a><figcaption>{label} <small>{size[0]} × {size[1]}</small></figcaption></figure>'
html="""<!doctype html><html lang="lt"><meta charset="utf-8"><title>Ore Monitor · I etapas</title>
<meta name="viewport" content="width=device-width,initial-scale=1">
<style>body{margin:auto;padding:4vw;max-width:1450px;background:#0b1016;color:#f4f6fa;font:17px/1.5 "Segoe UI",sans-serif}
h1{font-size:clamp(36px,6vw,72px);letter-spacing:-.04em;margin:8px 0}h2{margin:55px 0 15px}
b,a{color:#ffa544}p{color:#c4d1df}nav{display:flex;flex-wrap:wrap;gap:20px}figure{margin:0 0 14px}
img{display:block;width:100%;object-fit:contain;background:#141d28}figcaption{display:flex;justify-content:space-between;align-items:center;padding:10px 0;font-weight:600}
section{display:grid;grid-template-columns:repeat(2,minmax(0,1fr));gap:22px}section img{height:auto;aspect-ratio:4/3}
small{color:#9babbf;font-weight:400}a:hover{color:white}
@media(max-width:750px){section{display:block}small{display:none}}</style>
<b>FORTRESSCRAFT PHOENIX &nbsp; / &nbsp; I ETAPAS</b><h1>Ore Monitor</h1>
<p>Pasirinkite vaizdą, kad atvertumėte visos raiškos PNG. Ekrane rodomi pavyzdiniai duomenys.</p>
<nav><a href="#modelis">Modelis</a><a href="#montavimas">Tvirtinimas</a><a href="#signalai">Indikatoriai</a>
<a href="../assets/review_only/OreMonitor_Demo.glb" download>Demonstracinis GLB</a><a href="../assets/reference/OreMonitor_Reference.png">Visas etalonas</a></nav>
<h2>Etalonas ir modelis</h2>"""
html+=card(15,'Etalono ištrauka ir vaizdas iš „Blender“')
html+='<a href="../assets/renders/17_WallDetail.png">Palyginimui naudotas 3D vaizdas visu dydžiu</a>'
for name,title,ids in [('modelis','Konstrukcija',[1,2,3,4,5,6]),('montavimas','Tvirtinimas ir apšvietimas',[8,9,10,7]),('signalai','Indikatorių būsenos',[11,12,13,14])]:
    html+=f'<h2 id="{name}">{title}</h2><section>'+''.join(card(i,titles[i-1]) for i in ids)+'</section>'
html+='<p>Matmenys preliminarūs. „Unity“ ir HDRP suderinamumas nepatikrintas.</p></html>'
(docs/'PERZIURA.html').write_text(html,encoding='utf8')
print('Indexed',len(inventory),'distinct full-resolution PNGs')
