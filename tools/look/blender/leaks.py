"""Finds holes in kit parts. The game draws one side of a face only, so a gap between two stones shows the sky behind.
Rays from outside must meet the front of a face first; a ray that meets a back first went through a hole.
Run: blender -b --factory-startup -P leaks.py -- <kit folder> [+rays=400000] [+low=0] [+through] [+together] <part> [<part> ...]
+through: count only rays that meet nothing at all behind such a back, so one really looks through the part.
+together: the parts stand in one frame (a place) and close each other. +low: no ray starts under this height (share of the
part's height, -1 = from below as well). A part name that ends in * means all that begin so."""
import sys, os, struct, math, glob, numpy as np
from mathutils.bvhtree import BVHTree
from mathutils import Vector


def read(path, level=0):
    """vertices (Unity: y up), triangles, slot of every triangle"""
    b = open(path, 'rb').read(); assert b[:4] == b'LKM1', path; o = 4; levels, = struct.unpack_from('<i', b, o); o += 4
    for l in range(levels):
        nv, ns = struct.unpack_from('<ii', b, o); o += 8; slots = []
        for _ in range(ns):
            n, = struct.unpack_from('<i', b, o); o += 4; name = b[o:o + n].decode('ascii'); o += n; first, count = struct.unpack_from('<ii', b, o); o += 8; slots.append((name, first, count))
        raw = np.frombuffer(b, np.uint8, nv * 24, o).reshape(nv, 24); o += nv * 24; total = max(f + c for _, f, c in slots); idx = np.frombuffer(b, '<u4', total, o).reshape(-1, 3); o += total * 4
        if l == level:
            V = raw[:, :12].copy().view('<f4').reshape(-1, 3).astype(float); N = raw[:, 12:15].copy().view(np.int8).astype(float); kind = np.zeros(len(idx), int)
            for s, (_, f, c) in enumerate(slots): kind[f // 3:(f + c) // 3] = s
            return V, idx.astype(int), N, kind, [s[0] for s in slots]


def scan(parts, rays, low, seed=5, through=False):
    """parts: list of (V, T, N, kind, names); returns share of leaking rays and the places where they came in"""
    V, T, NN, names = [], [], [], []; base = 0
    for v, t, n, k, s in parts: V.append(v); T.append(t + base); NN.append(n); names += [s[i] for i in k]; base += len(v)
    V = np.concatenate(V); T = np.concatenate(T); NN = np.concatenate(NN); a, b, c = V[T[:, 0]], V[T[:, 1]], V[T[:, 2]]; G = np.cross(b - a, c - a); L = np.linalg.norm(G, axis=1); keep = L > 1e-9
    sign = np.sign((G[keep] * NN[T[keep][:, 0]]).sum()); tree = BVHTree.FromPolygons([tuple(q) for q in V], [tuple(q) for q in T[keep].tolist()], all_triangles=True); G = G[keep] * sign; names = [n for n, k in zip(names, keep) if k]
    g = np.random.default_rng(seed); lo, hi = V.min(0), V.max(0); mid, R = (lo + hi) / 2, np.linalg.norm(hi - lo) * .75 + .1; area = np.linalg.norm(G, axis=1); pick = g.choice(len(area), rays, p=area / area.sum()); TT = T[keep][pick]
    u = g.random((rays, 2)); f = u.sum(1) > 1; u[f] = 1 - u[f]; tgt = V[TT[:, 0]] + (V[TT[:, 1]] - V[TT[:, 0]]) * u[:, :1] + (V[TT[:, 2]] - V[TT[:, 0]]) * u[:, 1:]
    d = g.normal(size=(rays, 3)); d /= np.linalg.norm(d, axis=1)[:, None]
    if low >= 0: d[:, 1] = np.abs(d[:, 1]) * .8
    start = tgt + d * 2 * R; bad = {}; ways = np.zeros(3); hits = 0; n = 0; floor = lo[1] + low * (hi[1] - lo[1])
    for s, w in zip(start, -d):
        p, _, i, _ = tree.ray_cast(Vector(s), Vector(w))
        if p is None: continue
        n += 1
        if (G[i] * w).sum() > 0:
            # the game does not draw this back side: does the eye meet anything behind it, or does it look right through?
            if through:
                q = p
                for _ in range(24):
                    q, _, j, _ = tree.ray_cast(q + Vector(w) * R * 1e-5, Vector(w))
                    if q is None or (G[j] * w).sum() < 0: break
                if q is not None: continue
            hits += 1; key = tuple(np.round(np.array((p.x, p.y, p.z)) / max(.5, R / 30)).astype(int)); q = bad.setdefault(key, [0, np.zeros(3), names[i], np.zeros(3)]); q[0] += 1; q[1] += np.array((p.x, p.y, p.z)); q[3] -= w; ways -= w
    top = sorted(bad.values(), key=lambda q: -q[0])[:14]
    return hits / max(1, n), [(q[0], tuple(float(x) for x in np.round(q[1] / q[0], 1)), q[2], 'seen from', tuple(float(x) for x in np.round(q[3] / q[0], 1))) for q in top], len(T)


if __name__ == '__main__':
    A = sys.argv[sys.argv.index('--') + 1:]; kit = A[0]; rays, low, both, through = 400000, 0., False, False; want = []
    for q in A[1:]:
        if q.startswith('+rays='): rays = int(q[6:])
        elif q.startswith('+low='): low = float(q[5:])
        elif q == '+together': both = True
        elif q == '+through': through = True
        elif q.endswith('*'): want += sorted(os.path.basename(f)[:-6] for f in glob.glob(kit + '/' + q + '.bytes'))
        else: want.append(q)
    if both:
        s, top, n = scan([read(kit + '/' + w + '.bytes') for w in want], rays, low, through=through); print('LEAK together %.4f%% of the rays, %d triangles %s' % (100 * s, n, top))
    else:
        for w in want:
            try: s, top, n = scan([read(kit + '/' + w + '.bytes')], rays, low, through=through); print('LEAK %-28s %7.3f%% tris %5d %s' % (w, 100 * s, n, top[:3]))
            except Exception as e: print('LEAK', w, 'not read', repr(e)[:90])
