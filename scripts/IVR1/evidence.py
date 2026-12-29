"""Index the original GPU captures. No image synthesis, retouching or resampling."""
from pathlib import Path
from PIL import Image
import numpy as np, json, shutil, hashlib
root=Path(__file__).resolve().parents[2]
log=root/'logs/IVR1'
dest=root/'assets/renders/unity/v0.4.0-dev.2'
dest.mkdir(exist_ok=True)
def sha(p): return hashlib.sha256(p.read_bytes()).hexdigest().upper()
plugin=sha(root/'build/IVR1/unpacked/Ridas.OreMonitor/1/plugin_Ridas.OreMonitor.dll')
result={}
for name in ['field','mount','fade','perf']:
    src=log/(name+'-zip')
    run=(log/(name+'-zip.log')).read_text()
    assert 'LAB COMPLETE' in run and plugin in run and 'LAB FAIL' not in run
    for p in sorted(src.glob('*.png')):
        key=name+'_'+p.name
        t=dest/key
        if not t.exists(): shutil.copyfile(p,t)
        assert sha(p)==sha(t)
        with Image.open(t) as pic:
            result[key]=dict(file=p.relative_to(root).as_posix(),sha256=sha(p),resolution=pic.size)
            pic.verify()
def frame(n): return np.asarray(Image.open(dest/f'field_ore{n:02d}.png').convert('RGB'))
def ratio(img,x,y,w,h):
    v=img[y:y+h,x:x+w].astype(float)/255
    lin=np.where(v<.04045,v/12.92,((v+.055)/1.055)**2.4)
    l=lin@np.array([.2126,.7152,.0722])
    return round((np.percentile(l,98)+.05)/(np.percentile(l,25)+.05),2)
icons=[]
for i in range(13):
    img=frame(i)
    sample=np.array([img[y,x,:].astype(int) for x,y in [(710,130),(710,947),(160,540),(1280,540)]])
    if i<12:
        r,g,b=sample.T
        assert (g>r*1.4).all() if i%4==0 else ((r>g)&(g>b*1.6)).all() if i%4==1 else (r>g*2).all() if i%4==2 else (sample.min()>140)
    else: assert sample.max()<45
    # In a STALE readout both unavailable glyphs occupy less than two percent of
    # a full duration field. Measure the actual dashes and adjacent background.
    lower=[(437,680,232,70),(843,682,235,74)] if i!=12 else [(437,695,78,54),(843,695,78,54)]
    values=[float(ratio(img,*box)) for box in [(518,330,304,55),(516,418,327,89),(886,437,207,60)]+lower]
    assert min(values)>3,(i,values)
    result[f'field_ore{i:02d}.png'].update(ledRGB=sample.tolist(),contrast98to25=values)
    if i<11: icons.append(img[347:497,337:477].astype(float))
    print(i,'LED top',sample[0],'contrast',values)
separation=min(abs(a-b).mean() for i,a in enumerate(icons) for b in icons[i+1:])
assert separation>2
print('Unique icon regions, minimum pairwise MAE',separation)
print('Verified captured PNGs',len(result))
(log/'evidence.json').write_text(json.dumps(dict(plugin=plugin,frames=result),indent=2))
