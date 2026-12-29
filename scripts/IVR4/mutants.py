"""Can the tests fail at all? Breaks one line in a copy of the source, builds it and runs the test that has to notice.
usage: python scripts/IVR4/mutants.py <label> [name ...]     logs: logs/IVR4/mutant-<label>-<name>.log, table: logs/IVR4/mutants-<label>.txt"""
import os, re, shutil, subprocess, sys
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path
root = Path(__file__).resolve().parents[2]
game = Path(r'X:\Steam\steamapps\common\FortressCraft  Phoenix')
bundle = root / 'build/IVR4/runtime/oremonitor_assets'
# name: file, line as it is, line as it is broken, test, part
M = {
    'rate-not-required': ('Mining.cs', 'r.Quality==Quality.Complete && r.Baseline>0 && OreCatalog.Key(r.Kind)!=null && r.Eta!="---"', 'r.Valid && r.Baseline>0 && OreCatalog.Key(r.Kind)!=null', 'scene', 'start'),
    'lamps-before-screen': ('OreMonitorScene.cs', 'if(map==null && v.Screen!=null && !woke) { Use(v.Screen,clock); return; }', 'if(map==null && v.Screen!=null && !woke) { Use(v.Screen,clock); map=v.Screen; }', 'scene', 'crowd'),
    'renderer-stays-on': ('OreMonitorScene.cs', 'v.Hide(assets); Voice(', 'Voice(', 'scene', 'walk'),
    'red-blinks-at-500-ms': ('OreMonitorSettings.cs', 'LowBlink = .6', 'LowBlink = .5', 'scene', 'lamps'),
    'breathing-down-to-60': ('OreMonitorSettings.cs', 'BreathLow = .4', 'BreathLow = .6', 'scene', 'lamps'),
    'dark-phase-in-depleted': ('Lamps.cs', 'DepletedBlink) ? Lamp.White : Lamp.Red', 'DepletedBlink) ? Lamp.White : Lamp.Dark', 'scene', 'lamps'),
    'active-at-half-volume': ('OreMonitorSettings.cs', '5f,  0f, 1f)', '5f,  0f, .5f)', 'audio', 'curve'),
    'two-clips-swapped': ('OreMonitorAssets.cs', '("Audio_" + state)', '("Audio_" + (i==1 ? "LowResource" : i==2 ? "Paused" : state))', 'audio', 'scene'),
    'alarms-in-one-instant': ('OreMonitorSettings.cs', 'SignalGap = .35f', 'SignalGap = 0f', 'audio', 'crowd'),
    'fade-too-weak': ('OreMonitorSettings.cs', 'DisplayFadePower = 2f', 'DisplayFadePower = 1f', 'view', 'std'),
    'rate-lost-after-a-trip': ('OreMonitorScene.cs', 'device.Checkpoint,boot.Pace)', 'device.Checkpoint)', 'scene', 'trip'),
    'old-rate-not-verified': ('Survey.cs', 'Math.Abs(lost-due)<=old.Rate/2+due*.005', 'lost>=0', 'core', ''),
    'no-sleep-from-35-m': ('Survey.cs', 'distance<OreMonitorSettings.DisplayDarkFrom?5:0', 'distance<999?5:0', 'core', ''),
    'pause-counts-as-work': ('Mining.cs', 'if(paused) still+=time-last;', 'if(paused) still+=0;', 'core', ''),
    'white-lamps-while-a-large-deposit-is-read': ('OreMonitorScene.cs', 'if(r.Quality==Quality.Finding) v.Trust=clock+KeepLamps;', '', 'scene', 'giants'),
    'dark-lamps-while-a-saved-deposit-is-read': ('Survey.cs', 'Present(saved.Lost?Quality.Unknown:Quality.Finding);', 'Present(saved.Lost?Quality.Unknown:Ready?Quality.Stale:Quality.Finding);', 'scene', 'giants'),
    'machines-unwatched-during-a-long-pass': ('Survey.cs', 'cursor==0 && now>=Next) return false;', 'now>=Next) return false;', 'core', ''),
    'long-pass-counts-as-silence': ('Survey.cs', 'if(cursor>0) maxGap+=now-read;', '', 'core', ''),
    'rate-needs-exactly-30-s': ('Deposit.cs', 'Shortest=29.6, Longest=30.6', 'Shortest=30, Longest=30', 'core', ''),
    'no-drift-after-hours': ('Survey.cs', 'old.Rate/2+due*.005', 'old.Rate/2', 'core', ''),
    'clock-waits-for-the-picture': ('OreMonitorMod.cs', 'work.Frame(Time.unscaledTimeAsDouble', 'work.Frame(Time.timeAsDouble', 'core', ''),
    'stalled-picture-counts-as-silence': ('Survey.cs', 'if(still>0) site.Excuse(still);', '', 'core', ''),
    'emission-4-times': ('OreMonitorSettings.cs', 'LedEmission = 5f', 'LedEmission = 4f', 'core', ''),
    # IV.R4
    'resuming-shown-as-active': ('Deposit.cs', 'Working ? OreMonitorState.Resuming', 'Working ? OreMonitorState.Active', 'led', 'paths'),
    'resuming-green-breathes': ('Lamps.cs', 'Lamp.White : Lamp.SteadyGreen', 'Lamp.White : Lamp.Green', 'led', 'side'),
    'resuming-blinks-at-500-ms': ('OreMonitorSettings.cs', 'ResumeBlink = .25', 'ResumeBlink = .5', 'scene', 'lamps'),
    'off-phase-glows-faintly': ('OreMonitorAssets.cs', 'if ((Lamp)i == Lamp.Dark) { lamps[i][n].SetColor(Emissive, Color.black); lamps[i][n].SetTexture("_EmissiveColorMap", Texture2D.blackTexture); }', 'if ((Lamp)i == Lamp.Dark) lamps[i][n].SetColor(Emissive, new Color(.002f, .002f, .002f));', 'led', 'off'),
    'forward-loop-instead-of-ping-pong': ('OreMonitorAssets.cs', 'if (loop) Clips[(int)OreMonitorState.Active] = loop;', '', 'audio', 'loop'),
    'empty-deposit-flashes-dark': ('OreMonitorScene.cs', 'if(clock-v.StaleSince<KeepStale) r=v.Shown;', '', 'led', 'paths'),
}
def build(name):
    file, good, bad, *_ = M[name]; d = root / 'build/IVR4/mutants' / name
    if d.exists(): shutil.rmtree(d)
    shutil.copytree(root / 'src', d / 'src', ignore=shutil.ignore_patterns('obj', 'bin'))
    f = d / 'src' / file; s = f.read_bytes().decode('utf-8'); assert s.count(good) == 1, (name, s.count(good)); f.write_bytes(s.replace(good, bad).encode('utf-8'))
    r = subprocess.run(['dotnet', 'build', str(d / 'src/OreMonitor.csproj'), '-c', 'Release', '-v', 'q', '-nologo'], capture_output=True, text=True, cwd=root); assert r.returncode == 0, (name, r.stdout[-600:])
    dll = d / 'build/IVR4/plugin/Ridas.OreMonitor.dll'; (d / 'harness').mkdir()  # the lab refuses a plugin that differs from the one beside the harness
    for f in (root / 'build/IVR4/harness/OreMonitorHarness.dll', dll): shutil.copy(f, d / 'harness')
    return dll
def run(name, dll, label):
    *_, test, part = M[name]; log = root / f'logs/IVR4/mutant-{label}-{name}.log'; assert not log.exists(), log
    if test == 'core':
        r = subprocess.run([str(root / 'build/IVR4/core/Release/net10.0/Core.exe'), str(dll), str(game / 'FortressCraftPhoenix_Data/Managed')], capture_output=True, text=True, cwd=root); log.write_text(r.stdout + r.stderr, encoding='utf-8')
    else:
        extra = f"'-labPlugin','\"{dll}\"','-labBundle','\"{bundle}\"','-labPart','{part}'"
        subprocess.run(['pwsh', '-NoProfile', '-Command', f"& ./scripts/IVR4/lab.ps1 -Test {test} -Log mutant-{label}-{name} -TimeoutSec 170 -Harness build/IVR4/mutants/{name}/harness -Extra @({extra})"], capture_output=True, text=True, cwd=root)
    text = log.read_text(encoding='utf-8', errors='replace')
    if (test, part) == ('audio', 'scene'):  # what is heard is compared with the owner's files after the lab
        r = subprocess.run([sys.executable, 'scripts/IVR4/audio_identity.py', str(log.with_suffix('')), str(log.with_suffix('.json'))], capture_output=True, text=True, encoding='utf-8', cwd=root, env={**os.environ, 'PYTHONPATH': str(root / 'build/R2/pylib'), 'PYTHONIOENCODING': 'utf-8'}); assert 'RESULT' in r.stdout, r.stderr[-400:]
        text += '\n'.join('FAIL ' + l for l in r.stdout.splitlines() if 'WRONG' in l or l.startswith('RESULT FAIL'))
    fails = [l.split('FAIL ', 1)[1].strip() for l in text.splitlines() if re.search(r'(^|LAB )FAIL ', l)]; total = re.findall(r'RESULT (\d+) passed, (\d+) failed', text)
    return name, test, part, total[-1] if total else None, fails
if __name__ == '__main__':
    label, names = sys.argv[1], sys.argv[2:] or list(M); dlls = {n: build(n) for n in names}
    with ThreadPoolExecutor(5) as pool: rows = list(pool.map(lambda n: run(n, dlls[n], label), names))
    out = []; missed = 0
    for name, test, part, total, fails in rows:
        ok = len(fails) > 0; missed += not ok
        out.append(f"{'CAUGHT' if ok else 'MISSED'} {name}: {test} {part} {total[0] + ' passed, ' + total[1] + ' failed' if total else 'stopped with an exception'}"); out += ['    ' + f[:230] for f in fails[:3]]
    out.append(f'RESULT {len(rows) - missed} caught, {missed} missed'); text = '\n'.join(out); (root / f'logs/IVR4/mutants-{label}.txt').write_text(text + '\n', encoding='utf-8'); print(text); sys.exit(missed)
