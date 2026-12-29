"""Summarises the alternating MatrixTest runs of scripts/V/pairs.ps1. Reads logs only.
usage: python scripts/V/pairs.py <label> <out.md>"""
import re, statistics, sys
from pathlib import Path
root = Path(__file__).resolve().parents[2]
label, out = sys.argv[1], Path(sys.argv[2])
rows = {}
for log in sorted((root / 'logs/V').glob(f'matrix-pair-{label}-*.log')):
    version = log.stem.split('-')[-2]
    text = log.read_text(encoding='utf-8', errors='replace')
    if not re.search(r'RESULT \d+ passed, 0 failed', text):
        raise SystemExit(f'not passed: {log.name}')
    for m in re.finditer(r'LAB MATRIX n=(\d+) z=(\d+) cpuMeanUs=([\d.]+) cpuMedianUs=([\d.]+) cpuP95Us=([\d.]+) syncMedianMs=([\d.]+) syncP95Ms=([\d.]+) resident=(-?\d+) dedicated=(-?\d+)', text):
        n, z = int(m[1]), int(m[2])
        rows.setdefault((n, z), {}).setdefault(version, []).append(tuple(float(m[i]) for i in (3, 4, 6, 7, 8, 9)))
lines = [f'# Matrix pairs "{label}": 0.4.0-dev.5 against 0.5.0', '',
         'MEASURED in the release lab player, 3840x2160, GPU Resident Drawer, the game grading. Mean of the runs of each version (order dev5, 0.5.0, 0.5.0, dev5).',
         'cpu = Ore Monitor scene update on the main thread, sync = update + CPU and GPU rendering + 1 px readback (the whole frame).', '',
         '| Monitors | Eye m | cpu mean µs dev5 | cpu mean µs 0.5.0 | sync median ms dev5 | sync median ms 0.5.0 | difference ms | sync p95 ms dev5 | sync p95 ms 0.5.0 | working set MB dev5 | working set MB 0.5.0 |',
         '|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|']
mean = lambda xs, i: statistics.fmean(x[i] for x in xs)
for (n, z), v in sorted(rows.items()):
    a, b = v.get('dev5', []), v.get('v050', [])
    if not a or not b:
        raise SystemExit(f'missing runs for n={n} z={z}')
    lines.append(f'| {n} | {z} | {mean(a,0):.1f} | {mean(b,0):.1f} | {mean(a,2):.3f} | {mean(b,2):.3f} | {mean(b,2)-mean(a,2):+.3f} | {mean(a,3):.3f} | {mean(b,3):.3f} | {mean(a,4)/2**20:.0f} | {mean(b,4)/2**20:.0f} |')
out.write_text('\n'.join(lines) + '\n', encoding='utf-8')
print('\n'.join(lines))
