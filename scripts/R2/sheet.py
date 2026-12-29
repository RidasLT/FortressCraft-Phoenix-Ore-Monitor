"""Contact sheet for looking at pictures: sheet.py out.png columns width file..."""
import sys
from PIL import Image
out, cols, w = sys.argv[1], int(sys.argv[2]), int(sys.argv[3]); ims = [Image.open(f).convert("RGB") for f in sys.argv[4:]]
ims = [i.resize((w, round(i.height * w / i.width)), 1) for i in ims]; h = max(i.height for i in ims); o = Image.new("RGB", (cols * w, h * -(-len(ims) // cols)))
[o.paste(i, (k % cols * w, k // cols * h)) for k, i in enumerate(ims)]; o.save(out); print(out, o.size)
