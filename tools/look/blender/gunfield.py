"""Sculpting with distance fields (runs inside Blender, numpy and its own openvdb). Shapes of one material melt into each
other where they meet, as if they were modelled in clay, and come out as one closed skin that is then cut to few faces.
One Field holds one material of a thing; fields of other materials push through each other with a clean line.
Axes as in kitlib while modelling: x across, y forward, z up. Metres."""
import bpy, math, numpy as np, openvdb as vdb
import kitlib

PI = math.pi


def arr(*v): return np.array(v, float)
def unit(v): v = np.asarray(v, float); return v / max(1e-12, np.linalg.norm(v))


def spline(P, n=6):
    """a smooth line through the given points (rows), n steps for each span"""
    P = np.asarray(P, float); one = P.ndim == 1; P = P[:, None] if one else P
    if len(P) < 3 or n <= 1:
        t = np.linspace(0, len(P) - 1, max(2, (len(P) - 1) * max(1, n) + 1)); i = np.minimum(t.astype(int), len(P) - 2); f = (t - i)[:, None]; out = P[i] * (1 - f) + P[i + 1] * f
        return out[:, 0] if one else out
    Q = np.concatenate([[2 * P[0] - P[1]], P, [2 * P[-1] - P[-2]]]); out = []
    for i in range(1, len(Q) - 2):
        a, b, c, d = Q[i - 1:i + 3]
        for k in range(n): t = k / n; out.append(.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    out.append(P[-1]); out = np.array(out); return out[:, 0] if one else out


def frame(fwd, up=(0, 0, 1)):
    """a turned frame whose y runs along fwd: columns are the own x, y, z"""
    y = unit(fwd); u = np.asarray(up, float); u = u if abs(np.dot(unit(u), y)) < .98 else arr(1, 0, 0); x = unit(np.cross(y, u)); return np.stack([x, y, np.cross(x, y)], 1)


def turn(axis, deg):
    a = math.radians(deg); x, y, z = unit(axis); c, s = math.cos(a), math.sin(a); C = 1 - c
    return np.array([[c + x * x * C, x * y * C - z * s, x * z * C + y * s], [y * x * C + z * s, c + y * y * C, y * z * C - x * s], [z * x * C - y * s, z * y * C + x * s, c + z * z * C]])


class Field:
    """One material as a distance field on a grid of cells of size h"""
    def __init__(s, lo, hi, h):
        s.h = h; s.lo = np.array(lo, float); s.n = tuple(int(math.ceil((b - a) / h)) + 1 for a, b in zip(lo, hi)); s.D = np.full(s.n, 1., np.float32)
        s.ax = [(s.lo[i] + h * np.arange(s.n[i])).astype(np.float32) for i in range(3)]; s.empty = True

    def _cut(s, lo, hi):
        out = []
        for i in range(3):
            a = max(0, int(math.floor((lo[i] - s.lo[i]) / s.h))); b = min(s.n[i], int(math.ceil((hi[i] - s.lo[i]) / s.h)) + 1)
            if b - a < 2: return None
            out.append(slice(a, b))
        return tuple(out)

    def _grid(s, sl): return s.ax[0][sl[0]][:, None, None], s.ax[1][sl[1]][None, :, None], s.ax[2][sl[2]][None, None, :]

    def merge(s, sl, d, k=0., op='+'):
        D = s.D[sl]; d = np.broadcast_to(d, D.shape)
        if op == '+':
            if k > 0: t = np.clip(.5 + .5 * (D - d) / k, 0, 1); s.D[sl] = D + (d - D) * t - k * t * (1 - t)
            else: s.D[sl] = np.minimum(D, d)
            s.empty = False
        elif op == '-':
            e = -d
            if k > 0: t = np.clip(.5 + .5 * (e - D) / k, 0, 1); s.D[sl] = D + (e - D) * t + k * t * (1 - t)
            else: s.D[sl] = np.maximum(D, e)
        else: s.D[sl] = np.maximum(D, d)

    def put(s, fn, lo, hi, k=0., op='+', mir=False):
        """fn(x, y, z) gives the distance; lo and hi hold the shape. mir: the same once more on the other side of x = 0"""
        lo, hi = np.minimum(lo, hi), np.maximum(lo, hi); pad = 4 * s.h + k; sl = s._cut(lo - pad, hi + pad)
        if sl is not None: s.merge(sl, fn(*s._grid(sl)), k, op)
        if mir:
            a, b = arr(-hi[0], lo[1], lo[2]), arr(-lo[0], hi[1], hi[2]); sl = s._cut(a - pad, b + pad)
            if sl is not None: X, Y, Z = s._grid(sl); s.merge(sl, fn(-X, Y, Z), k, op)
        return s

    def carve(s, fn, lo, hi, mir=False):
        """fn(x, y, z) metres are cut into the skin (below 0: raised) inside the box lo..hi"""
        lo, hi = np.minimum(lo, hi), np.maximum(lo, hi)
        for side in ((1, -1) if mir else (1,)):
            a, b = (lo, hi) if side > 0 else (arr(-hi[0], lo[1], lo[2]), arr(-lo[0], hi[1], hi[2])); sl = s._cut(a, b)
            if sl is not None: X, Y, Z = s._grid(sl); s.D[sl] = s.D[sl] + fn(X * side, Y, Z)
        return s

    @staticmethod
    def _own(X, Y, Z, o, R):
        dx, dy, dz = X - o[0], Y - o[1], Z - o[2]
        return tuple(R[0, i] * dx + R[1, i] * dy + R[2, i] * dz for i in range(3))

    def ball(s, c, r, R=None, **kw):
        """an egg: r one number or three (x, y, z of its own frame R)"""
        r = np.broadcast_to(np.asarray(r, float), (3,)); R = np.eye(3) if R is None else R; c = np.asarray(c, float)
        def fn(X, Y, Z):
            q = s._own(X, Y, Z, c, R); a = np.sqrt(sum((q[i] / r[i]) ** 2 for i in range(3))); b = np.sqrt(sum((q[i] / r[i] ** 2) ** 2 for i in range(3)))
            return np.where(b > 1e-6, a * (a - 1) / np.maximum(b, 1e-6), -r.min())
        e = np.abs(R) @ r; return s.put(fn, c - e, c + e, **kw)

    def slab(s, c, half, R=None, r=.002, **kw):
        """a box with round edges"""
        half = np.asarray(half, float); R = np.eye(3) if R is None else R; c = np.asarray(c, float)
        def fn(X, Y, Z):
            q = s._own(X, Y, Z, c, R); a = [np.abs(q[i]) - half[i] + r for i in range(3)]
            return np.sqrt(sum(np.maximum(v, 0) ** 2 for v in a)) + np.minimum(np.maximum(np.maximum(a[0], a[1]), a[2]), 0) - r
        e = np.abs(R) @ half; return s.put(fn, c - e, c + e, **kw)

    def ring(s, c, big, small, R=None, **kw):
        """a ring round the own y"""
        R = np.eye(3) if R is None else R; c = np.asarray(c, float)
        def fn(X, Y, Z):
            q = s._own(X, Y, Z, c, R); return np.sqrt((np.sqrt(q[0] ** 2 + q[2] ** 2) - big) ** 2 + q[1] ** 2) - small
        e = np.abs(R) @ arr(big + small, small, big + small); return s.put(fn, c - e, c + e, **kw)

    def tube(s, path, rad, n=6, flat=None, k=0., op='+', mir=False):
        """a rope through the points with its own thickness at each; flat = (direction, factor): thinner or thicker that way"""
        P = spline(path, n); r = np.maximum(spline(np.broadcast_to(np.asarray(rad, float), (len(path),)).copy(), n), s.h * .3)
        for side in ((1, -1) if mir else (1,)):
            Q = P * arr(side, 1, 1); big = r.max() * (max(1, flat[1]) if flat else 1); pad = big + 4 * s.h + k; sl = s._cut(Q.min(0) - pad, Q.max(0) + pad)
            if sl is None: continue
            T = np.full([b.stop - b.start for b in sl], 1., np.float32); ax = [s.ax[i][sl[i]] for i in range(3)]
            fn = unit(np.asarray(flat[0], float) * arr(side, 1, 1)) if flat else None
            for a, b, ra, rb in zip(Q[:-1], Q[1:], r[:-1], r[1:]):
                e = max(ra, rb) * (max(1, flat[1]) if flat else 1) + 4 * s.h + k; lo, hi = np.minimum(a, b) - e, np.maximum(a, b) + e; w = [slice(int(np.searchsorted(ax[i], lo[i])), int(np.searchsorted(ax[i], hi[i]))) for i in range(3)]
                if min(q.stop - q.start for q in w) < 1: continue
                X, Y, Z = ax[0][w[0]][:, None, None] - a[0], ax[1][w[1]][None, :, None] - a[1], ax[2][w[2]][None, None, :] - a[2]; d = b - a
                if flat:
                    f = 1 / flat[1] - 1; m = (X * fn[0] + Y * fn[1] + Z * fn[2]) * f; X, Y, Z = X + fn[0] * m, Y + fn[1] * m, Z + fn[2] * m; d = d + fn * (d @ fn) * f
                l = max(1e-12, d @ d); t = np.clip((X * d[0] + Y * d[1] + Z * d[2]) / l, 0, 1); q = np.sqrt((X - t * d[0]) ** 2 + (Y - t * d[1]) ** 2 + (Z - t * d[2]) ** 2) - (ra + (rb - ra) * t)
                if flat: q = q * min(1, flat[1])
                T[tuple(w)] = np.minimum(T[tuple(w)], q)
            s.merge(sl, T, k, op)
        return s

    def loft(s, ys, rx, rz, cz=0., cx=0., p=2., at=None, cap0=None, cap1=None, mod=None, wall=0., n=8, k=0., op='+', mir=False):
        """a body along the own y with its own half width and half height at every station. cap0, cap1: functions of the angle
        (0 = +x, pi/2 = up) that move the two ends; mod(angle, y): factor on the radius (ribs, keels, flutes); wall: hollow,
        open at the far end"""
        ys = np.asarray(ys, float); m = len(ys); f = lambda v: spline(np.broadcast_to(np.asarray(v, float), (m,)).copy(), n)
        yy, A, B, CZ, CX = f(ys), np.maximum(f(rx), 1e-4), np.maximum(f(rz), 1e-4), f(cz), f(cx); order = np.argsort(yy, kind='stable'); yy = yy[order]; A, B, CZ, CX = A[order], B[order], CZ[order], CX[order]
        o, R = (np.zeros(3), np.eye(3)) if at is None else (np.asarray(at[0], float), at[1]); y0, y1 = yy[0], yy[-1]; th = np.linspace(-PI, PI, 65)
        e0 = min(0, float(np.min(cap0(th)))) if cap0 else 0; e1 = max(0, float(np.max(cap1(th)))) if cap1 else 0; g = 1. if mod is None else max(1., max(float(np.max(mod(th, y))) for y in yy))
        def fn(X, Y, Z):
            x, y, z = (X, Y, Z) if at is None else s._own(X, Y, Z, o, R); a, b, u, v = np.interp(y, yy, A), np.interp(y, yy, B), x - np.interp(y, yy, CX), z - np.interp(y, yy, CZ)
            t = np.arctan2(v / b, u / a) if (cap0 or cap1 or mod) else None; w = mod(t, y) if mod else 1.
            def shell(a, b): q = (np.abs(u / a) ** p + np.abs(v / b) ** p) ** (1 / p) / w; return (q - 1) * np.minimum(a, b)
            d = shell(a, b)
            if wall > 0: d = np.maximum(d, -shell(np.maximum(a - wall, 1e-4), np.maximum(b - wall, 1e-4)))
            return np.maximum(np.maximum(d, (y0 + (cap0(t) if cap0 else 0)) - y), y - (y1 + (cap1(t) if cap1 else 0)))
        c = np.array([(CX[i] + sx * A[i] * g, y, CZ[i] + sz * B[i] * g) for i in range(len(yy)) for y in (yy[i] + (e0 if i == 0 else 0), yy[i] + (e1 if i == len(yy) - 1 else 0)) for sx in (-1, 1) for sz in (-1, 1)]) @ R.T + o
        return s.put(fn, c.min(0), c.max(0), k=k, op=op, mir=mir)

    # ---- reading
    def at(s, P):
        q = (np.asarray(P, float) - s.lo) / s.h; q = np.clip(q, 0, np.array(s.n) - 1.001); i = q.astype(int); f = q - i; r = 0
        for a in (0, 1):
            for b in (0, 1):
                for c in (0, 1): r = r + s.D[i[:, 0] + a, i[:, 1] + b, i[:, 2] + c] * (f[:, 0] if a else 1 - f[:, 0]) * (f[:, 1] if b else 1 - f[:, 1]) * (f[:, 2] if c else 1 - f[:, 2])
        return r

    def normal(s, P, e=None):
        e = e or s.h * .8; g = np.stack([s.at(P + d) - s.at(P - d) for d in np.eye(3) * e], 1); return g / np.maximum(np.linalg.norm(g, axis=1, keepdims=True), 1e-9)

    def bend(s, P, e):
        """how much the skin bulges at a point: above 0 an edge, below 0 a groove"""
        return np.mean([np.clip(s.at(P + d), -2 * e, 2 * e) for v in np.eye(3) * e for d in (v, -v)], 0) / e

    def skin(s):
        """the closed skin: vertices, quads"""
        c = 4 * s.h; D = np.clip(s.D, -c, c); D[0], D[-1], D[:, 0], D[:, -1], D[:, :, 0], D[:, :, -1] = c, c, c, c, c, c; g = vdb.FloatGrid(c); g.copyFromArray(D.copy()); P, T, Q = g.convertToPolygons(isovalue=0., adaptivity=0.); V = s.lo + np.asarray(P, float) * s.h; Q = np.asarray(Q, int).reshape(-1, 4)
        if len(Q):   # out is out
            a = V[Q[:400]]; n = np.cross(a[:, 2] - a[:, 0], a[:, 3] - a[:, 1])
            if ((s.normal(a.mean(1)) * n).sum(1) > 0).mean() < .5: Q = Q[:, ::-1]
        return V, Q


def thin(V, F, want):
    """fewer faces: V, faces (3 or 4 corners) to about want triangles"""
    me = bpy.data.meshes.new('thin'); F = np.asarray(F, np.int32); m = F.shape[1]; me.vertices.add(len(V)); me.vertices.foreach_set('co', np.asarray(V, np.float32).ravel()); me.loops.add(F.size); me.loops.foreach_set('vertex_index', F.ravel()); me.polygons.add(len(F))
    me.polygons.foreach_set('loop_start', np.arange(len(F), dtype=np.int32) * m); me.polygons.foreach_set('loop_total', np.full(len(F), m, np.int32)); me.update(calc_edges=True); ob = bpy.data.objects.new('thin', me); bpy.context.scene.collection.objects.link(ob)
    tris = len(F) * (m - 2); d = ob.modifiers.new('d', 'DECIMATE'); d.ratio = min(1., want / max(1, tris)); d.use_collapse_triangulate = True; dg = bpy.context.evaluated_depsgraph_get(); ev = ob.evaluated_get(dg); m2 = ev.to_mesh(); m2.calc_loop_triangles()
    W = np.empty(len(m2.vertices) * 3, np.float32); m2.vertices.foreach_get('co', W); T = np.empty(len(m2.loop_triangles) * 3, np.int32); m2.loop_triangles.foreach_get('vertices', T); ev.to_mesh_clear(); bpy.data.objects.remove(ob); bpy.data.meshes.remove(me)
    return W.reshape(-1, 3).astype(float), T.reshape(-1, 3).astype(int)


class Thing:
    """One sculpted thing at one level of detail: fields by slot, and hard pieces (tubes, turned parts, cut stones) in a Kit"""
    def __init__(s, seed, lod, lo, hi, h):
        s.lod = lod; s.h = h * (1 if lod == 0 else 1.2); s.lo, s.hi = np.array(lo, float), np.array(hi, float); s.F = {}; s.k = kitlib.Kit(seed, lod); s.rng = np.random.default_rng(seed); s.rough = {}; s.share = {}; s.loose = (0., 0.); s.hw = []

    def f(s, slot):
        if slot not in s.F: s.F[slot] = Field(s.lo, s.hi, s.h)
        return s.F[slot]

    # ---- hard pieces
    def wire(s, path, rad, slot, seg=6, n=4, cap=True, rnd=None):
        """a round wire or pipe through the points"""
        P = spline(path, n if s.lod == 0 else max(1, n // 2)); r = spline(np.broadcast_to(np.asarray(rad, float), (len(path),)).copy(), n if s.lod == 0 else max(1, n // 2)); s.rope(P, r, slot, seg if s.lod == 0 else max(3, seg - 2), cap, rnd)

    def rope(s, P, r, slot, seg, cap=True, rnd=None):
        P = np.asarray(P, float); m = len(P); d = np.gradient(P, axis=0); d /= np.maximum(np.linalg.norm(d, axis=1, keepdims=True), 1e-9); up = arr(0, 0, 1) if abs(d[0][2]) < .9 else arr(1, 0, 0); V, F, N = [], [], []
        for i in range(m):
            x = np.cross(d[i], up); x /= max(1e-9, np.linalg.norm(x)); up = np.cross(x, d[i])
            for j in range(seg): a = 2 * PI * j / seg; n = x * math.cos(a) + up * math.sin(a); V.append(P[i] + n * r[i]); N.append(n)
        for i in range(m - 1):
            for j in range(seg): F.append((i * seg + j, i * seg + (j + 1) % seg, (i + 1) * seg + (j + 1) % seg, (i + 1) * seg + j))
        V, N = np.array(V), np.array(N); s.face(V, F, slot, N, rnd)
        if cap:
            for i, sg in ((0, -1), (m - 1, 1)):
                if r[i] < 2e-4: continue
                W = np.concatenate([[P[i]], V[i * seg:(i + 1) * seg]]); s.face(W, [(0, 1 + j, 1 + (j + 1) % seg) for j in range(seg)], slot, np.tile(d[i] * sg, (seg + 1, 1)), rnd)

    def _add(s, V, F, rnd, smooth, slot, nrm=None, wear=None):
        s.k.add(V, F, rnd, smooth, slot, nrm=nrm, uv=np.tile(np.asarray(s.loose, float), (len(V), 1))); s.hw.append(np.full(len(V), .5) if wear is None else np.broadcast_to(np.asarray(wear, float), (len(V),)))

    def lathe(s, prof, slot, seg=16, at=None, sharp=35., rnd=None, wave=None, wear=None):
        """turned about the own y: prof = (radius, y) from one end to the other; a bend over 'sharp' degrees stays an edge;
        wear: 0 groove to 1 edge at every point of the profile"""
        o, R = (np.zeros(3), np.eye(3)) if at is None else (np.asarray(at[0], float), at[1]); seg = seg if s.lod == 0 else max(5, seg // 2); p = np.asarray(prof, float); t = np.diff(p, axis=0); ln = np.maximum(np.linalg.norm(t, axis=1, keepdims=True), 1e-9); nn = np.stack([t[:, 1], -t[:, 0]], 1) / ln
        for i in range(len(p) - 1):
            if np.linalg.norm(t[i]) < 1e-7: continue
            n0, n1 = nn[i], nn[i]
            if i > 0 and nn[i - 1] @ nn[i] > math.cos(math.radians(sharp)): n0 = unit(nn[i - 1] + nn[i])
            if i < len(p) - 2 and nn[i + 1] @ nn[i] > math.cos(math.radians(sharp)): n1 = unit(nn[i + 1] + nn[i])
            V, N = [], []
            for q, n in ((p[i], n0), (p[i + 1], n1)):
                for j in range(seg): a = 2 * PI * j / seg; c, z = math.cos(a), math.sin(a); r = q[0] * (wave(a, q[1]) if wave else 1); V.append((r * c, q[1], r * z)); N.append((n[0] * c, n[1], n[0] * z))
            s.face(np.array(V) @ R.T + o, [(j, (j + 1) % seg, seg + (j + 1) % seg, seg + j) for j in range(seg)], slot, np.array(N) @ R.T, rnd, None if wear is None else np.repeat([wear[i], wear[i + 1]], seg))

    def face(s, V, F, slot, N=None, rnd=None, wear=None):
        """faces that look the way their normals point (or, without normals, flat faces wound against the clock)"""
        V, F = np.asarray(V, float), np.asarray(F, int)
        if N is not None:
            N = np.asarray(N, float); a, b, c = V[F[:, 0]], V[F[:, 1]], V[F[:, 2]]; w = np.cross(b - a, c - a)
            if F.shape[1] == 4: w = w + np.cross(c - a, V[F[:, 3]] - a)
            bad = (w * N[F].mean(1)).sum(1) < 0; F = F.copy(); F[bad] = F[bad][:, ::-1]
        s._add(V, F, rnd, N is not None, slot, N, wear)

    def sheet(s, V, F, slot, thick=.0016, rnd=None):
        """a thin skin with two sides (fins, sails)"""
        V, F = np.asarray(V, float), np.asarray(F, int); T = F if F.shape[1] == 3 else np.concatenate([F[:, [0, 1, 2]], F[:, [0, 2, 3]]]); n = np.zeros_like(V); e = np.cross(V[T[:, 1]] - V[T[:, 0]], V[T[:, 2]] - V[T[:, 0]])
        for i in range(3): np.add.at(n, T[:, i], e)
        n /= np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-12); s.face(V + n * thick * .5, F, slot, n, rnd); s.face(V - n * thick * .5, F, slot, -n, rnd)

    def gem(s, a, b, rad, slot, sides=6, waist=.38, tip=.12, flat=None, spin=0., rnd=None, cut=.55, blunt=0.):
        """a cut stone from a to b: a slanted crown at both ends, flat faces. flat = (direction, factor)"""
        a, b = np.asarray(a, float), np.asarray(b, float); l = np.linalg.norm(b - a); R = frame(b - a, flat[0] if flat else (0, 0, 1)); rn = s.rng; sides = sides if s.lod == 0 else max(4, sides - 1); t = [(0., blunt), (tip, cut), (waist, 1.), (1 - tip * 1.25, .80), (1., blunt)]; rows = []; jit = rn.uniform(.86, 1.12, sides); sl = rn.uniform(-.05, .05, 2)
        for u, q in t:
            row = []
            for j in range(sides): w = 2 * PI * (j + spin) / sides; x, z = math.cos(w) * rad * q * jit[j], math.sin(w) * rad * q * jit[j] * (flat[1] if flat else 1); lean = (sl[0] * math.cos(w) + sl[1] * math.sin(w)) * (0 if u in (0., 1.) else 1); row.append(a + R @ arr(x, (u + lean) * l, z))
            rows.append(row)
        V, F = [], []
        def quad(p):
            i = len(V); V.extend(p); F.append((i, i + 1, i + 2, i + 3) if len(p) == 4 else (i, i + 1, i + 2, i + 2))
        T = []
        for r0, r1 in zip(rows, rows[1:]):
            for j in range(sides):
                p = [r0[j], r0[(j + 1) % sides], r1[(j + 1) % sides], r1[j]]; c = (p[0] + p[1] + p[2] + p[3]) / 4; mid = a + (b - a) * np.clip((c - a) @ (b - a) / l ** 2, 0, 1)
                for tri in ((p[0], p[1], p[2]), (p[0], p[2], p[3])):
                    n = np.cross(tri[1] - tri[0], tri[2] - tri[0])
                    if np.linalg.norm(n) < 1e-12: continue
                    T.append(tri if n @ (c - mid) > 0 else (tri[0], tri[2], tri[1]))
        if blunt > 0:
            for row, d in ((rows[0], a - b), (rows[-1], b - a)):
                for j in range(1, sides - 1): tri = (row[0], row[j], row[j + 1]); n = np.cross(tri[1] - tri[0], tri[2] - tri[0]); T.append(tri if n @ d > 0 else (tri[0], tri[2], tri[1]))
        V = np.array(T).reshape(-1, 3); s._add(V, np.arange(len(V)).reshape(-1, 3), rn.random() if rnd is None else rnd, False, slot)

    # ---- the finished mesh
    def finish(s, want, ao=.05, samples=20):
        k = s.k; hard = k.arrays() if k.V else None; used = len(hard[1]) if hard else 0; soft = []; h = s.h
        for slot, F in s.F.items():
            if F.empty: continue
            V, Q = F.skin()
            if not len(Q): continue
            c = V[Q].mean(1); hid = np.zeros(len(Q), bool)
            for o, G in s.F.items():
                if o != slot and not G.empty: hid |= G.at(c) < -2.2 * h
            Q = Q[~hid]; a = V[Q]; area = np.linalg.norm(np.cross(a[:, 2] - a[:, 0], a[:, 3] - a[:, 1]), axis=1).sum() * .5; soft.append((slot, F, V, Q, area * s.share.get(slot, 1.)))
        total = sum(q[4] for q in soft) or 1; left = max(300, want - used); VV, TT, NN, WW, RR, SL, slots, UU = [], [], [], [], [], [], [], []; n = 0
        for slot, F, V, Q, area in soft:
            W, T = thin(V, Q, max(24, left * area / total))
            if slot in s.rough: W = W + F.normal(W) * s.rough[slot](W)[:, None]
            g = F.normal(W); e = np.cross(W[T[:, 1]] - W[T[:, 0]], W[T[:, 2]] - W[T[:, 0]]); l = np.linalg.norm(e, axis=1); ok = l > 1e-12; T, e, l = T[ok], e[ok], l[ok]; fn = e / l[:, None]; N = g[T]; dot = (N * fn[:, None]).sum(2)
            # a corner whose field direction lies far from the face takes the direction of the face: plate edges stay crisp
            t = np.clip((dot - .45) / .35, 0, 1)[..., None]; N = N * t + fn[:, None] * (1 - t); N /= np.maximum(np.linalg.norm(N, axis=2, keepdims=True), 1e-9)
            w = np.clip(.5 + F.bend(W, 2.2 * h) * 1.15, 0, 1)
            VV.append(W); TT.append(T + n); NN.append(N); WW.append(w[T]); RR.append(np.full(T.shape, s.rng.random())); slots.append(slot); SL.append(np.full(len(T), len(slots) - 1)); UU.append(np.zeros((len(W), 2))); n += len(W)
        if hard:
            V, T, rnd, sm, sl, uv, pc = hard; nm = np.concatenate(k.nm); e = np.cross(V[T[:, 1]] - V[T[:, 0]], V[T[:, 2]] - V[T[:, 0]]); ok = np.linalg.norm(e, axis=1) > 1e-12; T, sm, sl = T[ok], sm[ok], sl[ok]; N, fn = kitlib._corner(V, T, sm); own = np.isfinite(nm[T[:, 0], 0]); N[own] = nm[T[own]]
            for i, slot in enumerate(k.slots):
                if slot not in slots: slots.append(slot)
            m = np.array([slots.index(q) for q in k.slots]); VV.append(V); TT.append(T + n); NN.append(N); WW.append(np.concatenate(s.hw)[T]); RR.append(rnd[T]); SL.append(m[sl]); UU.append(uv); n += len(V)
        V, T, N, W, R, SL = (np.concatenate(q) for q in (VV, TT, NN, WW, RR, SL)); A = kitlib.bake(V, T, N, ao, samples if s.lod == 0 else 10, False, np.zeros(len(T), int))[0]; C = np.ones((len(T), 3, 4)); C[..., 0] = A; C[..., 1] = W; C[..., 2] = R
        return V, T, N, C, SL, slots, np.concatenate(UU)
