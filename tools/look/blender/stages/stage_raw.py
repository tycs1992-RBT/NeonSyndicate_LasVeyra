"""Reads the plain body of one pet stage (raw_<archetype>_<stage>.bin, written by PetRaw.exe) in the shape beasts.read gives, and hooks it into clay.Model:
   import stage_raw; stage_raw.hook()      then  m = pets.Pet(r'...raw_quartz_guide_2.bin', seed)
Axes are Blender's: x to the side, y forward (the head), z up. Metres, one to one with the game."""
import os, sys, struct
import numpy as np
TOOLS = 'C:/games/NeonSyndicate_LookRevamp/tools/look/blender'
if TOOLS not in sys.path: sys.path.insert(0, TOOLS)


def read(path):
    b = open(path, 'rb').read(); nv, nt, nb = struct.unpack_from('<3i', b, 0); o = 12

    def take(kind, *shape):
        nonlocal o
        n = int(np.prod(shape)); a = np.frombuffer(b, kind, n, o).reshape(shape).copy(); o += n * 4; return a
    V = take('<f4', nv, 3).astype(float)[:, [0, 2, 1]]; uv = take('<f4', nv, 2).astype(float); slot = take('<i4', nv); bi = take('<i4', nv, 4); bw = take('<f4', nv, 4).astype(float); T = take('<i4', nt, 3)
    names = []; par = []; at = []
    for _ in range(nb):
        p, x, y, z, n = struct.unpack_from('<ifffi', b, o); o += 20; names.append(b[o:o + n].decode()); o += n; par.append(p); at.append((x, z, y))
    w = np.zeros((nv, nb)); np.add.at(w, (np.arange(nv)[:, None], np.clip(bi, 0, nb - 1)), bw); e1 = V[T[:, 1]] - V[T[:, 0]]; e2 = V[T[:, 2]] - V[T[:, 0]]; f = np.cross(e1, e2); N = np.zeros_like(V)
    for i in range(3): np.add.at(N, T[:, i], f)
    N /= np.maximum(np.linalg.norm(N, axis=1, keepdims=True), 1e-9)
    return dict(V=V, N=N, T=T, slot=slot, uv=uv, W=w / np.maximum(w.sum(1, keepdims=True), 1e-6), names=names, par=np.array(par), at=np.array(at, float))


def hook():
    import beasts; import pets; beasts.read = read; pets.B.read = read; return pets
