"""Appends the status word RESUMING to the readout masks of 0.4.0-dev.4. Every existing mask stays byte for byte.
Same font, weight, width, size and limit as the other status words (scripts/IV/prepare.py: tile(label,39,218)).
Proves it first: drawn again the same way, the existing status words must come out identical to the ones in the file."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont
import struct, hashlib, io, sys
root=Path(__file__).resolve().parents[2]
src=root/'build/IVR3/unpacked/Ridas.OreMonitor/1/OreMonitor/Marks.bin'
dst=root/'build/IVR4/display/Marks.bin'
S=1.6
def face(size,bold=700,width=85):
    f=ImageFont.truetype("C:/Windows/Fonts/bahnschrift.ttf",round(size*S)); f.set_variation_by_axes([bold,width]); return f
def tile(text,size,limit=999,width=85,bold=700):
    f=face(size,bold,width); box=f.getbbox(text)
    t=Image.new('L',(box[2]-box[0]+2,box[3]-box[1]+2)); ImageDraw.Draw(t).text((1-box[0],1-box[1]),text,font=f,fill=255)
    if t.width>round(limit*S): t=t.resize((round(limit*S),t.height),Image.Resampling.LANCZOS)
    return t
def read(data):
    f=io.BytesIO(data); out={}
    while f.tell()<len(data):
        k=f.read(f.read(1)[0]).decode('utf8'); w,h=struct.unpack('<HH',f.read(4)); out[k]=(w,h,f.read(w*h))
    return out
data=src.read_bytes(); have=read(data)
assert 'RESUMING' not in have
same=0
for word in ['ACTIVE','PAUSED','LOW RESOURCE','DEPLETED','SCANNING','MEASURING','STALE','CHANGED','SCAN LIMIT','UNAVAILABLE']:
    t=tile(word,39,218); ok=have[word]==(t.width,t.height,t.tobytes()); same+=ok; print(f"{word}: drawn again {'identical' if ok else 'DIFFERENT'} {t.size}")
assert same==10, 'the font of this computer does not reproduce the existing masks'
t=tile('RESUMING',39,218); k=b'RESUMING'
dst.parent.mkdir(parents=True,exist_ok=True)
dst.write_bytes(data+bytes([len(k)])+k+struct.pack('<HH',*t.size)+t.tobytes())
new=read(dst.read_bytes()); assert all(new[k]==v for k,v in have.items()) and len(new)==len(have)+1
t.save(root/'build/IVR4/display/RESUMING.png')
print(f"RESUMING {t.size}, {len(have)} masks kept, Marks.bin {len(data)} -> {dst.stat().st_size} B, sha256 {hashlib.sha256(dst.read_bytes()).hexdigest().upper()}")
