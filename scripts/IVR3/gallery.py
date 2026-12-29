"""Builds docs/STAGE_4_R3_GALLERY.html from the frames and logs of the release check.

python scripts/IVR3/gallery.py [zip]

Pictures are cropped, set side by side and stored without loss. Every one is read back and compared with its source pixel by pixel.
Every number comes from a log. Nothing is typed in here, brightened or retouched.
"""
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path
import hashlib,json,re,sys
import numpy as np
from PIL import Image,ImageSequence

root=Path(__file__).resolve().parents[2]
tag=sys.argv[1] if len(sys.argv)>1 else 'zip'
log=root/'logs/IVR3'
out=root/'assets/renders/unity/v0.4.0-dev.4'
page=root/'docs/STAGE_4_R3_GALLERY.html'
release=root/'releases/testing/v0.4.0-dev.4'
out.mkdir(parents=True,exist_ok=True)
sha=lambda p:hashlib.sha256(p.read_bytes()).hexdigest().upper()
text=lambda name:(log/name).read_text(encoding='utf-8-sig',errors='replace')
plugin=sha(root/'build/IVR3/unpacked/Ridas.OreMonitor/1/plugin_Ridas.OreMonitor.dll')
evidence={'plugin':plugin,'zip':sha(release/'Ridas.OreMonitor-0.4.0-dev.4.zip'),'pictures':{}}

def suite(name):
    """The log of a suite that passed on exactly the released plugin."""
    t=text(f'{name}-{tag}.log')
    assert re.search(r'RESULT \d+ passed, 0 failed',t),name
    if name!='core':assert 'plugin sha256='+plugin in t,(name,'other plugin')
    return t
def one(pattern,t,flags=0):
    m=re.findall(pattern,t,flags)
    assert len(m)==1,(pattern,len(m))
    return m[0]

# ---------------------------------------------------------------- pictures
def pixels(p):return np.asarray(Image.open(p).convert('RGB'))
def cut(a,box):
    x,y,w,h=box
    assert x>=0 and y>=0 and x+w<=a.shape[1] and y+h<=a.shape[0],box
    return a[y:y+h,x:x+w]
def store(name,a,sources):
    p=out/(name+'.webp')
    if not p.exists() or not np.array_equal(pixels(p),a):
        Image.fromarray(a).save(p,'WEBP',lossless=True,quality=80,method=4,exact=True)
        assert np.array_equal(pixels(p),a),name
    evidence['pictures'][p.name]=[{'file':s.relative_to(root).as_posix(),'sha256':sha(s),**({'crop':list(map(int,b))} if b else {})} for s,b in sources]
    return p.name
pool,jobs=ThreadPoolExecutor(6),[]
def work(name,p,box):
    a=pixels(p)
    store(name,cut(a,box) if box else a,[(p,box)])
def single(name,p,box=None):
    """box: x, y, w, h in the source, or w, h around its middle. Settled here, before the work moves to another thread."""
    if box and len(box)==2:
        W,H=Image.open(p).size
        box=((W-box[0])//2,(H-box[1])//2,*box)
    jobs.append(pool.submit(work,name,p,box))
def film(name,paths,ms,cols):
    """One sheet for the page and the same frames as an animation that opens by itself."""
    frames=[pixels(p) for p in paths]
    h,w=frames[0].shape[:2]
    rows=-(-len(frames)//cols)
    sheet=np.zeros((rows*h,cols*w,3),np.uint8)
    for i,f in enumerate(frames):sheet[i//cols*h:i//cols*h+h,i%cols*w:i%cols*w+w]=f
    store(name+'_sheet',sheet,[(p,None) for p in paths])
    p=out/(name+'.webp')
    # Equal neighbours may be merged into one longer frame.
    kept=[frames[0]]
    for f in frames[1:]:
        if not np.array_equal(f,kept[-1]):kept.append(f)
    same=lambda got,want:len(got)==len(want) and all(np.array_equal(a,b) for a,b in zip(got,want))
    def exact():
        back=[np.asarray(f.convert('RGB')) for f in ImageSequence.Iterator(Image.open(p))]
        return same(back,frames) or same(back,kept)
    if not p.exists() or not exact():
        ims=[Image.fromarray(f) for f in frames]
        ims[0].save(p,'WEBP',save_all=True,append_images=ims[1:],duration=ms,loop=0,lossless=True,quality=80,method=4,exact=True)
        assert exact(),name
    evidence['pictures'][p.name]=evidence['pictures'][name+'_sheet.webp']
    return {'sheet':name+'_sheet.webp','file':p.name,'w':w,'h':h,'n':len(frames),'cols':cols,'ms':ms},frames

# The same place seen from every distance: dev.3 beside dev.4, both 4:3 around the middle of the frame.
stops=['050','100','125','150','175','200','225','250','275','300','325','340','349','350','400','450']
shown=['050','100','150','200','250','300','340','350','400','450']
for d in shown:
    old=log/f'view-dev3/ownzoom_{d}.png'
    new=log/f'view-zoom-ownzoom-{tag}/ownzoom_{d}.png'
    w=min(Image.open(old).width,Image.open(new).width)//4*4
    single(f'near_{d}_dev3',old,(w,w*3//4))
    single(f'near_{d}_dev4',new,(w,w*3//4))
    single(f'real_{d}_dev3',log/f'view-dev3/own_{d}.png',(228,171))
    single(f'real_{d}_dev4',log/f'view-own-{tag}/wide_own_{d}.png',(228,171))
walk=sorted((log/f'scene-walk-{tag}').glob('walk_*.png'))
assert len(walk)==60
walked,_=film('walk',walk,167,10)
walked['metres']=[int(p.stem.split('_')[2])/10 for p in walk]

for state in ('green_ACTIVE','yellow_PAUSED'):
    for when in ('last_scanning','first'):
        single(f'start_{state.split("_")[1].lower()}_{"before" if when=="last_scanning" else "after"}',log/f'scene-start-{tag}/start_{state}_{when}_frame.png',(120,95,1040,780))

leds={}
for state,n in (('Scanning',40),('Active',60),('Paused',100),('LowResource',24),('Depleted',10)):
    paths=[log/f'scene-lamps-{tag}/anim_drawer_{state}_{i:03}.png' for i in range(n)]
    leds[state],frames=film('led_'+state.lower(),paths,50,10)
    # Mean colour of the whole upper strip in every picture, for the tape beside the animation. Averaged as light, not as display values.
    bright=np.max([f[:60].max(2) for f in frames],0)
    strip=bright>.4*bright.max()
    assert 60<strip.sum()<600,(state,int(strip.sum()))
    linear=[(lambda v:np.where(v<=.04045,v/12.92,((v+.055)/1.055)**2.4))(f[:60][strip]/255).mean(0) for f in frames]
    display=[np.where(v<=.0031308,v*12.92,1.055*v**(1/2.4)-.055) for v in linear]
    leds[state]['tape']=['#%02x%02x%02x'%tuple(int(round(c*255)) for c in v) for v in display]

for view in ('dark','bright','ownbright'):
    for lamp in ('green','yellow','red','white'):
        for kind in ('dev3','flat5','dev4'):
            single(f'glow_{view}_{lamp}_{kind}',log/f'glow-compare-{tag}/{view}_015_{lamp}_{kind}.png',(343,70,560,420))
for i,k in enumerate('Copper Iron Gold Coal Tin Lithium Chromium Molybdenum Nickel Titanium Diamond'.split()):
    single('ore_'+k.lower(),log/f'field-{tag}/ore{i:02}.png',(327,345,158,158))
    p=root/f'assets/icons/ores/enhanced/{k}.webp'
    evidence['pictures']['source '+k]=[{'file':p.relative_to(root).as_posix(),'sha256':sha(p)}]
for t in ('0','40','70','80','110','150'):single('step_'+t,log/f'field-{tag}/step{t}.png',(290,300,860,475))
for f in ('front','back','left','right','top','bottom'):single('face_'+f,log/f'mount-{tag}/face_{f}.png')
single('wall',log/f'perf-{tag}/wall_drawer.png',(960,130,1880,1880))

for job in jobs:job.result()
evidence['pictures']=dict(sorted(evidence['pictures'].items()))

# ---------------------------------------------------------------- numbers
lt=lambda x,n=0:(f'{x:.{n}f}').replace('-','−').replace('.',',')
def light(view,t):
    row=one(rf'LAB VIEW {view} (?:internal \d+ )?perceived brightness (.*)',t)
    got=dict((round(float(m)*10),int(p)) for m,p in re.findall(r'([\d.]+)m (-?\d+) %',row))
    assert len(got)==16
    return [got[int(d)] for d in stops]
before=text('view-dev3.log')
after={'own':suite('view-own'),'std':suite('view-std-classic'),'zoom':suite('view-zoom-ownzoom')}
curves={v:{'dev3':light(v,before),'dev4':light(v,after['zoom' if v=='ownzoom' else v])} for v in ('own','std','zoom','ownzoom')}

core,old=suite('core'),text('ready-dev3.log')
def ready(part,t):
    s,state,rate=one(r'READY '+re.escape(part)+r'[^\n]*?: (?:revealed after ([\d.]+) s as ([A-Z ]+),[^\n]*?rate (-?[\d.]+),|never revealed)',t)
    if not s:return 'lieka SCANNING'
    lamp={'ACTIVE':'žalia ACTIVE','PAUSED':'geltona PAUSED','LOW RESOURCE':'raudona LOW RESOURCE','DEPLETED':'DEPLETED'}[state]
    when='iš karto' if float(s)==0 else f'po {lt(float(s),1)} s'
    return f'{lamp} {when}'+(', be greičio ir ETA' if float(rate)<0 else '')
cases=[('Kasėjas dirba','rate not known after 10 s'),('Kasėjas dirba, bet 25 s to nepavyksta patvirtinti','rate not known after 30 s'),
 ('Kasėjas stovi','confirmed stop'),('Kasėjas sustoja 14-ą sekundę','machine stops at 14 s'),('Likę mažiau nei 5 %, kasėjas dirba','low deposit with a running machine'),
 ('Likę mažiau nei 5 %, kasėjas stovi','low deposit that stands still'),('Telkinys tuščias','empty deposit'),('Pasaulis įkeltas iš įrašo, kasėjas dirba','loaded from disk, running machine'),
 ('Kasėjo būsenos sužinoti nepavyksta','machine state unknown for ever')]
times=''.join(f'<tr><th scope="row">{name}</th><td>{ready(k,old)}</td><td>{ready(k,core)}</td></tr>' for name,k in cases)

start=suite('scene-start')
shots={k:float(one(rf'LAB SCENE {n}: {k} after ([\d.]+) s',start)) for k,n in (('ACTIVE','running machine'),('PAUSED','standing machine'))}

lamps=suite('scene-lamps')
measured={}
for state,label in (('Scanning','SCANNING'),('LowResource','LOW RESOURCE'),('Depleted','DEPLETED')):
    a,b=one(rf'LAB LED drawer {label}: .*? phases (\d+) to (\d+) ms',lamps)
    measured[state]=f'išmatuota {a} ms' if a==b else f'išmatuota {a}–{b} ms'
for state,label in (('Active','ACTIVE'),('Paused','PAUSED')):
    low,a,b=one(rf'LAB LED drawer {label}: light 100 % -> (\d+) % -> 100 %, darkest at ([\d.]+) and ([\d.]+) s',lamps)
    measured[state]=f'išmatuota {low}–100 %, ciklas {lt(float(b)-float(a),2)} s'
apart=max(float(x) for x in re.findall(r'show the same colour and light in every picture  \[\d+ pictures, largest difference ([\d.]+) %\]',lamps))

glow=suite('glow-compare')
names={'green':'Žalia','yellow':'Geltona','red':'Raudona','white':'Balta'}
def emission(lamp):
    v=one(rf'LAB EMISSION {lamp}: dev\.3 ([\d.]+) ([\d.]+) ([\d.]+), reference ([\d.]+) ([\d.]+) ([\d.]+), material at run time  \S.*?: ([\d.]+) ([\d.]+) ([\d.]+), map',glow)
    v=[lt(float(x),3) for x in v]
    return v[:3],v[3:6],v[6:]
def seen(view,lamp,kind):
    r,g,b,sat,l=one(rf'LAB COMPARE {view} 3m {lamp} .*?  {kind} (\d+),(\d+),(\d+) h\d+ s([\d.]+) L([\d.]+)',glow)
    return int(r),int(g),int(b),float(sat),float(l)
def swatch(c):return f'<i class="chip" style="background:rgb({c[0]},{c[1]},{c[2]})"></i>{c[0]}, {c[1]}, {c[2]}'
table=''
for lamp,n in names.items():
    a,r,f=emission(lamp)
    table+=f'<tr><th scope="row">{n}</th><td>{"; ".join(a)}</td><td>{"; ".join(r)}</td><td>{"; ".join(f)}</td>'
    for kind in ('dev3','flat5','dev4'):
        c=seen('dark',lamp,kind)
        table+=f'<td>{swatch(c)}<small>sotis {lt(c[3],2)}</small></td>'
    table+='</tr>'
orange=seen('dark','red','flat5old')

sound=json.loads((log/f'identity-{tag}.json').read_text(encoding='utf-8'))
assert 'RESULT PASS' in text(f'identity-{tag}.log')
def level(state,d):return [float(v) for v in sound['levels'][state][d]]
settings=(root/'src/OreMonitorSettings.cs').read_text(encoding='utf-8')
states={}
for label,reach,every,volume in re.findall(r'new OreMonitorStateSettings\("([A-Z ]+)",\s+new Color32\([^)]*\),\s*([\d.]+)f,\s*([\d.]+)f,\s*([\d.]+)f\)',settings):states[label]=(float(reach),float(every),float(volume))
assert len(states)==4 and all(v[2]==1 for v in states.values())
sounds='';bells=[]
for state,label in (('Scanning','SCANNING'),('Active','ACTIVE'),('Paused','PAUSED'),('LowResource','LOW RESOURCE'),('Depleted','DEPLETED')):
    s='Active' if state=='Scanning' else state
    match=sound['output'][state]
    file=max(match,key=match.get)
    reach,every,volume=states['ACTIVE' if state=='Scanning' else label]
    others=max(v for k,v in match.items() if k!=file)
    sounds+=f'<tr><th scope="row">{label}</th><td>{file}</td><td>{lt(match[file],4)}</td><td>{lt(others,2)}</td><td>{lt(volume*100)} %</td><td>{lt(reach)} m</td><td>{"nuolat" if every==0 else f"kas {lt(every)} s"}</td></tr>'
    if state!='Scanning':
        a,b=level(s,'3')
        bells.append({'name':label,'dev3':round(a,1),'dev4':round(b,1)})

perf,scene,ledcost=suite('perf'),suite('perf-scene'),suite('perf-leds')
rows=''
for n in (1,10,50,100):
    add=one(rf'LAB PERF GPU drawer, {n} monitors: added (-?[\d,]+) ms',perf)
    awake=one(rf'LAB PERF update, {n} monitors awake: mean ([\d.]+)',scene)
    asleep=one(rf'LAB PERF update, {n} monitors asleep at \d+ m: mean ([\d.]+)',scene)
    breath=one(rf'LAB PERF lamps, GPU drawer, {n} monitors, breathing green: added (-?[\d.]+) ms',ledcost)
    rows+=f'<tr><th scope="row">{n}</th><td>{add} ms</td><td>{lt(float(breath),2)} ms</td><td>{lt(float(awake)/1000,3)} ms</td><td>{lt(float(asleep)/1000,3)} ms</td></tr>'

# ---------------------------------------------------------------- page
metres=[int(d)/10 for d in stops]
m=lambda d:lt(int(d)/10,0 if int(d)%10==0 else 1)
strip=''
for d in shown:
    i=stops.index(d)
    strip+=f'''<label><input type="radio" name="d" value="{d}"{" checked" if d=="250" else ""}><span class="m">{m(d)} m</span><img src="{{base}}near_{d}_dev3.webp" alt="dev.3, {m(d)} m" loading="lazy"><img src="{{base}}near_{d}_dev4.webp" alt="dev.4, {m(d)} m" loading="lazy"></label>'''
lights=''.join(f'<tr><th scope="row">{m(d)} m</th>'+''.join(f'<td>{lt(curves[v][k][i])} %</td>' for v in ('own','ownzoom','std','zoom') for k in ('dev3','dev4'))+'</tr>' for i,d in enumerate(stops))
spec={'Scanning':('SCANNING','balta 1000 ms, tamsu 1000 ms'),'Active':('ACTIVE','žalia, tolygiai 100–40–100 % per 3000 ms'),'Paused':('PAUSED','geltona, tolygiai 100–40–100 % per 5000 ms'),
 'LowResource':('LOW RESOURCE','raudona 600 ms, tamsu 600 ms'),'Depleted':('DEPLETED','balta 250 ms, raudona 250 ms, be tamsos')}
films=''.join(f'<li><canvas class="film" data-film="{k}" width="320" height="240" role="img" aria-label="{n}: {s}"></canvas><div><h3>{n}</h3><p>{s}</p><p class="dim">{measured[k]}</p><p><a href="{{base}}{leds[k]["file"]}">Atskira animacija</a></p></div><canvas class="tape" data-film="{k}" height="56" aria-hidden="true"></canvas></li>' for k,(n,s) in spec.items())
kinds={'dev3':'dev.3','flat5':'5× per visą juostą','dev4':'dev.4: 5× juostos ašyje'}
glows=''.join(f'<div class="kind"><h4>{label}</h4>'+''.join(f'<img data-glow="{lamp}_{kind}" src="{{base}}glow_dark_{lamp}_{kind}.webp" width="560" height="420" alt="{names[lamp]}, {label}" loading="lazy">' for lamp in names)+'</div>' for kind,label in kinds.items())
ores=''
for k,n in (('Copper','Copper Ore'),('Iron','Iron Ore'),('Gold','Gold Ore'),('Coal','Coal'),('Tin','Tin Ore'),('Lithium','Lithium Ore'),('Chromium','Chromium Ore'),('Molybdenum','Molybdenum Ore'),('Nickel','Nickel Ore'),('Titanium','Titanium Ore'),('Diamond','Crystal Deposit')):
    ores+=f'<figure><div class="two"><img src="../assets/icons/ores/enhanced/{k}.webp" alt="{k}, originalas" loading="lazy"><img src="{{base}}ore_{k.lower()}.webp" alt="{k} monitoriaus ekrane" loading="lazy"></div><figcaption>{n}</figcaption></figure>'
steps=''.join(f'<figure><img src="{{base}}step_{t}.webp" width="860" height="475" alt="{t} ms" loading="lazy"><figcaption>{t} ms</figcaption></figure>' for t in ('0','40','70','80','110','150'))
faces=''.join(f'<figure><img src="{{base}}face_{f}.webp" width="1400" height="1050" alt="{n} pusė" loading="lazy"><figcaption>{n}</figcaption></figure>' for f,n in (('front','Priekis'),('back','Galas'),('left','Kairė'),('right','Dešinė'),('top','Viršus'),('bottom','Apačia')))
data={'stops':metres,'shown':[int(d)/10 for d in shown],'light':curves['ownzoom'],'walk':walked,'leds':leds,'bells':bells}
fill={'data':json.dumps(data,ensure_ascii=False,separators=(',',':')).replace('</','<\\/'),'strip':strip,'lights':lights,'times':times,'films':films,'apart':lt(apart,1),'glows':glows,'emission':table,
 'orange':swatch(orange),'sounds':sounds,'ores':ores,'steps':steps,'faces':faces,'perf':rows,'active':lt(shots['ACTIVE'],1),'paused':lt(shots['PAUSED'],1),'zip':evidence['zip'],'plugin':plugin}
html=(root/'scripts/IVR3/gallery_template.html').read_text(encoding='utf-8')
for k,v in fill.items():
    assert '{{'+k+'}}' in html,k
    html=html.replace('{{'+k+'}}',v)
html=html.replace('{base}','../assets/renders/unity/v0.4.0-dev.4/')
assert '{{' not in html
page.write_text(html,encoding='utf-8',newline='\n')
(log/f'evidence-{tag}.json').write_text(json.dumps(evidence,indent=1,ensure_ascii=False),encoding='utf-8')
for ref in set(re.findall(r'(?:src|href)="([^"#]+)"',html)):
    if not (page.parent/ref).exists():print('missing link',ref)
size=sum(p.stat().st_size for p in out.glob('*'))
print(f'{len(evidence["pictures"])} pictures, {size/2**20:.1f} MiB, {page}')
