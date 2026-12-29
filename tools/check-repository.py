# Read-only check of the repository: python tools/check-repository.py
# Project author: Ridas. Needs only Python 3 and Git. Looks at the tracked files, so untracked local folders are not reported.
# The plugin build, the bundles and the lab tests need the installed game and Unity and run only on the author's PC: docs/DEVELOPMENT.md.
import re, subprocess, sys
from pathlib import Path
from urllib.parse import unquote
root = Path(__file__).resolve().parents[1]
files = subprocess.run(['git', '-C', str(root), 'ls-files', '-z'], check=True, capture_output=True).stdout.decode('utf-8').split('\0')
files = [f for f in files if f and (root/f).is_file()]
known = set(files) | {p.as_posix() for f in files for p in Path(f).parents}
fails = 0
def check(bad, what):
    global fails; bad = list(bad); fails += bool(bad); print('FAIL' if bad else 'PASS', what)
    for b in bad[:20]: print('     ', b)
data = {f: (root/f).read_bytes() for f in files}
TEXT = ('.md', '.cs', '.ps1', '.psd1', '.py', '.txt', '.config', '.csproj', '.hlsl', '.shader', '.json', '.yml', '.xml', '.cjs', '.html')
text, bad = {}, []
for f, b in data.items():
    if f.lower().endswith(TEXT) or f.startswith('.git') or f == '.editorconfig':
        try: text[f] = b.decode('utf-8-sig')
        except UnicodeDecodeError: bad.append(f)
check(bad, f'{len(text)} text files are UTF-8')

# .blend: Blender keeps its last used folders, with personal paths, inside the compressed file, where the scan below cannot see them.
FORBIDDEN = re.compile(r'(^|/)(build|logs|backups|archive|obj|bin|Library|Temp|Logs|UserSettings|__pycache__)/|^releases/(?!README\.md$)|^assets/(renders|experiments|review_only)/|^tools/(Blender|python)/|\.(zip|dll|exe|pdb|cfg|log|pem|key|pfx|env|spp|blend|blend1)$', re.I)
check((f for f in files if FORBIDDEN.search(f)), 'no packages, binaries, logs, backups, renders or other local folders')
check((f'{f} {len(b)}' for f, b in data.items() if len(b) > 20_000_000), 'no file above 20 MB')
# Every file is scanned as bytes, including Unity assets and pictures. Each pattern starts with a fixed part, so long hex lines of Unity meshes stay fast.
# The patterns are written so that this file does not match itself.
SECRET = re.compile(rb'gh[opsu]_[A-Za-z0-9]{30,}|github_pat_\w{20,}|sk-[A-Za-z0-9-]{20,}|AKIA[0-9A-Z]{16}|BEGIN [A-Z ]*PRIVATE KEY|\b7656119\d{10}\b|[A-Za-z]:[\\/]+Users[\\/]+(?!Public\b)\w+|@(?:gmail|outlook|hotmail|yahoo|icloud)\.[a-z]{2,}|\b[A-Z0-9]{2}-(?:[A-Z0-9]{4}-){4}[A-Z0-9]{4}\b')
check((f'{f}: {m.group()[:12]!r}…' for f, b in data.items() for m in SECRET.finditer(b)), 'no tokens, private keys, account numbers, personal paths, e-mail addresses or licence serials')

# Stage reports, released texts and design references are records with links to local folders (logs, build, backups, renders). Not checked.
RECORD = re.compile(r'^(STAGE_\d|docs/STAGE_|docs/(CHANGELOG|OWNER_INSTRUCTIONS)_dev|docs/testing/STAGE_|docs/design/|docs/releases/|docs/MODEL_SPECIFICATION|docs/ORE_MONITOR_FUTURE|assets/|scripts/|tests/|unity/|src/)')
links = []
for f, t in text.items():
    if not f.endswith('.md') or RECORD.match(f): continue
    for m in re.finditer(r'\]\(<?([^)\s>]+)>?\)|<img[^>]+src="([^"]+)"|<a[^>]+href="([^"]+)"', re.sub(r'```.*?```|`[^`\n]*`', '', t, flags=re.S)):
        u = unquote(next(g for g in m.groups() if g)).split('#')[0]
        if not u or re.match(r'\w+:', u): continue
        p = (root/f).parent.joinpath(u).resolve()
        try: r = p.relative_to(root).as_posix()
        except ValueError: r = None
        if r != '.' and r not in known: links.append(f'{f} -> {u}')
check(links, 'relative links and pictures of the current documents exist')

NAMED = ['README.md', 'AGENTS.md', 'CHANGELOG.md', 'CONTRIBUTING.md', 'SECURITY.md', 'PROJECT_STATUS.md', 'PROJECT_RESUME.md', 'docs/README.md',
         'docs/ARCHITECTURE.md', 'docs/DEVELOPMENT.md', 'docs/KNOWN_ISSUES.md', 'docs/LESSONS_LEARNED.md', 'docs/testing/README.md', 'docs/images/README.md', 'releases/README.md']
check((f for f in NAMED if not re.search(r'(Project author|Projekto autorius)[^\n]{0,8}Ridas', text.get(f, ''))), 'main documents name the author Ridas')

version = re.search(r'<Version>([^<]+)', text['src/OreMonitor.csproj']).group(1)
code = re.search(r'Version\s*=\s*"([^"]+)"', text['src/OreMonitorSettings.cs']).group(1)
config = text['src/mod.config']
check([] if version == code and f'| {version} |' in config and '<Version>1</Version>' in config and '<Id>Ridas.OreMonitor</Id>' in config else [f'{version} {code}'], f'version {version} is the same in all sources')
lcd = re.search(r'LcdSum\s*=\s*"([0-9A-F]{64})"', text['src/OreMonitorAssets.cs']).group(1)
check([] if lcd in text['scripts/V/release.ps1'] and re.search(r'Sha256 = "[0-9A-F]{64}"', text['src/BundleIdentity.cs']) else ['src/OreMonitorAssets.cs scripts/V/release.ps1'], 'the LCD bundle hash of the plugin and of the release script agree')
print(f'TOTAL files={len(files)} failures={fails}'); sys.exit(bool(fails))
