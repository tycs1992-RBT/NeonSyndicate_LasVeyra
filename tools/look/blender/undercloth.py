"""Cuts away the parts of a garment that lie fully under another one, so a shirt cannot poke through a coat when an arm hangs down.
Works on the finished LKW3 files that wardrobe.py writes. blender --background --factory-startup --python undercloth.py -- [+gear] <file.bytes>..."""
import os, struct, sys
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree


def _text(b, o): n = struct.unpack_from('<i', b, o)[0]; return b[o + 4:o + 4 + n].decode(), o + 4 + n


GEAR = ('glow', 'crystal', 'float', 'fur', 'metal', 'trim')  # the parts of a gear set that lie on top or stand out: never cut, never a cover


def strip(path, reach=.045, margin=.042, free=('hair', 'crystal', 'metal', 'steel')):
    b = open(path, 'rb').read(); o = 16; names = []
    for _ in range(2):
        n = struct.unpack_from('<i', b, o)[0]; o += 4; row = []
        for _ in range(n): s, o = _text(b, o); row.append(s)
        names.append(row)
    slots = names[1]; levels = struct.unpack_from('<i', b, o)[0]; o += 4; out = [b[:o]]; said = []
    for _ in range(levels):
        nv, nf = struct.unpack_from('<2i', b, o); o += 8; raw = np.frombuffer(b, np.uint8, nv * 28, o).reshape(nv, 28); o += nv * 28; T = np.frombuffer(b, '<u2', nf * 3, o).reshape(nf, 3).astype(int); o += nf * 6
        P = raw[:, :12].copy().view('<f4').reshape(nv, 3).astype(float); N = raw[:, 12:15].copy().view(np.int8).astype(float); N /= np.maximum(np.linalg.norm(N, axis=1, keepdims=True), 1e-6); slot = ((raw[:, 18] + .5) / 25).astype(int); ts = slot[T[:, 0]]
        t = BVHTree.FromPolygons(P.tolist(), T.tolist()); FN = np.cross(P[T[:, 1]] - P[T[:, 0]], P[T[:, 2]] - P[T[:, 0]]); FN /= np.maximum(np.linalg.norm(FN, axis=1, keepdims=True), 1e-9)
        if (FN * N[T].mean(1)).sum() < 0: FN = -FN
        loose = {i for i, s in enumerate(slots) if s.split('#')[0] in free}

        def covered(p, n, s):
            if s in loose: return False
            q = p + n * .0008; left = reach
            for _ in range(4):
                h = t.ray_cast(Vector(q), Vector(n), left)
                if h[0] is None: return False
                if ts[h[2]] != s and ts[h[2]] not in loose and FN[h[2]] @ n > .15: return True
                q = np.array(h[0]) + n * .0008; left -= h[3] + .0008
                if left <= 0: return False
            return False
        cv = np.array([covered(P[i], N[i], slot[i]) for i in range(nv)]); ok = cv[T].all(1); C = P[T].mean(1)
        for i in np.nonzero(ok)[0]: ok[i] = covered(C[i], unit(N[T[i]].mean(0)), ts[i])
        _, w = np.unique(np.round(P * 5000).astype(int), axis=0, return_inverse=True); W = w.ravel()[T]; edge = np.median(np.linalg.norm(P[T[:, 0]] - P[T[:, 1]], axis=1)); bad = ~ok
        for _ in range(max(1, int(round(margin / max(edge, .004))))): f = np.zeros(W.max() + 1, bool); f[W[bad]] = True; bad |= f[W].any(1)
        K = T[bad]; used = np.unique(K); new = np.zeros(nv, int); new[used] = np.arange(len(used)); out += [struct.pack('<2i', len(used), len(K)), raw[used].tobytes(), new[K].astype('<u2').tobytes()]; said.append('%d of %d' % (nf - len(K), nf))
    out.append(b[o:]); open(path, 'wb').write(b''.join(out)); print('STRIPPED', os.path.basename(path), ', '.join(said))


def unit(a): return a / max(np.linalg.norm(a), 1e-9)


if __name__ == '__main__' and '--' in sys.argv:
    a = sys.argv[sys.argv.index('--') + 1:]
    for p in a:
        if p != '+gear': strip(p, **(dict(reach=.05, margin=.045, free=GEAR) if '+gear' in a else {}))
