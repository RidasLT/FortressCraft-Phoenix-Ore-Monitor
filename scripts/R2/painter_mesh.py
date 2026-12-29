# Reads the mesh Substance Painter stored inside the owner's project (HDF5 -> Allegorithmic variant of an ASSIMP binary dump).
# The .spp is opened read-only. Every array length is cross-checked; any mismatch aborts.
import h5py, numpy as np, struct
class R:
    def __init__(s, b, p=0): s.b, s.p = b, p
    def u32(s): v = struct.unpack_from("<I", s.b, s.p)[0]; s.p += 4; return v
    def u64(s): v = struct.unpack_from("<Q", s.b, s.p)[0]; s.p += 8; return v
    def f(s, n): v = np.frombuffer(s.b, "<f4", n, s.p).copy(); s.p += 4*n; return v
    def st(s): n = s.u32(); assert 0 < n < 200, (n, s.p); v = s.b[s.p:s.p+n]; s.p += n; return v.decode()
    def vec(s, n=None): c = s.u32(); assert n in (None, c), (c, n, s.p); return s.f(3*c).reshape(-1, 3)
def load(path):
    with h5py.File(path, "r") as f: b = f["paint/scene.assbin"][()].tobytes()
    assert b[:19] == b"ASSIMP.binary-dump."
    r = R(b, 512); assert r.u64() == len(b)-512; r.u32(); at = r.p; r.p = at+r.u64(); meshes = {}  # block sizes include their own 8 byte header
    count = r.u32(); assert count == 13, count
    for _ in range(count):
        at = r.p; end = at+r.u64(); name = r.st(); prim, material, flags = r.u32(), r.u32(), r.u32(); assert (prim, flags) == (4, 0x107), (name, prim, flags)
        d = {"material": material, "pos": r.vec()}; n = len(d["pos"])
        d["nor"], d["tan"], d["bit"] = r.vec(n), r.vec(n), r.vec(n); assert r.u32() == 2; d["uv"] = r.vec(n)[:, :2]
        nf = r.u32(); q = np.frombuffer(b, "<u4", nf*5, r.p).reshape(nf, 5); r.p += nf*20; assert (q[:, 0] == 1).all() and (q[:, 1] == 3).all() and q[:, 2:].max() < n
        d["idx"] = q[:, 2:].astype(np.int64); assert r.u32() == 0 and r.p == end, (name, r.p, end); meshes[name] = d
    return meshes, b, r.p
