"""Stage III.R2: Unity-ready derived assets. Originals are only read, never written.

python scripts/R2/derive.py        (PYTHONPATH=build/R2/pylib)
Output: unity/OreMonitorAssetProject/Assets/Ridas/{Textures,Audio,Data} and logs/R2/derived-assets.json
"""
import hashlib, json, struct, sys, wave
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[2]
sys.path[:0] = [str(ROOT / "scripts/R2"), str(ROOT / "scripts")]
from painter_mesh import load                                   # noqa: E402
import finishes as art                                          # noqa: E402  approved Stage I panel artwork

SRC = ROOT / "assets/textures/Ridas_Final"
SPP = ROOT / "assets/experiments/SubstancePainter/Ridas_Final.spp"
OUT = ROOT / "unity/OreMonitorAssetProject/Assets/Ridas"
sha = lambda p: hashlib.sha256(Path(p).read_bytes()).hexdigest().upper()
rel = lambda p: Path(p).resolve().relative_to(ROOT).as_posix()
report = {"textures": [], "constants": {}, "panels": [], "audio": [], "uv": {}}


def textures():
    """Armour and glass maps are byte-exact copies under Unity-friendly names. Flat maps become material constants."""
    d = OUT / "Textures"; d.mkdir(parents=True, exist_ok=True)
    keep = {("Armour atlas", "BaseMap"): "RF_Armour_BaseMap", ("Armour atlas", "MaskMap"): "RF_Armour_MaskMap",
            ("Armour atlas", "Normal"): "RF_Armour_Normal", ("AR cover", "BaseMap"): "RF_Glass_BaseMap", ("AR cover", "MaskMap"): "RF_Glass_MaskMap"}
    for f in sorted(SRC.glob("*.png")):
        slot, kind = f.stem.replace("OreMonitor_OM _ ", "").rsplit("_", 1)
        im = Image.open(f); a = np.asarray(im); lo, hi = a.reshape(-1, a.shape[-1]).min(0).tolist(), a.reshape(-1, a.shape[-1]).max(0).tolist()
        assert im.size == (2048, 2048) and im.mode in ("RGB", "RGBA"), f
        row = {"source": rel(f), "sha256": sha(f), "mode": im.mode, "min": lo, "max": hi}
        if (slot, kind) in keep:
            t = d / (keep[slot, kind] + ".png"); t.write_bytes(f.read_bytes()); assert sha(t) == row["sha256"]
            row["use"] = "byte-exact copy " + rel(t)
        else:
            assert lo == hi, f"{f.name} is not flat, it would have to be used as a texture"
            report["constants"][f"{slot}/{kind}"] = lo; row["use"] = "flat colour, used as a material constant"
        report["textures"].append(row)
    assert len(report["textures"]) == 25


def panel(state, amount, percent, rate, time, label, color, ore):
    """Approved Stage I layout. Changes: operational status text, a DEMO tag, and a black (unlit) background."""
    S = 8; pt = lambda x, y: (round(x * S), round(y * S))
    im = Image.new("RGB", pt(720, 440)); d = ImageDraw.Draw(im)
    white, gray, amber, cyan = (222, 231, 240), (181, 198, 207), (255, 155, 15), (16, 213, 239)

    def tile(word, size, width, limit, bold):
        font = ImageFont.truetype("C:/Windows/Fonts/bahnschrift.ttf", int(size * S)); font.set_variation_by_axes([bold, width])
        b = font.getbbox(word); t = Image.new("L", (b[2] - b[0] + 6, b[3] - b[1] + 6))
        ImageDraw.Draw(t).text((3 - b[0], 3 - b[1]), word, font=font, fill=255)
        return t.resize((int(limit * S), t.height), Image.Resampling.LANCZOS) if t.width > limit * S else t

    def txt(x, y, word, size, col, width=100, limit=999, bold=700, right=False):
        t = tile(word, size, width, limit, bold); tx = int(x * S) - (t.width if right else 0)
        im.paste(col, (tx, int(y * S)), t); return (tx if right else tx + t.width) / S

    line = lambda pts, c, w: d.line([pt(*p) for p in pts], fill=c, width=int(w * S), joint="curve")
    ring = lambda cx, cy, r, c, w: d.ellipse((*pt(cx - r, cy - r), *pt(cx + r, cy + r)), outline=c, width=int(w * S))

    def pick(x, y, k, c):
        f = lambda a, b: pt(x + a * k, y + b * k)
        d.polygon([f(-17, 23), f(-22, 18), f(7, -12), f(12, -6)], fill=c)
        d.polygon([f(*p) for p in [(-13, -19), (-6, -20), (5, -17), (10, -14), (13, -17), (19, -11), (16, -8), (22, 1), (23, 10), (20, 10), (12, 0), (3, -9), (-6, -15), (-13, -17)]], fill=c)

    line([(37, 87), (70, 54), (140, 54), (173, 87), (173, 165), (140, 198), (70, 198), (37, 165), (37, 87)], (25, 233, 200), 2.3)
    im.paste(ore, pt(41, 62), ore)
    name_end = txt(197, 55, "COPPER ORE", 44, amber, 85, 200)
    x = txt(679, 56, label, 40 if len(label) < 10 else 36, color, 83 if len(label) < 10 else 75, 999, right=True)
    assert x - 52 > name_end + 6, (label, x, name_end)
    if state in ("Active", "LowResource"): pick(x - 30, 72, .87, color)
    elif state == "Paused": [d.rectangle((*pt(q, 57), *pt(q + 7, 85)), fill=color) for q in (x - 30, x - 17)]
    else: ring(x - 22, 71, 14, color, 3)
    end = txt(198, 125, amount, 79, white, 92, 280)
    end = txt(end + 12, 150, "/ 365,000", 42, gray, 82, 138, 550)
    assert end < 612, end
    d.rounded_rectangle((*pt(619, 150), *pt(679, 178)), radius=5 * S, outline=gray, width=int(2 * S))
    t = tile("DEMO", 24, 92, 48, 700); im.paste(gray, (int(649 * S - t.width / 2), int(164 * S - t.height / 2)), t)
    bar = 558; d.rounded_rectangle((*pt(46, 228), *pt(bar, 262)), radius=6 * S, outline=tuple(int(v * .49) for v in color), width=S * 2)
    for i in range(20):
        w = (bar - 52) / 20; r = min(1, max(0, percent * .2 - i))
        if r >= .02: d.rounded_rectangle((*pt(49 + w * i, 231), *pt(49 + w * i + (w - 1.6) * r, 259)), radius=2 * S, fill=color)
    txt(578, 227, f"{percent:.1f}%", 43, color, 78, 103)
    line([(45, 284), (679, 284)], (80, 108, 115), 1.5); line([(354, 307), (354, 393)], (103, 121, 131), 1.5)
    pick(81, 348, 1.48, gray); txt(138, 307, "RATE", 30, gray, 90, 122, 560)
    txt(txt(136, 350, rate, 54, cyan, 93, 99) + 8, 361, "/min", 35, (109, 207, 228), 93, 86, 500)
    ring(417, 347, 30, gray, 5); line([(417, 327), (417, 348), (433, 352)], gray, 4)
    txt(466, 307, "TIME REMAINING", 30, gray, 82, 212, 560)
    if time == "∞": d.text(pt(500, 368), time, font=ImageFont.truetype("C:/Windows/Fonts/arialbd.ttf", 90 * S), anchor="mm", fill=amber)
    else: txt(466, 350, time, 52, amber if state != "Depleted" else white, 91, 206)
    im = im.resize((4096, 2048), Image.Resampling.LANCZOS)  # power of two, or Unity keeps it uncompressed. The screen's 0-1 UV restores 720:440.
    t = OUT / f"Textures/RF_Panel_{state}.png"; im.save(t); report["panels"].append({"file": rel(t), "sha256": sha(t), "size": im.size})


def panels():
    ore = art.ore_icon(128 * 4); ore = ore.resize((128 * 8, 128 * 8), Image.Resampling.LANCZOS)
    panel("Active", "248,560", 68.1, "320", "12h 57m", "ACTIVE", (8, 242, 69), ore)
    panel("Paused", "365,000", 100., "0", "∞", "PAUSED", (253, 194, 10), ore)
    panel("LowResource", "18,250", 5., "320", "57 min", "LOW RESOURCE", (253, 30, 28), ore)
    panel("Depleted", "0", 0., "0", "0 min", "DEPLETED", (228, 237, 251), ore)


def loudness(m, sr):
    """ITU-R BS.1770 K-weighted level without gating, mono. Power spectrum times |H|^2, so no per-sample loop."""
    assert sr == 48000
    n = 2 * len(m); z = np.exp(-2j * np.pi * np.arange(n // 2 + 1) / n)
    h = lambda b, a: (b[0] + b[1] * z + b[2] * z * z) / (1 + a[0] * z + a[1] * z * z)
    k = h((1.53512485958697, -2.69169618940638, 1.19839281085285), (-1.69065929318241, .73248077421585)) * h((1., -2., 1.), (-1.99004745483398, .99007225036621))
    p = np.abs(np.fft.rfft(m, n) * k) ** 2; p[1:-1] *= 2
    return -.691 + 10 * np.log10(p.sum() / n / len(m))


def audio():
    """Mono for 3D playback. The continuous loop keeps every sample position, so its verified seam stays intact."""
    d = OUT / "Audio"; d.mkdir(parents=True, exist_ok=True); clips = {}
    for state, name in (("Active", "ZS_Active"), ("Paused", "GS_Paused"), ("LowResource", "RS_LowResource"), ("Depleted", "BS_Depleted")):
        p = ROOT / f"assets/audio/{name}.wav"
        with wave.open(str(p)) as w: sr = w.getframerate(); a = np.frombuffer(w.readframes(w.getnframes()), "<i2").reshape(-1, w.getnchannels()) / 32768.
        m = a.mean(1); clips[state] = (p, sr, m, loudness(m, sr))
    target = np.mean([clips[k][3] for k in ("Paused", "LowResource", "Depleted")])
    for state, (p, sr, m, lufs) in clips.items():
        gain = 1.; note = []
        if state == "Active":
            gain = min(10 ** ((target - lufs) / 20), .89 / np.abs(m).max()); note.append(f"level-matched to the other clips: {20 * np.log10(gain):+.1f} dB")
        else:
            i, o = sr * 3 // 1000, sr * 10 // 1000; m = m.copy(); m[:i] *= np.linspace(0, 1, i); m[-o:] *= np.linspace(1, 0, o); note.append("3 ms fade-in, 10 ms fade-out against edge clicks")
        q = np.clip(np.round(m * gain * 32767), -32768, 32767).astype("<i2"); t = d / f"RF_{state}.wav"
        with wave.open(str(t), "wb") as w: w.setnchannels(1); w.setsampwidth(2); w.setframerate(sr); w.writeframes(q.tobytes())
        report["audio"].append({"source": rel(p), "source_sha256": sha(p), "derived": rel(t), "sha256": sha(t), "seconds": round(len(m) / sr, 3), "source_lufs": round(lufs, 1),
                                "derived_lufs": round(loudness(q / 32768., sr), 1), "peak_dbfs": round(20 * np.log10(np.abs(q).max() / 32768), 1), "processing": "stereo to mono; " + "; ".join(note)})
        print(state, report["audio"][-1]["source_lufs"], "->", report["audio"][-1]["derived_lufs"], "LUFS peak", report["audio"][-1]["peak_dbfs"], note)


def uv():
    """The owner's real UV layout, per triangle corner, in device space (x right, y up, z out of the screen, metres)."""
    mesh, _, _ = load(SPP); d = OUT / "Data"; d.mkdir(parents=True, exist_ok=True); blob = struct.pack("<4sI", b"RFUV", len(mesh))
    for n, m in mesh.items():
        P = (m["pos"][m["idx"]] * .49 + [0, 0, .081]).astype("<f4"); U = m["uv"][m["idx"]].astype("<f4")
        blob += struct.pack("<I", len(n)) + n.encode() + struct.pack("<I", len(P)) + np.concatenate([P, U], -1).astype("<f4").tobytes()
    t = d / "PainterUV.bytes"; t.write_bytes(blob)
    report["uv"] = {"source": rel(SPP), "source_sha256": sha(SPP), "derived": rel(t), "sha256": sha(t), "triangles": int(sum(len(m["idx"]) for m in mesh.values()))}
    assert report["uv"]["triangles"] == 23398


if __name__ == "__main__":
    before = {p: sha(p) for p in [*SRC.glob("*"), SPP, *(ROOT / "assets/audio").glob("*.wav")]}
    textures(); panels(); audio(); uv()
    assert all(sha(p) == h for p, h in before.items()), "an original changed"
    report["originals_unchanged"] = len(before)
    (ROOT / "logs/R2/derived-assets.json").write_text(json.dumps(report, indent=1, ensure_ascii=False), encoding="utf-8")
    print("constants", report["constants"]); print("originals unchanged:", len(before), "uv", report["uv"]["triangles"], "triangles")
