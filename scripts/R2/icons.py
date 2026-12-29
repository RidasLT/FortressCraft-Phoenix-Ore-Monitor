"""Cuts the device out of the lab's black and white pictures and scales it: assets/icons/dev.5/{Inventory,Menu}_*.png, RGBA like before."""
import numpy as np
from pathlib import Path
from PIL import Image
R = Path(__file__).resolve().parents[2]; out = R / "assets/icons/dev.5"; out.mkdir(parents=True, exist_ok=True)
lin = lambda a: np.where(a <= .04045, a / 12.92, ((a + .055) / 1.055) ** 2.4); srgb = lambda a: np.where(a <= .0031308, a * 12.92, 1.055 * np.maximum(a, 1e-9) ** (1 / 2.4) - .055)
def scale(a, n): return np.stack([np.asarray(Image.fromarray(a[..., c].astype("f4")).resize((n, n), Image.LANCZOS)) for c in range(4)], -1)
for name, sizes in (("Inventory", (1024, 512, 256, 128, 64)), ("Menu", (1024, 256))):
    b, w = (np.asarray(Image.open(R / f"logs/R2/dev5-icon/{name}_{c}.png").convert("RGB")).astype("f4") / 255 for c in ("black", "white"))
    solid = (np.abs(w - b).max(-1) < .5)  # the background differs by a full 1.0, the device by nothing
    y, x = np.flatnonzero(solid.any(1)), np.flatnonzero(solid.any(0)); h, v = x[-1] - x[0] + 1, y[-1] - y[0] + 1; side = int(round(max(h, v) / .95)); assert 1024 <= side
    a = np.zeros((side, side, 4), "f4"); oy, ox = (side - v) // 2, (side - h) // 2; cut = solid[y[0]:y[-1] + 1, x[0]:x[-1] + 1]
    a[oy:oy + v, ox:ox + h, :3] = lin(b[y[0]:y[-1] + 1, x[0]:x[-1] + 1]) * cut[..., None]; a[oy:oy + v, ox:ox + h, 3] = cut  # premultiplied, linear light
    for n in sizes:
        s = scale(a, n); al = np.clip(s[..., 3], 0, 1); rgb = srgb(np.clip(s[..., :3] / np.maximum(al, 1 / 255)[..., None], 0, 1))
        if n <= 128:  # small sizes: a light sharpening keeps the frame, the LEDs and the big number apart
            m = lambda i: np.asarray(Image.fromarray(i.astype("f4")).resize((n // 2, n // 2), Image.BOX).resize((n, n), Image.BICUBIC)); k = np.maximum(m(al), 1e-3)
            y = rgb @ np.array([.2126, .7152, .0722], "f4"); rgb = np.clip(rgb * np.clip(1 + .5 * (y - m(y * al) / k) / np.maximum(y, .05), .5, 1.6)[..., None], 0, 1)  # brightness only, no colour fringes
        p = np.concatenate([rgb * (al > 0)[..., None], al[..., None]], -1); Image.fromarray((p * 255 + .5).astype("u1"), "RGBA").save(out / f"{name}_{n}.png", optimize=True)
    print(name, "device fills", f"{max(h, v) / side:.0%}", "corner alpha", [int(q) for q in (p[0, 0, 3], p[0, -1, 3], p[-1, 0, 3], p[-1, -1, 3])])
