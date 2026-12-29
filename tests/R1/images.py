"""Read-only checks of the final GPU renders, original maps and Blender outputs."""
from pathlib import Path
import sys, hashlib, json
root = Path(__file__).resolve().parents[2]
sys.path.insert(0,str(root/'tools/python'))
import numpy as np
from PIL import Image
logs=root/'logs/R1'
assets=root/'assets'
frames=assets/'renders/unity'
report={}
def check(ok,why):
    if not ok: raise AssertionError(why)
def read(path):
    with Image.open(path) as im:
        check(im.format=='PNG',path)
        return np.asarray(im)
def sanity(a):
    if a.ndim!=3 or a.shape[2] not in (3,4): return False
    if a.shape[2]==4 and (a[:,:,3]>200).mean()<.95: return False
    rgb=a[:,:,:3]
    gray=rgb.mean(2)
    if gray.std()<10 or (gray>244).mean()>.06 or (gray<5).mean()>.98: return False
    if (gray[1:,:]-gray[:-1,:]).__abs__().mean()<.28: return False
    r,g,b=rgb.transpose(2,0,1)
    if ((r>200)&(g<45)&(b>190)).mean()>.001: return False
    return True
old=list(frames.glob('*.png'))
check(len(old)==9 and all(not sanity(read(f)) for f in old),'old blank renders')
for val in [0,128,255]:
    check(not sanity(np.full((80,80,3),val,np.uint8)),'flat negative')
fake=np.random.default_rng(321).integers(0,256,(100,100,4),dtype=np.uint8)
fake[:,:,3]=0
check(not sanity(fake),'alpha negative')
negative=root/'build/R1/overexposed02/dev.4/01_front.png'
if negative.exists(): check(not sanity(read(negative)),'blown out negative')
report['rejected']='9 previous previews, black, gray, white, transparent, overexposed control if available'
files=sorted((frames/'dev.4').glob('*.png'))
check(len(files)==10 and len({hashlib.sha256(x.read_bytes()).hexdigest() for x in files})==10,'missing/duplicate frames')
report['views']={}
for f in files:
    a=read(f)
    check(a.shape[:2]==(1200,1600) and sanity(a),f)
    report['views'][f.name]=dict(luminance_std=round(float(a.mean(2).std()),2),white_fraction=round(float((a.min(2)>245).mean()),5),sha256=hashlib.sha256(f.read_bytes()).hexdigest())
def samples(a):
    return [a[y-4:y+4,x-6:x+6,:3].mean((0,1)).round().astype(int).tolist() for x,y in [(800,146),(800,1053),(173,600),(1427,600)]]
def hue(rgb):
    r,g,b=rgb
    if min(rgb)>210:return 'white'
    if r>200 and g>180 and b<115:return 'yellow'
    if r>200 and max(g,b)<115:return 'red'
    if g>200 and max(r,b)<115:return 'green'
    return 'other'
report['LED']={}
for f,label in zip(files[4:8],['green','yellow','red','white']):
    values=samples(read(f))
    report['LED'][label]=values
    check(all(hue(x)==label for x in values),(label,values))
check([hue(x) for x in samples(read(logs/'only_top_red.png'))]==['red','green','green','green'],'independent LED')
a=read(files[4]).astype('int16')
delta=np.abs(a-read(logs/'without_glass.png'))
screen=float(delta[380:820,500:1120].mean())
edge=float(delta[:70,:70].mean())
check(.1<screen<18 and edge<.1 and a[380:820,500:1120].std()>40,'glass A/B')
report['glass']={'screen_mean_abs_delta':screen,'background':edge}
report['icons']={}
for name,sizes in [('Inventory',[1024,512,256,128,64]),('Menu',[1024,256])]:
    for s in sizes:
        path=assets/'icons'/f'{name}_{s}.png'
        a=read(path)
        check(a.shape==(s,s,4),path)
        r,g,b,alpha=a.transpose(2,0,1)
        check(not any(edge.any() for edge in (alpha[0],alpha[-1],alpha[:,0],alpha[:,-1])) and .40<(alpha>200).mean()<.95,'alpha bounds '+str(path))
        check(((r>185)&(g<165)&(g>55)&(b<90)&(alpha>200)).mean()>.015 and ((g>180)&(r<210)&(b<210)&(alpha>200)).mean()>.005,'accents '+str(path))
        report['icons'][path.name]=round(float((alpha>200).mean()),3)
def tex(name):
    f=assets/'textures'/f'OM_{name}.png'
    check(f.read_bytes()==(root/'unity/OreMonitorAssetProject/Assets/Textures'/f.name).read_bytes(),'Unity input '+name)
    a=read(f)
    check(a.shape[:2]==(2048,2048),name)
    return a
base,normal,metal,rough,mask=[tex(x) for x in ['BaseColor','NormalGL','Metallic','Roughness','HDRP_Mask']]
def channel(a): return a if a.ndim==2 else a[:,:,0]
check(np.array_equal(mask[:,:,0],channel(metal)) and mask[:,:,1].min()==255 and mask[:,:,2].max()==0 and np.array_equal(mask[:,:,3],255-channel(rough)),'mask packing')
check(normal[:,:,2].mean()>230 and normal[:,:,1].std()>0,'normal map')
report['mask']='4194304 pixels exact R metallic G 255 B 0 A 255-roughness'
(logs/'images.json').write_text(json.dumps(report,indent=2),encoding='utf-8')
print('PASS 10 GPU views + controls, four LED areas x four states, independent top LED, glass A/B, 7 RGBA icons, five original 2K maps, all Mask Map pixels')
