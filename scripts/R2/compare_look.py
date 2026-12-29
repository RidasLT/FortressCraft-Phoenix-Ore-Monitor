"""Owner's exported textures in Blender (left) against the shipped bundle in Unity (right): outline, colour per area, side-by-side sheet."""
import numpy as np
from pathlib import Path
from PIL import Image
R = Path(__file__).resolve().parents[2]; rows = []
def lin(a): a = a / 255; return np.where(a <= .04045, a / 12.92, ((a + .055) / 1.055) ** 2.4)
for name in ("front", "face", "rear"):
    b = np.asarray(Image.open(R / f"logs/R2/reference/blender_{name}.png").convert("RGBA")).astype(float); u = np.asarray(Image.open(R / f"logs/R2/dev5-look/compare_{name}.png").convert("RGB")).astype(float)
    mb = b[..., 3] > 127; bg = u[5, 5]; mu = np.abs(u - bg).max(-1) > 3
    # holes in the Unity mask are only dark pixels: fill between the outermost hits of each row
    f = np.zeros_like(mu)
    for y in range(mu.shape[0]):
        x = np.flatnonzero(mu[y]);
        if len(x): f[y, x[0]:x[-1] + 1] = True
    iou = (mb & f).sum() / (mb | f).sum(); m = mb & f
    B, U = lin(b[..., :3]), lin(u); hue = lambda c: (c.max(-1) - c.min(-1)) / np.maximum(c.max(-1), 1e-6)
    led = m & (b[..., 1] > 200) & (b[..., 0] < 140); orange = m & ~led & (hue(B) > .6) & (B[..., 0] > .04) & (b[..., 0] > b[..., 1]); metal = m & ~led & (hue(B) < .25) & (B.max(-1) > .02)
    def mean(I, k): c = I[k].mean(0); s = np.where(c <= .0031308, c * 12.92, 1.055 * c ** (1 / 2.4) - .055) * 255; return tuple(int(round(v)) for v in s)
    print(f"{name}: outline overlap {iou:.2%}; " + "; ".join(f"{t} {k.sum() / m.sum():.0%} of area, reference {mean(B, k)} Unity {mean(U, k)}" for t, k in (("all", m), ("orange paint", orange), ("grey metal", metal), ("LED", led)) if k.sum() > 500))
    # local structure: do scratches and wear sit in the same places?
    g = lambda I: np.log(I.mean(-1) + .01); a, c = g(B), g(U); k = 16; h, w = (d // k * k for d in m.shape); blk = lambda I: I[:h, :w].reshape(h // k, k, w // k, k).mean((1, 3)); ok = blk(m.astype(float)) > .99
    da, dc = (a - np.kron(blk(a), np.ones((k, k))))[m & np.kron(ok, np.ones((k, k))).astype(bool)], (c - np.kron(blk(c), np.ones((k, k))))[m & np.kron(ok, np.ones((k, k))).astype(bool)]
    print(f"   fine detail correlation {np.corrcoef(da, dc)[0, 1]:.3f}")
    s = Image.new("RGB", (1600, 600), (0, 0, 0)); im = Image.fromarray(b.astype("u1"), "RGBA"); base = Image.new("RGBA", im.size, tuple(int(v) for v in bg) + (255,)); base.alpha_composite(im); s.paste(base.convert("RGB").resize((800, 600), 1), (0, 0)); s.paste(Image.fromarray(u.astype("u1")).resize((800, 600), 1), (800, 0)); rows.append(s)
o = Image.new("RGB", (1600, 1800)); [o.paste(s, (0, 600 * i)) for i, s in enumerate(rows)]; o.save(R / "logs/R2/reference/compare.png"); print("saved")
