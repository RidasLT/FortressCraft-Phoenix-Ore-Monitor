"""Studio only. Load the production .blend, render disposable review scenes, never save it."""
import bpy,sys,math,random
from mathutils import Vector,Quaternion
from pathlib import Path
from math import pi,radians,cos,sin
ROOT=Path(__file__).resolve().parents[1]
args=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
draft='draft' in args
out=ROOT/('archive' if draft else 'assets/renders')
out.mkdir(exist_ok=True,parents=True)
s=bpy.context.scene
s.render.engine='CYCLES'
s.cycles.samples=7 if draft else 40
s.cycles.max_bounces=4
s.cycles.diffuse_bounces=1
s.cycles.glossy_bounces=2
s.cycles.transparent_max_bounces=6
s.cycles.use_denoising=True
s.cycles.denoiser='OPENIMAGEDENOISE'
s.cycles.use_adaptive_sampling=True
s.cycles.adaptive_threshold=.045 if draft else .028
s.cycles.use_light_tree=True
s.cycles.sample_clamp_indirect=2.0
prefs=bpy.context.preferences.addons['cycles'].preferences
prefs.compute_device_type='OPTIX'
prefs.refresh_devices()
for dev in prefs.devices:dev.use=dev.type=='OPTIX' and '4090' in dev.name
if 'cpu' not in args and any(dev.use for dev in prefs.devices):
    s.cycles.device='GPU'
    s.cycles.denoiser='OPTIX'
    print('Renderer OPTIX 4090')
s.render.image_settings.file_format='PNG'
s.render.image_settings.color_mode='RGB'
s.render.resolution_percentage=100
s.render.image_settings.compression=22
s.view_settings.view_transform='Khronos PBR Neutral'
s.render.film_transparent=False
s.world=bpy.data.worlds.new('Softbox environment')
s.world.use_nodes=True
bg=s.world.node_tree.nodes.get('Background')
bg.inputs['Color'].default_value=(.28,.31,.36,1)
bg.inputs['Strength'].default_value=.45
s.use_nodes=True
nt=s.node_tree
nt.nodes.clear()
layers=nt.nodes.new('CompositorNodeRLayers')
g=nt.nodes.new('CompositorNodeGlare')
g.glare_type='FOG_GLOW';g.quality='HIGH'
g.inputs['Strength'].default_value=.69
g.inputs['Size'].default_value=.41
g.inputs['Threshold'].default_value=1.65
nt.links.new(layers.outputs[0],g.inputs[0])
nt.links.new(g.outputs[0],nt.nodes.new('CompositorNodeComposite').inputs[0])
def add(name,data):
    ob=bpy.data.objects.new(name,data)
    s.collection.objects.link(ob)
    return ob
cam=add('Review camera',bpy.data.cameras.new('Product'))
s.camera=cam
def point(ob,pos,look):
    ob.location=pos
    ob.rotation_euler=(Vector(look)-Vector(pos)).to_track_quat('-Z','Y').to_euler()
def view(pos,look=(0,-.09,0),lens=64,ortho=None):
    point(cam,pos,look)
    cam.data.type='ORTHO' if ortho else 'PERSP'
    if ortho:cam.data.ortho_scale=ortho
    cam.data.lens=lens
    cam.data.clip_start=.01
lights=[]
def light(pos,power,size,col,height=None,aim=(0,-.08,0)):
    src=bpy.data.lights.new('Studio','AREA')
    src.shape='RECTANGLE';src.size=size;src.size_y=height or size
    src.energy=power;src.color=col
    ob=add('Softbox',src)
    point(ob,pos,aim)
    lights.append((ob,power))
light((-.85,-1.18,1.33),72,1.22,(1,.84,.71),.6)
light((1.48,-.65,.56),50,.62,(.77,.87,1),1.4)
light((.17,.57,1.17),108,1.6,(.68,.81,1),.33)
light((-1.6,.55,.2),42,.41,(1,.49,.22),.82)
light((.42,-1.82,-.81),26,1.4,(.80,.86,1),.28)
def principled(m):return m.node_tree.nodes.get('Principled BSDF')
def matte(name,col,metal=0,rough=.5):
    mat=bpy.data.materials.new(name);mat.use_nodes=True
    p=principled(mat)
    p.inputs['Base Color'].default_value=(*col,1)
    p.inputs['Roughness'].default_value=rough
    p.inputs['Metallic'].default_value=metal
    return mat
def geom(name,verts,faces,mat):
    me=bpy.data.meshes.new(name)
    me.from_pydata(verts,[],faces)
    me.materials.append(mat)
    return add(name,me)
# Swept charcoal photographic backdrop
sweep=[(-5,-.38),(.36,-.38)]+[(.36+.95*sin(i*pi/48),.57-.95*cos(i*pi/48)) for i in range(1,25)]+[(1.31,5)]
cyclo=geom('Studio cove',[(x,y,z) for y,z in sweep for x in (-6,6)],[(j,j+1,j+3,j+2) for j in range(0,len(sweep)*2-2,2)],matte('Midnight',(.011,.014,.020),.08,.71))
for f in cyclo.data.polygons:f.use_smooth=True
objs=bpy.data.objects
root=objs['OreMonitor_Root']
display=objs['DisplaySurface']
dm=display.active_material
dp=principled(dm)
dp.inputs['Emission Strength'].default_value=1.36
principled(objs['DisplayGlass'].active_material).inputs['Alpha'].default_value=.055
dp.inputs['Base Color'].default_value=(.001,.002,.003,1)
dp.inputs['Specular IOR Level'].default_value=.065
tex=dm.node_tree.nodes.new('ShaderNodeTexImage')
dm.node_tree.links.new(tex.outputs[0],dp.inputs['Emission Color'])
# Only the camera sees emissive displays. Glare is composited in screen space.
for ob in root.children:
    if ob.name.startswith(('Display','Indicator')):
        ob.visible_diffuse=False
        ob.visible_glossy=False
        ob.visible_transmission=False
        ob.active_material.cycles.emission_sampling='NONE'
def card(key):
    tex.image=bpy.data.images.load(str(ROOT/'assets/review_only'/f'Panel_{key}.png'),check_existing=True)
    rgb={'Green':(.013,1,.026),'Yellow':(1,.76,.004),'Red':(1,.006,.006),'White':(.87,.94,1)}[key]
    for side in ['Top','Left','Right','Bottom']:
        p=principled(objs['Indicator_'+side].active_material)
        p.inputs['Base Color'].default_value=(*rgb,1)
        p.inputs['Emission Color'].default_value=(*rgb,1)
        p.inputs['Emission Strength'].default_value=6.5
card('Green')
def render(key,w=2560,h=1920):
    s.render.resolution_x=w//2 if draft else w
    s.render.resolution_y=h//2 if draft else h
    s.render.filepath=str(out/(key+'.png'))
    bpy.ops.render.render(write_still=True)
    print('FINISHED',key,flush=True)
def want(num):
    selected=[a for a in args if a.isdigit()]
    return not selected or str(num) in selected
if want(1):
    view((-1.17,-2.24,.56),lens=72)
    render('01_Perspective')
if want(2):
    view((0,-3,0),ortho=1.16)
    cyclo.location.z=-.076
    render('02_Front')
    cyclo.location.z=0
if want(3):
    lights[3][0].data.color=(.74,.84,1)
    view((-3,-.08,.0),ortho=.98)
    render('03_Profile',1680,2560)
    lights[3][0].data.color=(1,.49,.22)
if want(4):
    cyclo.hide_render=True
    rear_light=len(lights)
    light((.5,1.26,-.5),42,.8,(1,.84,.67),.32)
    light((-.65,1.2,1),50,.45,(.78,.84,1),1.15)
    view((.46,2.72,.31),lens=79)
    render('04_Rear')
    for ob,power in lights[rear_light:]:ob.hide_render=True
    cyclo.hide_render=False
if want(5):
    view((-.73,-1.07,.65),(-.181,-.135,.153),lens=81)
    render('05_Macro',2880,1800)
if want(6):
    cyclo.location.z=-.38
    base={ob:ob.location.copy() for ob in root.children}
    offsets={'RearMount':-.64,'MainHousing':-.36,'VentilationDetails':-.21,
        'DisplaySurface':-.052,'DisplayGlass':.19,'FrontFrame':.42,'OrangeTrim':.59,
        'LampBezels':.68,'Fasteners':.89}
    for ob in root.children:
        ob.location.y-=offsets.get(ob.name,.91)
    gp=principled(objs['DisplayGlass'].active_material)
    gp.inputs['Alpha'].default_value=.26
    s.cycles.samples=14 if draft else 80
    view((-4.45,-2.57,1.9),(0,-.181,0),ortho=2.42)
    render('06_Exploded',3200,2048)
    s.cycles.samples=7 if draft else 40
    gp.inputs['Alpha'].default_value=.055
    for ob,pos in base.items():ob.location=pos
    cyclo.location.z=0
if want(7):
    for ob,power in lights:ob.data.energy=.049*power
    lights[2][0].data.energy=26
    lights[3][0].data.energy=10
    bg.inputs['Strength'].default_value=.016
    lights[3][0].data.energy=1.5
    view((1.12,-2.08,.45),lens=61)
    render('07_Dark',2688,1792)
    for ob,power in lights:ob.data.energy=power
    bg.inputs['Strength'].default_value=.45
for i,k in enumerate(['Green','Yellow','Red','White'],11):
    if not want(i):continue
    card(k)
    view((-.24,-2.54,.205),lens=78)
    render(f'{i}_{k}')
card('Green')

if any(want(i) for i in [8,9,10,17]):
    # Disposable set built after studio renders. The prop is never exported.
    cyclo.hide_render=True
    def block(label,center,dims,mat,bv):
        bpy.ops.mesh.primitive_cube_add(size=1,location=center)
        ob=bpy.context.object;ob.name=label
        ob.dimensions=dims
        bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
        ob.data.materials.append(mat)
        mod=ob.modifiers.new('Edge','BEVEL');mod.width=bv;mod.segments=3
        return ob
    stone=matte('Native copper • set dressing',(.18,.05,.01),.6,.5)
    sp=principled(stone)
    t=stone.node_tree
    def node(type_):return t.nodes.new('ShaderNode'+type_)
    def link(a,b):t.links.new(a,b)
    def noise(freq,detail,rgh):
        tex=node('TexNoise')
        tex.inputs['Scale'].default_value=freq
        tex.inputs['Detail'].default_value=detail
        tex.inputs['Roughness'].default_value=rgh
        return tex
    def ramp(source,levels):
        ramp=node('ValToRGB')
        link(source,ramp.inputs[0])
        pts=ramp.color_ramp.elements
        pts.remove(pts[1])
        for i,(pos,c) in enumerate(levels):
            el=pts[0] if i==0 else pts.new(pos)
            el.position=pos
            el.color=(*c,1)
        return ramp.outputs[0]
    raw=noise(8.5,6,.62)
    ore=ramp(raw.outputs[0],[(.18,(.019,.014,.014)),(.42,(.038,.022,.016)),(.487,(.067,.033,.021)),(.525,(.112,.048,.026)),(.552,(.44,.103,.032)),(.6,(.76,.267,.073)),(.73,(1,.51,.14))])
    fiss=node('TexVoronoi');fiss.feature='DISTANCE_TO_EDGE';fiss.inputs['Scale'].default_value=9.
    vec=node('TexCoord')
    warp=node('VectorMath');warp.operation='SCALE'
    link(noise(11,5,.52).outputs[1],warp.inputs[0]);warp.inputs['Scale'].default_value=.069
    warp2=node('VectorMath');warp2.operation='ADD'
    link(warp.outputs[0],warp2.inputs[0]);link(vec.outputs['Generated'],warp2.inputs[1]);link(warp2.outputs[0],fiss.inputs[0])
    seams=ramp(fiss.outputs[0],[(0,(.13,)*3),(.018,(.52,)*3),(.064,(1,)*3)])
    mix=node('MixRGB');mix.blend_type='MULTIPLY';mix.inputs[0].default_value=1
    link(ore,mix.inputs[1]);link(seams,mix.inputs[2])
    link(mix.outputs[0],sp.inputs['Base Color'])
    link(ramp(raw.outputs[0],[(.46,(.26,)*3),(.565,(.86,)*3)]),sp.inputs['Metallic'])
    link(ramp(raw.outputs[0],[(.46,(.69,)*3),(.56,(.34,)*3)]),sp.inputs['Roughness'])
    for inp,dist,strength in [(seams,.036,.64),(raw.outputs[0],.135,.76),(noise(115,2,.54).outputs[0],.011,.45)]:
        b=node('Bump');b.inputs['Strength'].default_value=strength;b.inputs['Distance'].default_value=dist
        link(inp,b.inputs['Height'])
        if sp.inputs['Normal'].links:link(sp.inputs['Normal'].links[0].from_socket,b.inputs['Normal'])
        link(b.outputs[0],sp.inputs['Normal'])
    oreblock=block('Copper test cube',(0,.675,0),(1.35,1.35,1.35),stone,.038)
    sub=oreblock.modifiers.new('Coarse rock','SUBSURF')
    sub.subdivision_type='SIMPLE';sub.render_levels=5
    texr=bpy.data.textures.new('Chisel',type='CLOUDS');texr.noise_scale=.095;texr.noise_depth=2
    dis=oreblock.modifiers.new('Faults','DISPLACE');dis.texture=texr;dis.strength=.029;dis.mid_level=1
    weights=oreblock.vertex_groups.new(name='Non-contact')
    weights.add([v.index for v in oreblock.data.vertices if v.co.y>0],1,'REPLACE')
    dis.vertex_group=weights.name
    for f in oreblock.data.polygons:f.use_smooth=True
    # Industrial bay behind the cube. These lamps are defocused background set pieces.
    bay=matte('Bay',(.035,.048,.067),.6,.56)
    rail=matte('Bay rails',(.09,.103,.125),.7,.42)
    def luminous(color):
        m=matte('Signal',color)
        principled(m).inputs['Emission Color'].default_value=(*color,1)
        principled(m).inputs['Emission Strength'].default_value=1.9
        m.cycles.emission_sampling='NONE'
        return m
    cool=luminous((.033,.37,.69));warm=luminous((1,.24,.025))
    block('Back wall',(0,2.8,0),(16,.5,12),bay,.02)
    for a in range(-7,8):
        x=a*.58
        block('Pillar',(x,2.4,0),(.106,.49,8),rail,.024)
        for j in [-2,-1,0,1,2]:
            block('Panel',(x+.29,2.37,j*.82),(.44,.17,.75),rail,.032)
            block('Rack',(x+.29,2.23,j*.82),(.34,.14,.56),bay,.022)
            block('Marker',(x+.21,2.14,j*.82+.18),(.136,.025,.022),cool if a%2 else warm,.005)
    for sign in [-1,1]:
        for a in range(-4,5):
            block('Bay deck',(a*.7,.5,2.29*sign),(.693,7,.24),bay,.015)
            if a%2:
                block('Deck strip',(a*.7,.5,2.15*sign),(.018,7,.03),cool,.004)
    light((1.2,.54,-1.5),114,1.0,(1,.63,.395),.65)
    light((-1.5,-1.1,-.84),69,.65,(.73,.84,1),.65)
    light((1.5,.8,.33),104,.95,(.36,.58,1),1.1,(0,2.4,0))
    light((-.69,-.29,1.75),55,.39,(1,.58,.29),.35)
    bg.inputs['Strength'].default_value=.14
    for ob,_ in lights:ob.data.energy*=.50
    lights[2][0].data.energy*=.55
    lights[4][0].data.energy*=.6
    lights[-1][0].data.energy*=.5
    cam.data.dof.use_dof=True
    cam.data.dof.aperture_fstop=2.7
    def mounting(key,rotation,campos,target,lens):
        root.rotation_euler.x=radians(rotation)
        oreblock.rotation_euler=root.rotation_euler
        oreblock.location=root.rotation_euler.to_matrix()@Vector((0,.675,0))
        view(campos,target,lens=lens)
        cam.data.dof.focus_distance=(Vector(campos)-root.rotation_euler.to_matrix()@Vector((0,-.14,0))).length
        render(key,2880,1920)
    if want(8):mounting('08_Floor',-90,(1.42,-1.76,1.39),(0,0,.014),56)
    if want(9):mounting('09_Wall',0,(-1.10,-2.60,.17),(-.008,-.08,0),69)
    if want(17):
        lights[0][0].data.energy*=.74
        lights[1][0].data.energy*=.7
        mounting('17_WallDetail',0,(-1.19,-2.52,.028),(-.102,-.08,0),79)
        lights[0][0].data.energy/=.74
        lights[1][0].data.energy/=.7
    if want(10):mounting('10_Ceiling',90,(-1.16,-1.83,-1.41),(0,0,0),55)
