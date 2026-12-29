"""Blender only. Reuse the Stage I studio without running its render queue or saving the model."""
from pathlib import Path
studio=Path(__file__).resolve().parents[1]/"render_review.py"
__file__=str(studio)
exec(compile(studio.read_text(encoding='utf-8').split('def want(num):')[0], str(studio),'exec'))
out=ROOT/'assets/icons'
out.mkdir(exist_ok=True)
s.render.film_transparent=True
s.render.image_settings.color_mode='RGBA'
s.render.image_settings.color_depth='8'
s.cycles.samples=64
s.use_nodes=False
cyclo.hide_render=True
# Fit projected corners tightly into a square without clipping or changing geometry.
from bpy_extras.object_utils import world_to_camera_view
s.render.resolution_x=s.render.resolution_y=1024
for title,angle,height in [('Inventory',36,14),('Menu',-19,9)]:
    t=radians(angle)
    view((2.25*sin(t),-.081-2.25*cos(t),2.25*math.tan(radians(height))),look=(0,-.081,0),lens=70)
    bpy.context.view_layer.update()
    pts=[ob.matrix_world@v.co for ob in root.children for v in ob.data.vertices]
    for i in range(2):
        uv=[world_to_camera_view(s,cam,x) for x in pts]
        xmin,xmax=min(x.x for x in uv),max(x.x for x in uv)
        ymin,ymax=min(x.y for x in uv),max(x.y for x in uv)
        if i==0:
            cam.data.lens*=.944/max(xmax-xmin,ymax-ymin)
        else:
            cam.data.shift_x=(xmin+xmax)/2-.5
            cam.data.shift_y=(ymin+ymax)/2-.5
    print(title,angle,height,cam.data.lens)
    render(title+'_1024',1024,1024)
    for size in ([512,256,128,64] if title=='Inventory' else [256]):
        im=bpy.data.images.load(str(out/(title+'_1024.png')),check_existing=False)
        im.scale(size,size)
        im.filepath_raw=str(out/(title+'_'+str(size)+'.png'))
        im.file_format='PNG'
        im.save()
        bpy.data.images.remove(im)
    cam.data.shift_x=cam.data.shift_y=0
