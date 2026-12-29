"""Stage V display assets, derived copies only.

1. Face.png for 0.5.0: the dev.5 face with the static octagon frame and the static pickaxe
   removed, because the approved D3 ring and G1 drill take their places (drawn by the LCD
   shader). Everything else in the face stays byte-for-byte the same pixel values.
2. The two approved runtime images, copied unchanged into the Unity project, so the
   LCD shader bundle can carry them. The reference package in docs/design/references
   is only read.

Writes build/V/display/Face.png, the Unity copies and logs/V/face.json (SHA-256 of
every input and output). Refuses to overwrite a different existing output.
"""
from pathlib import Path
import hashlib, json, shutil, sys
sys.path.insert(0, str(Path(__file__).resolve().parents[2] / 'build/R2/pylib'))
from PIL import Image, PngImagePlugin
import numpy as np

root = Path(__file__).resolve().parents[2]
ref = root / 'docs/design/references'
base = root / 'build/V/baseline/Ridas.OreMonitor/1/OreMonitor/Face.png'
out = root / 'build/V/display/Face.png'
unity = root / 'unity/OreMonitorAssetProject/Assets/Ridas/LCD'
sources = {'D3_Ring_Transparent.png': ref / 'D3/D3_Ring_Transparent.png',
           'G1_Drill_2D_SpriteSheet.png': ref / 'G1/G1_Drill_2D_SpriteSheet.png'}

def sha(p): return hashlib.sha256(Path(p).read_bytes()).hexdigest().upper()

def write_once(path, data):
    path.parent.mkdir(parents=True, exist_ok=True)
    if path.exists():
        if path.read_bytes() != data:
            raise SystemExit(f'Refusing to overwrite a different {path}')
        return
    path.write_bytes(data)

face = Image.open(base)
assert face.size == (1152, 704) and face.mode == 'RGB', (face.size, face.mode)
a = np.asarray(face).copy()
before = a.copy()
# Pixel boxes (x0, y0, x1, y1), exclusive ends, in the 1152 x 704 face. scripts/IV/prepare.py
# drew the octagon at layout (37..173, 54..198) and the pickaxe around (81, 348), scale 1.6.
octagon = (40, 70, 300, 335)
pickaxe = (60, 470, 205, 650)
for x0, y0, x1, y1 in (octagon, pickaxe):
    a[y0:y1, x0:x1] = 0
changed = np.any(a != before, axis=2)
ys, xs = np.nonzero(changed)
# Only the two drawings may change: nothing outside the boxes, and both boxes really held ink.
inside = np.zeros_like(changed)
for x0, y0, x1, y1 in (octagon, pickaxe):
    inside[y0:y1, x0:x1] = True
assert not (changed & ~inside).any()
cyan = (before[..., 1] > 150) & (before[..., 0] < 120)
assert cyan[octagon[1]:octagon[3], octagon[0]:octagon[2]].sum() > 1500, 'octagon not found'
assert (before[pickaxe[1]:pickaxe[3], pickaxe[0]:pickaxe[2]].max(2) > 120).sum() > 2000, 'pickaxe not found'
# The separator, the divider, the clock and both labels stay identical.
for x0, y0, x1, y1 in [(60, 440, 1100, 470), (540, 470, 600, 650), (600, 490, 730, 620), (215, 480, 450, 545), (740, 480, 1020, 545)]:
    assert (a[y0:y1, x0:x1] == before[y0:y1, x0:x1]).all()
meta = PngImagePlugin.PngInfo(); meta.add(b'sRGB', b'\0')
tmp = out.with_suffix('.tmp.png'); out.parent.mkdir(parents=True, exist_ok=True)
Image.fromarray(a).save(tmp, optimize=True, pnginfo=meta)
write_once(out, tmp.read_bytes()); tmp.unlink()

record = {'baseline Face.png': sha(base), 'Face.png 0.5.0': sha(out),
          'removed pixels': int(changed.sum()), 'boxes': {'octagon': octagon, 'pickaxe': pickaxe}}
for name, src in sources.items():
    data = src.read_bytes()
    img = Image.open(src)
    assert img.mode == 'RGBA'
    assert img.size == ((512, 512) if name.startswith('D3') else (512, 768)), img.size
    write_once(unity / name, data)
    assert sha(unity / name) == sha(src)
    record[name] = sha(src)
(root / 'logs/V').mkdir(exist_ok=True)
(root / 'logs/V/face.json').write_text(json.dumps(record, indent=1))
print(json.dumps(record, indent=1))
