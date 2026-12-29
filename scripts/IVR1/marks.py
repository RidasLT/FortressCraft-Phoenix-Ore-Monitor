"""Only extend the existing dev.1 display alphabet. No changes to owner icons."""
from pathlib import Path
import struct,shutil
from PIL import Image, ImageDraw, ImageFont
base=Path(__file__).resolve().parents[2]/'build/IVR1'
src=base/'baseline/Ridas.OreMonitor/1/OreMonitor'
dst=base/'display'
dst.mkdir(exist_ok=True)
shutil.copyfile(src/'Face.png',dst/'Face.png')
font=ImageFont.truetype('C:/Windows/Fonts/bahnschrift.ttf',115)
font.set_variation_by_axes([700,85])
with open(dst/'Marks.bin','wb') as out:
    out.write((src/'Marks.bin').read_bytes())
    for c in '>in':
        mask=Image.new('L',(round(font.getlength(c))+1,117))
        ImageDraw.Draw(mask).text((0,0),c,font=font,fill=255)
        out.write(b'\x01'+c.encode()+struct.pack('<HH',*mask.size)+mask.tobytes())
