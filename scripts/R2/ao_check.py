# Ray-cast reference AO on the untouched FBX geometry and compare it with the exported Armour AO channel.
import bpy, sys, numpy as np, random, math
from mathutils import Vector
from mathutils.bvhtree import BVHTree
npz, mask, out = sys.argv[sys.argv.index("--")+1:]
d = np.load(npz); img = bpy.data.images.load(mask); W, H = img.size
px = np.empty(W*H*4, np.float32); img.colorspace_settings.name = "Non-Color"; img.pixels.foreach_get(px); px = px.reshape(H, W, 4)
parts = sorted({k.split("/")[0] for k in d.files}); solid = [p for p in parts if p != "DisplayGlass"]
def tree(names):
    v = np.concatenate([d[n+"/pos"].reshape(-1, 3) for n in names]); return BVHTree.FromPolygons(v.tolist(), [(i, i+1, i+2) for i in range(0, len(v), 3)])
bvh, full = tree(solid), tree(parts)
rng = random.Random(7); dirs = []
for i in range(24):
    u, a = (i+.5)/24, i*2.399963; r = math.sqrt(u); dirs.append((r*math.cos(a), r*math.sin(a), math.sqrt(1-u)))
rows = []
arm = [p for p in solid if p in ("Fasteners","FrontFrame","LampBezels","MainHousing","OrangeTrim","RearMount","VentilationDetails")]
for name in arm:
    pos, uv, nor = d[name+"/pos"], d[name+"/uv"], d[name+"/nor"]
    area = np.linalg.norm(np.cross(pos[:,1]-pos[:,0], pos[:,2]-pos[:,0]), axis=1)/2; n = 2600
    pick = rng.choices(range(len(area)), weights=area.tolist(), k=n)
    for t in pick:
        a, b = rng.random(), rng.random()
        if a+b > 1: a, b = 1-a, 1-b
        w = (1-a-b, a, b)
        p = Vector(sum(w[i]*pos[t][i] for i in range(3))); N = Vector(sum(w[i]*nor[t][i] for i in range(3))).normalized()
        g = Vector(np.cross(pos[t][1]-pos[t][0], pos[t][2]-pos[t][0])).normalized(); g = g if g.dot(N) > 0 else -g
        q = sum(w[i]*uv[t][i] for i in range(3))
        T = g.orthogonal().normalized(); B = g.cross(T); o = p + g*.0004
        free = sum(1 for x, y, z in dirs if bvh.ray_cast(o, T*x+B*y+g*z, .25)[0] is None)/len(dirs)
        freeg = sum(1 for x, y, z in dirs if full.ray_cast(o, T*x+B*y+g*z, .25)[0] is None)/len(dirs)
        X = min(W-1, max(0, int(q[0]*W))); Y = min(H-1, max(0, int(q[1]*H)))
        rows.append((arm.index(name), free, px[Y, X, 1], px[Y, X, 0], px[Y, X, 3], freeg, area.sum(), t, q[0], q[1], p[0], p[1], p[2], g[0], g[1], g[2]))
r = np.array(rows); np.save(out, r)
print("AOCHECK part            area_cm2 visible%  baked(vis)  ref(vis)  visible&baked<0.10 %")
for i, n in enumerate(arm):
    s = r[r[:,0]==i]; v = s[s[:,1] > .3]
    print("AOCHECK %-20s %7.0f %6.1f %9.2f %9.2f %9.1f" % (n, s[0,6]*1e4, 100*len(v)/len(s), v[:,2].mean(), v[:,1].mean(), 100*(v[:,2] < .1).mean()))
