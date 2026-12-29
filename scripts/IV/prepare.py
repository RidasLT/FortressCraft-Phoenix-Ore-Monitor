"""Build-only conversion of the owner's RGBA textures and the dev.5 readout layout."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont, ImageFilter, PngImagePlugin
import numpy as np, csv, struct
root=Path(__file__).resolve().parents[2]
ore=root/'assets/icons/ores'
out=root/'build/IV/display'
out.mkdir(exist_ok=True,parents=True)
names='Chromium Coal Copper Diamond Gold Iron Lithium Molybdenum Nickel Tin Titanium'.split()
assert sorted(p.name for p in (ore/'enhanced').iterdir())==[n+'.webp' for n in names]
meta=PngImagePlugin.PngInfo()
meta.add(b'sRGB',b'\0')
with open(root/'logs/IV/icons.csv','w',newline='') as log:
 w=csv.writer(log)
 w.writerow('file format width height mode alpha0 translucent originalBox visibleBox distantNoise maxNoise bytes256 bytes512'.split())
 for n in names:
    src=ore/'enhanced'/(n+'.webp')
    img=Image.open(src)
    assert img.format=='PNG' and img.mode=='RGBA' and img.size==(1024,1024) and not img.info.get('icc_profile')
    a=np.asarray(img.getchannel('A')).copy()
    body=Image.fromarray((a>30).astype('uint8'))
    x,y,r,b=body.getbbox()
    near=np.asarray(body.filter(ImageFilter.MaxFilter(13)))
    stray=(near==0)&(a>0)
    worst=a[stray].max(initial=0)
    assert worst<=7
    row=[src.name,img.format,*img.size,img.mode,(a==0).sum(),((a>0)&(a<255)).sum(),img.getbbox(),body.getbbox(),stray.sum(),worst]
    a[stray]=0
    img.putalpha(Image.fromarray(a))
    # Preserve silhouette, colours and scale. Shift by integer pixels only.
    im=Image.new("RGBA",img.size)
    im.paste(img,(512-(x+r)//2,512-(y+b)//2))
    for size in [256,512]:
        t=ore/'runtime'/str(size)/(n+'.png')
        t.parent.mkdir(exist_ok=True,parents=True)
        im.convert('RGBa').resize((size,size),Image.Resampling.LANCZOS).convert('RGBA').save(t,optimize=True,pnginfo=meta)
        test=Image.open(t)
        assert test.mode=='RGBA' and test.size==(size,size) and test.info['srgb']==0
        l,top,rt,bot=test.getbbox()
        assert min(l,top,size-rt,size-bot)>0
        row.append(t.stat().st_size)
    w.writerow(row)
S=1.6
pt=lambda x,y:(round(x*S),round(y*S))
def face(size,bold=700,width=85):
    f=ImageFont.truetype("C:/Windows/Fonts/bahnschrift.ttf",round(size*S))
    f.set_variation_by_axes([bold,width])
    return f
def tile(text,size,limit=999,width=85,bold=700):
    f=face(size,bold,width)
    if text=='∞': f=ImageFont.truetype('C:/Windows/Fonts/arialbd.ttf',round(size*S))
    box=f.getbbox(text)
    t=Image.new('L',(box[2]-box[0]+2,box[3]-box[1]+2))
    ImageDraw.Draw(t).text((1-box[0],1-box[1]),text,font=f,fill=255)
    if t.width>round(limit*S): t=t.resize((round(limit*S),t.height),Image.Resampling.LANCZOS)
    return t
im=Image.new('RGB',pt(720,440));d=ImageDraw.Draw(im)
gray=(181,198,207)
def label(x,y,word,size,limit):
    im.paste(gray,pt(x,y),tile(word,size,limit,85,560))
def line(points,c,w): d.line([pt(*p) for p in points],fill=c,width=round(w*S),joint='curve')
line([(37,87),(70,54),(140,54),(173,87),(173,165),(140,198),(70,198),(37,165),(37,87)],(25,233,200),2.3)
line([(45,284),(679,284)],(80,108,115),1.5)
line([(354,307),(354,393)],(103,121,131),1.5)
f=lambda a,b: pt(81+a*1.48,348+b*1.48)
d.polygon([f(-17,23),f(-22,18),f(7,-12),f(12,-6)],fill=gray)
d.polygon([f(*p) for p in [(-13,-19),(-6,-20),(5,-17),(10,-14),(13,-17),(19,-11),(16,-8),(22,1),(23,10),(20,10),(12,0),(3,-9),(-6,-15),(-13,-17)]],fill=gray)
d.ellipse((*pt(387,317),*pt(447,377)),outline=gray,width=7)
line([(417,327),(417,348),(433,352)],gray,4)
label(138,307,'LOSS / MIN',30,199)
label(466,307,'EST. TIME LEFT',30,212)
im.save(out/'Face.png',optimize=True,pnginfo=meta)
tiles={}
for name in ['IRON ORE','LITHIUM ORE','GOLD ORE','COAL','COPPER ORE','TIN ORE','CHROMIUM ORE','MOLYBDENUM ORE','MAGMACITE','URANIUM','NICKEL ORE','TITANIUM ORE','CRYSTAL DEPOSIT','BIOMASS','ENRICHED COAL','INFUSED COAL','RESIN-INFUSED COAL','UNKNOWN']:
    tiles[name]=tile(name,44,245)
for label in ['ACTIVE','PAUSED','LOW RESOURCE','DEPLETED','SCANNING','MEASURING','STALE','CHANGED','SCAN LIMIT','UNAVAILABLE']:
    tiles[label]=tile(label,39,218)
tiles['BASE']=tile('BASE',25)
tiles['LAST']=tile('LAST',25)
tiles['?']=tile('?',84)
tiles['∞']=tile('∞',80)
f=face(72)
for c in '0123456789.,hm%/- <':
    mask=Image.new('L',(round(f.getlength(c))+1,117))
    ImageDraw.Draw(mask).text((0,0),c,font=f,fill=255)
    tiles[c]=mask
with open(out/'Marks.bin','wb') as f:
    for name,t in tiles.items():
        k=name.encode('utf8')
        f.write(bytes([len(k)])+k+struct.pack('<HH',*t.size)+t.tobytes())
print(len(tiles),'readout masks and 22 derived PNGs')
