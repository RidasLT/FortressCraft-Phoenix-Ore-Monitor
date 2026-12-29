"""Writes the table of every automated suite of one check run, straight from its logs. Reads logs only.
python scripts/IVR4/results.py <name> <out.md>      name: rc2, zip, ...
Each row: suite, passed, failed, the plugin the lab loaded. A missing log or an unreadable result stops the script."""
import hashlib, re, sys
from pathlib import Path
root = Path(__file__).resolve().parents[2]; name, out = sys.argv[1], Path(sys.argv[2]); log = root / 'logs/IVR4'
suites = re.findall(r"'([a-z]+:[a-z+]*)'", (root / 'scripts/IVR4/suites.psd1').read_text(encoding='utf-8'))
pkg = root / ('build/IVR4/unpacked' if name == 'zip' else f'build/IVR4/stage/{name}') / 'Ridas.OreMonitor/1/plugin_Ridas.OreMonitor.dll'
sha = hashlib.sha256(pkg.read_bytes()).hexdigest().upper(); rows = []; total = [0, 0]
for s in suites:
    test, part = s.split(':'); idn = '-'.join(x for x in (test, part.replace('+', '-'), name) if x); t = (log / f'{idn}.log').read_text(encoding='utf-8-sig', errors='replace')
    m = re.findall(r'RESULT (\d+) passed, (\d+) failed', t)
    if m: p, f = map(int, m[-1])
    elif re.search(r'^RESULT PASS', t, re.M): p, f = 1, 0
    elif re.search(r'^PASS all 11', t, re.M): p, f = 11, 0
    else: raise SystemExit(f'no result in {idn}.log')
    lab = test not in ('core', 'native', 'identity', 'pingpong', 'pixels'); same = ('plugin sha256=' + sha) in t if lab else None
    if lab and not same: raise SystemExit(f'other plugin in {idn}.log')
    total[0] += p; total[1] += f; rows.append(f"| {s} | {p} | {f} | {'lab player, plugin ' + sha[:12] if lab else 'outside the lab player, plugin file ' + sha[:12] if test in ('core', 'native') else 'analysis of the recordings and pictures'} | logs/IVR4/{idn}.log |")
head = [f'# Automated results · 0.4.0-dev.5 · run "{name}"', '', f'Plugin SHA-256 {sha}. Every suite of scripts/IVR4/suites.psd1, as its log reports it. Written by scripts/IVR4/results.py.', '',
        f'Total: {len(rows)} suites, {total[0]} checks passed, {total[1]} failed.', '', '| Suite | Passed | Failed | Ran on | Log |', '|---|---:|---:|---|---|']
out.write_text('\n'.join(head + rows) + '\n', encoding='utf-8'); print('\n'.join(head[4:5])); sys.exit(1 if total[1] else 0)
