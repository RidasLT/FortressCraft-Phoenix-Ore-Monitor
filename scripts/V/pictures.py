"""Lab pictures for the Stage V report, taken from the logs of one run (motion, support, angle). Reads logs, writes only <out>.
usage: python -I scripts/V/pictures.py <run> <out dir>"""
import sys
from pathlib import Path
root = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(root / 'build/R2/pylib'))
from PIL import Image

run, out = sys.argv[1], Path(sys.argv[2])
out.mkdir(parents=True, exist_ok=False)
L = root / f'logs/V/motion-{run}'
ring, drill = (214, 310, 372, 468), (244, 526, 304, 606)  # LCD crops around the D3 ring and the G1 drill in the motion close-ups


def strip(frames, columns, scale):
    w, h = frames[0].size
    rows = (len(frames) + columns - 1) // columns
    m = Image.new('RGB', (w * columns + 10 * (columns - 1), h * rows + 10 * (rows - 1)), (20, 20, 20))
    for i, f in enumerate(frames):
        m.paste(f, ((i % columns) * (w + 10), (i // columns) * (h + 10)))
    return m.resize((m.width * scale, m.height * scale), Image.LANCZOS)


strip([Image.open(L / f'motion_d3_{k}.png').crop(ring) for k in range(4)], 4, 2).save(out / 'd3_ring_0.0-0.3s.png')
strip([Image.open(L / f'motion_g1_{k:02d}.png').crop(drill) for k in range(16)], 8, 3).save(out / 'g1_drill_16_frames.png')
copies = [(L / 'motion_000.png', 'states_active_scanning_resuming_paused_low_depleted'), (L / 'motion_active_0.png', 'lcd_active_closeup'), (L / 'motion_far.png', 'lcd_eye_14m'),
          (root / f'logs/V/support-{run}/support_active_dark.png', 'area_lights_active_dark'), (root / f'logs/V/support-{run}/support_active_ore.png', 'area_lights_active_ore')]
copies += [(root / f'logs/V/angle-{run}/lcd_{a}.png', f'viewing_angle_{a}') for a in ('00', '45', '70', '82')]
for source, name in copies:
    Image.open(source).save(out / f'{name}.png')
print('\n'.join(sorted(p.name for p in out.iterdir())))
