# Green channel direction. A normal map is the gradient of a height field, so its curl must vanish - but only with the right green sign.
# Only texels well inside the owner's UV islands count (padding between islands is smeared and has no meaning).
import sys, numpy as np; sys.path.insert(0,"scripts/R2")
from painter_mesh import load
from PIL import Image, ImageDraw, ImageFilter
m,_,_=load("assets/experiments/SubstancePainter/Ridas_Final.spp"); S=2048
def islands(names,erode):
    im=Image.new("L",(S,S)); q=ImageDraw.Draw(im)
    for n in names:
        for t in m[n]["uv"][m[n]["idx"]]:
            if abs((t[1,0]-t[0,0])*(t[2,1]-t[0,1])-(t[2,0]-t[0,0])*(t[1,1]-t[0,1]))>1e-9: q.polygon([(x*S,(1-y)*S) for x,y in t],fill=255)
    a=np.asarray(im)>0
    b=a.copy()
    for _ in range(erode): b=b&np.roll(b,1,0)&np.roll(b,-1,0)&np.roll(b,1,1)&np.roll(b,-1,1)
    return a,b
arm=("Fasteners","FrontFrame","LampBezels","MainHousing","OrangeTrim","RearMount","VentilationDetails")
T="assets/textures/Ridas_Final/OreMonitor_OM _ "
n=np.asarray(Image.open(T+"Armour atlas_Normal.png").convert("RGB")).astype(np.float64)/255*2-1
cover,inside=islands(arm,6)
print("atlas coverage of used islands %.1f%%, interior tested %.1f%%"%(100*cover.mean(),100*inside.mean()))
nz=np.clip(n[...,2],.2,1); hu,hv=-n[...,0]/nz,-n[...,1]/nz
def blur(a,k):
    for _ in range(k): a=(4*a+2*(np.roll(a,1,0)+np.roll(a,-1,0)+np.roll(a,1,1)+np.roll(a,-1,1))+np.roll(np.roll(a,1,0),1,1)+np.roll(np.roll(a,1,0),-1,1)+np.roll(np.roll(a,-1,0),1,1)+np.roll(np.roll(a,-1,0),-1,1))/16
    return a
for k in (0,1,2,4):
    a,b=blur(hu,k),blur(hv,k)
    A=(np.roll(a,1,0)-np.roll(a,-1,0))/2; B=(np.roll(b,-1,1)-np.roll(b,1,1))/2
    for th in (.01,.03):
        w=inside&((np.abs(A)+np.abs(B))>th)
        if w.sum()<500: continue
        print("blur %d thr %.2f n=%7d corr +Y %.3f / -Y %.3f   residual +Y %.5f / -Y %.5f"%(k,th,w.sum(),np.corrcoef(A[w],B[w])[0,1],np.corrcoef(A[w],-B[w])[0,1],np.abs(A[w]-B[w]).mean(),np.abs(A[w]+B[w]).mean()))
print("inside islands: tilt nz<.95 %.3f%% nz<.99 %.3f%% mean xy (%.4f,%.4f)"%(100*(n[...,2][inside]<.95).mean(),100*(n[...,2][inside]<.99).mean(),n[...,0][inside].mean(),n[...,1][inside].mean()))
# picture of the detail itself
q=np.zeros((S,S,3),np.uint8); q[...,0]=np.clip((n[...,0]*3+.5)*255,0,255)*cover; q[...,1]=np.clip((n[...,1]*3+.5)*255,0,255)*cover; q[...,2]=cover*128
Image.fromarray(q).resize((1024,1024),Image.LANCZOS).save("build/R2/textures/normal_detail.png")
# Block statistics: does +Y win consistently over independent 64 px tiles?
A=(np.roll(hu,1,0)-np.roll(hu,-1,0))/2; B=(np.roll(hv,-1,1)-np.roll(hv,1,1))/2; W=inside&((np.abs(A)+np.abs(B))>.01); win=lose=0
for y in range(0,S,64):
    for x in range(0,S,64):
        w=W[y:y+64,x:x+64]
        if w.sum()<150: continue
        p,q_=np.abs((A-B)[y:y+64,x:x+64][w]).mean(),np.abs((A+B)[y:y+64,x:x+64][w]).mean(); win+=p<q_; lose+=p>q_
from math import comb
n_=win+lose; print("tiles with detail: %d, +Y better in %d, -Y better in %d, sign-test p=%.2e"%(n_,win,lose,sum(comb(n_,k) for k in range(win,n_+1))/2**n_))
