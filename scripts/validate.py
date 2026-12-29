"""Independent Blender reimports. Fails on wrong dimensions, hierarchy, UV, geometry or missing media."""
import bpy,bmesh,math,json,struct,hashlib
from collections import Counter
from pathlib import Path
from mathutils import Vector
ROOT=Path(__file__).resolve().parents[1]
models=ROOT/'assets/models'
report={'blender':bpy.app.version_string,'formats':{}}
names=set('MainHousing RearMount FrontFrame OrangeTrim DisplaySurface DisplayGlass Indicator_Left Indicator_Right Indicator_Top Indicator_Bottom Fasteners VentilationDetails LampBezels'.split())
errors=[]
def check(cond,msg):
    if not cond:errors.append(ext+': '+msg)
def examine(ob):
    data=ob.data
    data.calc_loop_triangles()
    name=ob.name
    check(ob.parent and ob.parent.name=='OreMonitor_Root',name+' hierarchy')
    check(all(abs(k-1)<.00001 for k in ob.scale),name+' scale')
    check(ob.rotation_euler.to_matrix().to_quaternion().angle<.0002,name+' rotation')
    check(len(ob.material_slots)==1 and ob.active_material and all(face.material_index==0 for face in data.polygons),name+' slot')
    mat=ob.active_material.name
    check(mat==('OM | LED '+name[10:] if name.startswith('Indicator_') else {
        'DisplaySurface':'OM | Display - dynamic UV0','DisplayGlass':'OM | AR cover'}.get(name,'OM | Armour atlas')),name+' material '+mat)
    uv=data.uv_layers.active
    check(uv!=None,name+' missing UV')
    pos=[ob.matrix_world@v.co for v in data.vertices]
    lo=[min(p[i] for p in pos) for i in range(3)]
    hi=[max(p[i] for p in pos) for i in range(3)]
    check(all(math.isfinite(f) for v in pos for f in v),name+' finite coords')
    uv0=[q.uv.copy() for q in uv.data]
    check(all(-.00001<=c<=1.00001 for pt in uv0 for c in pt),name+' range')
    corners=[n.vector.copy() for n in data.corner_normals]
    bad=Counter()
    for tri in data.loop_triangles:
        a,b,c=(pos[i] for i in tri.vertices)
        n=(b-a).cross(c-a)
        if n.length<1e-12:bad['area']+=1
        n.normalize()
        i,j,k=tri.loops
        u,v,w=uv0[i],uv0[j],uv0[k]
        if abs((v-u).cross(w-u))<1e-12:bad['uvarea']+=1
        for ix in tri.loops:
            if not .999<corners[ix].length<1.001 or n.dot(corners[ix])<.5:bad['normal']+=1
        if name=='DisplaySurface' and n.y>-.999:bad['display orientation']+=1
    if name=='DisplaySurface':
        for loop in data.loops:
            pt=pos[loop.vertex_index]
            expected=Vector((.5+pt.x/.72,.5+pt.z/.44))
            if (expected-uv0[loop.index]).length>1e-5:bad['display mapping']+=1
    if ext=='blend':
        bm=bmesh.new();bm.from_mesh(data)
        boundary=sum(e.is_boundary for e in bm.edges)
        check(boundary==(8 if name=='DisplaySurface' else 0),f'{name}: boundary {boundary}')
        check(all(e.is_boundary or e.is_contiguous for e in bm.edges),name+' nonmanifold/winding')
        if name!='DisplaySurface':
            check(bm.calc_volume(signed=True)>0,name+' signed volume')
            pending=set(bm.faces)
            while pending:
                island=[pending.pop()]
                for f in island:
                    for e in f.edges:
                        for nb in e.link_faces:
                            if nb in pending:pending.remove(nb);island.append(nb)
                origin=island[0].verts[0].co
                signed=sum(f.calc_area()*f.normal.dot(f.verts[0].co-origin) for f in island)
                if signed<=0:bad['inverted island']+=1
        bm.free()
    check(not bad,name+' '+str(dict(bad)))
    return {'triangles':len(data.loop_triangles),'vertices':len(data.vertices),'slot':mat,
            'bounds_m':[round(v,7) for v in lo+hi],'bad':dict(bad)}
for ext in ['blend','fbx','glb','demo']:
    f=ROOT/'assets/review_only/OreMonitor_Demo.glb' if ext=='demo' else models/('OreMonitor.'+ext)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    if ext=='blend':bpy.ops.wm.open_mainfile(filepath=str(f))
    elif ext=='fbx':bpy.ops.import_scene.fbx(filepath=str(f),use_image_search=False)
    else:bpy.ops.import_scene.gltf(filepath=str(f),merge_vertices=False)
    bpy.context.view_layer.update()
    obs=bpy.context.scene.objects
    check(set(o.name for o in obs)==names|{'OreMonitor_Root'},'object list')
    check(not bpy.data.actions and not bpy.data.lights and not bpy.data.cameras,'animation, camera or light')
    origin=obs['OreMonitor_Root']
    check(origin.type=='EMPTY' and max(abs(v-int(i==j)) for i,row in enumerate(origin.matrix_world) for j,v in enumerate(row))<.00001,'root')
    stats={name:examine(obs[name]) for name in sorted(names)}
    total=sum(r['triangles'] for r in stats.values())
    bounds=[(min if i<3 else max)(r['bounds_m'][i] for r in stats.values()) for i in range(6)]
    check(all(abs(a-b)<.00001 for a,b in zip(bounds,[-.49,-.162,-.378,.49,0,.378])),str(bounds))
    materials=set(o.active_material for o in obs if o.type=='MESH')
    check(len(materials)==7,'material count')
    images=[]
    for mat in materials:
        shader=mat.node_tree.nodes.get('Principled BSDF')
        check(shader is not None,mat.name+' shader')
        if mat.name.startswith(('OM | LED','OM | Display')):
            check(shader.inputs['Emission Strength'].default_value>0,mat.name+' emission')
        if mat.name=='OM | AR cover':
            check(abs(shader.inputs['Alpha'].default_value-.055)<.0001,mat.name+' alpha')
        if mat.name=='OM | Armour atlas':
            for inp in ['Base Color','Roughness','Metallic','Normal']:
                check(shader.inputs[inp].is_linked,mat.name+' '+inp)
    for mat in materials:
        for node in mat.node_tree.nodes:
            if node.type!='TEX_IMAGE':continue
            im=node.image
            check(im and (im.packed_file or Path(bpy.path.abspath(im.filepath)).exists()),mat.name+' missing texture')
            is_display=mat.name.startswith('OM | Display')
            if is_display:check(ext=='demo','unwanted preview image')
            check(list(im.size)==([2880,1760] if is_display else [2048,2048]),mat.name+' image size')
            images.append({'name':im.name,'packed':bool(im.packed_file),'color_space':im.colorspace_settings.name})
    check(len(images)==(3 if ext=='glb' else 4),'PBR image links '+str(len(images)))
    if ext in ('demo','glb'):
        blob=f.read_bytes()
        doc=json.loads(blob[20:20+struct.unpack_from('<I',blob,12)[0]])
        check(not any('uri' in i for i in doc['images']+doc['buffers']),'GLB external dependencies')
        check(len(doc['images'])==(4 if ext=='demo' else 3) and len(doc['materials'])==7,'GLB counts')
        screen=next(m for m in doc['materials'] if m['name'].startswith('OM | Display'))
        check(('emissiveTexture' in screen)==(ext=='demo'),'demo texture isolation')
        check('animations' not in doc and 'cameras' not in doc and 'KHR_lights_punctual' not in doc.get('extensionsUsed',[]),'GLB rig')
        check(all({'POSITION','NORMAL','TANGENT','TEXCOORD_0'}<=set(p['attributes']) for mesh in doc['meshes'] for p in mesh['primitives']),'glTF attributes')
        check(len([m for m in doc['materials'] if 'emissiveFactor' in m])==5,'GLB emission')
    if ext=='fbx':
        raw=f.read_bytes()
        for nm in ['BaseColor','NormalGL','Metallic','Roughness']:
            path='..\\textures\\OM_'+nm+'.png'
            check(path.encode() in raw and (models/path).is_file(),path)
    if ext!='blend':
        for name,row in stats.items():
            prev=report['formats']['blend']['objects'][name]
            check(prev['triangles']==row['triangles'],name+' lost triangles')
            check(all(abs(v-w)<.00001 for v,w in zip(row['bounds_m'],prev['bounds_m'])),name+' shifted')
    images.sort(key=lambda im:im['name'])
    report['formats'][ext]={'bytes':f.stat().st_size,'sha256':hashlib.sha256(f.read_bytes()).hexdigest(),
      'triangles':total,'vertices':sum(r['vertices'] for r in stats.values()),'materials':len(materials),
      'bounds_m':bounds,'images':images,'objects':stats}
    print(ext,total,bounds,images)
report['errors']=errors
report['status']='FAIL' if errors else 'PASS'
(ROOT/'docs').mkdir(exist_ok=True)
(ROOT/'docs/validation.json').write_text(json.dumps(report,indent=2),encoding='utf8')
print('VALIDATION',report['status'],errors)
if errors:raise RuntimeError('See docs/validation.json')
