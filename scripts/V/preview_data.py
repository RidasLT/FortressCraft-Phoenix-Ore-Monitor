"""Build offline LCD samples for the design review, using Atlas.Paint's CPU layout.

These are illustrative readings before Unity lighting, post-processing or motion.
No fixed artwork, fonts, game resources or release files are regenerated.
"""
import base64
from decimal import Decimal
import hashlib
import io
import json
import math
from pathlib import Path
import struct

import numpy as np
from PIL import Image


ROOT = Path(__file__).resolve().parents[2]
LCD = ROOT / "build/V/baseline/Ridas.OreMonitor/1/OreMonitor"
ICONS = ROOT / "assets/icons/ores/runtime/256"
OUT = ROOT / "build/V/preview_data.json"
GRAY, AMBER, WHITE, CYAN = (181, 198, 207), (255, 155, 15), (222, 231, 240), (16, 213, 239)
GREEN = (57, 255, 20)  # LCD colours from OreMonitorSettings.States, independent of the strips
SAMPLES = {
    # state: (ore, remaining, baseline, loss/min, readout colour)
    "SCANNING":     ("Copper", None, None, None, WHITE),
    "ACTIVE":       ("Copper", 248560, 365000, 320, GREEN),
    "PAUSED":       ("Copper", 248560, 365000, 0, (253, 194, 10)),
    "RESUMING":     ("Copper", 248400, 365000, None, GREEN),
    "LOW RESOURCE": ("Iron", 18250, 365000, 320, (253, 30, 28)),
    "DEPLETED":     ("Iron", 0, 365000, 0, (228, 237, 251)),
}


def checked(path, expected):
    data = path.read_bytes()
    if hashlib.sha256(data).hexdigest().upper() != expected:
        raise ValueError(f"Baseline asset changed: {path}")
    return io.BytesIO(data)


def masks():
    stream = checked(LCD / "Marks.bin", "0713BA8136411344C1570F57A8401E5798F536D1704CC4B3E700B68A159BD3DB")
    result = {}
    while length := stream.read(1):
        # All keys in the dev.5 BinaryWriter file have single-byte length prefixes.
        assert length[0] < 128
        key = stream.read(length[0]).decode("utf-8")
        w, h = struct.unpack("<HH", stream.read(4))
        assert key not in result
        result[key] = np.frombuffer(stream.read(w * h), np.uint8).reshape(h, w)
    return result


def u(v):
    return (v * 8 + 2) // 5


def example(ore, quantity, baseline, rate):
    # The fixture uses whole rates and quantities. As in Reading.Eta, round up
    # to the next minute before splitting hours and minutes.
    eta = "---"
    if quantity == 0:
        eta = "0 min"
    elif rate == 0:
        eta = "∞"
    elif rate is not None:
        minutes = math.ceil(quantity / rate)
        eta = f"{minutes // 60}h {minutes % 60:02d}m"
    return dict(ore=ore.upper() + " ORE", quantity=quantity, baseline=baseline, lossPerMin=rate,
                amount="--- ---" if quantity is None else f"{quantity:,}",
                base="--- ---" if baseline is None else f"{baseline:,}",
                percent="---%" if baseline is None else f"{Decimal(100 * quantity) / baseline:.2f}%",
                rate="---" if rate is None else f"{rate:,}", eta=eta)


def paint(face, marks, icons, state):
    ore, quantity, baseline, rate, ink = SAMPLES[state]
    reading = example(ore, quantity, baseline, rate)
    pixels = face.copy()
    occupied = np.zeros(face.shape[:2], dtype=bool)

    def stamp(key, x, y, w, h, colour):
        mask = marks[key]
        js = np.arange(h) * mask.shape[0] // h
        step = (mask.shape[1] << 16) // w
        ns = (np.arange(w) * step) >> 16
        alpha = mask[js[:, None], ns]
        region = pixels[y:y + h, x:x + w]
        assert region.shape == (h, w, 3)
        used = occupied[y:y + h, x:x + w]
        draw = alpha != 0
        assert not used[draw].any(), (state, key, "glyph overlap")
        used[draw] = True
        region[draw] = alpha[draw, None].astype(np.uint16) * np.asarray(colour, np.uint16) // 255

    def label(key, x, y, colour, right=False):
        h, w = marks[key].shape
        stamp(key, u(x) - (w if right else 0), u(y), w, h, colour)

    def text(value, x, y, height, limit, colour):
        if value == "∞":
            label(value, x, y, colour)
            return
        h = u(height)
        scale = min(h / 117.0, u(limit) / sum(marks[c].shape[1] for c in value))
        used = 0
        for c in value:
            left = int(used * scale)
            used += marks[c].shape[1]
            stamp(c, u(x) + left, u(y), int(used * scale) - left, h, colour)

    # Pillow and the mask rows both use a top-left origin. Atlas.Row inverts
    # the memory order for Unity, an inversion which cancels on PNG export.
    sample = (np.arange(204) * 256 + 102) // 204
    rgba = icons[ore][sample[:, None], sample].astype(np.uint32)
    alpha = rgba[:, :, 3:]
    patch = np.s_[u(62):u(62) + 204, u(41):u(41) + 204]
    pixels[patch] = (rgba[:, :, :3] * alpha + face[patch] * (255 - alpha)) // 255
    occupied[patch] = True
    label(reading["ore"], 197, 55, AMBER)
    label(state, 679, 56, ink, True)
    text(reading["amount"], 197, 116, 80, 274, WHITE)
    label("BASE", 494, 111, GRAY)
    text(reading["base"], 493, 138, 47, 186, GRAY)
    text(reading["percent"], 573, 218, 49, 108, ink)

    # Exact outer border, internal gaps and fractional fill from Atlas.Bar.
    pct = 0.0 if not baseline else quantity * 100.0 / baseline
    assert 0 <= pct <= 100
    y, x = np.ogrid[u(228):u(262), u(46):u(558)]
    border = (y < u(230)) | (y >= u(260)) | (x < u(48)) | (x >= u(556))
    fill = (x >= u(49)) & (x < u(555)) & (x - u(49) < pct * 8.096) & (((x - u(49)) * 20) % 810 < 749)
    bar = pixels[u(228):u(262), u(46):u(558)]
    bar[border] = np.asarray(ink) * 100 // 255
    bar[~border & fill] = ink
    text(reading["rate"], 136, 341, 56, 196, CYAN)
    text(reading["eta"], 466, 341, 54, 211, WHITE if state == "DEPLETED" else AMBER)
    for left, right in [(40, 130), (382, 452)]:
        fixed = np.s_[u(300):u(400), u(left):u(right)]
        assert np.array_equal(pixels[fixed], face[fixed]), "pickaxe or clock changed"
    data = io.BytesIO()
    Image.fromarray(pixels).save(data, format="PNG", compress_level=9)
    assert np.array_equal(np.asarray(Image.open(data)), pixels)
    return "data:image/png;base64," + base64.b64encode(data.getvalue()).decode("ascii"), reading


def main():
    face = np.asarray(Image.open(checked(LCD / "Face.png", "F3C816A5F65072E6E74480C875DF5944D1BE90E23436D1561461CEFDEC923270")).convert("RGB"))
    assert face.shape == (704, 1152, 3)
    marks = masks()
    icons = {}
    for name, digest in [
        ("Copper", "ABBC2D569A038DDC7AFD0F9F540F799E2137AC1EB21D95C5943890306958C9A9"),
        ("Iron", "EDD9384A4719D8F19F2FC12C7634C8EA019D0CE3A14F3EFE671BA69D6D6C8782"),
    ]:
        icons[name] = np.asarray(Image.open(checked(ICONS / f"{name}.png", digest)))
        assert icons[name].shape == (256, 256, 4)
    result = {}
    readings = {}
    for state in SAMPLES:
        result[state], readings[state] = paint(face, marks, icons, state)
    result["readings"] = readings
    OUT.write_text(json.dumps(result, ensure_ascii=False, separators=(",", ":")), encoding="utf-8")
    print(json.dumps(readings, ensure_ascii=True, indent=2))
    print(f"{OUT} ({OUT.stat().st_size:,} bytes)")


if __name__ == "__main__":
    main()
