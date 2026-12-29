"""Painter's mesh with the owner's UVs, plus the lab's studio room as an equirectangular picture, for scripts/R2/blender_reference.py."""
import sys, numpy as np
from pathlib import Path
sys.path.insert(0, str(Path(__file__).parent)); from painter_mesh import load
ROOT = Path(__file__).resolve().parents[2]
mesh, _, _ = load(ROOT / "assets/experiments/SubstancePainter/Ridas_Final.spp"); out = {}
for n, m in mesh.items():
    P = (m["pos"] * .49 + [0, 0, .081])[m["idx"]].reshape(-1, 3); N = m["nor"][m["idx"]].reshape(-1, 3); U = m["uv"][m["idx"]].reshape(-1, 2)
    B = lambda v: np.stack([v[:, 0], -v[:, 2], v[:, 1]], 1)  # device space to Blender: screen towards -Y, up +Z
    out[n + "/p"], out[n + "/n"], out[n + "/uv"] = B(P).astype("f4"), B(N).astype("f4"), U.astype("f4")
h, w = 512, 1024; th = (np.arange(h) + .5) / h * np.pi - np.pi / 2; ph = (np.arange(w) + .5) / w * 2 * np.pi - np.pi; T, F = np.meshgrid(th, ph, indexing="ij")
d = np.stack([np.cos(T) * np.cos(F), -np.cos(T) * np.sin(F), np.sin(T)], -1)  # Cycles: u = 0.5 - atan2(y, x) / 2pi, rows from the bottom
unity = np.stack([-d[..., 0], d[..., 2], -d[..., 1]], -1)
def box(c, half, soft):
    c = np.array(c, float); a = np.degrees(np.arccos(np.clip(unity @ (c / np.linalg.norm(c)), -1, 1))); t = np.clip((a - half) / soft, 0, 1); return 1 - t * t * (3 - 2 * t)
c = np.array([.05, .05, .055]) + (np.array([.22, .24, .27]) - [.05, .05, .055]) * (unity[..., 1:2] * .5 + .5)
for col, k, v, a, b in [((1, .95, .88), 4.5, (1.1, .9, 1.2), 15, 14), ((.8, .9, 1), 3, (-1.5, .35, .8), 13, 14), ((1, 1, 1), 2.2, (.1, 1, .1), 22, 20), ((.9, .95, 1), 2, (-.4, .5, -1.5), 18, 14)]: c = c + np.array(col) * k * box(v, a, b)[..., None]
out["room"] = c.astype("f4"); np.savez(ROOT / "build/R2/textures/reference.npz", **out); print(len(mesh), "parts, room", c.shape, c.max())
