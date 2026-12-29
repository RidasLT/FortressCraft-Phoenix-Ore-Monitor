"""ACTIVE ping-pong loop, IV.R4. Reads files only, writes nothing but its own result file.
1. The joints of the loop as built by OreMonitorAssets.PingPong (forward 0..n-1, then backward n-2..1, then forward again):
   the sample steps and the curvature at the two turns against the body of the sound, and against the forward loop of dev.4.
2. The mixer output recorded by the lab (tests/IVR4/Harness/AudioTest.cs, part "loop", out_loop.f32, 34 s while ACTIVE plays):
   block by block, where in the loop the sound is; the place has to advance with the clock, without a jump, a restart or a gap,
   across both turns.
Usage: pingpong.py <lab folder of audio-loop> <result.json>"""
import json, sys, wave
from pathlib import Path
import numpy as np

lab, out = Path(sys.argv[1]), Path(sys.argv[2])
def wav(p):
    with wave.open(str(p)) as w:
        assert w.getsampwidth() == 2 and w.getframerate() == 48000
        return (np.frombuffer(w.readframes(w.getnframes()), "<i2") / 32768).reshape(-1, w.getnchannels()).mean(1)
pp = lambda x: np.concatenate([x, x[-2:0:-1]])
derived = wav(Path("unity/OreMonitorAssetProject/Assets/Ridas/Audio/RF_Active.wav")); original = wav(Path("assets/audio/ZS_Active.wav"))
n = len(derived); loop = pp(derived); N = len(loop); result = {"samples": {"forward": n, "pingpong": N}}; good = N == 2 * n - 2

def joint(x, at, k=3):
    """largest first and second difference of the looped signal x within k samples of position at"""
    i = (np.arange(at - k, at + k + 2)) % len(x); s = x[i]; return float(np.abs(np.diff(s)).max()), float(np.abs(np.diff(s, 2)).max())
d1, d2 = np.abs(np.diff(loop)), np.abs(np.diff(loop, 2)); body = {"step_median": float(np.median(d1)), "step_p999": float(np.percentile(d1, 99.9)), "curve_median": float(np.median(d2)), "curve_p999": float(np.percentile(d2, 99.9))}
far, start = joint(loop, n - 1), joint(loop, 0); fwd = joint(derived, 0)
result["joints"] = {"body": body, "far_end": far, "start": start, "forward_loop_of_dev4": fwd}
print(f"Body of the sound: step median {body['step_median']:.4f}, 99.9 % {body['step_p999']:.4f}; curvature median {body['curve_median']:.4f}, 99.9 % {body['curve_p999']:.4f}")
for name, (s1, s2) in [("ping-pong far end (sample n-1)", far), ("ping-pong start (sample 0)", start), ("dev.4 forward loop, last -> first", fwd)]:
    print(f"{name:36s} largest step {s1:.4f} ({s1 / body['step_median']:.1f} x median), largest curvature {s2:.4f} ({s2 / body['curve_median']:.1f} x median)")
# a turn may not step further than the body does at its 99.9th percentile: nothing there that the sound itself does not do anyway
turns_ok = max(far[0], start[0]) <= body["step_p999"] and max(far[1], start[1]) <= body["curve_p999"]; good &= turns_ok
print("turns as smooth as the sound itself:", turns_ok)
# the original stays as it is: the derived file is still the owner's sound, sample for sample in its own place
r = float(np.dot(derived, original) / np.sqrt(np.dot(derived, derived) * np.dot(original, original))); result["derived_vs_original_correlation"] = r; good &= r > .999
print(f"RF_Active.wav against ZS_Active.wav: correlation {r:.6f}, {len(derived)} and {len(original)} samples")

# 2. the recording
rec = np.fromfile(lab / "out_loop.f32", "<f4").reshape(-1, 2).mean(1); B = 4800  # 0.1 s blocks
first = int(np.argmax(np.abs(rec) > 1e-5)); rec = rec[first:]; blocks = len(rec) // B
size = 1 << int(np.ceil(np.log2(N + B))); L = np.fft.rfft(np.concatenate([loop, loop[:B]]), size)
energy = np.concatenate([[0], np.cumsum(np.concatenate([loop, loop[:B]]) ** 2)]); local = energy[B:B + N] - energy[:N]
places, quality, gains = [], [], []
for b in range(blocks):
    piece = rec[b * B:(b + 1) * B]; dot = np.fft.irfft(L * np.conj(np.fft.rfft(piece, size)), size)[:N]
    c = dot / np.sqrt(np.maximum(local, 1e-20) * max((piece ** 2).sum(), 1e-20)); k = int(c.argmax()); places.append(k); quality.append(float(c[k])); gains.append(float(dot[k] / max(local[k], 1e-20)))
places = np.array(places); step = (np.diff(places) % N); jumps = int(np.count_nonzero(step != B)); turns = [b for b in range(1, blocks) if (places[b - 1] < n - 1 <= places[b]) or (places[b] < places[b - 1])]
# Every block found where the clock says, the sound equal to the loop at one steady level: no restart, no gap, no doubled voice
level = np.array(gains); steady = float(level.std() / level.mean()) if level.mean() > 0 else 1.0
result["recording"] = {"seconds": len(rec) / 48000, "blocks": blocks, "worst_correlation": float(min(quality)), "jumps": jumps, "level_spread": steady,
                       "turns_at_s": [round(b * B / 48000, 2) for b in turns], "first_place": int(places[0])}
print(f"\nRecording: {len(rec) / 48000:.1f} s in {blocks} blocks of 0.1 s; worst match with the loop {min(quality):.5f}; blocks not where the clock says {jumps}; level spread {steady * 100:.3f} %")
print("turns passed at", ", ".join(f"{b * B / 48000:.1f} s" for b in turns), f"(loop entered at sample {places[0]})")
rec_ok = min(quality) > .999 and jumps == 0 and steady < .005 and len(turns) >= 2; good &= rec_ok
# the output around each turn, sample by sample, against its body
rd1 = np.abs(np.diff(rec)); med = float(np.median(rd1)); p999 = float(np.percentile(rd1, 99.9)); at = []
for b in range(1, blocks):
    a, z = int(places[b - 1]), int(places[b])
    for t in (n - 1, 0):
        off = (t - a) % N
        if off < B: i = (b - 1) * B + off; at.append(float(rd1[max(0, i - 3):i + 4].max()))
result["recording"]["turn_steps"] = at; result["recording"]["step_median"] = med; result["recording"]["step_p999"] = p999
print(f"recorded output: step median {med:.5f}, 99.9 % {p999:.5f}; largest step within 3 samples of each turn " + ", ".join(f"{v:.5f}" for v in at))
good &= len(at) >= 2 and max(at) <= p999
print("\nRESULT", "PASS: ping-pong loop without gap, click, restart or jump" if good else "FAIL"); out.write_text(json.dumps(result, indent=1)); sys.exit(not good)
