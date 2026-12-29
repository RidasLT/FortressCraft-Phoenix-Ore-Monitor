"""Which of the owner's original files is really heard in each state?
Compares the recorded output of the audio mixer (tests/IVR3/Harness/AudioTest.cs, part "scene") and the samples inside the
loaded clips with assets/audio/*.wav. Usage: audio_identity.py <lab folder> <result.json>"""
import json, sys, wave
from pathlib import Path
import numpy as np

lab, out = Path(sys.argv[1]), Path(sys.argv[2])
FILES = {"SCANNING / ACTIVE": "ZS_Active.wav", "PAUSED": "GS_Paused.wav", "LOW RESOURCE": "RS_LowResource.wav", "DEPLETED": "BS_Depleted.wav"}
WANT = {"Scanning": "ZS_Active.wav", "Active": "ZS_Active.wav", "Paused": "GS_Paused.wav", "LowResource": "RS_LowResource.wav", "Depleted": "BS_Depleted.wav"}
DEV3 = {"Active": .12, "Paused": .30, "LowResource": .375, "Depleted": .45}
RANGE = {"Active": 5, "Paused": 20, "LowResource": 20, "Depleted": 20}

def wav(p):
    with wave.open(str(p)) as w:
        assert w.getsampwidth() == 2 and w.getframerate() == 48000
        return (np.frombuffer(w.readframes(w.getnframes()), "<i2") / 32768).reshape(-1, w.getnchannels()).mean(1)
def match(piece, whole):
    """largest correlation of the piece with any place of the looped file, 1 = the same sound"""
    long = np.tile(whole, 1 + -(-len(piece) // len(whole))); n = 1 << int(np.ceil(np.log2(len(long) + len(piece))))
    dot = np.fft.irfft(np.fft.rfft(long, n) * np.conj(np.fft.rfft(piece, n)), n)[:len(long) - len(piece) + 1]
    energy = np.concatenate([[0], np.cumsum(long ** 2)]); local = energy[len(piece):] - energy[:-len(piece)]
    ok = local > local.max() * 1e-3; r = np.zeros_like(dot); r[ok] = dot[ok] / np.sqrt(local[ok] * (piece ** 2).sum()); k = int(np.abs(r).argmax()); return float(abs(r[k])), k
def a_weight(x):
    f = np.fft.rfftfreq(len(x), 1 / 48000); g = np.maximum(f, 1e-3) ** 2; c = 12194 ** 2
    w = c * g ** 2 / ((g + 20.6 ** 2) * np.sqrt((g + 107.7 ** 2) * (g + 737.9 ** 2)) * (g + c)) * 10 ** .1
    return np.fft.irfft(np.fft.rfft(x) * w, len(x))
db = lambda x: float(10 * np.log10(np.mean(np.square(x)) + 1e-30))

originals = {n: wav(Path("assets/audio") / n) for n in FILES.values()}; result = {"output": {}, "clips": {}, "levels": {}}; good = True
print("Recorded mixer output against the owner's files (correlation, 1 = identical)"); print(" " * 14 + "".join(f"{n:>20s}" for n in originals))
for state, want in WANT.items():
    x = np.fromfile(lab / f"out_{state}.f32", "<f4").reshape(-1, 2).mean(1); start = int(np.argmax(np.abs(x) > 1e-4)) + 480; piece = x[start:start + min(int(.8 * len(originals[want])), 6 * 48000)]  # nearly the whole sound
    row = {n: match(piece, o)[0] for n, o in originals.items()}; best = max(row, key=row.get); others = max(v for n, v in row.items() if n != want); good &= best == want and row[want] > .99 and others < .5
    result["output"][state] = row; print(f"{state:14s}" + "".join(f"{v:20.4f}" for v in row.values()), "OK" if best == want else "WRONG")
print("\nSamples inside the loaded clips against the same files")
for state in DEV3:
    x = np.fromfile(lab / f"clip_{state}.f32", "<f4"); o = originals[WANT[state]]; r, shift = match(x[480: int(.8 * len(x))], o); derived = wav(Path("unity/OreMonitorAssetProject/Assets/Ridas/Audio") / f"RF_{state}.wav"); n = min(len(x), len(derived))
    gain = db(x) - db(o); noise = db(x[:n] - derived[:n]) - db(derived); good &= r > .99 and len(x) == len(o); result["clips"][state] = dict(source=WANT[state], correlation=r, samples=len(x), gain_db=gain, peak_dbfs=float(20 * np.log10(np.abs(x).max())), error_db=noise)
    print(f"{state:14s} {WANT[state]:20s} correlation {r:.5f}, {len(x)} samples (source {len(o)}), level {gain:+.1f} dB against the source, peak {20*np.log10(np.abs(x).max()):.1f} dBFS, difference to the derived file {noise:.0f} dB")
print("\nLoudness as the ear weighs it (A-weighted dBFS in each ear, monitor straight ahead), dev.3 -> dev.4")
ds = [.5, 1, 2, 3, 4, 5, 10, 15]; print(" " * 14 + "".join(f"{d:>14} m" for d in ds))
for state, was in DEV3.items():
    x = np.fromfile(lab / f"clip_{state}.f32", "<f4"); base = db(a_weight(x)) - 3.01; cells = []
    for d in ds:
        g = min(1, (RANGE[state] - d) / (RANGE[state] - .5)); cells.append(None if g <= 0 else (base + 20 * np.log10(g * was), base + 20 * np.log10(g)))
    result["levels"][state] = {str(d): c for d, c in zip(ds, cells)}; print(f"{state:14s}" + "".join(f"{'silent':>16s}" if c is None else f"{c[0]:8.1f}{c[1]:8.1f}" for c in cells))
print("\nRESULT", "PASS: every state plays the owner's own file" if good else "FAIL"); out.write_text(json.dumps(result, indent=1)); sys.exit(not good)
