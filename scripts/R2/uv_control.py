import sys, numpy as np; sys.path.insert(0, "scripts/R2")
from painter_mesh import load
from PIL import Image, ImageDraw
m, _, _ = load("assets/experiments/SubstancePainter/Ridas_Final.spp"); d = np.load("build/R2/textures/uv.npz"); r = np.load("build/R2/textures/ao.npy")
arm = ("Fasteners","FrontFrame","LampBezels","MainHousing","OrangeTrim","RearMount","VentilationDetails")
T = "assets/textures/Ridas_Final/OreMonitor_OM _ "
L = lambda n: np.asarray(Image.open(T+n+".png").convert("RGBA")).astype(np.float32)/255
mask, base = L("Armour atlas_MaskMap"), L("Armour atlas_BaseMap")
# barycentric transfer of the earlier samples to Painter UVs
uv = np.zeros((len(r), 2)); 
for i, n in enumerate(arm):
    k = np.where(r[:, 0] == i)[0]; t = r[k, 7].astype(int); F = d[n+"/pos"][t]; P = r[k, 10:13]
    a, b, c = F[:, 0], F[:, 1], F[:, 2]; v0, v1, v2 = b-a, c-a, P-a
    d00, d01, d11, d20, d21 = [(x*y).sum(1) for x, y in ((v0,v0),(v0,v1),(v1,v1),(v2,v0),(v2,v1))]; den = d00*d11-d01*d01
    B = (d11*d20-d01*d21)/den; C = (d00*d21-d01*d20)/den; W = np.stack([1-B-C, B, C], 1)
    G = np.stack([F[..., 0], F[..., 2], -F[..., 1]], -1); Q = m[n]["pos"][m[n]["idx"][t]]*0.49; Q[..., 2] += .081
    rot = np.zeros(len(k), int); best = np.full(len(k), 9.)
    for s in range(3):
        e = np.abs(np.roll(Q, s, 1)-G).max((1, 2)); rot = np.where(e < best, s, rot); best = np.minimum(best, e)
    U = m[n]["uv"][m[n]["idx"][t]]; U = np.stack([np.roll(U, s, 1) for s in range(3)])[rot, np.arange(len(k))]
    uv[k] = (U*W[..., None]).sum(1)
def samp(t, flip):
    H, Wd = t.shape[:2]; y = (1-uv[:, 1] if flip else uv[:, 1])*H; return t[np.clip(y.astype(int), 0, H-1), np.clip((uv[:, 0]*Wd).astype(int), 0, Wd-1)]
vis = r[:, 1] > .3; ref = r[:, 1]
for fl in (True, False):
    g = samp(mask, fl)[:, 1]; print(f"V-up lookup={fl}: baked AO vs ray AO correlation all {np.corrcoef(g, ref)[0,1]:.3f}, visible {np.corrcoef(g[vis], ref[vis])[0,1]:.3f}; visible mean baked {g[vis].mean():.2f} ray {ref[vis].mean():.2f}; visible & baked<0.10 {100*(g[vis]<.1).mean():.1f}%")
g = samp(mask, True); c = samp(base, True)*255
for i, n in enumerate(arm):
    k = (r[:, 0] == i) & vis; print(f"{n:20s} visible: base RGB {c[k,:3].mean(0).round(0)} metallic {g[k,0].mean():.2f} AO {g[k,1].mean():.2f} (ray {ref[k].mean():.2f}, AO<0.10 {100*(g[k,1]<.1).mean():4.1f}%) smoothness {g[k,3].mean():.2f}")
S = 1024; im = Image.open(T+"Armour atlas_BaseMap.png").convert("RGB").resize((S, S), Image.LANCZOS); q = ImageDraw.Draw(im)
col = {"Fasteners":(255,255,0),"FrontFrame":(0,255,255),"LampBezels":(255,0,255),"MainHousing":(0,255,0),"OrangeTrim":(255,128,0),"RearMount":(80,160,255),"VentilationDetails":(255,80,80)}
for n in arm:
    for t in m[n]["uv"][m[n]["idx"]]:
        p = [(x*S, (1-y)*S) for x, y in t]; q.line(p+[p[0]], fill=col[n], width=1)
im.save("build/R2/textures/uv_painter_overlay.png"); np.save("build/R2/textures/sample_uv.npy", uv)
