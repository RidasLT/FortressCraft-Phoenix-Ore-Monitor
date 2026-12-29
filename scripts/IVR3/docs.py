"""Fills the five IV.R3 documents with the numbers of the release check.

python scripts/IVR3/docs.py [zip]     templates: scripts/IVR3/docs/*.md     result: docs/*.md

A number that stands in a log is taken from the log. A missing log, a failed suite, an unknown placeholder or a dead link stops the script.
"""
from pathlib import Path
import csv,hashlib,re,sys

root=Path(__file__).resolve().parents[2]
tag=sys.argv[1] if len(sys.argv)>1 else 'zip'
log=root/'logs/IVR3'
release=root/'releases/testing/v0.4.0-dev.4'
sha=lambda p:hashlib.sha256(Path(p).read_bytes()).hexdigest().upper()
plugin=sha(root/'build/IVR3/unpacked/Ridas.OreMonitor/1/plugin_Ridas.OreMonitor.dll')
text=lambda p:Path(p).read_text(encoding='utf-8-sig',errors='replace')
V={}

def suite(name):
    t=text(log/f'{name}-{tag}.log')
    assert re.search(r'RESULT \d+ passed, 0 failed',t),name
    if name not in ('core','native'):assert 'plugin sha256='+plugin in t,(name,'other plugin')
    return t
def one(pattern,t):
    m=re.findall(pattern,t,re.M)
    assert len(m)==1,(pattern,m[:4])
    return m[0]
num=lambda s:float(str(s).replace(',','.'))
def lt(x,d=None):
    """Lithuanian number: decimal comma, real minus sign, thin groups."""
    x=num(x)
    s=f'{x:.{d}f}' if d is not None else f'{x:g}'
    if d is not None and float(s)==0:s=s.lstrip('-')
    a,_,b=s.lstrip('-').partition('.')
    if len(a)>4:a=f'{int(a):,}'.replace(',',' ')
    return ('−' if s.startswith('-') else '')+a+(','+b if b else '')
def table(head,rows,align=None):
    align=align or ['---']+['---:']*(len(head)-1)
    row=lambda r:'| '+' | '.join(map(str,r))+' |'
    return '\n'.join([row(head),row(align)]+[row(r) for r in rows])
LT={'SCANNING':'SCANNING','ACTIVE':'ACTIVE','PAUSED':'PAUSED','LOW RESOURCE':'LOW RESOURCE','DEPLETED':'DEPLETED'}
STATES=['SCANNING','ACTIVE','PAUSED','LOW RESOURCE','DEPLETED']
FILES=dict(zip(STATES,['ZS_Active.wav','ZS_Active.wav','GS_Paused.wav','RS_LowResource.wav','BS_Depleted.wav']))

# ---------------------------------------------------------------- start-up
start,core,crowd=suite('scene-start'),suite('core'),suite('scene-crowd')
V['START_ACTIVE']=lt(one(r'SCENE running machine: ACTIVE after ([\d.]+) s',start),1)
V['START_LATE']=lt(one(r'SCENE machine not proven for 25 s: ACTIVE after ([\d.]+) s',start),1)
V['STOP']=lt(one(r'turns the strips yellow within 1\.1 s, with rate 0 and endless time  \[([\d.]+) s\]',start),1)
assert len(re.findall(r'complete reading, the frame before only placeholders  \[strips (?:green|yellow), 0 pixels differ from the finished picture',start))==3
old=text(log/'ready-dev3.log')
def ready(t):
    r={}
    for name,after,state,rate,eta in re.findall(r'^READY (.+?): revealed after ([\d.]+) s as (.+?), amount .*?, rate (-?[\d.]+), time (.+?)\s*$',t,re.M):r[name]=(float(after),state,float(rate),eta)
    return r
was,now=ready(old),ready(core)
def said(r):
    after,state,rate,eta=r
    if rate<0:tail=', greičio ir ETA nėra'
    elif rate==0:tail=', 0 ir 0 min' if state=='DEPLETED' else ', 0 ir ∞'
    else:tail=f', {lt(rate)} per min., {eta}'
    return f'{state} po {lt(after,1)} s{tail}'
rows=[]
for key,label in [('rate not known after 10 s: SCANNING goes on, then ACTIVE with every number','Kasėjas dirba'),('rate not known after 30 s: SCANNING goes on','Kasėjo darbas patvirtinamas tik po 25 s'),
    ('confirmed stop: PAUSED right after the 10 s with rate 0 and endless time','Kasėjas stovi'),('machine stops at 14 s, before any rate: PAUSED at once','Kasėjas sustoja 14-ą sekundę'),
    ('analysis needs 13 s because a chunk loads late: PAUSED when it is done','Vietovė pilnai užsikrauna tik per 13 s, kasėjas stovi'),('low deposit with a running machine: LOW RESOURCE only with rate and time','Likę mažiau nei 5 %, kasėjas dirba'),
    ('low deposit that stands still: LOW RESOURCE after 10 s, no endless wait for a rate','Likę mažiau nei 5 %, kasėjas stovi'),('empty deposit, verified twice: DEPLETED after 10 s','Iškasta'),
    ('loaded from disk, stopped machine: no artificial 10 s','Įkeltas pasaulis, kasėjas stovi'),('loaded from disk, running machine: ACTIVE only with every number','Įkeltas pasaulis, kasėjas dirba')]:
    rows.append([label,said(was[key]),said(now[key])])
    assert now[key][2]>=0 and now[key][3]!='---',key
V['READY_TABLE']='\n'.join('| '+' | '.join(r)+' |' for r in rows)

# ---------------------------------------------------------------- response, waking, large deposits
r=re.findall(r'^RESPONSE d=\d+ period=\d+ startS=([\d,]+) stopS=([\d,]+) restartS=([\d,]+)',core,re.M)
assert len(r)==3 and len({x for row in r for x in row})==1
V['RESPONSE']=lt(r[0][0],1)
r=[float(x) for x in re.findall(r'^RESTART \d+ m: ACTIVE > PAUSED > ACTIVE, ACTIVE ([\d.]+) s',core,re.M)]
assert len(r)==3
V['RESTART']=f'{lt(min(r),1)}–{lt(max(r),1)}'
V['CUT']=lt(one(r'a power cut reaches all 100 monitors within 2 s, lamps and numbers together  \[([\d,]+) s\]',crowd),1)
V['WAKE100']=lt(one(r'every screen complete with its rate within 3 s, no lamp changes  \[([\d,]+) s',crowd),1)
walk,trip,vast,giants=suite('scene-walk'),suite('scene-trip'),suite('scene-vast'),suite('scene-giants')
a,b=one(r'complete within 1\.5 s  \[amount ([\d.]+) s, rate ([\d.]+) s\]',walk)
V['JUMP_AMOUNT'],V['JUMP_RATE']=lt(a,2),lt(b,1)
a,b=one(r'nothing jumps when the renderer switches at 35 m  \[([\d.]+) % out, ([\d.]+) % back\]',walk)
V['WALK_CUT']=lt(max(num(a),num(b)),1)
a,b=one(r'largest change between two pictures ([\d.]+) % out, ([\d.]+) % back',walk)
V['WALK_STEP']=lt(max(num(a),num(b)),1)
V['LEAST']=str(round(100*num(one(r'least light ([\d.]+) at',walk))))
V['TRIP']=lt(one(r'PASS five minutes away: ACTIVE with rate and time within 1\.5 s, never a wrong rate  \[([\d.]+) s',trip),1)
a,b=one(r'PASS 60000 cubes, ACTIVE: true amount, same BASE and rate, all of it within 6 s  \[amount ([\d.]+) s, rate ([\d.]+) s\]',vast)
V['VAST_AMOUNT'],V['VAST_RATE']=lt(a,1),lt(b,1)
assert len(re.findall(r'\[0 frames in another state',vast))==4
a,b=one(r'GIANTS back from 80 m: all four read after ([\d.]+) s, complete after ([\d.]+) s, 0 lamp frames in another state',giants)
V['GIANT_AMOUNT'],V['GIANT_RATE']=lt(a,1),lt(b,1)
V['GIANT_STOP']=lt(one(r'\[slowest of six ([\d.]+) s\]',giants),1)
far=[max(num(x) for x in row) for row in re.findall(r'^RATE .*?one cut every [\d.]+ s: off by up to 5 m ([\d.]+) %, 15 m ([\d.]+) %, 30 m ([\d.]+) %',core,re.M)]
assert len(far)==12
V['RATE_FAR']=lt(max(far),1)

# ---------------------------------------------------------------- sound
heard=text(log/f'identity-{tag}.log')
assert 'RESULT PASS' in heard
wavs=one(r'^ +(ZS_Active\.wav) +(GS_Paused\.wav) +(RS_LowResource\.wav) +(BS_Depleted\.wav)',heard)
match,least=[],1
for state,key in zip(STATES,['Scanning','Active','Paused','LowResource','Depleted']):
    v=[float(x) for x in one(rf'^{key} +([\d.]+) +([\d.]+) +([\d.]+) +([\d.]+) OK',heard)]
    own=wavs.index(FILES[state]);least=min(least,v[own])
    assert v[own]>.99 and all(x<.5 for i,x in enumerate(v) if i!=own)
    match.append([state]+[f'**{lt(x,4)}**' if i==own else lt(x,2) for i,x in enumerate(v)])
V['IDENTITY_TABLE']=table(['Įrašyta būsena']+[f.replace('_','\\_') for f in wavs],match)
V['IDENTITY_MIN']=lt(least,4)
at=[.5,1,2,3,4,5,10,15]
loud={}
part=heard[heard.index('Loudness as the ear'):]
for state,key in zip(STATES[1:],['Active','Paused','LowResource','Depleted']):
    line=one(rf'^{key} +(.+)$',part).split()
    v=[];i=0
    for _ in at:
        if line[i]=='silent':v.append((None,None));i+=1
        else:v.append((float(line[i]),float(line[i+1])));i+=2
    assert i==len(line);loud[state]=dict(zip(at,v))
db=lambda x:'tyla' if x is None else lt(x,1)
rows=[]
for state in STATES[1:]:
    q=loud[state]
    rows.append([state]+[f'{db(q[m][0])} → {db(q[m][1])}' if q[m][0] is not None else 'tyla' for m in (1,3,10)]+[f'{lt(q[3][1]-q[3][0],1)} dB'])
V['LOUDNESS_TABLE']=table(['Būsena, dev.3 → dev.4','1 m, dB(A)','3 m, dB(A)','10 m, dB(A)','Garsiau'],rows)
gap=lambda n:loud['DEPLETED'][3][n]-loud['ACTIVE'][3][n]
assert 19.5<gap(0)<20.5
V['ACTIVE_GAIN'],V['GAP3']=lt(loud['ACTIVE'][3][1]-loud['ACTIVE'][3][0],0),lt(gap(1),0)
dev3={'SCANNING':'12 %','ACTIVE':'12 %','PAUSED':'30 %','LOW RESOURCE':'37,5 %','DEPLETED':'45 %'}
assert re.search(r'"ACTIVE",.*1\.28f, 5f,  0f, \.12f',text(root/'backups/IVR3/src/OreMonitorSettings.cs')) and re.search(r'"DEPLETED",.*\.45f\)',text(root/'backups/IVR3/src/OreMonitorSettings.cs'))
rows=[]
for state,reach,every in zip(STATES,['5 m','5 m','20 m','20 m','20 m'],['nuolat','nuolat','kas 30 s','kas 15 s','kas 5 s']):
    q=loud['ACTIVE' if state=='SCANNING' else state]
    rows.append([state,FILES[state].replace('_','\\_'),dev3[state],'**100 %**',reach,every,f'{db(q[1][0])} → {db(q[1][1])}'])
V['SOUND_LEVELS']=table(['Būsena','Failas','Garsumas dev.3','Garsumas dev.4','Girdima iki','Kartojimas','Lygis iš 1 m, dB(A)'],rows,['---','---','---:','---:','---:','---','---:'])
curve=suite('audio-curve');cols=[.5,1,2,3,4.9,5,10,15,19,20];rows=[]
for state,key in zip(STATES[1:],['Active','Paused','LowResource','Depleted']):
    q={float(m):float(v) for m,v in re.findall(r'([\d.]+)m:(-?[\d.]+)dB',one(rf'LAB CURVE {key} (.+)$',curve))}
    rows.append([state]+['–' if m not in q else 'tyla' if q[m]<=-190 else lt(q[m],1) for m in cols])
rows[0][-4:]=['tyla']*4
V['CURVE_TABLE']=table(['Būsena']+[lt(m)+' m' for m in cols],rows)
r=[float(x) for x in re.findall(r'level falls in a straight line  \[largest deviation ([\d.]+) dB',curve)]
assert len(r)==4
V['CURVE_DEV']=lt(max(r),2)
signals,scene=suite('audio-signals'),suite('audio-scene')
for key,state in [('PAUSED','PAUSED'),('LOW','LOW RESOURCE'),('DEPL','DEPLETED')]:
    V['SIG_'+key]=' / '.join(lt(x,1) for x in one(rf'PASS {state} starts at once and repeats every \d+ s  \[starts ([\d.]+), ([\d.]+), ([\d.]+)',signals))
V['KEEP']=lt(one(r'same source, never restarted  \[([\d.]+) s without a jump',scene),1)
for state in STATES:assert re.search(rf'PASS {state}: the assigned clip plays, alone',scene),state
hall,before=suite('audio-crowd'),text(log/'audio-before-crowd.log')
rows=[]
for state in STATES[1:]:
    pattern=rf'CROWD 100 x {state}: .*?at most (\d+) at once, closest ([\d.]+) s, .*?peak (-?[\d.]+) dBFS, (\d+) clipped'
    x,y=one(pattern,before),one(pattern,hall)
    assert y[3]=='0'
    rows.append([f'100 × {state}',y[0],lt(x[2],1),lt(y[2],1),lt(x[3]),y[3]])
mixed=r'mixed crowd: within the voice limit and without clipping  \[most at once (\d+), peak (-?[\d.]+) dBFS'
x,y=one(mixed,before),one(mixed,hall)
rows.append(['100 įvairių būsenų',y[0],lt(x[1],1),lt(y[1],1),'taip','0'])
V['CROWD_TABLE']=table(['Monitoriai','Garsų vienu metu','Viršūnė be tarpo, dBFS','Viršūnė dev.4, dBFS','Iškraipytų mėginių be tarpo','Dev.4'],rows)
V['CROWD_PEAK']=lt(y[1],1)
suite('audio-rivals');suite('audio-loop')

# ---------------------------------------------------------------- display
def view(t,name):return {float(m):int(p) for m,p in re.findall(r'([\d.]+)m (-?\d+) %',one(rf'LAB VIEW {name} (?:internal \d+ )?perceived brightness(.+)$',t))}
own,oldview=view(suite('view-own'),'own'),view(text(log/'view-dev3.log'),'own')
suite('view-std-classic');suite('view-zoom-ownzoom');suite('fade')
V['VIEW_OWN']=', '.join(f'{m} m {own[m]} %' for m in (15,20,25,30))+', nuo 35 m 0 %'
assert '[0 pixels lighter than a dead screen' in suite('view-own') and max(own[m] for m in (35,40,45))<=3
V['DEV3_20']=str(oldview[20])
near=lambda m,v:f'![{v}, {m} m](../assets/renders/unity/v0.4.0-dev.4/near_{m*10:03}_{v.replace(".","")}.webp)'
meters=[5,10,15,20,25,30,34,35,40,45]
V['VIEW_TABLE']=table(['Atstumas']+[f'{m} m' for m in meters],[['Dev.3']+[f'{oldview[m]} %' for m in meters],['Dev.4']+[f'{own[m]} %' if m<35 else '0 %' for m in meters],['Rodmenų komponentas dev.4']+['įjungtas' if m<35 else 'išjungtas' for m in meters]])
V['VIEW_PICTURES']=table(['']+[f'{m} m' for m in (10,20,25,30,35)],[['Dev.3']+[near(m,'dev.3') for m in (10,20,25,30,35)],['Dev.4']+[near(m,'dev.4') for m in (10,20,25,30,35)]],['---']*6)

# ---------------------------------------------------------------- lamps
lamps,classic,compare=suite('scene-lamps'),suite('scene-lampsclassic'),suite('glow-compare')
suite('glow-colours');suite('far')
V['STRIPS']=lt(max(float(x) for x in re.findall(r'same colour and light in every picture  \[\d+ pictures, largest difference ([\d.]+) %\]',lamps+classic)),1)
wrong=[int(x) for x in re.findall(r'largest deviation (\d+) ms, one picture is 17 ms',lamps+classic)]
assert len(wrong)==6 and max(wrong)<=17
V['LED_ERROR']=str(max(wrong))
def phases(state):
    a,b=one(rf'LED drawer {state}: .*?, phases (\d+) to (\d+) ms',lamps)
    return f'{a} ms' if a==b else f'{a}–{b} ms'
def breath(state):
    low,at=one(rf'LED drawer {state}: light 100 % -> (\d+) % -> 100 %, darkest at ([\d.]+) and',lamps)
    return f'100 → {low} → 100 %, tamsiausia po {lt(at,2)} s'
low=one(r'no dark phase between white and red  \[least light ([\d.]+)\]',lamps)
V['LED_TABLE_REPORT']=table(['Būsena','Reikalauta','Išmatuota paveiksluose'],[
    ['SCANNING','balta 1000 ms, tamsu 1000 ms',phases('SCANNING')],['ACTIVE','žalia, 3000 ms, 40–100 %',breath('ACTIVE')],['PAUSED','geltona, 5000 ms, 40–100 %',breath('PAUSED')],
    ['LOW RESOURCE','raudona 600 ms, tamsu 600 ms',phases('LOW RESOURCE')],['DEPLETED','balta 250 ms, raudona 250 ms, be tamsos',f'{phases("DEPLETED")}, skaistis nenukrinta žemiau {round(100*num(low))} %']],['---','---','---'])
names=[('green','Žalia'),('yellow','Geltona'),('red','Raudona'),('white','Balta')]
rgb=lambda s:' / '.join(lt(x,3) for x in s.split())
rows=[]
for key,label in names:
    a,b,c=one(rf'EMISSION {key}: dev\.3 ([\d. ]+), reference ([\d. ]+), material at run time  Mat_OreMonitor_LED_Bottom_\w+: ([\d. ]+), map RF_LED_Glow, exposure weight 0',compare)
    assert all(abs(5*float(x)-float(y))<.002 for x,y in zip(b.split(),c.split())),key
    rows.append([label,rgb(a),rgb(b),rgb(c)])
V['EMISSION_TABLE']=table(['Spalva','Dev.3','Pamatinė','Dev.4 juostos ašyje, ×5'],rows)
rows=[]
for key,label in names:
    t=one(rf'COMPARE dark 3m {key} internal \d+(.+)$',compare)
    q={k:(c.replace(',',', '),round(float(s)*100),round(float(l)*100)) for k,c,s,l in re.findall(r'(\w+) (\d+,\d+,\d+) h\d+ s([\d.]+) L([\d.]+)',t)}
    if key in('green','red'):V['LIGHT_'+key.upper()]=str(q['dev4'][2])
    rows.append([label]+[f'{q[k][0]}, sodrumas {q[k][1]} %, skaistis {q[k][2]} %' for k in('dev3','flat5','dev4')])
V['COLOUR_TABLE']=table(['3 m tamsoje','Dev.3','Lygi 5 kartų emisija','Dev.4'],rows)
glow=lambda c,k,label:f'![{label}](../assets/renders/unity/v0.4.0-dev.4/glow_dark_{c}_{k}.webp)'
V['GLOW_PICTURES']=table(['','Dev.3','Lygi 5 kartų emisija','Dev.4'],[[name]+[glow(c,k,f'{name}, {label}') for k,label in(('dev3','dev.3'),('flat5','lygi 5 kartų emisija'),('dev4','dev.4'))] for c,name in(('green','Žalia'),('yellow','Geltona'),('red','Raudona'))],['---']*4)

# ---------------------------------------------------------------- unchanged
same=suite('same')
r=re.findall(r'same picture as dev\.3  \[(\d+) of (\d+) pixels differ\]',same)
assert len(r)==14 and max(int(a) for a,_ in r)<=1 and 'all eleven ore icons are byte for byte those of dev.3' in same
V['SAME_PIXELS']=lt(max(int(b) for _,b in r)/1e6,2)

# ---------------------------------------------------------------- performance
perf,work,leds,noise,mem=suite('perf'),suite('perf-scene'),suite('perf-leds'),suite('perf-sound'),suite('memory')
suite('leak')
# dev.3 and dev.4 measured in turns by pairs.ps1
turns=[[text(log/f'pair-{v}-{i}.log') for i in (1,2,3,4)] for v in('dev3','dev4')]
for v,s in zip(turns,('732DB242DBADE78F19E9F16BDF3F9368E9844162EF0934349A298FB16439D96E',plugin)):assert all('plugin sha256='+s in t for t in v)
def frame(t,kind,n):
    x=one(rf'PERF {kind}, '+('control without monitors' if n==0 else rf'{n} monitors')+r': added (-?[\d,]+) ms \(middle half of 8 rounds (-?[\d,]+) to (-?[\d,]+)\)',t)
    return [num(v) for v in x]
counts=[1,10,50,100]
cell=lambda x:f'{lt(x[0],2)} ({lt(x[1],2)} … {lt(x[2],2)})'
V['FRAME_TABLE']=table(['Monitorių','GRD, ms (vidurinė pusė matavimų)','Be GRD, ms (vidurinė pusė matavimų)'],[['0, kontrolė' if n==0 else n,cell(frame(perf,'GPU drawer',n)),cell(frame(perf,'classic',n))] for n in [0]+counts])
V['GRD100']=lt(frame(perf,'GPU drawer',100)[0],2)
a,b,c=one(r'check and load the bundle (\d+) ms, first model ([\d,]+) ms, first frame with it (\d+) ms',perf)
V['FIRST_LOAD'],V['FIRST_MODEL'],V['FIRST_FRAME']=a,lt(b,1),c
V['TEXTURES']=one(r'textures loaded (\d+) MB',perf)
rows=[]
for n in counts:
    a=one(rf'PERF update, {n} monitors awake: mean ([\d.]+), median ([\d.]+), p99 ([\d.]+), worst [\d.]+ microseconds a frame, (\d+) ore reads',work)
    b=one(rf'PERF update, {n} monitors asleep at \d+ m: mean ([\d.]+), .*?, (\d+) ore reads a second, (\d+) sounds, (\d+) screens',work)
    assert b[1:]==('0','0','0')
    rows.append([n,lt(a[0],0) if num(a[0])>=10 else lt(a[0],1),lt(a[1],1),lt(a[2],0),a[3],lt(b[0],1),0])
V['SCENE_TABLE']=table(['Monitorių','Budint, vidurkis','Budint, mediana','Lėčiausias 1 % kadrų','Rūdos skaitymų per s','Miegant, vidurkis','Skaitymų miegant'],rows)
rows=[]
led=lambda kind,n,what:lt(one(rf'PERF lamps, {kind}, {n} monitors, {what}: added (-?[\d.]+) ms',leds),2)
for n in counts:rows.append([n,led('GPU drawer',n,'breathing green'),led('GPU drawer',n,'DEPLETED white/red')])
rows.append(['100, be GRD',led('classic',100,'breathing green'),led('classic',100,'DEPLETED white/red')])
V['LED_TABLE']=table(['Monitorių','ACTIVE alsavimas, ms','DEPLETED kaita, ms'],rows)
rows=[]
for n in counts:
    a=one(rf'PERF with sounds, {n} monitors awake, 2 m away .*?: mean ([\d.]+), .*?at most (\d+) sounds at once',noise)
    b=one(rf'PERF with sounds, {n} monitors asleep, 82 m away .*?: mean ([\d.]+), .*?at most (\d+) sounds at once',noise)
    assert b[1]=='0'
    rows.append([n,lt(a[0],0),a[1],lt(b[0],0),b[1]])
V['SOUND_TABLE']=table(['Monitorių','Arti, µs per kadrą','Garsų vienu metu','Toli, µs per kadrą','Garsų'],rows)
def upload(t,n):
    a=one(rf'UPLOAD n={n} changes=\d+ animated=\d+ mean=([\d,]+) p95=([\d,]+)',t)
    return num(a[0]),num(a[1]),num(one(rf'DYNAMIC n={n} synchronized median=([\d,]+)',t))
V['SCREEN_TABLE']=table(['Monitorių','Ekranų perpiešimas, vidurkis ms','95 % kadrų iki, ms','Visas kadras, mediana ms','Ekranų atmintis, MiB'],[[n]+[lt(x,2) for x in upload(perf,n)]+[lt(one(rf'SCREEN GPU drawer n={n} actual Unity readout objects ([\d,]+) MiB',perf),1)] for n in counts])
a=one(r'PERF with sounds, 100 monitors awake.*?new objects: 0 in \d+ frames without a new number, (\d+) in the other (\d+), at most (\d+) in one frame',mem)
V['GC_TOTAL'],V['GC_FRAMES'],V['GC_MAX']=a
assert len(re.findall(r'a frame without a new number creates no managed object.*?\[0 in',mem))==4 and len(re.findall(r'asleep: no managed object at all  \[0 in',mem))==4
def turn(f,d=2):
    r=[]
    for v in turns:
        x=[f(t) for t in v];r.append((sum(x)/len(x),f'{lt(sum(x)/len(x),d)} ({lt(min(x),d)}–{lt(max(x),d)})'))
    assert r[1][0]<=r[0][0] # the text says that dev.4 is not slower
    return [r[0][1],r[1][1]]
V['DEV3_TABLE']=table(['100 monitorių, vidurkis (mažiausias–didžiausias)','Dev.3','Dev.4'],[
    ['Pridėtas kadro laikas su GRD, ms']+turn(lambda t:frame(t,'GPU drawer',100)[0]),['Pridėtas kadro laikas be GRD, ms']+turn(lambda t:frame(t,'classic',100)[0]),
    ['Visų ekranų perpiešimas kas sekundę, vidurkis ms']+turn(lambda t:upload(t,100)[0]),['Visas kadras tuo metu, mediana ms']+turn(lambda t:upload(t,100)[2]),
    ['Bendros tekstūros, MB']+[one(r'textures loaded (\d+) MB',v[0]) for v in turns],['Skaičiai nebeatnaujinami nuo','40 m','35 m']],['---','---:','---:'])
off=[abs(frame(t,kind,0)[0]) for v in turns for t in v for kind in('GPU drawer','classic')]
V['CONTROL_MOST'],V['CONTROL_OFF']=lt(max(off),2),str(sum(any(abs(frame(t,kind,0)[0])>=.2 for kind in('GPU drawer','classic')) for v in turns for t in v))
swing=[abs(float(x)) for x in re.findall(r'^LAB PERF lamps, .*?: added (-?[\d.]+) ms',leds,re.M)]
assert len(swing)==10 and swing.index(max(swing))<2 # the text says that the largest one belongs to a single monitor
V['LED_MOST']=lt(max(swing),2)
one100=lambda n:one(rf'PERF update, {n} monitors awake: mean ([\d.]+)',work)
V['PERF_SHORT']='\n'.join([f'- 100 matomų monitorių prie 4K kadro prideda {V["GRD100"]} ms, 50 – {lt(frame(perf,"GPU drawer",50)[0],2)} ms, 10 – {lt(frame(perf,"GPU drawer",10)[0],2)} ms, 1 – {lt(frame(perf,"GPU drawer",1)[0],2)} ms. Kontrolė be monitorių per visus paleidimus nukrypo iki {V["CONTROL_MOST"]} ms.',
    f'- LED animacijos 100 monitorių keičia kadro laiką {led("GPU drawer",100,"breathing green")} ms (ACTIVE) ir {led("GPU drawer",100,"DEPLETED white/red")} ms (DEPLETED). Tai matavimo paklaidos dydžio skirtumai: ir vieno monitoriaus matavimas parodė iki {lt(max(abs(num(led("GPU drawer",1,k).replace("−","-"))) for k in("breathing green","DEPLETED white/red")),2)} ms.',
    f'- Pats modas 100 budinčių monitorių pagrindinėje gijoje vidutiniškai užima {lt(num(one100(100))/1000,2)} ms per kadrą. Miegant rūdos skaitymų, garsų ir ekranų yra 0.',
    '- Vienu metu skamba ne daugiau kaip septyni garsai. Pastačius ir nuėmus 4000 monitorių, atmintyje nieko nelieka.'])

# ---------------------------------------------------------------- totals
psd=text(root/'scripts/IVR3/suites.psd1')
groups={g:re.findall(r"'([^']+)'",line) for g,line in re.findall(r"^ (\w+)=(.+)$",psd,re.M)}
ids=lambda g:['-'.join(x for x in s.replace('+','-').split(':') if x) for s in groups[g]]
passed={n:int(re.findall(r'RESULT (\d+) passed, 0 failed',suite(n))[-1]) for g in('a','b','c','perf') for n in ids(g)}
pixels=text(log/f'pixels-{tag}.log')
assert re.search(r'^PASS all 11',pixels,re.M)
lab=sum(v for k,v in passed.items() if k not in('core','native'))
V['TOTAL']=str(sum(passed.values()))
V['SUITES']=str(len(passed))
V['EVIDENCE_TABLE']=table(['Rūšis','Kas tikra, kas imituota','Patikros','Rezultatas'],[
    ['Simuliacija','Tikras modulis. Rūda, kasėjai ir laikas imituoti',f'{passed["core"]} iš {passed["core"]}, [core](../logs/IVR3/core-{tag}.log)','PASS'],
    ['Izoliuotos žaidimo klasės','Tikros 1.00d žaidimo klasės ir failai, be veikiančio pasaulio',f'{passed["native"]} iš {passed["native"]}, [native](../logs/IVR3/native-{tag}.log)','PASS'],
    ['„Unity“ vaizdo ir garso laboratorija','Tikras modulis ir rinkinys, RTX 4090, tikri GPU kadrai ir garso išėjimas. Rūda ir laikas imituoti',f'{lab} iš {lab}, {len(passed)-2} {"rinkinys" if (len(passed)-2)%10==1 and (len(passed)-2)%100!=11 else "rinkiniai"}','PASS'],
    ['Garso tapatybė ir piktogramos','Įrašytas garsas ir kadrai palyginti su originalais',f'5 būsenos, [identity](../logs/IVR3/identity-{tag}.log) ir 11 rūdų, [pixels](../logs/IVR3/pixels-{tag}.log)','PASS'],
    ['Rido bandymas žaidime','Tikras pasaulis, mikseris, DLSS ir kiti modai','–','**NOT TESTED**']],['---','---','---','---'])
m=text(log/'mutants-last.txt')
a,b=one(r'^RESULT (\d+) caught, (\d+) missed',m)
assert b=='0'
V['MUTANTS'],V['MUTANTS_ALL']=f'{a} iš {int(a)+int(b)}',str(int(a)+int(b))
assert 2<=int(V['MUTANTS_ALL'])%10 and int(V['MUTANTS_ALL'])>20 # the form of the noun in the report
rowsof=lambda n:{r['Path'].lower():r['Hash'] for r in csv.DictReader(open(log/f'{n}.csv',encoding='utf-8-sig'))}
x,y=rowsof('before'),rowsof('after-last')
assert all(y.get(k)==v for k,v in x.items()),'a protected file changed'
V['PROTECTED']=str(len(x))
zipped=release/'Ridas.OreMonitor-0.4.0-dev.4.zip'
V['ZIP_SIZE'],V['ZIP_SHA'],V['DLL_SHA']=f'{zipped.stat().st_size:,}'.replace(',',' '),sha(zipped),plugin
assert V['ZIP_SHA'] in text(release/'SHA256SUMS.txt')
guide=text(release/'OWNER_INSTRUCTIONS_LT.md').replace('\r\n','\n').strip()
V['INSTRUCTIONS']=re.sub(r'^## ','### ',guide.split('\n',1)[1].strip(),flags=re.M)

# ---------------------------------------------------------------- write
used=set()
for source in sorted((root/'scripts/IVR3/docs').glob('*.md')):
    s=text(source).replace('\r\n','\n')
    def put(m):
        used.add(m[1]);return V[m[1]]
    s=re.sub(r'@([A-Z][A-Z0-9_]+)@',put,s)
    assert not re.search(r'@[A-Z]',s),source.name
    s=re.sub(r'^\|(?:\s*:?-+:?\s*\|)+$',lambda m:'| '+' | '.join(c.strip() for c in m[0].strip('|').split('|'))+' |',s,flags=re.M)
    s=s.replace('-zip.log',f'-{tag}.log')
    target=root/'docs'/source.name
    for link in re.findall(r'\]\(([^)#]+)\)',s):
        if not link.startswith('http') and not (target.parent/link).exists() and link!='STAGE_4_R3_GALLERY.html' and not (root/'scripts/IVR3/docs'/link).exists():raise SystemExit(f'{source.name}: dead link {link}')
    target.write_text(s.rstrip('\n')+'\n',encoding='utf-8',newline='\n')
    print(source.name,len(s))
print('not used:',sorted(set(V)-used))
