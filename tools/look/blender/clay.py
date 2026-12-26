"""Look Revamp: small shapes for creatures and arms. Soft parts (limbs, balls, tubes) are fused into one skin; hard parts
(cut crystals, plates, claws, wings, eyes, rings) keep their own mesh. A finished model is written as LKB1 (see LookBeast.cs)."""
import math, os, sys
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy, bmesh
from mathutils import Vector
from mathutils.bvhtree import BVHTree
import wardrobe as W, beasts as B
from kitlib import fbm, bake
from beasts import HIDE, BELLY, CRYSTAL, GLOW, CLAW, ACCENT, MEMBRANE, MOUTH, SCALES, FUR, CHITIN, STONE, IRON, SKIN, WING, HORN, GLASS, EYE
CRACKED, GROWN, WETBLACK, IRIS, MOLTEN, ARC, LIGHT, SMOKE = range(11, 19)
unit = W.unit
TINT = dict(none=0, frost=1, tan=2, cream=3, sand=4, granite=5, lava=6, dust=7, slate=8, yellow=9, umber=10, flesh=11, ivory=12, ice=13, lilac=14, coal=15, amber=16, snow=17, violet=18, storm=19)      # the same list lives in NeonCharacterURP.shader
TONES = np.array([(0, 0, 0), (.40, .46, .53), (.36, .25, .14), (.60, .52, .40), (.46, .34, .20), (.25, .255, .27), (.17, .085, .055), (.27, .235, .19), (.10, .11, .13), (.62, .40, .05), (.10, .068, .045), (.36, .10, .09), (.62, .55, .43), (.42, .52, .60), (.52, .49, .66), (.030, .030, .034), (.75, .38, .08), (.62, .65, .68), (.20, .125, .37), (.115, .135, .165)])
A = lambda *x: np.array(x, float)


def frame(d):
    d = unit(np.array(d, float)); u = unit(np.cross(d, (0, 1, 0) if abs(d[1]) < .9 else (1, 0, 0))); return u, np.cross(d, u), d


def tube(P, R, n=16, sq=(1, 1), up=None, ends=True):
    """rings along a line, closed at both ends; sq squeezes across and along up"""
    P = np.array(P, float); R = np.broadcast_to(np.array(R, float), (len(P),)); T = unit(np.gradient(P, axis=0)); up = A(0, 0, 1) if up is None else np.array(up, float); V = []; m = len(P); a = np.arange(n) * 2 * math.pi / n
    for p, r, t in zip(P, R, T):
        x = np.cross(t, up); x = unit(x) if np.linalg.norm(x) > 1e-3 else frame(t)[0]; y = np.cross(x, t); V.append(p + r * (np.cos(a)[:, None] * x * sq[0] + np.sin(a)[:, None] * y * sq[1]))
    V = np.concatenate(V); F = [(i * n + (j + 1) % n, i * n + j, (i + 1) * n + j, (i + 1) * n + (j + 1) % n) for i in range(m - 1) for j in range(n)]; F = W.tris(np.array(F))
    if ends: V = np.concatenate([V, P[:1], P[-1:]]); k = m * n; F = np.concatenate([F, [(j, (j + 1) % n, k) for j in range(n)], [((m - 1) * n + (j + 1) % n, (m - 1) * n + j, k + 1) for j in range(n)]])
    return V, F


def curve(P, R, k=5):
    P = np.array(P, float); R = np.broadcast_to(np.array(R, float), (len(P),)); Q = np.concatenate([2 * P[:1] - P[1:2], P, 2 * P[-1:] - P[-2:-1]]); o = []; r = []
    for i in range(len(P) - 1):
        a, b, c, d = Q[i:i + 4]
        for t in np.arange(k) / k: o.append(.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3)); r.append(R[i] * (1 - t) + R[i + 1] * t)
    return np.array(o + [P[-1]]), np.array(r + [R[-1]])


def leaf(p, d, up, L, w, bend=.06, cup=.18):
    """a feather, or a leaf of glass"""
    d = unit(A(*d)); x = unit(np.cross(d, A(*up))); n = np.cross(x, d); G = []
    for t, k in zip((0, .12, .35, .62, .86, 1), (.25, .72, 1, .95, .62, .06)): c = A(*p) + d * L * t - n * L * bend * t * t; G.append([c - x * w * k - n * w * cup * k, c, c + x * w * k * .8 - n * w * cup * k * .8])
    return sheet(np.array(G), L * .0022)


def cap(a, b, ra, rb, n=16, m=5, sq=(1, 1), up=None):
    """a limb with round ends"""
    a = A(*a); b = A(*b); d = unit(b - a); q = np.linspace(-math.pi / 2, 0, m + 1)[1:]; P = [a + d * ra * math.sin(t) for t in q] + [b + d * rb * math.sin(-t) for t in q[::-1]]; R = [ra * math.cos(t) for t in q] + [rb * math.cos(t) for t in q[::-1]]
    P = [a - d * ra * .999] + P + [b + d * rb * .999]; R = [ra * .05] + R + [rb * .05]; V = tube(P, R, n, sq, up); return V


def ball(c, r, n=20, m=12, ax=None):
    r = np.broadcast_to(np.array(r, float), (3,)); t = np.linspace(-math.pi / 2, math.pi / 2, m + 1); a = np.arange(n) * 2 * math.pi / n; V = np.array([[math.cos(q) * math.cos(x), math.cos(q) * math.sin(x), math.sin(q)] for q in t[1:-1] for x in a] + [[0, 0, -1], [0, 0, 1]]); k = (m - 1) * n
    F = [f for i in range(m - 2) for j in range(n) for f in ((i * n + j, i * n + (j + 1) % n, (i + 1) * n + (j + 1) % n), (i * n + j, (i + 1) * n + (j + 1) % n, (i + 1) * n + j))] + [((j + 1) % n, j, k) for j in range(n)] + [((m - 2) * n + j, (m - 2) * n + (j + 1) % n, k + 1) for j in range(n)]
    V = V * r; V = V if ax is None else V @ np.array(ax, float); return V + A(*c), np.array(F)


def flat(V, F):
    """every face with its own corners, so it stays flat"""
    F = np.asarray(F); return np.asarray(V)[F.ravel()], np.arange(F.size).reshape(-1, 3)


def gem(p, d, r, h, g, sides=6, tip=(1.2, 1.8), jag=.12, chips=1):
    """a cut crystal; also tells how far along its length each corner sits"""
    u, w, d = frame(d); b = bmesh.new(); bmesh.ops.create_cube(b, size=1.)
    for v in b.verts: v.co = (v.co.x * r * 3.4, v.co.y * r * 3.4, (v.co.z + .5) * h * 1.02)

    def off(n, dist):
        n = np.array(n, float); n /= np.linalg.norm(n); res = bmesh.ops.bisect_plane(b, geom=b.verts[:] + b.edges[:] + b.faces[:], plane_co=(n * dist).tolist(), plane_no=n.tolist(), clear_outer=True); ed = [e for e in res['geom_cut'] if isinstance(e, bmesh.types.BMEdge)]
        if len(ed) > 2: bmesh.ops.contextual_create(b, geom=ed)
    an = [g.uniform(0, 1) + (i + g.uniform(-.5, .5) * jag * 1.6) * 2 * math.pi / sides for i in range(sides)]; rr = r * g.uniform(1 - jag * 1.5, 1 + jag * .5, sides); L = r * g.uniform(*tip); le = g.uniform(-.25, .25, 2) * r
    for a, q in zip(an, rr): off((math.cos(a), math.sin(a), .05), q)
    for a, q in zip(an, rr): l = min(L * g.uniform(1 - jag * 2, 1 + jag * 2), h * .6); n = unit(A(l * math.cos(a), l * math.sin(a), q)); off(n, float(n @ A(le[0], le[1], h)))
    for i in range(chips): a = g.uniform(0, 6.3); n = unit(A(math.cos(a), math.sin(a), g.uniform(0, 1.4))); far = max(float(n @ np.array(v.co)) for v in b.verts); off(n, far - g.uniform(.05, .28) * r)
    M = np.stack([u, w, d]); V = []; F = []; t = []
    for f in b.faces:
        Q = np.array([v.co for v in f.verts])
        if len(Q) < 3 or Q[:, 2].max() < h * .02: continue
        o = len(V); V += (A(*p) + Q @ M).tolist(); t += np.clip(Q[:, 2] / h, 0, 1).tolist(); F += [(o, o + i, o + i + 1) for i in range(1, len(Q) - 1)]
    b.free(); return np.array(V), np.array(F), np.array(t)


def claw(p, d, up, L, r, n=7, bend=.55):
    d = unit(A(*d)); up = unit(A(*up)); t = np.linspace(0, 1, 6)[:, None]; P = A(*p) + d * L * t - up * L * bend * t ** 2; return tube(P, r * (1 - t[:, 0] ** 1.4 * .97), n)


def plate(c, n, back, w, l, t, peak, g, keel=.35):
    """a shell plate: a six-cornered slab with a ridge that rises towards its pointed back"""
    n = unit(A(*n)); y = A(*back); y = unit(y - n * (y @ n)); x = np.cross(y, n); j = lambda: g.uniform(-.06, .06); O = [(-.50 + j(), -.28 + j()), (-.18 + j(), -.52), (.18 + j(), -.52), (.50 + j(), -.28 + j()), (.46 + j(), .20 + j()), (0 + j(), .66 + j()), (-.46 + j(), .20 + j())]; k = len(O); c = A(*c)
    lo = [c + x * a * w + y * b * l - n * t * .6 for a, b in O]; hi = [c + x * a * w * .86 + y * b * l * .88 + n * t * (1 + .4 * g.random()) for a, b in O]; hi[5] = hi[5] + n * peak * .75; rd = [c - y * l * .20 + n * (t + peak * keel), c + y * l * .22 + n * (t + peak)]
    V = lo + hi + rd; F = []
    for i in range(k): m = (i + 1) % k; F += [(i, m, k + m), (i, k + m, k + i)]
    a, b = 2 * k, 2 * k + 1; F += [(k + 1, k + 2, a), (k, k + 1, a), (k + 2, k + 3, a), (k + 3, b, a), (k + 3, k + 4, b), (k + 4, k + 5, b), (k + 5, k + 6, b), (k + 6, k, b), (k, a, b)]
    V = np.array(V); F = np.array(F); e = np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]]); out = (e * (V[F].mean(1) - (c - n * (t + peak)))).sum(1) < 0; F[out] = F[out][:, ::-1]; return flat(V, F)


def sheet(G, thick=.0016):
    """a skin from a grid of points, closed on both sides"""
    m, n = G.shape[:2]; V = G.reshape(-1, 3); F = np.array([f for i in range(m - 1) for j in range(n - 1) for f in ((i * n + j, i * n + j + 1, (i + 1) * n + j + 1), (i * n + j, (i + 1) * n + j + 1, (i + 1) * n + j))]); N = W.normals(V, F); return np.concatenate([V + N * thick, V - N * thick]), np.concatenate([F, F[:, ::-1] + len(V)])


class Model:
    def __init__(s, raw, seed=1):
        s.r = B.read(raw); s.g = np.random.default_rng(seed); s.soft = []; s.jaw = []; s.hard = []; s.names = s.r['names']; s.stage = 0; s.tints = {}; s.b = {n: np.array(p) for n, p in zip(s.names, s.r['at'])}
        ok = np.isin(s.r['slot'][s.r['T'][:, 0]], (HIDE, BELLY, ACCENT)); ok = ok if ok.any() else np.ones(len(ok), bool); s.src = (s.r['V'], s.r['T'][ok])
        s.cell = {k: s.r['uv'][s.r['slot'] == k][0] for k in range(9) if (s.r['slot'] == k).any()}

    def bone(s, name, n=1):
        w = np.zeros((n, len(s.names))); w[:, s.names.index(name)] = 1; return w

    def rigid(s, p, n, near=None):
        """the weights of the skin under a point, for a whole hard part"""
        if isinstance(near, str): return s.bone(near, n)
        t, w = B.onto(s.src, np.array([p], float)); a = (s.r['W'][t] * w[:, :, None]).sum(1); return np.repeat(a, n, 0)

    def put(s, VF, slot, kind, root=None, edge=.5, wt=None, smooth=True, near=None, tint=None, dim=1.):
        V, F = VF[0], VF[1]; edge = VF[2] if len(VF) > 2 else np.broadcast_to(np.array(edge, float), (len(V),)); N = W.normals(V, F)
        if not smooth: V, i = V[F.ravel()], F.ravel(); edge = edge[i]; wt = wt[i] if wt is not None else None; F = np.arange(len(V)).reshape(-1, 3); N = W.normals(V, F)
        s.hard.append(dict(V=V, F=F, N=N, slot=np.full(len(V), slot), kind=np.full(len(V), kind + 32 * s.stage), tint=np.full(len(V), s.tints.get(slot, 0) if tint is None else TINT.get(tint, tint)), dim=np.broadcast_to(np.array(dim, float), (len(V),)), edge=np.array(edge, float), W=wt if wt is not None else s.rigid(V.mean(0) if root is None else root, len(V), near)))

    def gems(s, p, d, r, h, slot=CRYSTAL, near=None, tint=None, **k): s.put(gem(p, d, r, h, s.g, **k), slot, GROWN, p, near=near, tint=tint)

    def burst(s, p, d, r, h, count, spread=.9, slot=CRYSTAL, near=None, size=None):
        """a rose of crystals around one direction"""
        u, w, d = frame(d); s.gems(p, d, r, h, slot, near)
        for i in range(count): a = i * 2.4 + s.g.uniform(-.3, .3); l = spread * (.45 + .55 * ((i % 3) + 1) / 3); q = d + (u * math.cos(a) + w * math.sin(a)) * l; f = s.g.uniform(.5, .85) * (1 - .25 * l); s.gems(A(*p) + (u * math.cos(a) + w * math.sin(a)) * r * .8, q, r * s.g.uniform(.55, .85), h * f, slot, near)

    def eye(s, c, out, r, up=(0, 0, 1), near='Head', iris=GLOW, pupil=(.40, 1.0)):
        """a wet eyeball: dark rim, coloured iris, pupil (half angles in radians)"""
        c = A(*c); u, w, d = frame(out); V, F = ball((0, 0, 0), 1, 24, 22, np.stack([u, w, d])); q = np.arccos(np.clip(V @ d, -1, 1)); mid = q[F].mean(1); a0, a1 = pupil
        for lo, hi, sl, kd in ((-1, a0, MOUTH, WETBLACK), (a0, a1, iris, IRIS), (a1, 9, MOUTH, WETBLACK)):
            m = (mid > lo) & (mid <= hi)
            if m.any(): v, f = W.keep(V, F, m); e = np.clip((np.arccos(np.clip(v @ d, -1, 1)) - a0) / (a1 - a0), 0, 1); s.put((c + v * r, f, e), sl, kd, c, near=near)

    def lids(s, c, out, r, open_=.30, fat=1.18): s.soft.append(ball(A(*c) - unit(A(*out)) * r * open_, r * fat))

    def fin(s, root, dirs, L, rs, slot=MEMBRANE, spine=CLAW, near=None, sag=.22, kind=WING, r=.004):
        """spines that fan out from a root with skin between them"""
        P = [np.array(root, float) if np.ndim(root) == 1 else np.array(q, float) for q in (root if np.ndim(root) == 2 else [root] * len(dirs))]; T = [p + unit(A(*d)) * l for p, d, l in zip(P, dirs, L)]
        for p, t in zip(P, T): q = np.linspace(0, 1, 5)[:, None]; s.put(tube(p + (t - p) * q, r * (1 - q[:, 0] * .85), 6), spine, HORN, p, near=near)
        for i in range(len(T) - 1):
            G = np.array([[(P[i] * (1 - v) + P[i + 1] * v) * (1 - u) + (T[i] * (1 - v) + T[i + 1] * v) * u for v in np.linspace(0, 1, 7)] for u in np.linspace(0, 1, 6)]); base = (P[i] + P[i + 1]) / 2; q = np.sin(np.linspace(0, 1, 7) * math.pi)
            for a, u in enumerate(np.linspace(0, 1, 6)): G[a] = G[a] - (G[a] - base) * (sag * u * q)[:, None]
            s.put(sheet(G, r * .22), slot, kind, P[i], near=near)

    def wing(s, side, S, E, C, T, H, bones, r=(.019, .014, .010, .0075), sag=.16, slot=MEMBRANE):
        """a skin wing: arm, forearm, fingers, scalloped skin between them and back to the hip"""
        m = lambda p: A(p[0] * side, p[1], p[2]); S, E, C, H = m(S), m(E), m(C), m(H); T = [m(t) for t in T]; arm, fore, hand, f1, f2, f3, body = bones; fb = (f1, f2, f3)
        w = lambda n, *q: sum(s.bone(b, n) * np.broadcast_to(np.array(k, float).reshape(-1, 1), (n, 1)) for b, k in q)
        for a, b, ra, rb, bn in ((S, E, r[0], r[1], arm), (E, C, r[1], r[2], fore)): v = cap(a, b, ra, rb, 12, 4); s.put(v, HIDE, SCALES, wt=s.bone(bn, len(v[0])))
        v = ball(E, r[1] * 1.12, 12, 8); s.put(v, HIDE, SCALES, wt=s.bone(fore, len(v[0]))); v = ball(C, r[2] * 1.35, 12, 8); s.put(v, HIDE, SCALES, wt=s.bone(hand, len(v[0])))
        v = claw(C, (side * .35, .75, .45), (0, 0, 1), r[2] * 5.0, r[2] * .62); s.put(v, CLAW, HORN, wt=s.bone(hand, len(v[0])))
        for t, b in zip(T, fb):
            q = np.linspace(0, 1, 9)[:, None]; bow = np.array([0, 0, 1.]) * np.linalg.norm(t - C) * .045; P = C + (t - C) * q + bow * np.sin(q * math.pi); v = tube(P, r[3] * (1 - q[:, 0] * .86), 8); s.put(v, HIDE, SCALES, wt=s.bone(b, len(v[0]))); v = claw(t, t - C, (0, 0, 1), r[3] * 3.0, r[3] * .30); s.put(v, CLAW, HORN, wt=s.bone(b, len(v[0])))
        us = np.linspace(0, 1, 9); vs = np.linspace(0, 1, 9); n = 81
        for i in range(2):
            G = np.zeros((9, 9, 3)); wt = np.zeros((n, len(s.names)))
            for a, u in enumerate(us):
                for b, v in enumerate(vs): k = math.sin(v * math.pi); p = C + ((T[i] - C) * (1 - v) + (T[i + 1] - C) * v) * u * (1 - sag * k * u); G[a, b] = p - A(0, 0, 1) * k * u * .05 * np.linalg.norm(T[i] - C); h = max(0, 1 - u * 5) * .6; q = a * 9 + b; wt[q, s.names.index(fb[i])] = (1 - v) * (1 - h); wt[q, s.names.index(fb[i + 1])] = v * (1 - h); wt[q, s.names.index(hand)] = h
            v = sheet(G, r[3] * .16); s.put(v, slot, WING, wt=np.concatenate([wt, wt]))
        G = np.zeros((9, 13, 3)); wt = np.zeros((117, len(s.names)))
        for b, v in enumerate(np.linspace(0, 1, 13)):
            top = C + (E - C) * v * 2 if v < .5 else E + (S - E) * (v * 2 - 1); low = T[2] * (1 - v) + H * v; k = math.sin(v * math.pi)
            for a, u in enumerate(us):
                p = top + (low - top) * u * (1 - sag * 1.35 * k * u); G[a, b] = p - A(0, 0, 1) * k * math.sin(u * math.pi) * .03 * np.linalg.norm(C - S); q = a * 13 + b; far = u ** .8
                wt[q, s.names.index(fore if v < .5 else arm)] += (1 - far) * (1 - max(0, v * 2 - 1.4)); wt[q, s.names.index(body)] += far * v + (1 - far) * max(0, v * 2 - 1.4); wt[q, s.names.index(f3)] += far * (1 - v) * .8; wt[q, s.names.index(fore)] += far * (1 - v) * .2
        wt /= wt.sum(1, keepdims=True); v = sheet(G, r[3] * .16); s.put(v, slot, WING, wt=np.concatenate([wt, wt]))

    def bolt(s, a, b, r, near=None, wt=None, group=0, bend=.12, kind=ARC):
        """a crooked line of lightning"""
        a, b = A(*a), A(*b); n = 8; t = np.linspace(0, 1, n)[:, None]; l = np.linalg.norm(b - a); P = a + (b - a) * t + s.g.normal(0, bend * l, (n, 3)) * np.sin(t * math.pi) ** .5; v = tube(P, r * (1 - .6 * np.abs(t[:, 0] - .3)), 3); s.put(v, GLOW, kind, a, edge=(.1, .3, .5)[group % 3], near=near, wt=None if wt is None else s.bone(wt, len(v[0])))

    def ringlet(s, c, n, R, r, near=None, turns=1., kind=LIGHT):
        u, w, d = frame(n); q = np.linspace(0, 2 * math.pi * turns, int(28 * turns) + 1); P = np.array(c, float) + R * (np.cos(q)[:, None] * u + np.sin(q)[:, None] * w) + d * (q[:, None] / (2 * math.pi) * r * 5 if turns > 1 else 0); s.put(tube(P, r, 7), GLOW, kind, c, near=near)

    def finish(s, path, want=9000, cover=SCALES, vox=None, fill=1.5, soft=4, sculpt=None, slots=None, jawbone='Jaw', headbone='Head', coat=None, facet=False):
        size = float((s.r['V'].max(0) - s.r['V'].min(0)).max() * .8); v = vox or size / 150; body = []; jw = s.names.index(jawbone) if jawbone in s.names else -1
        for parts, jaw in ((s.soft, False), (s.jaw, True)):
            if not parts: continue
            a, f = B.fuse(parts, v * (.6 if jaw else 1), 0 if jaw else v * fill, 2 if jaw else soft); a = sculpt(a, f, W.normals(a, f), jaw) if sculpt else a; HN = W.normals(a, f); P, D = B.reduce(a, f, want // 9 if jaw else want); bv = BVHTree.FromPolygons(a.tolist(), [tuple(int(i) for i in x) for x in f]); f = np.asarray(f); N = np.array([HN[f[bv.find_nearest(Vector(p))[2]]].mean(0) for p in P]); geo = W.normals(P, D); N = unit(N); N = unit(np.where((N * geo).sum(1, keepdims=True) < .2, geo, N))
            t, w = B.onto(s.src, P); wt = (s.r['W'][t] * w[:, :, None]).sum(1)
            if jw >= 0:
                if jaw: wt[:] = 0; wt[:, jw] = 1
                else: wt[:, s.names.index(headbone)] += wt[:, jw]; wt[:, jw] = 0
            wt = W.smooth(wt, W.edges(D), 0 if jaw else 6, .5); c = P[D].mean(1); fn = unit(np.cross(P[D[:, 1]] - P[D[:, 0]], P[D[:, 2]] - P[D[:, 0]])); q = slots(c, fn, jaw) if slots else (np.full(len(D), HIDE), np.full(len(D), cover)); sl, kd = q[:2]; tn = q[2] if len(q) > 2 else np.array([s.tints.get(int(x), 0) for x in sl]); key = (tn * 32 + sl) * 32 + kd
            for u in np.unique(key):
                m = key == u; F = D[m]; i, x = np.unique(F, return_inverse=True); q = dict(V=P[i], F=x.reshape(-1, 3), N=N[i], slot=np.full(len(i), u // 32 % 32), kind=np.full(len(i), u % 32), tint=np.full(len(i), u // 1024), dim=np.ones(len(i)), edge=None, W=wt[i])
                if facet: i = q['F'].ravel(); q.update(V=q['V'][i], slot=q['slot'][i], kind=q['kind'][i], tint=q['tint'][i], dim=q['dim'][i], W=q['W'][i], edge=np.full(len(i), .85), F=np.arange(len(i)).reshape(-1, 3)); q['N'] = W.normals(q['V'], q['F'])
                body.append(q)
        parts = body + s.hard; V, T = W.join(*[(q['V'], q['F']) for q in parts]); nc = np.concatenate([q['N'][q['F']] for q in parts]); ao, wear = bake(V, T, nc, size * .20, 14, False); sh = np.zeros(len(V)); ed = np.zeros(len(V)); ct = np.zeros(len(V))
        for i in range(3): np.add.at(sh, T[:, i], ao[:, i]); np.add.at(ed, T[:, i], wear[:, i]); np.add.at(ct, T[:, i], 1)
        sh /= np.maximum(ct, 1); ed /= np.maximum(ct, 1); sh = sh * np.concatenate([q['dim'] for q in parts]); o = 0
        for q in parts:
            n = len(q['V'])
            if q['edge'] is not None: ed[o:o + n] = q['edge']
            o += n
        L = dict(V=V, N=np.concatenate([q['N'] for q in parts]), T=T[:, ::-1], slot=np.concatenate([q['slot'] for q in parts]).astype(int), kind=np.concatenate([q['kind'] for q in parts]).astype(int), ao=sh, edge=ed, W=np.concatenate([q['W'] for q in parts])); L['tint'] = np.concatenate([q['tint'] for q in parts]).astype(int)
        if coat:
            eyes = np.concatenate([q['V'] for q in s.hard if (q['kind'] % 32 == IRIS).any()] or [np.zeros((0, 3))]); o = 0; add = []
            for q in body:
                n = len(q['V'])
                if n > 150 and (q['kind'] % 32 == FUR).all(): pts, nn, TT, s2, own = B.fur(s.r, q['V'], q['F'], q['N'], dict(W=q['W'], slot=q['slot'], eyes=eyes), int(coat[0] * len(q['F']) / max(1, sum(len(z['F']) for z in body))), coat[1], size, s.g, coat[2]); add.append(dict(V=pts, N=nn, T=TT, slot=q['slot'][own], kind=np.full(len(pts), FUR), ao=s2 * (.40 + .60 * sh[o:o + n][own]), edge=np.full(len(pts), .5), W=q['W'][own], tint=q['tint'][own]))
                o += n
            for q in add:
                q['T'] = q['T'] + len(L['V'])
                for k in L: L[k] = np.concatenate([L[k], q[k]])
        L['uv'] = np.array([s.cell.get(int(x), s.cell[HIDE]) for x in L['slot']]); L['slot'] = np.where(np.isin(list(s.cell), range(8)).all() and max(s.r['slot'][s.r['slot'] < 9], default=99) < 9, L['slot'], 255) if not getattr(s, 'person', False) else np.full(len(L['V']), 255); L['show'] = np.concatenate([np.concatenate([q['slot'] for q in parts]).astype(int), np.full(len(L['V']) - sum(len(q['V']) for q in parts), HIDE)]); n = B.pack(s.r, None, size, path, [L]); print('CLAY', os.path.basename(path), 'verts', len(V), 'tris', len(T), n // 1024, 'KB', flush=True); return L


def show(models, path, look, view=(-.72, 1., .30), wide=1800, high=760, gap=1.05, zoom=1.0, spin=None):
    """a studio picture of several models side by side (for judging against the owner's pictures)"""
    bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene; mats = {}; x = 0; lo = []; hi = []; d = unit(A(*view)); right = unit(np.cross(A(0, 0, 1), d)) * -1
    for L in models:
        ex = (L['V'] @ right); w = ex.max() - ex.min(); at = right * (x - ex.min()); x += w * gap; at = at + A(0, 0, -L['V'][:, 2].min())
        ky = L['show'] * 4096 + L['kind'] % 32 * 64 + L['tint']; tk = np.where((L['kind'][L['T'][:, 0]] < 32) | L.get('grown', True), ky[L['T'][:, 0]], -1)
        for u in np.unique(tk):
                if u < 0: continue
                m = tk == u; sl, kd, tn = u // 4096, u // 64 % 64, u % 64
                F = L['T'][m][:, ::-1]; i, y = np.unique(F, return_inverse=True); me = bpy.data.meshes.new('m'); me.from_pydata((L['V'][i] + at).tolist(), [], y.reshape(-1, 3).tolist()); me.normals_split_custom_set_from_vertices(L['N'][i].tolist()); a = me.color_attributes.new('Col', 'FLOAT_COLOR', 'POINT'); c = np.stack([L['ao'][i], L['edge'][i], 0 * i, 0 * i + 1.], 1); a.data.foreach_set('color', c.astype(np.float32).ravel()); ob = bpy.data.objects.new('m', me); sc.collection.objects.link(ob); me.materials.append(_mat(mats, look, int(sl), int(kd), int(tn)))
        lo.append((L['V'] + at).min(0)); hi.append((L['V'] + at).max(0))
    lo = np.min(lo, 0); hi = np.max(hi, 0); mid = (lo + hi) / 2; R = np.linalg.norm(hi - lo) / 2
    fl = bpy.data.meshes.new('f'); q = R * 9; z = lo[2]; fl.from_pydata([(mid[0] - q, mid[1] - q, z), (mid[0] + q, mid[1] - q, z), (mid[0] + q, mid[1] + q, z), (mid[0] - q, mid[1] + q, z)], [], [(0, 1, 2, 3)]); fo = bpy.data.objects.new('f', fl); sc.collection.objects.link(fo); fm = bpy.data.materials.new('floor'); fm.use_nodes = True; fm.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (.20, .20, .21, 1); fm.node_tree.nodes['Principled BSDF'].inputs['Roughness'].default_value = .6; fl.materials.append(fm)
    for dd, e, sz, col in ((d * .7 + right * -.9 + A(0, 0, 1.1), 210, 1.2, (1, .96, .90)), (d * .6 + right * 1.2 + A(0, 0, .5), 70, 1.6, (.75, .85, 1)), (-d + A(0, 0, .9), 150, 1.2, (.85, .92, 1))):
        l = bpy.data.lights.new('l', 'AREA'); l.energy = e * R * R * .55; l.size = R * sz; l.color = col; lo_ = bpy.data.objects.new('l', l); lo_.location = mid + unit(dd) * R * 2.4; lo_.rotation_euler = (Vector(mid) - lo_.location).to_track_quat('-Z', 'Y').to_euler(); sc.collection.objects.link(lo_)
    w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.16, .165, .175, 1); cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.type = 'ORTHO'; asp = wide / high; ww = x; hh = hi[2] - lo[2]; cam.data.ortho_scale = max(ww * 1.04, hh * asp * 1.18) / zoom; cam.location = mid + d * R * 6; cam.rotation_euler = Vector(-d).to_track_quat('-Z', 'Y').to_euler(); cam.data.clip_end = R * 30
    en = {e.identifier for e in bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items}; sc.render.engine = 'BLENDER_EEVEE' if 'BLENDER_EEVEE' in en else 'BLENDER_EEVEE_NEXT'; sc.render.resolution_x = wide; sc.render.resolution_y = high; sc.view_settings.view_transform = 'AgX'
    try: sc.eevee.use_raytracing = True; sc.eevee.taa_render_samples = 24
    except Exception: pass
    sc.render.filepath = path; sc.render.image_settings.file_format = 'JPEG'; sc.render.image_settings.quality = 90; bpy.ops.render.render(write_still=True)


def _mat(mats, look, sl, kd, tn=0):
    if (sl, kd, tn) in mats: return mats[(sl, kd, tn)]
    m = bpy.data.materials.new('%d_%d' % (sl, kd)); m.use_nodes = True; nt = m.node_tree; b = nt.nodes['Principled BSDF']; col = TONES[tn] if tn else look.get(sl, (.5, .5, .5)); vc = nt.nodes.new('ShaderNodeVertexColor'); vc.layer_name = 'Col'; sp = nt.nodes.new('ShaderNodeSeparateColor'); nt.links.new(vc.outputs[0], sp.inputs[0]); mx = nt.nodes.new('ShaderNodeMix'); mx.data_type = 'RGBA'; mx.inputs[6].default_value = (*(np.array(col) * .22), 1); mx.inputs[7].default_value = (*col, 1); nt.links.new(sp.outputs[0], mx.inputs[0]); nt.links.new(mx.outputs[2], b.inputs['Base Color']); b.inputs['Roughness'].default_value = .5
    if kd in (SCALES, STONE, CHITIN, SKIN, CRACKED, HORN):
        v = nt.nodes.new('ShaderNodeTexVoronoi'); v.inputs['Scale'].default_value = look.get('scale', 60) * (1 if kd == SCALES else .5); bp = nt.nodes.new('ShaderNodeBump'); bp.inputs['Strength'].default_value = .55; bp.inputs['Distance'].default_value = .004; bp.invert = True; tc = nt.nodes.new('ShaderNodeTexCoord'); nt.links.new(tc.outputs['Object'], v.inputs['Vector']); nt.links.new(v.outputs['Distance'], bp.inputs['Height']); nt.links.new(bp.outputs[0], b.inputs['Normal'])
        if kd == CRACKED: nt.links.remove(b.inputs['Base Color'].links[0]); b.inputs['Base Color'].default_value = (.05, .042, .036, 1); v.feature = 'DISTANCE_TO_EDGE'; r = nt.nodes.new('ShaderNodeMath'); r.operation = 'LESS_THAN'; r.inputs[1].default_value = .035; nt.links.new(v.outputs['Distance'], r.inputs[0]); ml = nt.nodes.new('ShaderNodeMath'); ml.operation = 'MULTIPLY'; ml.inputs[1].default_value = 5; nt.links.new(r.outputs[0], ml.inputs[0]); b.inputs['Emission Color'].default_value = (*look[GLOW], 1); nt.links.new(ml.outputs[0], b.inputs['Emission Strength'])
    if kd == GROWN:
        b.inputs['Roughness'].default_value = .07; b.inputs['Transmission Weight'].default_value = .55; b.inputs['Emission Color'].default_value = (*look.get('light', look[GLOW]), 1); r = nt.nodes.new('ShaderNodeMapRange'); r.inputs[3].default_value = 1.9 if sl == GLOW else .55; r.inputs[4].default_value = .25 if sl == GLOW else .02; r.inputs[2].default_value = .8; nt.links.new(sp.outputs[1], r.inputs[0]); nt.links.new(r.outputs[0], b.inputs['Emission Strength'])
    if kd == WETBLACK: b.inputs['Roughness'].default_value = .04; nt.links.remove(b.inputs['Base Color'].links[0]); b.inputs['Base Color'].default_value = (.004, .004, .005, 1)
    if kd == IRIS: b.inputs['Roughness'].default_value = .05; b.inputs['Emission Color'].default_value = (*look[GLOW], 1); b.inputs['Emission Strength'].default_value = .12
    if kd == WING: b.inputs['Subsurface Weight'].default_value = .3; b.inputs['Roughness'].default_value = .45
    if kd in (MOLTEN, ARC, LIGHT): b.inputs['Emission Color'].default_value = (*look[GLOW], 1); b.inputs['Emission Strength'].default_value = {MOLTEN: 3., ARC: 9., LIGHT: 6.}[kd]
    mats[(sl, kd, tn)] = m; return m
