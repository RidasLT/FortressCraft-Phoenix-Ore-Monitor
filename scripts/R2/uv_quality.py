import sys, numpy as np; sys.path.insert(0,"scripts/R2")
from painter_mesh import load
m,_,_=load("assets/experiments/SubstancePainter/Ridas_Final.spp")
print(f"{'part':20s} {'tris':>5s} {'zero-uv':>7s} {'area mm2':>9s} {'px/mm p5/50/95':>18s} {'mirrored':>8s} uv range")
for n,d in m.items():
    P=d["pos"][d["idx"]]*0.49*1000; U=d["uv"][d["idx"]]
    A=np.linalg.norm(np.cross(P[:,1]-P[:,0],P[:,2]-P[:,0]),axis=1)/2
    s=((U[:,1,0]-U[:,0,0])*(U[:,2,1]-U[:,0,1])-(U[:,2,0]-U[:,0,0])*(U[:,1,1]-U[:,0,1]))/2; a=np.abs(s)*2048**2
    bad=(a<1e-4)&(A>1e-3); ok=~bad&(A>1e-3); den=np.sqrt(a[ok]/A[ok]); w=np.argsort(den); c=np.cumsum(A[ok][w])/A[ok].sum()
    q=[den[w][np.searchsorted(c,x)] for x in (.05,.5,.95)]
    unused=np.setdiff1d(np.arange(len(d["uv"])),d["idx"].ravel()); used=d["uv"][np.unique(d["idx"])]
    print(f"{n:20s} {len(P):5d} {bad.sum():7d} {A[bad].sum():9.3f} {q[0]:6.2f}/{q[1]:.2f}/{q[2]:.2f} {100*(s[ok]<0).mean():7.0f}% min {used.min(0).round(3)} max {used.max(0).round(3)} verts {len(d['uv'])} unused {len(unused)} at(0,0): {int((np.abs(used).max(1)<1e-6).sum())}")
