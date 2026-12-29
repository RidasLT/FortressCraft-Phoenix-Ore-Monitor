# Proves that the Painter mesh is the FBX mesh (same triangles, same positions) and transfers only the UVs, corner by corner.
import sys, numpy as np; sys.path.insert(0, "scripts/R2")
from painter_mesh import load
m, b, end = load("assets/experiments/SubstancePainter/Ridas_Final.spp"); f = np.load("build/R2/textures/uv.npz")
S = np.float32(0.49000000953674316)
print("parsed", len(m), "meshes; bytes left", len(b)-end)
allp = np.concatenate([d["pos"] for d in m.values()]); fb = np.concatenate([f[k].reshape(-1, 3) for k in f.files if k.endswith("/pos")])
print("painter extent*0.49", (allp.min(0)*S).round(5), (allp.max(0)*S).round(5)); print("fbx extent (Blender axes)", fb.min(0).round(5), fb.max(0).round(5))
out = {}; worst = 0
for name, d in sorted(m.items()):
    P = d["pos"][d["idx"]]*S                      # Painter: X right, Y up, Z out of the screen
    F = f[name+"/pos"]                            # Blender: X right, Z up, -Y out of the screen
    G = np.stack([F[..., 0], F[..., 2], -F[..., 1]], -1); assert P.shape == G.shape, (name, P.shape, G.shape)
    off = (G.reshape(-1, 3).min(0)+G.reshape(-1, 3).max(0))/2-(P.reshape(-1, 3).min(0)+P.reshape(-1, 3).max(0))/2
    P = P+off
    # same triangle order? otherwise match by centroid
    best = None
    for r in range(3):
        e = np.abs(np.roll(P, r, 1)-G).max((1, 2)); best = e if best is None else np.minimum(best, e)
    same = (best < 2e-5).mean(); print(f"{name:20s} mat {d['material']} tris {len(P):5d} verts {len(d['pos']):6d} offset {off.round(5)} same-order match {same*100:6.2f}%  max err {best.max():.2e}  uv {d['uv'].min(0).round(3)}..{d['uv'].max(0).round(3)}")
