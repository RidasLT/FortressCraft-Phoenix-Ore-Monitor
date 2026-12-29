"""Collects the final lab pictures in assets/renders/unity/dev.5 and proves that none is blank. The full-size originals stay in logs/R2/dev5-*."""
import hashlib, json
from concurrent.futures import ThreadPoolExecutor
import numpy as np
from pathlib import Path
from PIL import Image
R = Path(__file__).resolve().parents[2]; L = R / "logs/R2"; out = R / "assets/renders/unity/dev.5"; out.mkdir(parents=True, exist_ok=True); report = {}
def save(name, im, src, how):
    p = out / name; im.save(p); a = np.asarray(im)[::3, ::3]; colours = len(np.unique(a.reshape(-1, 3) @ np.array([65536, 256, 1]))); std = float(a.std())
    assert std > 5 and colours > 300, f"{name} looks blank: std {std:.1f}, {colours} colours"
    report[name] = dict(source=[str(Path(s).relative_to(R)).replace("\\", "/") for s in src], how=how, size=im.size, colours=colours, std=round(std, 1), mean=round(float(a.mean()), 1), sha256=hashlib.sha256(p.read_bytes()).hexdigest())
def one(name, src, box=None, width=None):
    im = Image.open(src).convert("RGB"); how = "original"
    if box: w, h = im.size; cw, ch = round(w * box), round(h * box); im = im.crop(((w - cw) // 2, (h - ch) // 2, (w + cw) // 2, (h + ch) // 2)); how = f"middle {box:.0%}"
    if width and im.width > width: im = im.resize((width, round(im.height * width / im.width)), Image.LANCZOS); how += f", scaled to {width} px"
    save(name, im, [src], how)
def strip(name, files, w, h):  # unscaled cut-outs side by side, one picture pixel is one 4K screen pixel
    o = Image.new("RGB", (w * len(files) + 8 * (len(files) - 1), h), (90, 94, 98))
    for i, f in enumerate(files): im = Image.open(f).convert("RGB"); x, y = (im.width - w) // 2, (im.height - h) // 2; o.paste(im.crop((x, y, x + w, y + h)), (i * (w + 8), 0))
    save(name, o, files, "1:1 cut-outs of 4K frames")
def pair(name):  # the owner's untouched files in Blender on the very background of the Unity picture, to lay one over the other
    b, u = (Image.open(L / f).convert("RGBA") for f in (f"reference/blender_{name}.png", f"dev5-look/compare_{name}.png"))
    base = Image.new("RGBA", b.size, u.getpixel((5, 5))); base.alpha_composite(b)
    save(f"design_{name}_blender.png", base.convert("RGB"), [L / f"reference/blender_{name}.png"], "on the background of its Unity counterpart"); save(f"design_{name}_unity.png", u.convert("RGB"), [L / f"dev5-look/compare_{name}.png"], "original")
pool = ThreadPoolExecutor(8); jobs = []; now = one, strip
def one(*a, **k): jobs.append(pool.submit(now[0], *a, **k))
def strip(*a): jobs.append(pool.submit(now[1], *a))
for n in ("01_front_perspective", "02_side_profile", "03_rear", "04_display_closeup", "05_state_Active", "06_state_Paused", "07_state_LowResource", "08_state_Depleted", "09_on_ore_block", "10_on_ore_front", "11_dark_cave"): one(n.lower() + ".png", L / f"dev5-look/{n}.png")
for f in ("top", "bottom", "front", "back", "left", "right"): one(f"face_{f}.png", L / f"dev5-mount/face_{f}.png")
one("contact_edge.png", L / "dev5-mount/contact_edge.png")
far = ("05", "10", "20", "30", "40")
for d in far: one(f"distance_{d}m.png", L / f"dev5-fade/d{d}_panel.png", width=1600)
strip("distance_player_view.png", [L / f"dev5-fade/d{d}_fov80.png" for d in far], 480, 360)
strip("distance_zoom_view.png", [L / f"dev5-fade/d{d}_fov20.png" for d in far], 640, 480)
# the game lowers its render resolution: 30 m through a long lens, full resolution, 32 % with the shader before the correction, 32 % now
strip("scaled_30m.png", [L / "dev5-scale/tele_30_0100.png", L / "dev5-scale-red/tele_30_3032.png", L / "dev5-scale/tele_30_3032.png"], 640, 480)
strip("scaled_2m.png", [L / f"dev5-scale/read_200_{n}.png" for n in ("1100", "3032", "4023")], 720, 560)
one("headlamp_standing.png", L / "dev5-lamp/stand_medium_120.png", .62, 1600); one("headlamp_reflection.png", L / "dev5-lamp/mirror_medium_120.png", .62, 1600)
one("wall_100.png", L / "dev5-perf/wall_drawer.png", .92, 2400); one("compare_blender_unity.png", L / "reference/compare.png")
one("cause_dev4_drawer_off.png", L / "drawer/dev4_player_drawerOFF.png"); one("cause_dev4_drawer_on.png", L / "drawer/dev4_player_drawerON.png"); one("cause_dev5_drawer_on.png", L / "dev5-drawer/x_drawerON.png")
jobs += [pool.submit(pair, n) for n in ("front", "face", "rear")]
[j.result() for j in jobs]; report = dict(sorted(report.items()))
(L / "evidence.json").write_text(json.dumps(report, indent=1), encoding="utf-8")
print(len(report), "pictures,", round(sum((out / n).stat().st_size for n in report) / 1e6, 1), "MB, lowest contrast", min((v["std"], k) for k, v in report.items()), "fewest colours", min((v["colours"], k) for k, v in report.items()))
