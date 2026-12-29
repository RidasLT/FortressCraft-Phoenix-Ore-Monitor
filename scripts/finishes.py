"""Build the shared finish sheet and static review artwork. Windows Python + numpy + Pillow."""
import sys, random, math
from pathlib import Path
ROOT=Path(__file__).resolve().parents[1]
sys.path.insert(0,str(ROOT/'tools/python'))
import numpy as np
from PIL import Image,ImageDraw,ImageFont,ImageFilter
TX=ROOT/'assets/textures'
DEMO=ROOT/'assets/review_only'
for p in [TX,DEMO]: p.mkdir(parents=True,exist_ok=True)
rng=np.random.default_rng(52271)
r=random.Random(549)
def noise(n,k,l=None):
    a=Image.fromarray(rng.standard_normal((l or k,k)).astype('f'))
    return np.array(a.resize((n,n),Image.Resampling.BICUBIC))
def byte(a):
    return np.clip(a+.5,0,255).astype('uint8')
def sheet():
    # X,Y from top left, resolution, base sRGB, metallic, roughness, grain, scratch strength
    tiles=[
    (0,0,1024,(69,74,82),.77,.42,1.0,.85),
    (1024,0,1024,(113,114,121),.85,.365,.83,.94),
    (0,1024,1024,(244,116,13),.32,.335,.64,.60),
    (1024,1024,512,(27,31,37),.46,.54,.83,.24),
    (1536,1024,512,(166,170,177),.94,.295,.47,.48),
    (1024,1536,512,(12,16,20),.1,.68,.68,.08),
    (1536,1536,512,(47,49,54),.81,.30,.58,.73)]
    N=2048
    C=np.zeros((N,N,3),'uint8')
    M=np.zeros((N,N),'uint8'); R=M.copy()
    T=C.copy()
    for x,y,n,c,m,rough,amp,wear in tiles:
        fine=noise(n,n)
        grain=noise(n,n//2)
        brush=noise(n,n//33,n)
        patina=noise(n,8)*.54+noise(n,31)*.38+noise(n,84)*.19
        lines=Image.new('L',(n*2,n*2))
        pen=ImageDraw.Draw(lines)
        for i in range(n*2):
            sx,sy=r.randrange(2*n),r.randrange(2*n)
            ang=r.uniform(-3,3) if i%2 else r.gauss(0,.12)
            dist=min(280,r.expovariate(.028))
            pen.line((sx,sy,sx+math.cos(ang)*dist,sy+math.sin(ang)*dist),r.randrange(40,255),r.choice([1,1,1,2]))
        sc=np.array(lines.resize((n,n),Image.Resampling.LANCZOS)).astype('f')/255*wear
        height=amp*(grain*.35+brush*.16+fine*.11+patina*.43)-sc*1.5
        dy,dx=np.gradient(height)
        dx*=.49 if n==512 else .78
        dy*=.49 if n==512 else .78
        z=1/np.sqrt(1+(dx**2+dy**2)*.0625)
        idx=np.s_[y:y+n,x:x+n]
        T[idx]=byte(np.stack([-dx*z*.25,dy*z*.25,z],axis=-1)*127.5+127.5)
        light=(fine*3.9+grain*3.0+brush*2.2+patina*7)*amp
        C[idx]=byte(np.array(c)+light[:,:,None]+sc[:,:,None]*np.array([77,77,73]))
        M[idx]=byte(m*255+sc*16)
        R[idx]=byte(rough*255+patina*12+fine*5+brush*5-sc*42)
    for key,a in [('BaseColor',C),('Metallic',M),('Roughness',R),('NormalGL',T),
                  ('HDRP_Mask',np.stack([M,np.full_like(R,255),np.zeros_like(R),255-R],axis=-1))]:
        Image.fromarray(a).save(TX/f'OM_{key}.png',compress_level=6)
def ore_icon(n):
    # Orthographically projected rounded ore sample with faceted copper inclusions.
    yy,xx=np.mgrid[-1:1:complex(n),-1:1:complex(n)]
    v=-yy
    pts=np.stack([xx*.76-v*.38,-xx*.65-v*.45,v*.83],axis=-1)
    eye=np.array([.54,.64,.55])
    t=np.min((.60-pts)/eye,axis=-1)
    p=pts+t[:,:,None]*eye
    for i in range(5):
        dist=(np.sum(abs(p)**7,axis=-1)**(1/7)-.556)
        t-=dist*1.27
        p=pts+t[:,:,None]*eye
    mask=(np.max(abs(p),axis=-1)<.56)
    rock=noise(n,6)*.47+noise(n,16)*.33+noise(n,57)*.22+noise(n,n//3)*.14
    dy,dx=np.gradient(t+.084*rock+noise(n,n)*.002)
    L=(-dx*n*.33+dy*n*.55+.65)/np.sqrt(1+(dx*n*.5)**2+(dy*n*.5)**2)
    vein=np.clip((rock+.2)*2+.35,.0,1.)
    albedo=np.stack([124+131*vein,47+80*vein,14+36*vein],axis=2)
    pix=albedo*(np.clip(.60+.65*L,.25,1.6)[:,:,None])+np.maximum(0,L-.99)[:,:,None]**2*1380
    pix*=np.clip((1-yy*.33),.65,1.4)[:,:,None]
    return Image.fromarray(byte(np.dstack((pix,mask*255))))
S=4
def pt(x,y):return (round(x*S),round(y*S))
def panel(state,amount,percent,rate,time,label,color,icon):
    im=Image.new('RGB',pt(720,440),(3,10,14))
    d=ImageDraw.Draw(im)
    def txt(x,y,word,size,col,width=100,limit=999,bold=700,mid=False):
        font=ImageFont.truetype('C:/Windows/Fonts/bahnschrift.ttf',int(size*S))
        font.set_variation_by_axes([bold,width])
        bbox=font.getbbox(word)
        tile=Image.new('L',(bbox[2]-bbox[0]+6,bbox[3]-bbox[1]+6))
        ImageDraw.Draw(tile).text((3-bbox[0],3-bbox[1]),word,font=font,fill=255)
        if tile.width>limit*S: tile=tile.resize((int(limit*S),tile.height),Image.Resampling.LANCZOS)
        tx=int(x*S-tile.width/2) if mid else int(x*S)
        im.paste(col,(tx,int(y*S)),tile)
        return (tx+tile.width)/S
    def line(pts,c,w=2):
        d.line([pt(*p) for p in pts],fill=c,width=int(w*S),joint='curve')
    def ring(cx,cy,rad,c,w):
        d.ellipse((*pt(cx-rad,cy-rad),*pt(cx+rad,cy+rad)),outline=c,width=int(w*S))
    def pick(x,y,k,c):
        def f(a,b):return pt(x+a*k,y+b*k)
        d.polygon([f(-17,23),f(-22,18),f(7,-12),f(12,-6)],fill=c)
        d.polygon([f(-13,-19),f(-6,-20),f(5,-17),f(10,-14),f(13,-17),f(19,-11),f(16,-8),f(22,1),f(23,10),f(20,10),f(12,0),f(3,-9),f(-6,-15),f(-13,-17)],fill=c)
    white=(222,231,240); gray=(181,198,207); amber=(255,155,15); cyan=(16,213,239)
    corners=[(37,87),(70,54),(140,54),(173,87),(173,165),(140,198),(70,198),(37,165),(37,87)]
    line(corners,(25,233,200),2.3)
    im.paste(icon,pt(41,62),icon)
    txt(197,55,'COPPER ORE',44,amber,85,222)
    if state in ['Green','Red']:pick(522,72,.87,color)
    if state=='Yellow':
        for x in [504,517]:d.rectangle((*pt(x,57),*pt(x+7,85)),fill=color)
    if state=='White':ring(504,71,14,color,3)
    txt(551 if state in ['Green','Red'] else 536,56,label,40,color,83,131 if state in ['Green','Red'] else 146)
    end=txt(198,125,amount,79,white,92,292)
    txt(end+12,150,'/ 365,000',42,gray,82,164,550)
    barend=558
    dim=tuple(int(v*.49) for v in color)
    d.rounded_rectangle((*pt(46,228),*pt(barend,262)),radius=6*S,outline=dim,width=S*2)
    nseg=20
    for i in range(nseg):
        length=(barend-46-6)/nseg
        ratio=min(1,max(0,percent*.2-i))
        if ratio<.02: continue
        x=49+length*i
        d.rounded_rectangle((*pt(x,231),*pt(x+(length-1.6)*ratio,259)),radius=2*S,fill=color)
    txt(578,227,f'{percent:.1f}%',43,color,78,103)
    line([(45,284),(679,284)],(80,108,115),1.5)
    line([(354,307),(354,393)],(103,121,131),1.5)
    pick(81,348,1.48,gray)
    txt(138,307,'RATE',30,gray,90,122,560)
    end=txt(136,350,rate,54,cyan,93,99)
    txt(end+8,361,'/min',35,(109,207,228),93,86,500)
    ring(417,347,30,gray,5)
    line([(417,327),(417,348),(433,352)],gray,4)
    txt(466,307,'TIME REMAINING',30,gray,82,212,560)
    if time=='∞':
        f=ImageFont.truetype('C:/Windows/Fonts/arialbd.ttf',90*S)
        d.text(pt(554,365),time,font=f,anchor='mm',fill=amber)
    else:txt(466,350,time,52,amber if state!='White' else white,91,206)
    im.save(DEMO/f'Panel_{state}.png')
if __name__=='__main__':
    if '--panels' not in sys.argv:sheet()
    icon=ore_icon(128*S)
    # Fixed demonstration cards, no game-state evaluation.
    panel('Green','248,560',68.1,'320','12h 57m','MINING',(8,242,69),icon)
    panel('Yellow','365,000',100.,'0','∞','STOPPED',(253,194,10),icon)
    panel('Red','18,250',5.,'320','57 min','MINING',(253,30,28),icon)
    panel('White','0',0.,'0','0 min','DEPLETED',(228,237,251),icon)
