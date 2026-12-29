"""Analyse actual Unity frame pixels. No modification to any image."""
from pathlib import Path
import sys,colorsys
from PIL import Image
import numpy as np
root=Path(__file__).resolve().parents[2]
tag=sys.argv[1] if len(sys.argv)>1 else 'zip'
base=root/('logs/V/field-'+tag)
pkg=root/('logs/V/range-'+tag)
def read(k):return np.asarray(Image.open(base/(k+'.png')).convert("RGB")).astype(float)
# One pixel in the middle of each strip. Whole strips and all timings are measured by the scene and glow suites.
def leds(k):
 a=read(k)
 return np.array([a[y,x].astype(int) for x,y in [(710,130),(710,947),(160,540),(1280,540)]])
def name(c):
 h,s,v=colorsys.rgb_to_hsv(*(c/255)); h*=360
 return 'dark' if v<.2 else 'white' if s<.1 else 'yellow' if 40<h<62 else 'green' if 75<h<150 else 'red' if h<20 or h>345 else '?'
for k in ['scan'+str(i) for i in range(11)]+['instantStop','instantEmpty']:
 s=leds(k); got={name(c) for c in s}
 print(k,s.tolist(),*got)
 assert got=={'yellow' if k in ('instantStop','scan10') else 'dark' if k.startswith('scan') and int(k[4:])%2 else 'white'},(k,got)
regions=[(415,507,520,840),(435,497,882,1100),(537,599,980,1120),(678,756,437,673),(680,760,843,1100),(561,583,338,957),(337,380,515,750)]
def stats(k):
 a=read(k)
 v=np.array([a[y:Y,l:r].mean() for y,Y,l,r in regions])
 print(k,v.round(2))
 return v
print("mean RGB levels: remaining BASE percent rate ETA bar ore")
before=stats('before')
steps=np.array([stats('step'+str(i)) for i in [0,40,70,80,110,150]])
assert np.allclose(before,steps[0],atol=.2)
assert (np.diff(steps[:3,:5],axis=0)<0).all() and (np.diff(steps[3:,:5],axis=0)>0).all()
assert (np.diff(steps[:,5])<0).all() and np.ptp(steps[:,6])<.1
assert (np.abs(stats('instantStop')[:2]-before[:2])<.2).all()
assert stats('instantEmpty')[5]<1
# No superimposed digits. A high-contrast mask at 70 ms must belong to the old text and at 80 ms only to the new.
for k,ref in [('step70','before'),('step80','step150')]:
 a,b=read(k),read(ref)
 for y,Y,l,r in regions[:5]:
  lit=a[y:Y,l:r].max(2)>65
  assert lit.sum()>200 and (b[y:Y,l:r].max(2)[lit]>60).mean()>.99
print("All five text masks match only their intended endpoint. Bar monotonic, ore heading stable.")
names='Copper Iron Gold Coal Tin Lithium Chromium Molybdenum Nickel Titanium Diamond'.split()
def ref(k):
 p=pkg/(k+'.png')
 assert p.read_bytes()==(root/'assets/icons/ores/runtime/256'/p.name).read_bytes()
 original=Image.open(root/'assets/icons/ores/enhanced'/(k+'.webp'))
 assert original.format=='PNG' and original.size==(1024,1024) and original.mode=='RGBA' and original.getextrema()[3]==(0,255)
 assert Image.open(root/'assets/icons/ores/runtime/512'/p.name).size==(512,512)
 a=np.asarray(Image.open(p)).astype(float)
 assert a.shape==(256,256,4) and a[:,:,3].min()==0 and a[:,:,3].max()==255
 # Compare premultiplied samples with the centred original. Read-only check, no image output.
 source=np.asarray(original)
 yy,xx=np.nonzero(source[:,:,3]>30)
 dx,dy=512-(xx.min()+xx.max()+1)//2,512-(yy.min()+yy.max()+1)//2
 axis=4*np.arange(256)+2
 orig=source[np.clip(axis-dy,0,1023)[:,None],np.clip(axis-dx,0,1023)[None,:]].astype(float)
 corr=np.corrcoef((orig[:,:,:3]*orig[:,:,3:]).ravel(),(a[:,:,:3]*a[:,:,3:]).ravel())[0,1]
 assert corr>.90,(k,corr)
 print(k,'original vs runtime',round(corr,4))
 # Area average of the premultiplied icon, as the plugin shrinks it (Atlas.Shrink), not nearest samples that alias at this size.
 pm=(a[:,:,:3]*a[:,:,3:]/255.).astype(np.float32)
 return np.stack([np.asarray(Image.fromarray(pm[:,:,c],mode='F').resize((N,N),Image.BOX)) for c in range(3)],2)
# Stage V: the icon is 144 instead of 204 LCD pixels, same centre, inside the turning D3 ring. 158 frame pixels were 204 LCD pixels,
# so the icon now spans 112. Compare only inside its inscribed circle (72 LCD px), which the ring (from 78.75 px) never reaches.
N=112
yy,xx=np.mgrid[0:N,0:N]; inside=(yy-(N-1)/2)**2+(xx-(N-1)/2)**2<(N/2-2)**2
def g(a):return a[inside].flatten()
pool=[g(ref(k)) for k in names]
for i,k in enumerate(names):
 a=read('ore%02d'%i)
 cor=np.corrcoef([g(a[424-N//2:424+N//2,406-N//2:406+N//2])]+pool)[0,1:]
 print(k, names[np.argmax(cor)],'runner-up / winner',np.sort(cor)[-2:].round(4))
 assert np.argmax(cor)==i and max(cor)>.9
print("PASS all 11 GPU regions independently identified. ZIP matches approved originals' runtime variants.")

