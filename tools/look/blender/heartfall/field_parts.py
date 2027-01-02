"""Heartfall (Run 9), job C part 1: the rigid things on the battlefield, written as kit parts (LKM1, read by LookKit.cs).

blender -b --factory-startup -t 4 -P field_parts.py -- [out folder] [name name ...]

Space while modelling: x right, y forward (Unity +Z), z up (Unity +Y), metres. Every piece is a closed solid, faces outward.
Slots: rock (bone stone), iron (old bronze), crystal (heart crystal), lamp (light the game switches), slate (obsidian).
  heart_shard_1..7   the fallen shard as seven pieces in ONE space (origin at its foot, it leans toward +x)
  heart_crater       the rim of thrown earth, inner radius 14 m, outer 20 m
  heart_anchor, _ring, _tip, _ruin      the obelisk and what belongs to it
  heart_seal, _knot, _dead              the seal on the dome (upright ring, facing Unity +Z)
  heart_chest_foot, _shell, _heart      the Heartshard chest
  heart_petal, heart_core               the heartglass on the back of a gauntlet
"""
import sys, os, math
sys.dont_write_bytecode = True
import numpy as np
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.dirname(HERE))
import bpy, bmesh
import kitlib

PI = math.pi
UPRIGHT = np.array([[1., 0, 0], [0, 0, 1.], [0, 1., 0]])     # a thing modelled lying flat stands up and faces +y
LEAN = math.radians(12.)
LEAN_M = np.array([[math.cos(LEAN), 0, math.sin(LEAN)], [0, 1., 0], [-math.sin(LEAN), 0, math.cos(LEAN)]])

# Numbers the game needs (Unity space of each part's own origin).
ANCHOR_TIP_Y = 8.35            # where heart_anchor_tip sits on heart_anchor
CHEST_HINGE = (0.0, 0.22, 0.56)  # where heart_chest_shell sits on heart_chest_foot (Unity x, y, z), then turned by 90 degrees each


def U(v):
    v = np.asarray(v, float); return v / (np.linalg.norm(v) + 1e-12)


def rz(a):
    c, s = math.cos(a), math.sin(a); return np.array([[c, -s, 0], [s, c, 0], [0, 0, 1.]])


def rx(a):
    c, s = math.cos(a), math.sin(a); return np.array([[1., 0, 0], [0, c, -s], [0, s, c]])


def ry(a):
    c, s = math.cos(a), math.sin(a); return np.array([[c, 0, s], [0, 1., 0], [-s, 0, c]])


def frame(d):
    d = U(d); up = np.array([0, 0, 1.]) if abs(d[2]) < .9 else np.array([1., 0, 0]); a = U(np.cross(up, d)); return d, a, np.cross(d, a)


def hull(P):
    """the convex solid round a cloud of points: points and triangles"""
    bm = bmesh.new()
    for p in np.asarray(P, float): bm.verts.new((float(p[0]), float(p[1]), float(p[2])))
    bmesh.ops.convex_hull(bm, input=list(bm.verts)); bmesh.ops.triangulate(bm, faces=list(bm.faces))
    ids = {}; V = []; F = []
    for f in bm.faces:
        t = []
        for v in f.verts:
            if v.index not in ids and v not in ids:
                ids[v] = len(V); V.append(tuple(v.co))
            t.append(ids[v])
        F.append(t)
    bm.free(); return np.array(V, float), np.array(F, int)


def clip(V, F, n, d):
    """the points of a convex solid that stay where n.x <= d, with the new points on the cut"""
    s = V @ n - d; keep = [V[s <= 1e-9]]
    E = np.unique(np.sort(np.concatenate([F[:, [0, 1]], F[:, [1, 2]], F[:, [2, 0]]]), axis=1), axis=0)
    a, b = s[E[:, 0]], s[E[:, 1]]; cut = (a * b) < 0
    if cut.any():
        t = (a[cut] / (a[cut] - b[cut]))[:, None]; keep.append(V[E[cut, 0]] * (1 - t) + V[E[cut, 1]] * t)
    return np.concatenate(keep)


def cell(P, planes):
    """a convex solid cut by planes (n, d): what stays where n.x <= d for all of them, or None"""
    V, F = hull(P)
    for n, d in planes:
        Q = clip(V, F, np.asarray(n, float), d)
        if len(Q) < 4: return None
        Q = Q[np.unique(np.round(Q * 2000).astype(np.int64), axis=0, return_index=True)[1]]
        if len(Q) < 4 or np.linalg.matrix_rank(Q - Q.mean(0), tol=1e-4) < 3: return None
        V, F = hull(Q)
    return V, F


def put(k, slot, V, F, M=None, at=None, conv=False, smooth=False, rnd=None, uv=None):
    """adds a closed solid, turned and moved, with its faces looking outward"""
    V = np.asarray(V, float); F = np.array(F, int)
    if M is not None: V = V @ np.asarray(M).T
    if at is not None: V = V + np.asarray(at, float)
    if conv:
        c = V.mean(0); n = np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]]); bad = (n * (V[F].mean(1) - c)).sum(1) < 0; F[bad] = F[bad][:, ::-1]
    else:
        W = V - V.mean(0)
        if (W[F[:, 0]] * np.cross(W[F[:, 1]], W[F[:, 2]])).sum() < 0: F = F[:, ::-1]
    k.add(V, F, rnd, smooth, slot, uv=uv)


def H(k, slot, P, **kw):
    V, F = hull(P); put(k, slot, V, F, conv=True, **kw)


def prism(p, d, L, r, n=6, tip=.3, foot=.75, flat=1., roll=0., back=.2):
    """a grown crystal: from p along d, L long, r thick, pointed; flat < 1 makes a blade"""
    p = np.asarray(p, float); d, a, b = frame(d); an = roll + np.arange(n) * 2 * PI / n
    ring = np.cos(an)[:, None] * a * flat + np.sin(an)[:, None] * b
    V = np.concatenate([p + ring * r * foot, p + d * L * (1 - tip) + ring * r, [p + d * L], [p - d * r * back]])
    F = [(i, (i + 1) % n, n + (i + 1) % n) for i in range(n)] + [(i, n + (i + 1) % n, n + i) for i in range(n)]
    F += [(n + i, n + (i + 1) % n, 2 * n) for i in range(n)] + [((i + 1) % n, i, 2 * n + 1) for i in range(n)]
    return V, F


def lathe(prof, n, a0=0., a1=None):
    """a closed ring (or a stretch of one with ends) from a convex outline of (radius, height), turned round z"""
    prof = np.asarray(prof, float); m = len(prof); full = a1 is None; cnt = n if full else n + 1
    an = a0 + np.arange(cnt) * ((2 * PI if full else a1 - a0) / n)
    V = np.stack([np.outer(np.cos(an), prof[:, 0]), np.outer(np.sin(an), prof[:, 0]), np.tile(prof[:, 1], (cnt, 1))], 2).reshape(-1, 3)
    F = []
    for i in range(n):
        i2 = (i + 1) % cnt
        for j in range(m):
            j2 = (j + 1) % m; F += [(i * m + j, i2 * m + j, i2 * m + j2), (i * m + j, i2 * m + j2, i * m + j2)]
    if not full:
        for j in range(1, m - 1): F += [(0, j, j + 1), (n * m, n * m + j + 1, n * m + j)]
    return V, F


def tube(path, rad, seg=6):
    """a bent rod along a path of points, closed at both ends"""
    P = np.asarray(path, float); n = len(P); rad = np.broadcast_to(np.asarray(rad, float), (n,))
    T = np.gradient(P, axis=0); T /= np.linalg.norm(T, axis=1, keepdims=True) + 1e-9
    up = np.array([1., 0, 0]) if abs(T[0, 0]) < .9 else np.array([0, 0, 1.]); R = []
    for t in T: up = U(up - t * (up @ t)); R.append(up.copy())
    R = np.array(R); S = np.cross(T, R); an = np.arange(seg) * 2 * PI / seg
    V = (P[:, None] + rad[:, None, None] * (np.cos(an)[None, :, None] * R[:, None] + np.sin(an)[None, :, None] * S[:, None])).reshape(-1, 3)
    F = []
    for i in range(n - 1):
        for j in range(seg):
            j2 = (j + 1) % seg; F += [(i * seg + j, (i + 1) * seg + j, (i + 1) * seg + j2), (i * seg + j, (i + 1) * seg + j2, i * seg + j2)]
    e = (n - 1) * seg
    for j in range(1, seg - 1): F += [(0, j, j + 1), (e, e + j + 1, e + j)]
    return V, F


def plate(G0, G1):
    """a bent plate between two grids of points of the same size (outer and inner skin)"""
    G0 = np.asarray(G0, float); G1 = np.asarray(G1, float); m, n = G0.shape[:2]; V = np.concatenate([G0.reshape(-1, 3), G1.reshape(-1, 3)]); o = m * n; F = []

    def q(a, b, c, d): F.extend([(a, b, c), (a, c, d)])
    for i in range(m - 1):
        for j in range(n - 1):
            a, b, c, d = i * n + j, (i + 1) * n + j, (i + 1) * n + j + 1, i * n + j + 1
            q(a, b, c, d); q(o + d, o + c, o + b, o + a)
    for i in range(m - 1):
        a, b = i * n, (i + 1) * n; q(b, a, o + a, o + b)
        a, b = (i + 1) * n + n - 1, i * n + n - 1; q(b, a, o + a, o + b)
    for j in range(n - 1):
        a, b = (m - 1) * n + j, (m - 1) * n + j + 1; q(b, a, o + a, o + b)
        a, b = j + 1, j; q(b, a, o + a, o + b)
    return V, F


def box(c, half, M=None, jit=0., rng=None):
    P = np.array([(x, y, z) for x in (-1, 1) for y in (-1, 1) for z in (-1, 1)], float) * np.asarray(half, float)
    if jit and rng is not None: P = P * (1 + rng.uniform(-jit, jit, P.shape))
    if M is not None: P = P @ np.asarray(M).T
    return P + np.asarray(c, float)


def frust(z0, z1, w0, w1, d0=None, d1=None):
    d0 = w0 if d0 is None else d0; d1 = w1 if d1 is None else d1
    return np.array([(sx * w, sy * d, z) for z, w, d in ((z0, w0, d0), (z1, w1, d1)) for sx in (-1, 1) for sy in (-1, 1)], float)


def ngon(R, z, n=8, a0=0.):
    an = a0 + np.arange(n) * 2 * PI / n; return np.stack([np.cos(an) * R, np.sin(an) * R, np.full(n, float(z))], 1)


def lump(rng, c, rad, n=14, rough=.18):
    """points of a faceted stone round c"""
    d = rng.normal(size=(n, 3)); d /= np.linalg.norm(d, axis=1, keepdims=True); return np.asarray(c, float) + d * np.asarray(rad, float) * (1 + rng.uniform(-rough, rough, (n, 1)))


# ====================================================================== 1. the shard, in seven pieces

SEEDS = np.array([(-2.6, -1.6, 2.5), (2.7, -1.4, 3.5), (0.3, 2.9, 5.0), (-1.9, 0.6, 11.0), (1.9, -0.4, 13.0), (0.0, 0.3, 19.5), (0.0, 0.0, 25.5)])
METRIC = np.array([1., 1., .34])
BANDS = (   # tilt x, tilt y, height on the axis, thickness, direction of the plate (degrees), how far round it reaches (m)
    (.18, .05, 6.4, 2.3, 200., -2.6), (-.22, .10, 12.8, 1.8, 30., -.8), (.10, -.25, 17.6, 1.4, 160., -1.2),
    (-.15, .15, 22.4, 1.0, 300., -3.), (-.10, .12, 2.1, 1.5, 60., -.5), (.25, -.1, 9.6, 1.0, 110., .6))
THIRD = ('iron', 'iron', 'rock', 'rock', 'iron', 'rock', 'iron')
_SH = {}


def _spire(seed, rows, tip, bow, flat, n=6):
    """the points of one splinter: rings of n points that shrink upward round a bowed axis, and a broken tip"""
    rng = np.random.default_rng(seed); P = []; top = rows[-1][0]
    for h, r in rows:
        cx = bow[0] * math.sin(PI * max(h, 0) / top * .9); cy = bow[1] * math.sin(PI * max(h, 0) / top * .9)
        for i in range(n):
            a = i * 2 * PI / n + rng.uniform(-.35, .35) + h * .05; rr = r * rng.uniform(.74, 1.0)
            P.append((cx + rr * math.cos(a), cy + rr * flat * math.sin(a), h))
    return np.array(P + list(tip))


def _shard_hull():
    """two bodies: the great splinter, and a shoulder grown to its side that ends at 17 m"""
    main = _spire(11, ((-2.8, 5.5), (0, 5.5), (3.5, 5.7), (8.5, 5.1), (14, 4.1), (20, 2.9), (24.5, 1.7)), ((.1, 0, 28.75), (-.9, .3, 26.6), (.5, -.6, 25.6)), (-.8, .3), .80)
    side = _spire(12, ((-2.8, 3.2), (0, 3.3), (5, 3.0), (10, 2.1), (14, 1.2)), ((.3, .2, 17.4), (-.4, -.2, 15.8)), (.5, -.4), .85, 5) + np.array([-2.9, -2.4, 0])
    return [main, side]


def _planes(i, gap):
    out = []
    for j in range(len(SEEDS)):
        if j == i: continue
        n = (SEEDS[j] - SEEDS[i]) * METRIC; d = ((SEEDS[j] * METRIC * SEEDS[j]).sum() - (SEEDS[i] * METRIC * SEEDS[i]).sum()) / 2
        l = np.linalg.norm(n); out.append((n / l, d / l - gap))
    return out


def shard_piece(k, i):
    """piece i (0..6): the crystal, its lit inside that shows in the cracks, and the folded armour grown into it"""
    bodies = _SH.setdefault('hull', _shard_hull()); rng = np.random.default_rng(100 + i)
    for bi, P in enumerate(bodies):
        mid = np.array([P[:, 0].mean(), P[:, 1].mean(), 0.])
        c = cell(P, _planes(i, .30))
        if c: put(k, 'crystal', c[0], c[1], M=LEAN_M, conv=True)
        inner = (P - mid) * np.array([.87, .87, .94]) + mid + np.array([0, 0, .07])
        c = cell(inner, _planes(i, .025))
        if c: put(k, 'lamp', c[0], c[1], M=LEAN_M, conv=True)
        big = (P - mid) * np.array([1.06, 1.06, 1.]) + mid
        for tx, ty, z, th, deg, reach in BANDS:
            n = U((tx, ty, 1.)); d = n[2] * z; a = math.radians(deg); u = np.array([math.cos(a), math.sin(a), 0.])
            c = cell(big, _planes(i, .46) + [(n, d + th / 2), (-n, -(d - th / 2)), (-u, -reach)])
            if c: put(k, THIRD[i], c[0], c[1], M=LEAN_M, conv=True)
        # Raw splinters that stand off the skin, so the outline is torn and not a cut gem.
        V, F = hull(P); fc = V[F].mean(1); fn = np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]]); ar = np.linalg.norm(fn, axis=1); fn /= ar[:, None] + 1e-9
        own = np.argmin((((fc[:, None] - SEEDS[None]) ** 2) * METRIC).sum(2), 1) == i
        pick = np.nonzero(own & (fc[:, 2] > .5) & (ar > 1.2) & (np.abs(fn[:, 2]) < .6))[0]
        for f in pick[:12]:
            for _ in range(3):
                w = rng.dirichlet((1.2, 1.2, 1.2)); p = (V[F[f]] * w[:, None]).sum(0); L = rng.uniform(1.8, 5.2) * (1 - p[2] / 42)
                d = U(fn[f] * rng.uniform(.18, .55) + np.array([0, 0, 1.]) + rng.normal(0, .10, 3))
                pv, pf = prism(p - fn[f] * .5 - d * .3, d, L, rng.uniform(.30, .62) * (1 - p[2] / 45), 5, rng.uniform(.3, .5), .8, rng.uniform(.5, 1.), rng.uniform(0, 3))
                put(k, 'crystal', pv, pf, M=LEAN_M, conv=True)
    # The two smaller splinters at the foot.
    if i == 1:
        pv, pf = prism((5.4, -2.2, -1.5), (.42, -.22, 1.), 10.5, 1.55, 6, .42, .9, .8, .4); put(k, 'crystal', pv, pf, M=LEAN_M, conv=True)
        pv, pf = prism((5.9, -.2, -1.), (.6, .2, 1.), 5.0, .9, 5, .45, .9, .8, 1.); put(k, 'crystal', pv, pf, M=LEAN_M, conv=True)
    if i == 2:
        pv, pf = prism((-2.6, 5.0, -1.5), (-.28, .5, 1.), 7.5, 1.25, 6, .42, .9, .75, .9); put(k, 'crystal', pv, pf, M=LEAN_M, conv=True)
        pv, pf = prism((.4, 5.6, -1.), (.1, .7, 1.), 4.0, .8, 5, .45, .9, .8, 2.); put(k, 'crystal', pv, pf, M=LEAN_M, conv=True)


# ====================================================================== 2. the crater rim

def _rim_h(r, a):
    t = np.clip((r - 14.) / 6., 0, 1); q = np.stack([np.cos(a) * 3, np.sin(a) * 3, np.zeros_like(a)], -1).reshape(-1, 3)
    Hn = (.70 + .42 * kitlib.fbm(q, 1.3, 2, 3)).reshape(np.shape(a)); p = (1.0 + .16 * kitlib.fbm(q, .7, 2, 9)).reshape(np.shape(a))
    return np.clip(Hn, .34, .97) * np.sin(PI * t ** p) ** 2


def crater(k):
    na, nr = 128, 13; a = np.arange(na) * 2 * PI / na; r = np.linspace(14., 20., nr); AA, RR = np.meshgrid(a, r, indexing='ij')
    Z = _rim_h(RR, AA); X, Y = RR * np.cos(AA), RR * np.sin(AA)
    Z = Z + .035 * kitlib.fbm(np.stack([X, Y, Z], -1).reshape(-1, 3), .7, 2, 5).reshape(Z.shape) * np.sin(PI * (RR - 14) / 6)
    slope = np.degrees(np.arctan(np.abs(np.diff(Z, axis=1)) / .5)).max(); print('CRATER steepest slope (deg)', round(float(slope), 1), 'top', round(float(Z.max()), 2), flush=True)
    V = np.concatenate([np.stack([X, Y, Z], -1).reshape(-1, 3), np.stack([14 * np.cos(a), 14 * np.sin(a), np.full(na, -.3)], 1), np.stack([20 * np.cos(a), 20 * np.sin(a), np.full(na, -.3)], 1)])
    F = []; bi, bo = na * nr, na * nr + na

    def q(p0, p1, p2, p3): F.extend([(p0, p1, p2), (p0, p2, p3)])
    for i in range(na):
        i2 = (i + 1) % na
        for j in range(nr - 1): q(i * nr + j, i * nr + j + 1, i2 * nr + j + 1, i2 * nr + j)
        q(i * nr, i2 * nr, bi + i2, bi + i); q(i2 * nr + nr - 1, i * nr + nr - 1, bo + i, bo + i2); q(bi + i, bi + i2, bo + i2, bo + i)
    put(k, 'rock', V, F, smooth=True, rnd=.5)
    rng = np.random.default_rng(5)
    for n in range(120):      # thrown blocks and slabs, half sunk; every seventh is a great slab
        an = rng.uniform(0, 2 * PI); rr = rng.uniform(14.5, 19.6); h = float(_rim_h(np.array([rr]), np.array([an]))[0]); great = n % 7 == 0
        half = np.array([rng.uniform(.9, 1.5), rng.uniform(.5, .9), rng.uniform(.16, .26)]) if great else np.array([rng.uniform(.25, .75), rng.uniform(.2, .55), rng.uniform(.16, .4)])
        M = rz(an + rng.uniform(-.5, .5)) @ rx(rng.uniform(-.3, .3)) @ ry(rng.uniform(-.55, -.25) if great else rng.uniform(-.4, .4))
        P = box((0, 0, 0), half, M, .18, rng); top = P[:, 2].max(); z = min(h + (.25 if great else .1) * half[2], 1.58 - top)
        H(k, 'slate' if n % 3 == 0 else 'rock', P + np.array([rr * math.cos(an), rr * math.sin(an), z]))
    for n in range(40):      # splinters of the shard, thrown outward
        an = rng.uniform(0, 2 * PI); rr = rng.uniform(14.4, 17.5); h = float(_rim_h(np.array([rr]), np.array([an]))[0])
        rad = np.array([math.cos(an), math.sin(an), 0.]); d = U(rad * rng.uniform(.5, 1.) + np.array([0, 0, .65]) + rng.normal(0, .15, 3)); L = min(rng.uniform(.8, 1.7), (1.5 - h) / max(.2, d[2]))
        pv, pf = prism(rad * rr + np.array([0, 0, h - .12]), d, L + .12, rng.uniform(.11, .2), 5, .45, .8, .7, n); put(k, 'crystal', pv, pf, conv=True)


# ====================================================================== 3. the anchors

def _w(z):
    return .92 + (z - .7) / 6.7 * (.56 - .92)


LINES = (((0, .78), (0, 2.0), (.28, 2.45), (0, 2.9), (0, 4.6), (-.28, 5.05), (0, 5.5), (0, 7.3)),
         ((-.58, .78), (-.58, 1.6), (-.40, 2.0), (-.58, 2.4), (-.58, 3.9), (-.36, 4.2)),
         ((.58, .78), (.58, 3.2), (.40, 3.6), (.58, 4.0), (.58, 6.3), (.34, 6.6)))


def obelisk_lines(k, slot, zmax, proud=.02):
    """the carved Veyari lines on the four faces, as thin strips; uv.y is the height as 0 to 1, for the game's filling light"""
    for f in range(4):
        a = f * PI / 2; n = np.array([math.cos(a), math.sin(a), 0.]); t = np.array([-math.sin(a), math.cos(a), 0.])
        for line in LINES:
            for (u0, z0), (u1, z1) in zip(line[:-1], line[1:]):
                if max(z0, z1) > zmax: continue
                a0 = np.array([u0 * _w(z0), z0]); a1 = np.array([u1 * _w(z1), z1]); dr = U(a1 - a0); pr = np.array([-dr[1], dr[0]]) * .04; P = []
                for (uu, zz) in (a0 - dr * .03 - pr, a0 - dr * .03 + pr, a1 + dr * .03 - pr, a1 + dr * .03 + pr):
                    for off in (proud, -.06): P.append(n * (_w(zz) + off) + t * uu + np.array([0, 0, zz]))
                V, F = hull(P); put(k, slot, V, F, conv=True, uv=np.stack([np.zeros(len(V)), V[:, 2] / 9.], 1))


def _prong(k, slot, sx, sy, z0=7.72, M=None, at=None, cut=1.):
    P = [(sx * (.48 + dx), sy * (.48 + dy), z0) for dx in (-.17, .17) for dy in (-.17, .17)]
    P += [(sx * (.62 + dx), sy * (.62 + dy), z0 + .62 * cut) for dx in (-.11, .11) for dy in (-.11, .11)]
    if cut >= 1.: P += [(sx * .13, sy * .13, z0 + 1.28), (sx * .30, sy * .30, z0 + 1.12)]
    H(k, slot, np.array(P), M=M, at=at)


def anchor(k):
    H(k, 'rock', frust(0, .34, 1.5, 1.5)); H(k, 'rock', frust(.34, .42, 1.5, 1.38)); H(k, 'rock', frust(.42, .70, 1.22, 1.12))
    H(k, 'rock', frust(.70, 7.4, .92, .56)); H(k, 'rock', frust(7.4, 7.62, .66, .72)); H(k, 'rock', frust(7.62, 7.74, .72, .60))
    for sx in (-1, 1):
        for sy in (-1, 1):
            _prong(k, 'rock', sx, sy)
            H(k, 'rock', box((sx * 1.22, sy * 1.22, .50), (.20, .20, .17)))      # corner stones of the base
    obelisk_lines(k, 'lamp', 9.)
    for f in range(4):       # a lit line round the foot, where the charge begins
        a = f * PI / 2; M = rz(a); H(k, 'lamp', box((0, 0, 0), (.03, .95, .035)) @ M.T + np.array([math.cos(a) * 1.13, math.sin(a) * 1.13, .56]), uv=np.tile((0., .06), (8, 1)))


def anchor_ring(k):
    V, F = lathe([(1.5, -.06), (1.5, .06), (1.44, .14), (1.30, .14), (1.23, .05), (1.23, -.05), (1.30, -.14), (1.44, -.14)], 28); put(k, 'iron', V, F)
    for i in range(7):       # cast blocks on the rim
        a = i * 2 * PI / 7; H(k, 'iron', box((0, 0, 0), (.09, .16, .19)) @ rz(a).T + np.array([math.cos(a) * 1.44, math.sin(a) * 1.44, 0]))
    V, F = lathe([(1.515, -.022), (1.515, .022), (1.47, .022), (1.47, -.022)], 28); put(k, 'lamp', V, F)
    V, F = lathe([(1.26, -.018), (1.26, .018), (1.215, .018), (1.215, -.018)], 28); put(k, 'lamp', V, F)


def anchor_tip(k):
    V, F = prism((0, 0, .045), (0, 0, 1.), .55, .31, 6, .62, .78, 1., .2, 0.); put(k, 'crystal', V, F, conv=True)
    V, F = prism((0, 0, -.045), (0, 0, -1.), .58, .31, 6, .66, .78, 1., .2 + PI / 6, 0.); put(k, 'crystal', V, F, conv=True)
    H(k, 'lamp', np.concatenate([ngon(.225, 0, 6, .2 + PI / 12), [(0, 0, .44), (0, 0, -.46)]]))
    for i in range(3):       # three slivers that hang round the belt
        a = i * 2 * PI / 3 + .5; p = np.array([math.cos(a) * .40, math.sin(a) * .40, -.10])
        V, F = prism(p, (0, 0, 1.), .36, .05, 4, .5, .4, 1., a); put(k, 'crystal', V, F, conv=True)


def anchor_ruin(k):
    rng = np.random.default_rng(3)
    H(k, 'rock', frust(0, .34, 1.5, 1.5)); H(k, 'rock', frust(.34, .42, 1.5, 1.38)); H(k, 'rock', frust(.42, .70, 1.22, 1.12))
    for sx in (-1, 1):
        for sy in (-1, 1): H(k, 'rock', box((sx * 1.22, sy * 1.22, .50), (.20, .20, .17)))
    w = _w(4.6); top = [(-w, -w, 4.95), (w, -w, 4.05), (-w, w, 5.55), (w, w, 4.35), (-.2, .15, 5.35)]
    H(k, 'rock', np.concatenate([frust(.70, 3.9, .92, _w(3.9))[:8], np.array(top)]))
    H(k, 'rock', np.array([(-w, .1, 5.0), (-w, w, 5.0), (-.25, w, 5.0), (-.45, .45, 6.25), (-w + .05, w - .05, 5.9)]))
    obelisk_lines(k, 'slate', 3.9, .012)
    # The top third lies beside the stump, its crown toward +x.
    M = rz(.42) @ ry(PI / 2 - .06); at = np.array([2.0, -.9, .60])
    H(k, 'rock', np.concatenate([frust(0, 2.25, _w(5.15), .56), [(.2, -.1, -.55), (-.3, .25, -.3)]]), M=M, at=at)
    H(k, 'rock', frust(2.25, 2.47, .66, .72), M=M, at=at); H(k, 'rock', frust(2.47, 2.59, .72, .60), M=M, at=at)
    _prong(k, 'rock', 1, 1, 2.57, M, at); _prong(k, 'rock', -1, 1, 2.57, M, at, .55); _prong(k, 'rock', 1, -1, 2.57, M, at, .5)
    for n in range(9):
        a = rng.uniform(-1.2, 2.2); rr = rng.uniform(1.7, 3.6); half = rng.uniform(.14, .42, 3)
        H(k, 'rock', box((rr * math.cos(a), rr * math.sin(a) + .4, half[2] * .7), half, rz(rng.uniform(0, 3)) @ rx(rng.uniform(-.5, .5)), .2, rng))


# ====================================================================== 4. the seals (modelled lying flat, then stood up)

SEAL_PROF = [(1.5, -.09), (1.5, .09), (1.42, .17), (1.20, .17), (1.10, .07), (1.10, -.07), (1.20, -.17), (1.42, -.17)]


def _stud(k, a, M):
    H(k, 'rock', box((0, 0, 0), (.11, .13, .23)) @ rz(a).T + np.array([math.cos(a) * 1.31, math.sin(a) * 1.31, 0]), M=M)


def _claw(k, a, M, L=.40):
    rad = np.array([math.cos(a), math.sin(a), 0.]); V, F = prism(rad * 1.14, -rad, L, .13, 4, .6, 1., .55, PI / 4); put(k, 'iron', V, F, M=M, conv=True)


def seal(k):
    V, F = lathe(SEAL_PROF, 28); put(k, 'iron', V, F, M=UPRIGHT)
    for i in range(9): _stud(k, i * 2 * PI / 9 + .35, UPRIGHT)
    for i in range(3): _claw(k, PI / 2 + i * 2 * PI / 3, UPRIGHT)
    for i in range(3):       # three horns outside, so the ring reads from afar and is not a hoop
        a = PI / 2 + PI / 3 + i * 2 * PI / 3; rad = np.array([math.cos(a), math.sin(a), 0.])
        V, F = prism(rad * 1.44, rad, .42, .16, 4, .7, 1., .6, PI / 4); put(k, 'iron', V, F, M=UPRIGHT, conv=True)


def seal_knot(k):
    rng = np.random.default_rng(8)
    H(k, 'lamp', lump(rng, (0, 0, 0), (.27, .27, .20), 14, .12), M=UPRIGHT)
    for i in range(11):
        a = i * 2 * PI / 11 + rng.uniform(-.2, .2); d = U((math.cos(a), math.sin(a), rng.uniform(-.45, .45))); L = rng.uniform(.5, .80) if i % 2 == 0 else rng.uniform(.34, .5)
        V, F = prism(d * .08, d, L, rng.uniform(.085, .13), 5, .5, .6, rng.uniform(.6, 1.), i); put(k, 'crystal', V, F, M=UPRIGHT, conv=True)
    for s in (-1, 1):
        V, F = prism((0, 0, s * .06), (.1 * s, .05, s), .30, .12, 5, .6, .7, 1., s); put(k, 'crystal', V, F, M=UPRIGHT, conv=True)


def seal_dead(k):
    for a0, a1, T, at in ((.40, 2.30, rx(.10), (0, 0, 0)), (2.62, 4.30, rz(-.10) @ ry(.32), (-.10, -.26, -.10)), (4.75, 6.35, rz(.07) @ rx(-.22), (.08, -.10, .06))):
        V, F = lathe(SEAL_PROF, 9, a0, a1); V = V @ T.T + np.array(at); put(k, 'iron', V, F, M=UPRIGHT)
        for a in np.linspace(a0 + .3, a1 - .3, 3):
            P = box((0, 0, 0), (.11, .13, .23)) @ rz(a).T + np.array([math.cos(a) * 1.31, math.sin(a) * 1.31, 0]); H(k, 'rock', P @ T.T + np.array(at), M=UPRIGHT)
        am = (a0 + a1) / 2; rad = np.array([math.cos(am), math.sin(am), 0.]); V, F = prism(rad * 1.14, -rad + np.array([0, 0, .3]), .2, .12, 4, .3, 1., .55, PI / 4)
        put(k, 'iron', V @ T.T + np.array(at), F, M=UPRIGHT, conv=True)


# ====================================================================== 5. the chest (origin: the middle of the foot, on the ground)

HINGE = np.array([CHEST_HINGE[0], CHEST_HINGE[2], CHEST_HINGE[1]])


def chest_foot(k):
    H(k, 'rock', np.concatenate([ngon(.66, 0, 8, PI / 8), ngon(.62, .13, 8, PI / 8)]))
    H(k, 'rock', np.concatenate([ngon(.52, .13, 8, PI / 8), ngon(.46, .27, 8, PI / 8)]))
    for i in range(4):
        M = rz(i * PI / 2)
        H(k, 'iron', box((0, .57, .21), (.11, .075, .075)), M=M)
        H(k, 'iron', box((0, .70, .05), (.07, .09, .05)), M=M)
        H(k, 'rock', box((.45, .45, .06), (.09, .09, .06)) , M=M)


def chest_shell(k):
    """one of the four: a bronze claw from the hinge over the top, and the husk of heart crystal it carries"""
    path = np.array([(0, .57, .21), (0, .76, .40), (0, .81, .70), (0, .60, .96), (0, .30, 1.085), (0, .10, 1.06), (0, .06, .97)]) - HINGE
    V, F = tube(path, (.075, .072, .062, .055, .045, .032, .012), 6); put(k, 'iron', V, F)
    for s in (-1, 1):        # two side talons that hug the husk
        p2 = np.array([(0, .77, .45), (s * .22, .72, .60), (s * .36, .56, .78), (s * .33, .40, .90)]) - HINGE
        V, F = tube(p2, (.045, .04, .03, .01), 5); put(k, 'iron', V, F)
    ph = np.radians([-42., -16., 16., 42.]); zs = (.25, .44, .70, .93, 1.04); rs = (.50, .69, .71, .47, .20); G0 = []; G1 = []
    for a in ph:
        d = np.array([math.sin(a), math.cos(a), 0.]); G0.append([d * r + np.array([0, 0, z]) for r, z in zip(rs, zs)]); G1.append([d * (r - .07) + np.array([0, 0, z - .01]) for r, z in zip(rs, zs)])
    V, F = plate(np.array(G0) - HINGE, np.array(G1) - HINGE); put(k, 'crystal', V, F)


def chest_heart(k):
    rng = np.random.default_rng(21)
    H(k, 'lamp', lump(rng, (0, 0, .66), (.35, .35, .39), 18, .10))
    for i in range(6):
        a = i * 2 * PI / 6 + .3; rad = np.array([math.cos(a), math.sin(a), 0.])
        V, F = prism(rad * .20 + np.array([0, 0, .27]), rad * .55 + np.array([0, 0, 1.]), rng.uniform(.26, .40), .07, 5, .5, .8, .8, i); put(k, 'crystal', V, F, conv=True)


# ====================================================================== 6. heartglass (metres: a petal is 2.5 cm long)

def petal(k):
    P = [(0, .0005, .0004), (-.0034, .008, .0003), (.0034, .008, .0003), (-.0040, .0135, .0003), (.0040, .0135, .0003), (-.0022, .0205, .0003), (.0022, .0205, .0003), (0, .025, .0010),
         (0, .004, .0026), (0, .012, .0034), (0, .019, .0026), (-.0022, .011, .0028), (.0022, .011, .0028)]
    H(k, 'crystal', np.array(P))
    H(k, 'iron', np.array([(-.0036, -.0012, 0), (.0036, -.0012, 0), (-.0042, .0048, 0), (.0042, .0048, 0), (-.0028, -.0008, .0024), (.0028, -.0008, .0024), (-.0032, .0042, .0022), (.0032, .0042, .0022)]))


def core(k):
    H(k, 'lamp', np.concatenate([ngon(.0046, .0030, 7, .2), ngon(.0030, .0050, 7, .2 + PI / 7), ngon(.0036, .0010, 7, .2 + PI / 7), [(0, 0, .0060)]]))
    V, F = lathe([(.0064, 0), (.0064, .0018), (.0054, .0030), (.0046, .0030), (.0046, 0)], 10); put(k, 'iron', V, F)
    for i in range(5):
        a = PI / 2 + i * 2 * PI / 5; V, F = prism((math.cos(a) * .0052, math.sin(a) * .0052, .0014), (math.cos(a), math.sin(a), .5), .0030, .0011, 4, .6, 1., .7, 0.); put(k, 'iron', V, F, conv=True)


def _piece(i):
    return lambda k: shard_piece(k, i)


PARTS = {      # name: (function, reach of the baked shade in metres, stands on the ground)
    'heart_crater': (crater, 1.2, True), 'heart_anchor': (anchor, 1.4, True), 'heart_anchor_ring': (anchor_ring, .5, False), 'heart_anchor_tip': (anchor_tip, .4, False),
    'heart_anchor_ruin': (anchor_ruin, 1.4, True), 'heart_seal': (seal, .6, False), 'heart_seal_knot': (seal_knot, .4, False), 'heart_seal_dead': (seal_dead, .6, False),
    'heart_chest_foot': (chest_foot, .5, True), 'heart_chest_shell': (chest_shell, .4, False), 'heart_chest_heart': (chest_heart, .4, False),
    'heart_petal': (petal, .01, False), 'heart_core': (core, .01, False),
}
for _i in range(7): PARTS['heart_shard_%d' % (_i + 1)] = (_piece(_i), 3.0, False)


def raw(name, seed=7):
    """one part without the baked shade: points (modelling space), triangles, the slot of each and the slot names"""
    k = kitlib.Kit(seed, 0); PARTS[name][0](k); V, T, rnd, sm, sl, uv, pc = k.arrays(); return V, T, sl, k.slots


if __name__ == '__main__':
    args = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    out = args[0] if args else os.path.join(HERE, '..', '..', '..', '..', 'Assets', 'NeonSyndicate', 'Resources', 'Look', 'Kit')
    names = args[1:] or list(PARTS); total = 0
    for name in names:
        fn, reach, ground = PARTS[name]
        res = kitlib.make(name, fn, out, seed=7, lods=1, ao=reach, samples=12, ground=ground)
        if name.startswith('heart_shard'): total += len(res[0][1])
    if total: print('SHARD triangles together', total, flush=True)
