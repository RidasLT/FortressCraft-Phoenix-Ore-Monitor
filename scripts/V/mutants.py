"""Can the tests fail at all? Breaks one line in a copy of the source, builds it and runs the test that has to notice.
usage: python scripts/V/mutants.py <label> [name ...]     logs: logs/V/mutant-<label>-<name>.log, table: logs/V/mutants-<label>.txt"""
import os, re, shutil, subprocess, sys
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path
root = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(root / 'build/R2/pylib'))  # project-local NumPy and Pillow, as check.ps1; nothing installed
game = Path(r'X:\Steam\steamapps\common\FortressCraft  Phoenix')
bundle = root / 'build/V/unpacked/Ridas.OreMonitor/1/OreMonitor/oremonitor_assets'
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
    # Stage V: a 4 s hold would reintroduce PAUSED during the tested 5 and 7 s interruptions.
    'stop-confirmation-too-short': ('Mining.cs', 'StopConfirmation=8', 'StopConfirmation=4', 'core', ''),
    # Stage V, D3 ring, G1 drill and the red LED.
    'ring-turns-anticlockwise': ('Screen.cs', 'double t=clock/OreMonitorSettings.RingRevolution%1;', 'double t=-clock/OreMonitorSettings.RingRevolution%1;', 'motion', ''),
    'drill-turns-without-extraction': ('Screen.cs', 'internal static bool Drilling(Reading r) => r.Extracting &&', 'internal static bool Drilling(Reading r) => r.Valid &&', 'motion', ''),
    'red-led-without-tone-blue': ('OreMonitorSettings.cs', 'new OreMonitorLampSettings(0xFF0000,0x1C0000,1.375f,.069f),', 'new OreMonitorLampSettings(0xFF0000,0x1C0000,1.375f),', 'core', ''),
}

# An unrelated failed test, a failed build, a process error or a timeout alone cannot count.
EXPECTED = {
    'rate-not-required': 'SCANNING until ACTIVE is complete',
    'lamps-before-screen': '100 monitors: every start-up',
    'renderer-stays-on': 'walk: the information renderer',
    'red-blinks-at-500-ms': 'LOW RESOURCE: red 600 ms',
    'breathing-down-to-60': 'breathes between 40 and 100',
    'dark-phase-in-depleted': 'DEPLETED: no dark phase',
    'active-at-half-volume': 'ACTIVE: at 100 % the full clip',
    'two-clips-swapped': 'WRONG',
    'alarms-in-one-instant': 'at once: one after the other',
    'fade-too-weak': 'visibly dimmer at 15 m',
    'rate-lost-after-a-trip': 'ACTIVE with rate and time within',
    'old-rate-not-verified': 'SLEEP a second machine joined',
    'no-sleep-from-35-m': 'inclusive ranges',
    'pause-counts-as-work': 'in the menu: still ACTIVE',
    'white-lamps-while-a-large-deposit-is-read': 'the lamps keep their state all the time',
    'dark-lamps-while-a-saved-deposit-is-read': 'the lamps keep their state all the time',
    'machines-unwatched-during-a-long-pass': 'a stop is seen within 1.1 s',
    'long-pass-counts-as-silence': 'VAST ',
    'rate-needs-exactly-30-s': 'every displayed rate is within',
    'no-drift-after-hours': 'SLEEP one cut every 29.88 s',
    'clock-waits-for-the-picture': 'the measurement runs on real time',
    'stalled-picture-counts-as-silence': 'BUSY picture stands still',
    'emission-4-times': 'independent linear HDR 5x gain',
    'resuming-shown-as-active': 'PAUSED > RESUMING > ACTIVE',
    'resuming-green-breathes': 'RESUMING green stays steady',
    'resuming-blinks-at-500-ms': 'RESUMING: white 250 ms',
    'off-phase-glows-faintly': 'OFF SCANNING',
    'forward-loop-instead-of-ping-pong': 'ACTIVE loop: the clip forward',
    'empty-deposit-flashes-dark': 'DEPLETED, no other state in between',
    'stop-confirmation-too-short': '120 s in RESUMING despite 7 s gaps',
    'ring-turns-anticlockwise': 'turns clockwise at 60 degrees',
    'drill-turns-without-extraction': 'stops with the extraction',
    'red-led-without-tone-blue': 'dev.5 HDR emission (1.375, 0, 0.069)',
}

logs = root / 'logs/V'
core = root / 'build/V/core/Release/net10.0/Core.exe'
harness = root / 'build/V/harness/OreMonitorHarness.dll'
config = root / 'scripts/V/offline.config'
env = dict(os.environ, DOTNET_CLI_TELEMETRY_OPTOUT='1', DOTNET_NOLOGO='1',
           DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE='1', DOTNET_SKIP_FIRST_TIME_EXPERIENCE='1',
           DOTNET_GENERATE_ASPNET_CERTIFICATE='false', PYTHONIOENCODING='utf-8')
env['PYTHONPATH'] = str(root / 'build/R2/pylib')  # the audio identity check runs with the same project-local NumPy


def exclusive(path, text):
    with path.open('x', encoding='utf-8') as stream:
        stream.write(text)


def invoke(args, extra=None):
    return subprocess.run(args, capture_output=True, text=True, encoding='utf-8',
                          errors='replace', cwd=root, env=env if extra is None else dict(env, **extra))


def preflight(label, names):
    if not re.fullmatch(r'[a-zA-Z0-9][a-zA-Z0-9_-]{0,31}', label):
        raise ValueError('Use a fresh alphanumeric run label, e.g. zip01')
    if len(set(names)) != len(names) or not set(names) <= M.keys() or M.keys() != EXPECTED.keys():
        raise ValueError('Unknown or repeated mutant or missing assertion signature')
    for file in (config, core, harness, bundle, bundle.with_name('oremonitor_fade'),
                 root / 'build/R2/player/OreMonitorLab.exe'):
        if not file.is_file():
            raise FileNotFoundError(file)
    if 'two-clips-swapped' in names:
        import numpy  # use the bundled interpreter, no network dependency installation
    out = root / 'build/V/mutants' / label
    summary = logs / f'mutants-{label}.txt'
    if out.exists() or summary.exists():
        raise FileExistsError(f'Preserve previous run {label}')
    for name in names:
        file, good, *_ = M[name]
        count = (root / 'src' / file).read_text(encoding='utf-8').count(good)
        if count != 1:
            raise ValueError(f'{name}: expected one match in {file}, found {count}')
        prefix = logs / f'mutant-{label}-{name}'
        for old in (prefix, prefix.with_suffix('.log'), prefix.with_suffix('.json')):
            if old.exists():
                raise FileExistsError(old)
    logs.mkdir(parents=True, exist_ok=True)
    out.mkdir(parents=True, exist_ok=False)
    return out, summary


def build(name, directory):
    file, good, bad, *_ = M[name]
    directory.mkdir()
    shutil.copytree(root / 'src', directory / 'src', ignore=shutil.ignore_patterns('obj', 'bin'))
    target = directory / 'src' / file
    data = target.read_bytes()
    if data.count(good.encode()) != 1:
        raise ValueError(f'{name}: source changed after preflight')
    target.write_bytes(data.replace(good.encode(), bad.encode()))
    result = invoke(['dotnet', 'build', str(directory / 'src/OreMonitor.csproj'),
                     '-c', 'Release', '-v', 'q', '-nologo', '--configfile', str(config),
                     '-p:NuGetAudit=false'])
    exclusive(directory / 'build.log', result.stdout + result.stderr)
    if result.returncode:
        raise RuntimeError(f'{name} build failed, see {directory / "build.log"}')
    dll = directory / 'build/V/plugin/Ridas.OreMonitor.dll'
    # The lab compares the loaded assembly beside its harness with the supplied DLL by SHA-256.
    (directory / 'harness').mkdir()
    for file in (harness, dll):
        shutil.copy(file, directory / 'harness')
    return dll


# All variable arguments are values read by PowerShell. Never interpolate paths into script source.
LAB = r"""
$ErrorActionPreference='Stop'
$extra=@('-labPlugin',('"'+$env:OM_MUT_DLL+'"'),'-labBundle',('"'+$env:OM_MUT_BUNDLE+'"'),'-labPart',$env:OM_MUT_PART)
& ./scripts/V/lab.ps1 -Test $env:OM_MUT_SUITE -Log $env:OM_MUT_LOG -TimeoutSec 320 -Harness $env:OM_MUT_HARNESS -Player 'build\R2\player' -Extra $extra
exit $LASTEXITCODE
"""


def run(name, dll, directory, label):
    *_, test, part = M[name]
    tag = f'mutant-{label}-{name}'
    log = logs / f'{tag}.log'
    if test == 'core':
        result = invoke([str(core), str(dll), str(game / 'FortressCraftPhoenix_Data/Managed')])
        exclusive(log, result.stdout + result.stderr)
    else:
        result = invoke(['pwsh', '-NoLogo', '-NoProfile', '-NonInteractive', '-Command', LAB],
                        dict(OM_MUT_DLL=str(dll), OM_MUT_BUNDLE=str(bundle), OM_MUT_PART=part,
                             OM_MUT_SUITE=test, OM_MUT_LOG=tag,
                             OM_MUT_HARNESS=str((directory / 'harness').relative_to(root))))
        exclusive(directory / 'player.log', result.stdout + result.stderr)
        if 'TIMEOUT,' in result.stdout or not log.is_file():
            raise RuntimeError(f'Lab did not finish, see {directory / "player.log"}')
    text = log.read_text(encoding='utf-8', errors='replace')
    totals = re.findall(r'RESULT (\d+) passed, (\d+) failed', text)
    counts = ', '.join((totals[-1][0] + ' passed', totals[-1][1] + ' failed')) if totals else 'no final count'
    fails = [line.split('FAIL ', 1)[1].strip() for line in text.splitlines() if re.search(r'(^|LAB )FAIL ', line)]
    if (test, part) == ('audio', 'scene'):
        audio = invoke([sys.executable, 'scripts/IVR4/audio_identity.py',
                        str(log.with_suffix('')), str(log.with_suffix('.json'))])
        exclusive(directory / 'identity.log', audio.stdout + audio.stderr)
        if not re.search(r'^RESULT (?:PASS|FAIL)', audio.stdout, re.MULTILINE):
            raise RuntimeError(f'Audio identity did not finish, see {directory / "identity.log"}')
        fails.extend(line for line in audio.stdout.splitlines() if 'WRONG' in line)
        counts += ', identity ' + ('FAIL' if audio.returncode else 'PASS')
    matches = [line for line in fails if EXPECTED[name] in line]
    if not totals and not matches:
        raise RuntimeError(f'No complete test result or expected assertion, see {log}')
    # The renderer-stays-on mutant can trip the exact visibility check and then abort
    # in the following edge measurement. Keep that missing count visible in the summary.
    return bool(matches), f'{test} {part} {counts}, exit {result.returncode}', matches or fails


def main(label, names):
    out, summary = preflight(label, names)
    rows = {}
    dlls = {}
    for name in names:
        try:
            dlls[name] = build(name, out / name)
        except (OSError, ValueError, RuntimeError) as error:
            rows[name] = (False, 'BUILD ERROR', [str(error)])
    # Same upper bound on simultaneous lab players as the three regression groups.
    with ThreadPoolExecutor(max_workers=3) as pool:
        futures = {name: pool.submit(run, name, dll, out / name, label) for name, dll in dlls.items()}
        for name, future in futures.items():
            try:
                rows[name] = future.result()
            except (OSError, ValueError, RuntimeError) as error:
                rows[name] = (False, 'RUN ERROR', [str(error)])
    lines = []
    missed = 0
    for name in names:
        ok, details, evidence = rows[name]
        missed += not ok
        lines.append(f"{'CAUGHT' if ok else 'MISSED'} {name}: {details}")
        lines.extend('    ' + line[:230] for line in evidence[:3])
    lines.append(f'RESULT {len(names) - missed} caught, {missed} missed')
    text = '\n'.join(lines)
    exclusive(summary, text + '\n')
    print(text)
    return missed


if __name__ == '__main__':
    if len(sys.argv) < 2:
        sys.exit(__doc__)
    sys.exit(main(sys.argv[1], sys.argv[2:] or list(M)))
