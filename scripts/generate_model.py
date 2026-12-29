"""Ore Monitor | Blender 4.5 LTS. Dimensions in mm in the front elevation."""
import bpy,bmesh,sys,math,json
from collections import defaultdict
from pathlib import Path
from math import pi,cos,sin
from mathutils import Vector
ROOT=Path(__file__).resolve().parents[1]
TEX=ROOT/'assets/textures'
OUT=ROOT/'assets/models'
OUT.mkdir(exist_ok=True,parents=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
scene=bpy.context.scene
scene.unit_settings.system='METRIC'
bpy.context.preferences.filepaths.save_version=0
def obj(name,data=None):
    o=bpy.data.objects.new(name,data)
    scene.collection.objects.link(o)
    return o
root=obj('OreMonitor_Root')
root.empty_display_type='PLAIN_AXES'
root.empty_display_size=.055
root['design']='Ore Monitor | OM-01'
root['mount']='Origin is flush to rear. Front -Y, vertical +Z, right +X. Metres.'
def material(name,color,metal,rough,emission=None,power=1,alpha=1):
    m=bpy.data.materials.new(name)
    m.diffuse_color=(*color,alpha)
    m.use_nodes=True
    p=m.node_tree.nodes.get('Principled BSDF')
    for key,v in [('Base Color',(*color,1)),('Metallic',metal),('Roughness',rough),('Alpha',alpha)]:
        p.inputs[key].default_value=v
    if alpha<1:
        m.surface_render_method='BLENDED'
        m.use_transparency_overlap=False
    if emission:
        p.inputs['Emission Color'].default_value=(*emission,1)
        p.inputs['Emission Strength'].default_value=power
    return m
armor=material('OM | Armour atlas',(.135,.14,.155),.72,.4)
tree=armor.node_tree
p=tree.nodes.get('Principled BSDF')
def addmap(label,x,y,slot):
    tile=tree.nodes.new('ShaderNodeTexImage')
    tile.image=bpy.data.images.load(str(TEX/f'OM_{label}.png'))
    tile.image.colorspace_settings.name='sRGB' if label=='BaseColor' else 'Non-Color'
    tile.location=(x,y)
    if slot=='Normal':
        n=tree.nodes.new('ShaderNodeNormalMap')
        n.location=(x+340,y)
        tree.links.new(tile.outputs['Color'],n.inputs['Color'])
        tree.links.new(n.outputs[0],p.inputs[slot])
    else: tree.links.new(tile.outputs['Color'],p.inputs[slot])
for k,(label,slot) in enumerate([('BaseColor','Base Color'),('Metallic','Metallic'),('Roughness','Roughness'),('NormalGL','Normal')]):
    addmap(label,-1040,580-330*k,slot)
panel=material('OM | Display - dynamic UV0',(.003,.009,.012),0,.32,(.002,.011,.014),.6)
glass=material('OM | AR cover',(.018,.042,.05),.16,.12,alpha=.055)
glass.use_backface_culling=True
emit={s:material('OM | LED '+s,(.013,.62,.055),.09,.26,(.018,1.,.025),5.0) for s in ['Left','Right','Top','Bottom']}
# UV atlas centres and half sizes, measured from bottom left.
G,A,O,B,M,R,D=range(7)
regions=[(.25,.75,.25),(.75,.75,.25),(.25,.25,.25),(.625,.375,.125),(.875,.375,.125),(.625,.125,.125),(.875,.125,.125)]
def P(x,y,d):return (x*.001,-d*.001,y*.001)
def octo(w,h,c,x=0,y=0):
    return [(x+a,y+b) for a,b in [(-w+c,-h),(w-c,-h),(w,-h+c),(w,h-c),(w-c,h),(-w+c,h),(-w,h-c),(-w,-h+c)]]
def disk(x,y,r,n=16,rot=0):
    return [(x+r*cos(i*2*pi/n+rot),y+r*sin(i*2*pi/n+rot)) for i in range(n)]
def rect(w,h,x=0,y=0):return [(x-w,y-h),(x+w,y-h),(x+w,y+h),(x-w,y+h)]
def rotate(loop,x,y,angle):return [(x+a*cos(angle)-b*sin(angle),y+a*sin(angle)+b*cos(angle)) for a,b in loop]
def quad(loop,i,j):return [(i*x,j*y) for x,y in loop]
def ccw(a):return a if sum(x*v-u*y for (x,y),(u,v) in zip(a,a[1:]+a[:1]))>0 else list(reversed(a))
# Each solid is a closed loft, optionally with a true central aperture.
bins=defaultdict(lambda:([],[],[]))
def build(name,loops,depths,colors,bv=0,edge=None,segments=1,ring=False):
    vs,fs,ids=bins[(name,bv,edge,segments)]
    n=len(loops[0])
    def face(ix,col):
        fs.append(ix);ids.append(col)
    levels=[]
    for loop,z in zip(loops,depths):
        assert len(loop)==n
        levels.append(list(range(len(vs),len(vs)+n)))
        vs.extend(P(x,y,z) for x,y in ccw(loop))
    if not ring:
        face(levels[0][::-1],colors[0])
        face(levels[-1],colors[-1])
    for k in range(len(levels) if ring else len(levels)-1):
        a=levels[k];b=levels[(k+1)%len(levels)]
        for i in range(n):
            j=(i+1)%n
            face([a[i],a[j],b[j],b[i]],colors[k])
def solid(name,loop,z,t,col,bv=0,edge=None,segments=1):
    build(name,[loop,loop],[z,t],[col,col],bv,edge,segments)
def ring(name,outer,inner,z,t,col,bv=0,edge=None,segments=1):
    build(name,[outer,outer,inner,inner],[z,t,t,z],[col]*4,bv,edge,segments,True)
def collar(name,w,h,c,z,t,width,col,bv=0,edge=None,segments=1):
    ring(name,octo(w,h,c),octo(w-width,h-width,c-width*.58),z,t,col,bv,edge,segments)
body='MainHousing';rear='RearMount';frame='FrontFrame';trim='OrangeTrim'
fan='VentilationDetails';bolt='Fasteners';pods='LampBezels'
# Contact land and inset rear plates. All mount pads terminate on Y=0.
solid(rear,octo(445,324,127),6,32,G,3,D,2)
collar(rear,440,319,125,0,9,23,B,1.8,D)
solid(rear,octo(412,291,109),3.72,8,D,1.7,A)
collar(rear,347,230,85,0,5,3.8,A,.65)
for x in [-1,1]:
    for y in [-1,1]:
        pts=quad([(80,184),(186,184),(279,91),(279,45),(270,36),(249,36),(249,78),(171,156),(80,156)],x,y)
        solid(rear,pts,0,5,G,1.3,A)
        for i in range(3):
            solid(rear,quad(octo(17,4,2,116+i*44,120),x,y),.6,5,B,.8)
ring(rear,disk(0,0,65,8,pi/8),disk(0,0,55,8,pi/8),0,5,A,1)
solid(rear,disk(0,0,49,8,pi/8),0,5,B,1.5,G)
# Perimeter, seam and isolator
solid(body,octo(459,338,134),26,49,B,4,D)
collar(body,466,345,134,34,47,16,A,2,D)
solid(body,octo(470,349,133),47,86,G,4,A,2)
collar(body,471,350,134,57,65,12,D,1.3,B)
solid(body,octo(464,343,130),81,99,R,2)
solid(body,octo(472,350,138),94,112,B,3,G,2)
# Frame, stripe, steel blade, removable glass and single-sided dynamic display
collar(frame,397,255,69,106,136,46,D,3,G,2)
collar(frame,390,248,65,129,141,18,B,1.5,A)
collar(trim,386,244,63,139,146,11,O,1.4,O,2)
collar(frame,374,232,56,134,145,13,G,1.7,A,2)
build(frame,[octo(363,221,51),octo(363,221,51),octo(354,212,46),octo(354,212,46)],
      [128,144,137,128],[D,A,B,B],.7,None,1,True)
solid('DisplayGlass',octo(357,215,48),133.5,135,0,.48,None,1)
screen=octo(360,220,50)
vs,fs,ids=bins[('DisplaySurface',0,None,1)]
vs.extend(P(x,y,132.5) for x,y in screen)
fs.append(list(range(8)));ids.append(0)
# Crossbars, machining, keyed orange inlays, diagonal louvres.
for v in [-1,1]:
    solid(body,quad([(-304,251),(304,251),(306,348),(176,348),(138,307),(-138,307),(-176,348),(-306,348)],1,v),
          109,126,G,2,A)
    solid(frame,quad([(-224,253),(224,253),(173,294),(-173,294)],1,v),121,144,A,2.5,M,2)
    for u in [-1,1]:
        def q(loop):return quad(loop,u,v)
        solid(body,q([(166,355),(334,355),(478,211),(478,142),(442,142),(442,199),(323,318),(200,318)]),
            90,143,G,4,A,2)
        solid(frame,q([(176,351),(332,351),(474,209),(474,147),(456,147),(456,202),(326,332),(190,332)]),
              140,148,A,2.6,M)
        solid(frame,q([(167,251),(267,251),(293,312),(294,350),(218,350),(205,336),(221,310)]),
              124,151,A,3.2,M,2)
        solid(trim,q([(266,253),(326,253),(395,184),(395,143),(421,143),(421,194),(334,281),(278,281)]),
              109,140,O,3,O,2)
        solid(body,q([(284,284),(336,284),(426,194),(426,151),(448,151),(448,199),(324,323),(292,323)]),
              110,117,R,1)
        for i in range(-4,5):
            solid(fan,q(rotate(rect(3.4,10.4),380+i*10.7,249-i*10.7,-pi*.19)),116,137,G,1.35,A)
        for i in range(3):solid(fan,q(rect(5.2,2.5,435,160+i*10)),116,135,G,1)
        solid(trim,q([(365,314),(439,240),(431,232),(357,306)]),58,79,O,1.8)
        for y in (158,181):solid(fan,q(rect(3.5,7,470,y)),52,80,D,1.3,A)
        solid(trim,q(octo(3.5,24,2,476,181)),100,130,O,.86)
for j in [-1,1]:
    for i in [-1,1]:
        solid(trim,quad(octo(48,6,3,240,347),i,j),61,79,O,1.6)
        for x in [80,106,132,158]:solid(fan,quad(octo(7.5,5,2,x,348),i,j),51,79,B,1.2,A)
# Machined seats, gaskets, reflector lips, lens and chevrons.
for side,x,y,angle,half,high,lens in [
    ('Top',0,323,0,209,55,111),('Bottom',0,-323,pi,209,55,111),
    ('Left',-446,0,pi/2,149,44,87),('Right',446,0,-pi/2,149,44,87)]:
    def local(loop):return rotate(loop,x,y,angle)
    def lamp(w,h,c):return local(octo(w,h,c))
    wide=bool(y)
    c=40 if wide else 21
    solid(body,lamp(half-6,high-4,c),37,129,D,4,G)
    solid(pods,lamp(half,high-3.5,c),94,146,B,4,G)
    ring(pods,lamp(half-3,high-3.5,c-1),lamp(half-22,high-15,c-10),137,162,G,3.1,A,2)
    ring(pods,lamp(half-21,high-15,c-10),lamp(half-28,high-20,c-14),144,159,A,1.7,M)
    solid(pods,lamp(half-27,high-19,c-14),145,150,R,1,D)
    ring(pods,lamp(lens+24,22,15),lamp(lens+11,16,10),148,156,D,1.5,G)
    solid(pods,lamp(lens+10,16,10),149,155,B,1)
    solid('Indicator_'+side,lamp(lens,11,7),154,160,0,2.3,None,1)
    # Lateral window in the same lens module, visible from grazing angles.
    def sidepart(ob,outline,z,t,col,bv,e=None):
        a=bins[(ob,bv,e,1)][0]
        start=len(a)
        solid(ob,outline,z,t,col,bv,e)
        for j in range(start,len(a)):
            px,py,pz=a[j]
            a[j]=(x*.001+px*cos(angle)+py*sin(angle),pz-.115,y*.001+px*sin(angle)-py*cos(angle))
    sidepart(pods,octo(lens+24,18,10),high-5,high-1,D,1.1,A)
    sidepart(pods,octo(lens+15,13,8),high-2,high-.55,R,.58)
    sidepart('Indicator_'+side,octo(lens-6,6.5,4),high-1.5,high,0,.62)
    for sg in [-1,1]:
        for k in range(3 if wide else 2):
            xp=lens+25+10*k
            solid(fan,local(quad([(xp,-15),(xp+6,-15),(xp+15,0),(xp+6,15),(xp,15),(xp+8,0)],sg,1)),149,154,G,.65)
def screw(x,y,z,r,rotation,sign=1):
    def cir(fr,n=16):return disk(x,y,r*fr,n,rotation)
    def depths(a,b):return sorted([z+sign*a*r,z+sign*b*r])
    # One continuous turned profile, including the bottom of the hex recess.
    rings=[(1.15,-.17,R),(1.15,.085,D),(1.06,.16,G),(.85,.16,B),(.755,.08,D),
           (.755,.242,M),(.686,.315,A),(.45,.315,M),(.375,.246,D),(.375,.03,R)]
    loops=[];levels=[];ids=[]
    for i,(fr,hue,region) in enumerate(rings):
        a=cir(fr,12)
        if i>=7:
            for j in range(1,12,2):
                a[j]=tuple(.5*(v+w) for v,w in zip(a[j-1],a[(j+1)%12]))
        loops.append(a);levels.append(z+sign*hue*r);ids.append(region)
    if sign<0:
        loops.reverse();levels.reverse();ids=ids[:-1][::-1]+[R]
    build(bolt,loops,levels,ids)
for i in [-1,1]:
    for j in [-1,1]:
        screw(i*246,j*305,151,16,i*.3+j*.2)
        screw(i*371,j*146,3.75,11.5,i-j*.4,-1)
exec(compile((ROOT/'scripts/export_parts.py').read_text(encoding='utf8'),'export_parts.py','exec'))
