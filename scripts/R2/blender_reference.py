"""Blender only. Independent look check: the owner's original exported PNGs on Painter's own mesh and UVs, same camera and light as the lab's 'compare' picture."""
import bpy, numpy as np, math
from pathlib import Path
from mathutils import Vector
ROOT = Path(__file__).resolve().parents[2]; TEX = ROOT / "assets/textures/Ridas_Final"; D = np.load(ROOT / "build/R2/textures/reference.npz")
bpy.ops.wm.read_factory_settings(use_empty=True); s = bpy.context.scene
def img(slot, kind, color):
    i = bpy.data.images.load(str(TEX / f"OreMonitor_OM _ {slot}_{kind}.png")); i.colorspace_settings.name = "sRGB" if color else "Non-Color"; i.alpha_mode = "CHANNEL_PACKED"; return i
def material(slot, ao_intensity=.75, glow=0, alpha=False):
    m = bpy.data.materials.new(slot); m.use_nodes = True; t = m.node_tree; n = t.nodes; L = t.links.new; b = n["Principled BSDF"]
    def tex(kind, color): x = n.new("ShaderNodeTexImage"); x.image = img(slot, kind, color); return x
    base, mask, nor = tex("BaseMap", True), tex("MaskMap", False), tex("Normal", False); sep = n.new("ShaderNodeSeparateColor"); L(mask.outputs[0], sep.inputs[0]); L(sep.outputs[0], b.inputs["Metallic"])
    inv = n.new("ShaderNodeMath"); inv.operation = "SUBTRACT"; inv.inputs[0].default_value = 1; L(mask.outputs[1], inv.inputs[1]); L(inv.outputs[0], b.inputs["Roughness"])
    nm = n.new("ShaderNodeNormalMap"); L(nor.outputs[0], nm.inputs["Color"]); L(nm.outputs[0], b.inputs["Normal"])
    ao = n.new("ShaderNodeMath"); ao.operation = "MULTIPLY_ADD"; L(sep.outputs[1], ao.inputs[0]); ao.inputs[1].default_value = ao_intensity; ao.inputs[2].default_value = 1 - ao_intensity
    mul = n.new("ShaderNodeVectorMath"); mul.operation = "SCALE"; L(base.outputs[0], mul.inputs[0]); L(ao.outputs[0], mul.inputs["Scale"]); L(mul.outputs[0], b.inputs["Base Color"])
    if alpha: L(base.outputs[1], b.inputs["Alpha"])
    if glow: L(base.outputs[0], b.inputs["Emission Color"]); b.inputs["Emission Strength"].default_value = glow
    return m
mats = {}
for part in sorted({k.split("/")[0] for k in D.files if "/" in k}):
    P, N, U = D[part + "/p"], D[part + "/n"], D[part + "/uv"]; me = bpy.data.meshes.new(part); me.from_pydata(P.tolist(), [], np.arange(len(P)).reshape(-1, 3).tolist())
    uv = me.uv_layers.new(name="UV"); uv.data.foreach_set("uv", U.ravel()); me.polygons.foreach_set("use_smooth", [True] * len(me.polygons)); me.normals_split_custom_set(N.tolist())
    slot = "AR cover" if part == "DisplayGlass" else "Display - dynamic UV0" if part == "DisplaySurface" else part.replace("Indicator_", "LED ") if part.startswith("Indicator_") else "Armour atlas"
    if slot not in mats: mats[slot] = material(slot, alpha=slot == "AR cover", glow=1.2 if slot.startswith("LED") else 0)
    me.materials.append(mats[slot]); s.collection.objects.link(bpy.data.objects.new(part, me))
room = D["room"]; h, w, _ = room.shape; env = bpy.data.images.new("room", w, h, float_buffer=True); env.colorspace_settings.name = "Linear Rec.709"; env.pixels.foreach_set(np.concatenate([room, np.ones((h, w, 1), "f4")], -1).ravel())
wd = bpy.data.worlds.new("Room"); s.world = wd; wd.use_nodes = True; e = wd.node_tree.nodes.new("ShaderNodeTexEnvironment"); e.image = env; wd.node_tree.links.new(e.outputs[0], wd.node_tree.nodes["Background"].inputs[0])
B = lambda x, y, z: Vector((-x, -z, y))  # Unity prefab space to Blender
sun = bpy.data.lights.new("Key", "SUN"); sun.energy = 2.2; sun.color = (1, .95 ** 2.2, .88 ** 2.2); sun.angle = .01; so = bpy.data.objects.new("Key", sun); s.collection.objects.link(so); so.rotation_euler = (-B(1.2, 1.5, 2)).to_track_quat("-Z", "Y").to_euler()
cam = bpy.data.cameras.new("Cam"); co = bpy.data.objects.new("Cam", cam); s.collection.objects.link(co); s.camera = co; cam.sensor_fit = "VERTICAL"; cam.angle = math.radians(23); cam.clip_start = .01
s.render.engine = "CYCLES"; s.cycles.samples = 96; s.cycles.use_denoising = True; s.render.film_transparent = True; s.render.image_settings.color_mode = "RGBA"
try:
    p = bpy.context.preferences.addons["cycles"].preferences; p.compute_device_type = "OPTIX"; p.get_devices(); [setattr(d, "use", d.type == "OPTIX") for d in p.devices]; s.cycles.device = "GPU"
except Exception as x: print("CPU", x)
s.view_settings.view_transform = "Standard"; s.view_settings.exposure = math.log2(1 / 1.2); s.render.resolution_x, s.render.resolution_y = 1600, 1200
out = ROOT / "logs/R2/reference"; out.mkdir(exist_ok=True)
for name, eye in {"front": (1.28, .62, 1.95), "face": (0, 0, 2.35), "rear": (-.75, .4, -2.1)}.items():
    co.location = B(*eye); co.rotation_euler = (B(0, 0, .08) - co.location).to_track_quat("-Z", "Y").to_euler(); s.render.filepath = str(out / f"blender_{name}.png"); bpy.ops.render.render(write_still=True)
print("REFERENCE DONE")
