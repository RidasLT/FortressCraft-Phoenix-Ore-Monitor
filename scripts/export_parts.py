# Chamfer, unwrap and consolidate each semantic group, retaining independent solid islands.
elements=defaultdict(list)
for (name,bv,edge,segments),(vs,fs,ids) in bins.items():
    geo=bpy.data.meshes.new(name)
    geo.from_pydata(vs,[],fs)
    geo.update()
    assert not geo.validate(verbose=True),name
    item=obj(name,geo)
    def focus():
        bpy.ops.object.select_all(action='DESELECT')
        item.select_set(True)
        bpy.context.view_layer.objects.active=item
    focus()
    for j in range(7): geo.materials.append(armor)
    for f,k in zip(geo.polygons,ids):f.material_index=k
    if bv:
        mod=item.modifiers.new('Machining radius','BEVEL')
        mod.width=bv/1000
        mod.segments=segments
        mod.limit_method='ANGLE'
        mod.angle_limit=.24
        mod.use_clamp_overlap=True
        mod.material=edge if edge!=None else -1
        mod.harden_normals=False
        bpy.ops.object.modifier_apply(modifier=mod.name)
    mesh=item.data
    bm=bmesh.new()
    bm.from_mesh(mesh)
    bmesh.ops.triangulate(bm,faces=[f for f in bm.faces if len(f.verts)>4],ngon_method='BEAUTY')
    bm.to_mesh(mesh)
    bm.free()
    mesh.update()
    uv=mesh.uv_layers.new(name='UVMap')
    for poly in mesh.polygons:
        normal=poly.normal
        axis=max(range(3),key=lambda a:abs(normal[a]))
        cx,cy,sc=regions[poly.material_index]
        for lix in poly.loop_indices:
            x,y,z=mesh.vertices[mesh.loops[lix].vertex_index].co
            u,v=[(-y,z),(x,z),(x,-y)][axis]
            if name=='DisplaySurface' or (name=='DisplayGlass' and axis==1):
                u,v=.5+x/.72,.5+z/.44
            else:
                u,v=cx+1.93*sc*u,cy+1.93*sc*v
            uv.data[lix].uv=(u,v)
    mesh.materials.clear()
    mesh.materials.append(panel if name=='DisplaySurface' else glass if name=='DisplayGlass' else emit[name[10:]] if name.startswith('Indicator_') else armor)
    for poly in mesh.polygons: poly.material_index=0
    elements[name].append(item)
for name,group in elements.items():
    bpy.ops.object.select_all(action='DESELECT')
    for ob in group: ob.select_set(True)
    item=group[0]
    bpy.context.view_layer.objects.active=item
    if len(group)>1:bpy.ops.object.join()
    item.name=name
    item.data.name=name+'.edit'
    item.parent=root
    # Keep local pivots useful for replacing the display / indicator modules.
    if name.startswith(('Display','Indicator')):
        bpy.ops.object.origin_set(type='ORIGIN_GEOMETRY',center='BOUNDS')
    if name.startswith('Indicator'):item['emission']='Independent LED, no scene light'
    if name.startswith('Indicator') or name=='DisplaySurface':
        item.visible_diffuse=False
        item.visible_glossy=False
        item.visible_transmission=False
        item.active_material.cycles.emission_sampling='NONE'
    if name=='DisplaySurface':item['UV0']='Front, width 720 by 440 mm, origin lower left. Replace material with HUD.'
    print(name,len(item.data.vertices),len(item.data.polygons))
bpy.ops.object.select_all(action='DESELECT')
root.select_set(True)
bpy.context.view_layer.objects.active=root
# Open with the product at a useful size and the shared atlas visible in Material Preview.
tree.nodes.active=next(n for n in tree.nodes if n.type=='TEX_IMAGE' and n.image.name=='OM_BaseColor.png')
from mathutils import Quaternion
for area in bpy.context.screen.areas:
    if area.type=='VIEW_3D':
        s=area.spaces.active
        s.overlay.show_overlays=False
        s.shading.color_type='TEXTURE'
        s.shading.show_cavity=True
        s.shading.type='MATERIAL'
        s.shading.studiolight_background_alpha=0.0
        s.region_3d.view_distance=1.64
        s.region_3d.view_location=(0,-.08,0)
        s.region_3d.view_rotation=Quaternion((0,0,1),-.25) @ Quaternion((1,0,0),1.42)
        s.clip_start=.003
        s.region_3d.view_perspective='ORTHO'
# First save establishes the relative texture root. Pack files for a stand-alone edit master.
for img in bpy.data.images:
    if img.source=='FILE' and img.name.startswith('OM_'):img.filepath=str(TEX/img.name)
bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'OreMonitor.blend'),compress=True)
bpy.ops.file.make_paths_relative()
bpy.ops.file.pack_all()
bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'OreMonitor.blend'),compress=True)
if '--draft' not in sys.argv:
    bpy.ops.export_scene.fbx(filepath=str(OUT/'OreMonitor.fbx'),object_types={'EMPTY','MESH'},use_selection=False,
        path_mode='RELATIVE',embed_textures=False,global_scale=1,apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',
        use_space_transform=True,axis_forward='-Z',axis_up='Y',bake_anim=False,mesh_smooth_type='FACE',use_triangles=True)
    bpy.ops.export_scene.gltf(filepath=str(OUT/'OreMonitor.glb'),export_format='GLB',export_apply=True,export_yup=True,
        export_texcoords=True,export_normals=True,export_tangents=True,export_materials='EXPORT',
        export_animations=False,export_cameras=False,export_lights=False,export_image_format='AUTO')
    print('Production exports complete.')
    # Extra self-contained owner's review file. Production data above stays untouched.
    review=ROOT/'assets/review_only'
    card=panel.node_tree.nodes.new('ShaderNodeTexImage')
    card.image=bpy.data.images.load(str(review/'Panel_Green.png'))
    dsp=panel.node_tree.nodes.get('Principled BSDF')
    panel.node_tree.links.new(card.outputs[0],dsp.inputs['Emission Color'])
    dsp.inputs['Emission Strength'].default_value=1.36
    bpy.ops.export_scene.gltf(filepath=str(review/'OreMonitor_Demo.glb'),export_format='GLB',export_apply=True,
        export_texcoords=True,export_normals=True,export_tangents=True,export_animations=False,
        export_cameras=False,export_lights=False,export_image_format='AUTO')
