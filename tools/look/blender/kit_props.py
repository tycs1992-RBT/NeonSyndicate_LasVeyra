"""Things a player picks up or uses (Look Revamp): pickups, quest objects, chests, keys, forge and build stations, collectibles.
Read in the game by LookProps*.cs. Everything is laid out by the numbers below; nothing is copied from anywhere.
blender -b --factory-startup -t 4 -P kit_props.py -- <out folder> <picture folder or -> [part ...] [+pictures] [+fast]
Space: x right, y forward (the game's z), z up, metres; the origin is where the old plain shapes had it.
Slots: steel brass dark leather rubber canvas wood stone cloth pale paper coin silver bone signal, and lit or clear ones:
glow (bright crystal), gem (dim crystal), liquid (the vial), core (light inside), lens, screen, hot (glowing iron), coals, beacon (red lamp), glass."""
import sys, os, math
import numpy as np
sys.dont_write_bytecode = True
HERE = os.path.dirname(os.path.abspath(__file__))
for p in (HERE, 'C:/games/NeonSyndicate_LookRevamp/tools/look/blender'):
    if os.path.isfile(os.path.join(p, 'gadgets.py')): sys.path.insert(0, p); break
import bpy
from mathutils import Vector
import kitlib, gearlib as gl, armory as ar
from gearlib import unit, lerp, Z
from gadgets import G, lathe, rod, ball, torus, X, Y, A, rad

PI = math.pi
TONED = ('wood', 'stone', 'cloth', 'pale', 'paper', 'canvas', 'leather', 'bone')
SG = np.array([[(s, a, c), (a, s, c), (a, c, s)][k] for k in range(3) for s in (-1, 1) for a in (-1, 1) for c in (-1, 1)], float)
KA = np.repeat(np.arange(3), 8); HOT = np.eye(3)[KA]


def _topo(r):
    """Faces of a bevelled box whose 24 corners each belong to one side."""
    at = {(k, tuple(sg)): i for i, (k, sg) in enumerate(zip(KA, SG.astype(int)))}; F = []
    def sig(**q): return tuple(q[str(i)] for i in range(3))
    for k in range(3):
        u, v = [i for i in range(3) if i != k]
        def g(f, a, c, s): q = [0, 0, 0]; q[k], q[u], q[v] = s, a, c; return at[(f, tuple(q))]
        for s in (-1, 1): q = [g(k, a, c, s) for a, c in ((-1, -1), (1, -1), (1, 1), (-1, 1))]; F += [(q[0], q[1], q[2]), (q[0], q[2], q[3])]
        if r:
            for a in (-1, 1):
                for c in (-1, 1): q = g(u, a, c, -1), g(u, a, c, 1), g(v, a, c, 1), g(v, a, c, -1); F += [(q[0], q[1], q[2]), (q[0], q[2], q[3])]
    if r: F += [tuple(at[(k, (a, c, e))] for k in range(3)) for a in (-1, 1) for c in (-1, 1) for e in (-1, 1)]
    F = np.array(F); V = SG - .3 * SG * (1 - HOT) if r else SG; n = np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]]); f = (n * V[F].mean(1)).sum(1) < 0; F[f] = F[f][:, ::-1]; return F


BOX = {False: _topo(False), True: _topo(True)}


def bx(b, c, size, slot, ax=None, r=.012, taper=None, keep=1, tone=None):
    """A box with soft edges (44 triangles near, 12 far). ax: its three axes as rows; taper: size of the top against the foot."""
    if b.lod > keep: return
    h = np.asarray(size, float) / 2; r = 0. if not b.small or (b.q < 1 and r < .0085) else min(r, h.min() * .9); V = SG * h - r * SG * (1 - HOT); N = SG * HOT
    if taper is not None: V = V.copy(); V[:, :2] *= 1 + (np.asarray(taper) - 1) * ((V[:, 2:] + h[2]) / (2 * h[2]))
    M = np.eye(3) if ax is None else np.asarray(ax, float); V = (V @ M + np.asarray(c, float)) @ b.R.T + b.o; flip = np.linalg.det(M) < 0
    if slot in ('glow', 'gem'): F = BOX[r > 0][:, ::-1] if flip else BOX[r > 0]; b.k.add(V[F].reshape(-1, 3), np.arange(len(F) * 3).reshape(-1, 3), .5, False, slot); return
    b.k.add(V, BOX[r > 0][:, ::-1] if flip else BOX[r > 0], tone, True, slot, nrm=(N @ M) @ b.R.T)


def turn(axis, deg):
    """Three axes as rows, turned round an axis."""
    a = unit(np.asarray(axis, float)); t = rad(deg); return np.array([v * math.cos(t) + np.cross(a, v) * math.sin(t) + a * (a @ v) * (1 - math.cos(t)) for v in np.eye(3)])


def boards(b, c, size, n, slot='wood', ax=None, gap=.007, jit=.003, r=.006):
    """n boards side by side: size = (length, width of all, thickness) along the three axes."""
    M = np.eye(3) if ax is None else np.asarray(ax, float); w = size[1] / n; q = b.k.rng
    for i in range(n): bx(b, np.asarray(c, float) + M[1] * ((i + .5) * w - size[1] / 2) + M[2] * q.uniform(-jit, jit) + M[0] * q.uniform(-jit, jit), (size[0], w - gap, size[2]), slot, M, r, tone=q.random())


def stud(b, p, n, r=.008, slot='steel'):
    if not b.small: return
    x, y, n = ar.frame(np.asarray(n, float)); a = np.arange(6) * PI / 3; d = np.cos(a)[:, None] * x + np.sin(a)[:, None] * y; p = np.asarray(p, float)
    V = np.concatenate([p + d * r - n * .001, p + d * r * .62 + n * r * .5, [p + n * r * .62]]); F = [f for i in range(6) for f in ((i, (i + 1) % 6, 6 + (i + 1) % 6), (i, 6 + (i + 1) % 6, 6 + i), (6 + i, 6 + (i + 1) % 6, 12))]
    N = np.concatenate([d * .9 + n * .3, d * .4 + n * .9, [n]]); b.k.add(V @ b.R.T + b.o, F, .5, True, slot, nrm=(N / np.linalg.norm(N, axis=1, keepdims=True)) @ b.R.T)


def gear(b, p, n, r, h, slot, teeth=12):
    """A light cog wheel: square teeth, a sunk web and a hub."""
    x, y, n = ar.frame(np.asarray(n, float)); teeth = teeth if b.small else 6; k = teeth * 4; a = np.arange(k) * 2 * PI / k; o = np.where(np.isin(np.arange(k) % 4, (0, 1)), 1., .82) * r; p = np.asarray(p, float); q = lambda e, z: p + n * z + (np.cos(a) * e)[:, None] * x + (np.sin(a) * e)[:, None] * y
    ar.loops(b, [q(o, -.002), q(o, h), q(np.full(k, r * .68), h), q(np.full(k, r * .64), h * .5)] if b.small else [q(o, -.002), q(o, h)], slot, None); lathe(b, p, n, [(r * .30, 0), (r * .30, h * 1.15), (r * .20, h * 1.3), (0, h * 1.3)], slot, 9)


def cut(b, V, F, slot):
    V = (np.asarray(V, float) @ b.R.T + b.o); F = np.asarray(F); T = V[F]; c = V.mean(0); f = (np.cross(T[:, 1] - T[:, 0], T[:, 2] - T[:, 0]) * (T.mean(1) - c)).sum(1) < 0; F = F.copy(); F[f] = F[f][:, ::-1]; b.k.add(V[F].reshape(-1, 3), np.arange(len(F) * 3).reshape(-1, 3), .5, False, slot)


def crystal(b, p, d, r, h, seed=0, sides=6, belly=.40, flat=.86, slot='glow'):
    """A free crystal with a point at both ends and a short prism between them; every face flat, no two alike."""
    g = np.random.default_rng(seed); d = unit(np.asarray(d, float)); x = unit(np.cross(d, [.36, .48, .80])); y = np.cross(d, x); n = sides; a = g.uniform(0, 6.28) + np.arange(n) * 2 * PI / n + g.uniform(-.18, .18, n); k = g.uniform(.84, 1.10, n); q = (x * np.cos(a)[:, None] + y * np.sin(a)[:, None] * flat) * (r * k)[:, None]; w = min(.16, .5 * min(belly, 1 - belly)); p = np.asarray(p, float)
    V = np.concatenate([p + q * .94 + d * h * (belly - w - .5 + g.uniform(-.04, .04, (n, 1))), p + q + d * h * (belly + w * .8 - .5 + g.uniform(-.05, .05, (n, 1))), [p - d * h * .5, p + d * h * .5]]); j = lambda i: (i + 1) % n
    cut(b, V, [f for i in range(n) for f in ((i, j(i), 2 * n), (i, j(i), n + j(i)), (i, n + j(i), n + i), (n + i, n + j(i), 2 * n + 1))], slot)


def shard(b, p, d, r, h, seed=0, slot='glow'):
    """One crystal growing out of p along d, slim and pointed."""
    g = np.random.default_rng(seed); d = unit(np.asarray(d, float)); x = unit(np.cross(d, [.36, .48, .80])); y = np.cross(d, x); n = 6; a = g.uniform(0, 6.28) + np.arange(n) * PI / 3 + g.uniform(-.2, .2, n); q = (x * np.cos(a)[:, None] + y * np.sin(a)[:, None] * .82) * (r * g.uniform(.80, 1.12, n))[:, None]; p = np.asarray(p, float); j = lambda i: (i + 1) % n
    V = np.concatenate([p + q * .84 - d * h * .10, p + q * .94 + d * h * (.60 + g.uniform(-.13, .11, (n, 1))), [p + d * h + (x * g.uniform(-.25, .25) + y * g.uniform(-.25, .25)) * r]]); cut(b, V, [f for i in range(n) for f in ((i, j(i), n + j(i)), (i, n + j(i), n + i), (n + i, n + j(i), 2 * n))], slot)


def curve(P, n):
    """A smooth line through points."""
    P = np.asarray(P, float); Q = np.concatenate([[2 * P[0] - P[1]], P, [2 * P[-1] - P[-2]]]); o = []
    for t in np.linspace(0, len(P) - 1, n):
        i = min(int(t), len(P) - 2); f = t - i; a, c, d, e = Q[i:i + 4]; o.append(.5 * (2 * c + (d - a) * f + (2 * a - 5 * c + 4 * d - e) * f * f + (3 * c - a - 3 * d + e) * f ** 3))
    return np.array(o)


def tube(b, P, r, slot, n=7, keep=1):
    """A round bar along points; r may change along it."""
    if b.lod > keep: return
    P = np.asarray(P, float)
    if not b.small and len(P) > 5: P = P[np.unique(np.round(np.linspace(0, len(P) - 1, (len(P) + 2) // 2)).astype(int))]
    m = len(P); n = max(4, int(n * b.q + .5)) if b.small else max(4, (n + 1) // 2); T = np.gradient(P, axis=0); T /= np.linalg.norm(T, axis=1, keepdims=True); R = np.interp(np.linspace(0, 1, m), np.linspace(0, 1, np.size(r)), np.atleast_1d(r)) if np.size(r) > 1 else np.full(m, float(r)); u = unit(np.cross(T[0], Z if abs(T[0][2]) < .9 else X)); V, N = [], []
    a = np.arange(n) * 2 * PI / n
    for i in range(m): u = unit(u - T[i] * (u @ T[i])); w = np.cross(T[i], u); d = np.cos(a)[:, None] * u + np.sin(a)[:, None] * w; V.append(P[i] + d * R[i]); N.append(d)
    F = [f for i in range(m - 1) for j in range(n) for f in ((i * n + j, i * n + (j + 1) % n, (i + 1) * n + (j + 1) % n), (i * n + j, (i + 1) * n + (j + 1) % n, (i + 1) * n + j))]; k = m * n
    V += [V[0], V[-1]]; N += [np.tile(-T[0], (n, 1)), np.tile(T[-1], (n, 1))]; F += [(k, k + j + 1, k + j) for j in range(1, n - 1)] + [(k + n, k + n + j, k + n + j + 1) for j in range(1, n - 1)]
    b.k.add(np.concatenate(V) @ b.R.T + b.o, F, None, True, slot, nrm=np.concatenate(N) @ b.R.T)


def slab(b, O, t, slot, c=(0, 0, 0), ax=None, bev=.01, keep=1):
    """A flat cut plate: outline points (u, v) in the plane of the first two axes, t thick along the third."""
    if b.lod > keep: return
    O = np.asarray(O, float); M = np.array([X, Z, -Y]) if ax is None else np.asarray(ax, float); m = O.mean(0); d = O - m; I = m + d * np.maximum(0, 1 - bev / np.linalg.norm(d, axis=1, keepdims=True)); P = lambda q, h: np.asarray(c, float) + q @ M[:2] + M[2] * h; bev = min(bev, t * .45)
    ar.loops(b, [P(I, -t / 2), P(O, -t / 2 + bev), P(O, t / 2 - bev), P(I, t / 2)] if b.small else [P(O, -t / 2), P(O, t / 2)], slot, None)


def strip(b, P, side, w, t, slot, keep=1):
    """A flat band along points, w broad across `side`, t thick."""
    if b.lod > keep: return
    P = np.asarray(P, float); T = np.gradient(P, axis=0); T /= np.linalg.norm(T, axis=1, keepdims=True); s = unit(np.asarray(side, float)); n = np.cross(T, s); n /= np.linalg.norm(n, axis=1, keepdims=True); ar.loops(b, [np.array([p - s * w / 2 - k * t / 2, p + s * w / 2 - k * t / 2, p + s * w / 2 + k * t / 2, p - s * w / 2 + k * t / 2]) for p, k in zip(P, n)], slot, None)


def grid(b, P, slot, close=False, both=0.):
    """A skin over rows of points; close joins the first row to the last; both > 0 gives cloth a second side."""
    P = np.asarray(P, float); nu, nv = P.shape[:2]; V = P.reshape(-1, 3); m = nu if close else nu - 1; F = np.array([(i * nv + j, ((i + 1) % nu) * nv + j, ((i + 1) % nu) * nv + j + 1, i * nv + j + 1) for i in range(m) for j in range(nv - 1)]); n = np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 3]] - V[F[:, 0]])
    if both: q = np.zeros_like(V); [np.add.at(q, F[:, k], n) for k in range(4)]; q /= np.maximum(np.linalg.norm(q, axis=1, keepdims=True), 1e-9); b.wear(V + q * both / 2, F, slot); b.wear(V - q * both / 2, F[:, ::-1], slot); return
    b.wear(V, F if (n * (V[F].mean(1) - V.mean(0))).sum() > 0 else F[:, ::-1], slot)


def rock(b, c, size, seed, slot='stone', cuts=7, fine=True):
    """A broken stone: a block with its corners knocked off along random planes."""
    g = np.random.default_rng(seed); k = 3 if b.small and fine else 2; V, F = [], []
    for a in range(3):
        for s in (-1, 1):
            o = len(V); u, v = [i for i in range(3) if i != a]
            for i in range(k + 1):
                for j in range(k + 1): p = np.zeros(3); p[a] = s; p[u], p[v] = 2 * i / k - 1, 2 * j / k - 1; V.append(p)
            for i in range(k):
                for j in range(k): q = [o + i * (k + 1) + j, o + (i + 1) * (k + 1) + j, o + (i + 1) * (k + 1) + j + 1, o + i * (k + 1) + j + 1]; F.append(q if s * (1 if a != 1 else -1) > 0 else q[::-1])
    V = np.array(V); V = V * .62 + unit_rows(V) * .42
    for _ in range(cuts): n = unit(g.normal(size=3)); h = g.uniform(.62, .86); e = V @ n - h; V = V - np.maximum(e, 0)[:, None] * n
    _, i = np.unique(np.round(V * 1e4).astype(int), axis=0, return_inverse=True); i = i.ravel(); W = np.zeros((i.max() + 1, 3)); W[i] = V; F = gl.tris(i[np.array(F)]); F = F[(F[:, 0] != F[:, 1]) & (F[:, 1] != F[:, 2]) & (F[:, 0] != F[:, 2])]
    M = turn(Z, g.uniform(0, 360)); b.wear(W * np.asarray(size, float) / 2 @ M + np.asarray(c, float), F, slot)


def unit_rows(V): return V / np.maximum(np.linalg.norm(V, axis=1, keepdims=True), 1e-9)


def coin(b, p, n, r=.017, slot='coin'):
    if b.small: lathe(b, p, n, [(0, 0), (r, 0), (r, r * .20), (r * .80, r * .20), (r * .76, r * .12), (0, r * .12)], slot, 10)
    else: lathe(b, p, n, [(r, 0), (r, r * .2), (0, r * .2)], slot, 10)


def oval(w, d, n=16, p=2.6, z=0., o=(0, 0)):
    a = np.arange(n) * 2 * PI / n; c, s = np.cos(a), np.sin(a); return np.stack([o[0] + np.sign(c) * np.abs(c) ** (2 / p) * w / 2, o[1] + np.sign(s) * np.abs(s) ** (2 / p) * d / 2, np.full(n, z)], 1)


def puffs(b, L, slot, n=16, p=3., folds=0., seed=0):
    """A soft filled thing out of level rings (z, width, depth, x, y)."""
    g = np.random.default_rng(seed); n = n if b.small else n // 2 + 2; R = []
    for i, l in enumerate(L): o = oval(l[1], l[2], n, p, l[0], (l[3:] + (0, 0))[:2] if len(l) < 5 else l[3:5]); m = o.mean(0); R.append(m + (o - m) * (1 + folds * g.uniform(-1, 1, (n, 1))))
    ar.loops(b, R, slot, None)


def handle(b, p, q, out, r, slot, n=9): p, q, out = (np.asarray(v, float) for v in (p, q, out)); tube(b, curve([p, p + out * .75 + (q - p) * .08, (p + q) / 2 + out, q + out * .75 - (q - p) * .08, q], n), r, slot, 6)


# ---------------------------------------------------------------- pickups

def pouch(b):
    """A full leather purse, its mouth open on brass and silver, a few coins going over the edge."""
    g = np.random.default_rng(4); n = 24 if b.small else 12; prof = [(0, .060), (.006, .100), (.050, .146), (.105, .158), (.160, .138), (.205, .096), (.228, .078), (.250, .090), (.285, .118), (.290, .112), (.262, .084), (.246, .060)]
    P = [[(math.cos(a) * r * (1 + f * math.cos(8 * a + .6)), math.sin(a) * r * .92 * (1 + f * math.cos(8 * a + .6)), z + (.010 * math.cos(3 * a) if z > .27 else 0)) for z, r in prof for f in (.085 * math.exp(-((z - .24) / .06) ** 2) + .012,)] for a in np.arange(n) * 2 * PI / n]
    grid(b, P, 'leather', close=True); lathe(b, (0, 0, .002), Z, [(0, 0), (.062, 0)], 'leather', 16); torus(b, (0, 0, .226), Z, .083, .0085, 'canvas', 20, 6); lathe(b, (0, 0, .248), Z, [(.074, 0), (0, .012)], 'coin', 12)
    for s, z in ((-1, .13), (1, .10)): e = A(s * .035, -.150, z); tube(b, curve([A(s * .012, -.080, .228), A(s * .03, -.118, .21), A(s * .036, -.148, .17), e], 6), .0045, 'canvas', 5); ball(b, e - Z * .012, .0135, 'brass', 9)
    for i in range(15 if b.small else 7): a, r = i * 2.4, .070 * math.sqrt((i + .5) / 15); coin(b, A(math.cos(a) * r, math.sin(a) * r, .262 + .020 * (1 - r / .07) + g.uniform(0, .008)), unit(A(g.uniform(-.7, .7), g.uniform(-.7, .7), 1)), .021, 'coin' if i % 3 else 'silver')
    for i, (p, d) in enumerate((((.115, .045, .272), (.8, .3, .6)), ((.152, .055, .235), (1, .3, .15)), ((.176, .040, .175), (1, .1, -.2)), ((.172, .075, .105), (.9, .5, .3)), ((.190, .020, .045), (.4, -.3, 1)), ((-.110, .060, .275), (-.7, .4, .7)))): coin(b, A(*p), unit(A(*d)), .022, 'silver' if i in (1, 4) else 'coin')
    lathe(b, (0, .149, .10), Y, [(.034, 0), (.034, .006), (.026, .010), (0, .011)], 'brass', 14); crystal(b, (0, .160, .10), Y, .016, .030, 2, 6)


def vial(b):
    """Red healing liquid in a glass vial, held in a brass cage with a red cross on both sides."""
    lathe(b, (0, 0, 0), Z, [(0, 0), (.088, 0), (.096, .008), (.096, .026), (.084, .034), (.084, .046), (.074, .052), (0, .052)], 'brass', 20); lathe(b, (0, 0, .054), Z, [(0, 0), (.058, .002), (.064, .02), (.064, .175), (.050, .205), (0, .207)], 'liquid', 16)
    lathe(b, (0, 0, .050), Z, [(.072, 0), (.076, .02), (.076, .20), (.060, .245), (.034, .268), (.034, .30)], 'glass', 14); lathe(b, (0, 0, .342), Z, [(.030, 0), (.046, .002), (.046, .024), (.036, .030), (.036, .046), (.028, .054), (0, .055)], 'brass', 16); torus(b, (0, 0, .408), Y, .020, .0055, 'steel', 14, 5)
    for i in range(4): a = i * PI / 2 + PI / 4; d = A(math.cos(a), math.sin(a), 0); tube(b, curve([d * .084 + Z * .040, d * .092 + Z * .10, d * .092 + Z * .22, d * .066 + Z * .315, d * .040 + Z * .352], 8), .0065, 'brass', 6); stud(b, d * .100 + Z * .16, d, .008, 'steel')
    torus(b, (0, 0, .165), Z, .088, .0075, 'steel', 22, 6)
    for s in (1, -1): y = s * .094; lathe(b, (0, y, .165), Y * s, [(.047, -.012), (.047, .004), (.040, .009), (0, .010)], 'steel', 16); [bx(b, (0, s * .107, .165), q, 'lens', r=.003) for q in ((.060, .010, .020), (.020, .0102, .060))]


def shield(b):
    """A heater shield: hammered steel, brass rim and cross band, a blue crystal in a claw setting."""
    hw = lambda t: .195 * (1 - max(0, (t - .30) / .70) ** 2.15) ** .85 if t < 1 else 0.; nu, nv = (13, 13) if b.small else (7, 6); top = lambda x: .232 + .010 * math.cos(x / .195 * PI * 1.5)
    def at(u, t, o=0.): w = hw(t); x = u * w; return A(x, .050 * (1 - (x / .195) ** 2) - .026 + o - .012 * t, lerp(top(x), -.240, t))
    T = np.r_[np.linspace(0, .9, nv - 2), .965, .998]; F = [[at(u, t) for t in T] for u in np.linspace(-1, 1, nu)]; K = [[at(u, t, -.014) for t in T] for u in np.linspace(-1, 1, nu)]
    grid(b, F, 'steel'); grid(b, K[::-1], 'leather'); rim = [at(-1, t) for t in np.linspace(0, .97, nv)] + [A(0, .012, -.243)] + [at(1, t) for t in np.linspace(.97, 0, nv)] + [at(u, 0) for u in np.linspace(.9, -.9, 8)] + [at(-1, 0)]
    rim = np.array(rim) - Y * .006; tube(b, rim, .0135, 'brass', 7)
    strip(b, [at(0, t, .006) for t in np.linspace(.02, .97, 9)], X, .040, .012, 'brass'); strip(b, [at(u, .36, .006) for u in np.linspace(-.96, .96, 9)], Z, .040, .012, 'brass')
    for u, t in ((-.88, .06), (.88, .06), (-.9, .55), (.9, .55), (-.45, .06), (.45, .06), (0, .80), (0, .10), (-.7, .36), (.7, .36)): stud(b, at(u, t, .010), Y, .010, 'steel')
    c = at(0, .36, .008); lathe(b, c, Y, [(.074, -.006), (.074, .010), (.062, .018), (.052, .018), (.048, .010), (0, .010)], 'brass', 20); crystal(b, c + Y * .020, Y, .046, .052, 3, 8, .5, 1.)
    for i in range(4): a = i * PI / 2 + .785; d = A(math.cos(a), 0, math.sin(a)); tube(b, [c + d * .062 + Y * .012, c + d * .052 + Y * .034, c + d * .034 + Y * .040], (.008, .007, .003), 'steel', 5)
    strip(b, curve([at(-.5, .25, -.02), A(-.02, -.075, .10), at(.5, .30, -.02)], 7), Z, .035, .008, 'leather')


# ---------------------------------------------------------------- crates, bags and small gear

def crate(b, w=1.10, d=.80, h=.84, full=True):
    """An iron bound supply crate with rope grips; the crystal plate stands where the old stencil glowed."""
    i = .014; bx(b, (0, 0, h * (.49 if full else .30)), (w - .10, d - .10, h * (.94 if full else .55)), 'dark', r=.0)
    n = max(3, round(h / .19))
    for s in (1, -1):
        boards(b, (0, s * (d / 2 - i - .018), h / 2), (w - .06, h - .03, .036), n, ax=[X, Z, Y]); boards(b, (s * (w / 2 - i - .018), 0, h / 2), (d - .10, h - .03, .036), n, ax=[Y, Z, X])
        for q in (1, -1):
            bx(b, (s * (w / 2 - .045), q * (d / 2 - .006), h / 2), (.090, .012, h), 'steel', r=0); bx(b, (s * (w / 2 - .006), q * (d / 2 - .0515), h / 2), (.012, .079, h), 'steel', r=0)
            for z in (.08, .5, .92): stud(b, (s * (w / 2 - .050), q * (d / 2), h * z), Y * q, .013); stud(b, (s * (w / 2), q * (d / 2 - .055), h * z), X * s, .013)
        z = h * .66; handle(b, A(s * (w / 2 - .01), -.13, z), A(s * (w / 2 - .01), .13, z), A(s * .045, 0, -.075), .013, 'canvas'); [bx(b, (s * (w / 2 - .004), y, z), (.022, .050, .050), 'steel', r=.006) for y in (-.14, .14)]
    for x in (-.27 * w, .27 * w):
        [bx(b, (x, s * (d / 2 - .007), h / 2), (.055, .014, h * .98), 'steel', r=0) for s in (1, -1)]
        if full: bx(b, (x, 0, h - .004), (.055, d - .01, .012), 'steel', r=.004)
    if full: boards(b, (0, 0, h - .022), (w - .05, d - .05, .034), max(4, round(d / .17)))
    else:
        for y in (1, -1): bx(b, (0, y * (d / 2 - .03), h - .010), (w, .05, .022), 'steel', r=.004)
        for k in range(5): puffs(b, [(h * .5, .16, .14, (k - 2) * w * .135, (k % 2 - .5) * d * .34), (h * .72, .24, .22, (k - 2) * w * .135, (k % 2 - .5) * d * .34), (h * .86, .20, .18, (k - 2) * w * .135, (k % 2 - .5) * d * .34), (h * .93, .06, .06, (k - 2) * w * .135, (k % 2 - .5) * d * .34)], 'canvas', 10, 2.4, .05, k)
        boards(b, (w * .02, -d / 2 - .085, h * .46), (w * .96, h * .92, .030), 3, ax=[X, unit(A(0, .16, 1)), unit(A(0, -1, .16))])
        return
    for s in (-1, 1):   # the lit plate: brass frame, crystal bar, a round seal
        y = s * (d / 2 + .004); z = h * .655; [bx(b, (0, y, z + q * .100), (.52, .020, .024), 'brass', r=.005) for q in (1, -1)]; [bx(b, (q * .25, y, z), (.024, .020, .20), 'brass', r=.005) for q in (1, -1)]; bx(b, (0, y - s * .004, z), (.49, .012, .19), 'dark', r=.0); [bx(b, (0, y + s * .001, z + q * .045), (.42 - .10 * abs(q), .012, .030), 'glow', r=0) for q in (1, 0, -1)]
        [stud(b, (p * .25, y + s * .010, z + q * .100), Y * s, .010, 'steel') for p in (1, -1) for q in (1, -1)]


def crate_open(b): crate(b, .70, .70, .60, False)


def cache(b):
    """A small steel strongbox: brass corners, a crystal seam all round, a lens lock; its middle is the origin."""
    bx(b, (0, 0, -.028), (.440, .440, .235), 'steel', r=.030); bx(b, (0, 0, .126), (.440, .440, .066), 'steel', r=.026); bx(b, (0, 0, .092), (.400, .400, .05), 'dark', r=.0)
    w, l, h = (.205, .41, .020) if b.small else (.2125, .449, .032)   # far off the edges are square, so the seam stands out a little
    for s in (1, -1): bx(b, (0, s * w, .091), (l, .024, h), 'glow', r=.004); bx(b, (s * w, 0, .091), (.024, l, h), 'glow', r=.004)
    for s in (1, -1):
        for q in (1, -1): [bx(b, (s * .196, q * .196, z), (.072, .072, h), 'brass', r=.014) for z, h in ((-.118, .066), (.052, .046), (.134, .056))]; bx(b, (s * .196, q * .196, -.035), (.050, .050, .16), 'dark', r=.010)
        bx(b, (0, s * .223, -.030), (.24, .010, .13), 'dark', r=.004); [stud(b, (x, s * .228, z), Y * s, .008, 'brass') for x in (-.10, .10) for z in (-.078, .018)]; lathe(b, (0, s * .224, -.028), Y * s, [(.052, 0), (.052, .008), (.044, .014), (.034, .014), (.030, .006), (0, .006)], 'brass', 16); crystal(b, (0, s * .235, -.028), Y * s, .026, .026, 5, 6, .5, 1.)
    handle(b, A(-.09, 0, .152), A(.09, 0, .152), A(0, 0, .040), .010, 'brass'); [bx(b, (x, 0, .158), (.040, .050, .014), 'dark', r=.005) for x in (-.09, .09)]


def satchel(b):
    """A courier's satchel: a letter under the flap, a sealed document tube strapped on top, a lit clasp."""
    puffs(b, [(0, .40, .17), (.012, .47, .22), (.11, .495, .255), (.20, .475, .225), (.262, .430, .150), (.270, .40, .10)], 'leather', 20, 3.6, .010, 2)
    F = curve([A(0, -.070, .200), A(0, -.075, .272), A(0, 0, .292), A(0, .098, .262), A(0, .130, .170), A(0, .138, .085)], 11); strip(b, F, X, .455, .013, 'leather'); strip(b, [F[-1] + Y * .004 + Z * .010, F[-1] + Y * .004 - Z * .010], X, .465, .018, 'dark')
    for s in (1, -1):
        x = s * .135; strip(b, [q + unit(np.cross(X, t)) * .011 for q, t in zip(F[2:], np.gradient(F, axis=0)[2:])], X, .036, .008, 'dark'); b.at((x, 0, 0)); strip(b, [q + A(0, .010 if i > 3 else .004, .009 if i <= 3 else .003) for i, q in enumerate(F[2:])], X, .036, .010, 'dark'); [bx(b, (0, .150, .105) + A(u, 0, v), q, 'brass', r=.003) for u, v, q in ((-.023, 0, (.009, .012, .052)), (.023, 0, (.009, .012, .052)), (0, .024, (.054, .012, .009)), (0, -.024, (.054, .012, .009)), (0, 0, (.006, .012, .046)))]; b.at((0, 0, 0))
        torus(b, (s * .247, 0, .215), X, .022, .006, 'brass', 12, 5)
    tube(b, curve([A(-.252, 0, .200), A(-.235, -.02, .30), A(-.13, -.03, .372), A(0, -.03, .392), A(.13, -.03, .372), A(.235, -.02, .30), A(.252, 0, .200)], 13), .016, 'leather', 6)
    lathe(b, (0, .143, .150), Y, [(.036, 0), (.036, .008), (.028, .013), (0, .013)], 'brass', 14); crystal(b, (0, .158, .150), Y, .022, .034, 7, 6, .5, 1.)
    lathe(b, (-.200, .010, .322), X, [(0, 0), (.026, 0), (.030, .006), (.030, .036), (.0255, .040), (.0255, .360), (.030, .364), (.030, .394), (.026, .400), (0, .400)], 'brass', 14); lathe(b, (-.156, .010, .322), X, [(.0262, 0), (.0268, .004), (.0268, .308), (.0262, .312)], 'leather', 14); lathe(b, (.206, .010, .322), X, [(.017, -.006), (.017, .004), (0, .006)], 'glow', 10)
    bx(b, (.02, .062, .285), (.17, .006, .11), 'paper', [unit(A(1, 0, .12)), Y, unit(A(-.12, 0, 1))], r=.002); lathe(b, (.035, .067, .305), Y, [(.016, -.002), (.015, .004), (0, .005)], 'signal', 9)


def toolbox(b):
    """A riveted steel tool box with a wooden grip, a hammer and a spanner sticking out."""
    bx(b, (0, 0, .085), (.50, .22, .17), 'steel', r=.010); bx(b, (0, 0, .172), (.46, .18, .012), 'dark', r=.0)
    for s in (1, -1): bx(b, (0, s * .108, .165), (.50, .012, .022), 'brass', r=.004); bx(b, (s * .244, 0, .19), (.016, .060, .20), 'steel', r=.005, taper=(1, .7)); [stud(b, (x, s * .110, .05), Y * s, .008, 'brass') for x in (-.2, -.07, .07, .2)]
    tube(b, [A(-.25, 0, .275), A(.25, 0, .275)], .016, 'wood', 8); tube(b, [A(-.12, .045, .13), A(-.17, .055, .30)], .012, 'wood', 6); bx(b, (-.176, .056, .315), (.095, .038, .036), 'steel', turn(Y, -16), .006); ar_w = [A(.05, -.04, .12), A(.11, -.05, .27)]; tube(b, ar_w, (.010, .009), 'steel', 6); torus(b, ar_w[1] + A(.006, 0, .022), Y, .020, .007, 'steel', 10, 5); bx(b, (0, .112, .10), (.10, .010, .06), 'brass', r=.004)


def lantern(b):
    """A brass lantern with a crystal burning behind its panes; hangs from the origin's top ring (.36)."""
    bx(b, (0, 0, .015), (.17, .17, .030), 'brass', r=.008); bx(b, (0, 0, .040), (.13, .13, .024), 'dark', r=.006); bx(b, (0, 0, .258), (.17, .17, .022), 'brass', r=.007); bx(b, (0, 0, .290), (.14, .14, .046), 'dark', r=.006, taper=.35); [bx(b, (s * .068, q * .068, .139), (.015, .015, .222), 'brass', r=.004) for s in (1, -1) for q in (1, -1)]
    [bx(b, (0, s * .066, .150), (.124, .004, .20), 'glass', r=.0) for s in (1, -1)]; [bx(b, (s * .066, 0, .150), (.004, .124, .20), 'glass', r=.0) for s in (1, -1)]; crystal(b, (0, 0, .148), Z, .034, .165, 9, 6, .45, 1.); shard(b, A(.026, .012, .052), unit(A(.35, .1, 1)), .013, .07, 4); shard(b, A(-.022, -.016, .052), unit(A(-.3, -.3, 1)), .012, .06, 5); torus(b, (0, 0, .338), X, .022, .0055, 'steel', 12, 5)


def barrel(b):
    """An oak barrel with iron hoops and a brass tap."""
    n = 16 if b.small else 10; H = np.linspace(0, .86, 7 if b.small else 4); P = [[(math.cos(a) * r, math.sin(a) * r, z) for z in H for r in ((.235 + .055 * math.sin(z / .86 * PI)) * (1 + .010 * (i % 2)),)] for i, a in enumerate(np.arange(n) * 2 * PI / n)]; grid(b, P, 'wood', close=True)
    for z, r in ((.05, .252), (.22, .280), (.60, .280), (.77, .254)): lathe(b, (0, 0, z), Z, [(r - .012, 0), (r + .006, .002), (r + .006, .040), (r - .012, .042)], 'steel', 20)
    [bx(b, (0, y, .838), (l, .099, .018), 'wood', r=.003, tone=.3 + .4 * (i % 2)) for i, (y, l) in enumerate(((-.156, .22), (-.052, .405), (.052, .405), (.156, .22)))]; lathe(b, (0, 0, .822), Z, [(.236, 0), (.236, .006), (0, .006)], 'wood', 14); lathe(b, (0, 0, .0), Z, [(0, .004), (.235, .004)], 'wood', 14); lathe(b, (0, .285, .15), Y, [(.022, -.02), (.022, .03), (.014, .034), (.014, .07), (0, .071)], 'brass', 9); tube(b, [A(0, .335, .150), A(0, .335, .205)], .007, 'brass', 5)


def sack(b, o=(0, 0, 0), s=1., seed=1):
    g = np.asarray(o, float); L = [(0, .26, .22), (.02, .36, .32), (.13, .42, .37), (.27, .39, .33), (.38, .25, .22), (.425, .12, .11), (.45, .13, .12), (.49, .22, .19), (.512, .235, .205), (.500, .19, .16), (.455, .07, .06)]; b.at(g, np.eye(3) * s); puffs(b, L, 'canvas', 16, 2.3, .045, seed); torus(b, (0, 0, .428), Z, .062, .011, 'leather', 12, 5); b.at((0, 0, 0))


def radio(b):
    """A field radio: wooden case, brass grille and dials, a crystal needle window, a whip aerial."""
    bx(b, (0, 0, .15), (.42, .18, .28), 'wood', r=.022); bx(b, (0, .090, .15), (.38, .012, .24), 'steel', r=.005); lathe(b, (-.085, .096, .155), Y, [(.082, 0), (.082, .008), (.072, .013), (.068, .006), (0, .006)], 'brass', 18); [bx(b, (-.085, .104, .155 + z), (w, .006, .008), 'dark', r=.002, keep=0) for z, w in ((-.045, .09), (-.022, .12), (0, .13), (.022, .12), (.045, .09))]
    bx(b, (.100, .098, .205), (.13, .010, .055), 'brass', r=.004); bx(b, (.100, .103, .205), (.110, .006, .036), 'screen', r=.002); [lathe(b, (x, .096, .10), Y, [(.024, 0), (.024, .016), (.018, .020), (0, .020)], 'brass', 11) for x in (.062, .136)]; handle(b, A(-.10, 0, .288), A(.10, 0, .288), A(0, 0, .042), .010, 'leather'); tube(b, [A(.18, -.04, .28), A(.205, -.06, .62)], (.006, .0025), 'steel', 5); ball(b, A(.205, -.06, .625), .009, 'brass', 7); [bx(b, (s * .15, 0, .008), (.05, .15, .018), 'rubber', r=.004) for s in (1, -1)]


def medcase(b):
    bx(b, (0, 0, .135), (.40, .15, .27), 'leather', r=.026); [bx(b, (s * .185, 0, z), (.05, .162, .05), 'brass', r=.010) for s in (1, -1) for z in (.026, .244)]; bx(b, (0, 0, .19), (.405, .156, .012), 'dark', r=.003); handle(b, A(-.07, 0, .270), A(.07, 0, .270), A(0, 0, .038), .010, 'leather')
    for s in (1, -1): lathe(b, (0, s * .074, .125), Y * s, [(.066, 0), (.066, .008), (.058, .012), (0, .012)], 'steel', 18); [bx(b, (0, s * .088, .125), q, 'glow', r=.003) for q in ((.082, .010, .026), (.026, .0102, .082))]; [bx(b, (x, s * .078, .200), (.030, .014, .045), 'brass', r=.004) for x in (-.13, .13)]


# ---------------------------------------------------------------- quest places

def board(b):
    """A job board: oak posts in iron shoes, a small roof, sealed letters, two crystal lanterns under the eaves."""
    for s in (1, -1):
        bx(b, (s * .80, 0, .93), (.105, .105, 1.86), 'wood', r=.014); bx(b, (s * .80, 0, .10), (.130, .130, .20), 'steel', r=.010); bx(b, (s * .80, 0, .012), (.22, .20, .024), 'steel', r=.006); bx(b, (s * .80, 0, 1.40), (.120, .120, .05), 'steel', r=.006); [stud(b, (s * .80, q * .066, z), Y * q, .012, 'brass') for q in (1, -1) for z in (.06, .15, 1.40)]
        tube(b, [A(s * .75, 0, .72), A(s * .55, 0, .92)], .026, 'wood', 6)
    boards(b, (0, 0, 1.40), (1.50, .90, .045), 5, ax=[X, Z, -Y]); [bx(b, (0, 0, z), (1.72, .085, .075), 'wood', r=.010) for z in (.93, 1.87)]; [bx(b, (s * .725, .0, 1.40), (.055, .070, .90), 'dark', r=.006) for s in (1, -1)]
    for s in (1, -1): boards(b, (0, s * .105, 1.945), (1.90, .235, .024), 2, ax=[X, unit(A(0, s, -.42)), unit(A(0, s * .42, 1))])
    tube(b, [A(-.96, 0, 1.992), A(.96, 0, 1.992)], .017, 'brass', 7); bx(b, (0, .038, 1.822), (1.36, .016, .016), 'glow', r=.004)
    g = np.random.default_rng(8)
    for i, (x, z, w, h) in enumerate(((-.50, 1.44, .30, .42), (-.02, 1.38, .34, .46), (.47, 1.45, .30, .40), (-.26, 1.13, .17, .20), (.27, 1.66, .16, .18), (.60, 1.12, .18, .20))):
        t = rad(g.uniform(-6, 6)); n = 5 if b.small else 2; P = [[A(x, .030 + .035 * v ** 3 * (1 if i % 2 else .6) + .004 * i / 6, z) + A(math.cos(t), 0, math.sin(t)) * (u - .5) * w + A(-math.sin(t), 0, math.cos(t)) * (.5 - v) * h for v in np.linspace(0, 1, n)] for u in (0, .5, 1)]; P = np.array(P); grid(b, P, 'paper', both=.003); stud(b, A(x, .036, z + h * .44), Y, .014, 'brass')
        if i < 3: [bx(b, (x, .036 + .010 * k / 5, z + h * (.24 - .11 * k)), (w * (.70 if k else .5), .003, .012 if k else .026), 'dark', r=.0, keep=0) for k in range(4)]; lathe(b, (x + w * .28, .052, z - h * .36), Y, [(.026, -.004), (.024, .006), (0, .008)], 'signal', 10)
    for s in (1, -1): b.at((s * .62, .105, 1.44), np.eye(3) * .72); lantern(b); b.at((0, 0, 0)); tube(b, curve([A(s * .62, .0, 1.83), A(s * .62, .07, 1.80), A(s * .62, .105, 1.705)], 4), .008, 'steel', 5)


def brazier(b):
    """An iron fire bowl on three bent legs with a brass rim; the coals carry the fire."""
    for i in range(3): a = i * 2 * PI / 3 + PI / 6; d = A(math.cos(a), math.sin(a), 0); tube(b, curve([d * .30 + Z * .012, d * .20 + Z * .10, d * .085 + Z * .45, d * .10 + Z * .80, d * .27 + Z * 1.10], 9), .021, 'steel', 6); bx(b, d * .31 + Z * .012, (.10, .07, .024), 'steel', [d, np.cross(Z, d), Z], .006); ball(b, d * .275 + Z * 1.085, .030, 'brass', 8)
    torus(b, (0, 0, .45), Z, .088, .014, 'brass', 18, 6); lathe(b, (0, 0, .30), Z, [(0, 0), (.020, .02), (.032, .06), (.020, .10), (.010, .16), (0, .17)], 'brass', 10)
    lathe(b, (0, 0, 1.02), Z, [(0, 0), (.09, .004), (.22, .050), (.315, .130), (.350, .235), (.372, .240), (.372, .262), (.335, .266), (.318, .20), (.28, .17)], 'steel', 24); torus(b, (0, 0, 1.275), Z, .358, .016, 'brass', 26, 6); lathe(b, (0, 0, 1.215), Z, [(.300, 0), (.20, .028), (0, .042)], 'coals', 14); g = np.random.default_rng(2)
    for i in range(12 if b.small else 6): a, r = i * 2.4, .25 * math.sqrt((i + .5) / 12); rock(b, A(math.cos(a) * r, math.sin(a) * r, 1.258 + .03 * (1 - r / .27)), g.uniform(.085, .13, 3), i, 'coals' if i % 3 else 'dark', 4, False)
    for i in range(6): a = i * PI / 3; d = A(math.cos(a), math.sin(a), 0); stud(b, d * .372 + Z * 1.27, d, .014, 'brass')


def campfire(b):
    """A ring of broken stones, charred logs leaning together, a bed of coals."""
    g = np.random.default_rng(6)
    for i in range(10): a = i * PI / 5 + g.uniform(-.1, .1); r = .555 + g.uniform(-.02, .03); s = g.uniform(.19, .27); rock(b, A(math.cos(a) * r, math.sin(a) * r, s * .22), (s, s * .85, s * .72), i + 3)
    lathe(b, (0, 0, .006), Z, [(.47, 0), (.36, .030), (.15, .055), (0, .060)], 'coals', 14)
    for i in range(9 if b.small else 4): a, r = i * 2.4, .34 * math.sqrt((i + .5) / 9); rock(b, A(math.cos(a) * r, math.sin(a) * r, .055), g.uniform(.06, .11, 3), 40 + i, 'coals' if i % 2 else 'dark', 4, False)
    for i in range(5): a = i * 2 * PI / 5 + .3; d = A(math.cos(a), math.sin(a), 0); s = np.cross(Z, d); P = [d * .43 + Z * .055 + s * .03, d * .20 + Z * .19 + s * .01, -d * .045 + Z * .335 - s * .035]; tube(b, P, (.052, .047, .036), 'dark' if i % 2 else 'wood', 7); lathe(b, P[0], P[0] - P[1], [(.050, 0), (.038, .005), (0, .006)], 'wood', 7)


def shrine(b):
    """Three worn steps, an arched stone with a rune of crystal, and a brass bowl for the pale flame."""
    for i, (w, z, h) in enumerate(((1.60, 0, .20), (1.40, .20, .20), (1.22, .40, .20))):
        q = np.random.default_rng(i); k = (3, 3, 2)[i]
        for s in (1, -1): [bx(b, (x * w / k, s * w * .32, z + h / 2), (w / k - .008, w * .36 - .006, h - .006), 'stone', r=.022) for x in np.arange(k) - (k - 1) / 2]
        [bx(b, (x * w / 2, 0, z + h / 2), (w / 2 - .008, w * .28 - .006, h - .006), 'stone', r=.022) for x in (-.5, .5)]
    a = np.linspace(0, PI, 9); O = [(-.50, .55), (.50, .55), (.47, 1.80)] + [(.47 * math.cos(t), 1.93 + .52 * math.sin(t)) for t in a[1:-1]] + [(-.47, 1.80)]; slab(b, O, .30, 'stone', (0, -.40, 0), bev=.035); I = [(x * .80, .30 + z * .815) for x, z in O]; slab(b, I, .03, 'dark', (0, -.250, 0), bev=.008)
    P = np.array(I); P = np.concatenate([P, P[:1]]); [tube(b, [A(P[i][0], -.240, P[i][1]) for i in q], .015, 'brass', 6) for q in ([range(len(P))] if b.small else [(0, 1), (1, 2), (2, 4, 6, 8, 10), (10, 11)])]
    for x0, z0, x1, z1 in ((0, 1.24, 0, 2.12), (0, 2.06, .20, 1.84), (0, 2.06, -.20, 1.84), (0, 1.68, .22, 1.46), (0, 1.68, -.22, 1.46), (-.13, 1.26, .13, 1.26)): p, q = A(x0, -.228, z0), A(x1, -.228, z1); d = unit(q - p); bx(b, (p + q) / 2, (np.linalg.norm(q - p) + .02, .042, .026), 'glow', [d, np.cross(Y, d), Y], .008)
    crystal(b, (0, -.215, 1.68), Y, .062, .06, 3, 8, .5, 1.); lathe(b, (0, .20, .60), Z, [(0, 0), (.13, 0), (.13, .025), (.05, .045), (.05, .07), (.13, .10), (.205, .175), (.215, .175), (.215, .195), (.19, .195), (.17, .165), (.0, .150)], 'brass', 22); lathe(b, (0, .20, .765), Z, [(.175, 0), (0, .018)], 'core', 12)
    for s in (1, -1):
        for i, (r, h) in enumerate(((.032, .20), (.026, .14), (.030, .09))): p = A(s * (.43 + .07 * (i % 2)), -.02 + i * .13, .60); lathe(b, p, Z, [(r * 1.5, 0), (r * 1.5, .008), (r, .012), (r, h), (r * .8, h + .006), (0, h)], 'pale', 9); crystal(b, p + Z * (h + .024), Z, .009, .034, i, 5, .4, 1.)
        bx(b, (s * .50, -.40, .66), (.12, .36, .12), 'brass', r=.014)


def jammer(b):
    """A signal machine: a riveted cabinet with pipes, a caged crystal, a mast with a dish and a red warning lamp."""
    bx(b, (0, 0, .05), (1.20, .90, .10), 'dark', r=.012); bx(b, (0, 0, .84), (1.10, .80, 1.50), 'steel', r=.020); bx(b, (0, 0, 1.585), (1.18, .88, .05), 'brass', r=.010)
    for s in (1, -1):
        for q in (1, -1): bx(b, (s * .555, q * .405, .84), (.080, .080, 1.46), 'dark', r=.012); [stud(b, (s * .555, q * .447, z), Y * q, .014, 'brass') for z in (.16, .55, .94, 1.33, 1.52)]
        [bx(b, (s * .30, -.402, .45 + .09 * i), (.34, .018, .040), 'dark', [X, unit(A(0, 1, -.6)), unit(A(0, .6, 1))], .004) for i in range(8)]
        P = [A(s * .57, -.18, .20), A(s * .66, -.18, .24), A(s * .67, -.18, 1.20), A(s * .67, -.10, 1.40), A(s * .57, -.02, 1.46)]; tube(b, curve(P, 9), .034, 'brass', 8); tube(b, curve([p + A(0, .16, -.06) for p in P], 9), .026, 'steel', 7); [lathe(b, (s * .667, -.18, z - .013), Z, [(.034, 0), (.045, .004), (.045, .022), (.034, .026)], 'steel', 12) for z in (.45, .85, 1.15)]; [gear(b, A(.575, .22, 1.10), X, .10, .024, 'brass', 10), gear(b, A(.578, .10, .98), X, .06, .022, 'steel', 7)] if s > 0 else 0
    bx(b, (0, .405, 1.20), (.90, .030, .50), 'brass', r=.008); bx(b, (0, .420, 1.20), (.80, .024, .40), 'screen', r=.006); [bx(b, (0, .434, 1.05 + .10 * i), (.76, .004, .006), 'dark', r=0, keep=0) for i in range(4)]
    bx(b, (0, .425, .885), (.86, .11, .035), 'dark', [X, unit(A(0, 1, -.35)), unit(A(0, .35, 1))], .006); [lathe(b, (-.34 + .085 * i, .43 + .012 * (i % 2), .896), unit(A(0, .35, 1)), [(.018, 0), (.018, .014), (.012, .018), (0, .018)], 'brass' if i % 3 else 'silver', 8) for i in range(9)]
    lathe(b, (0, .36, .50), Y, [(.24, 0), (.24, .055), (.21, .070), (.18, .070), (.17, .03), (0, .03)], 'brass', 22); crystal(b, (0, .405, .50), Z, .062, .30, 6, 6, .45, 1.); [crystal(b, (s * .07, .400, .47), unit(A(s * .4, 0, 1)), .034, .17, 7 + s, 6, .45, 1.) for s in (1, -1)]; [tube(b, [A(x, .425, .50 - math.sqrt(.18 ** 2 - x * x)), A(x, .450, .50), A(x, .425, .50 + math.sqrt(.18 ** 2 - x * x))], .008, 'steel', 5) for x in (-.09, 0, .09)]
    lathe(b, (0, 0, 1.60), Z, [(.24, 0), (.24, .05), (.17, .08), (.13, .22), (.10, .24)], 'dark', 16)
    for i in range(3): t = i * 2 * PI / 3 + .5; d = A(math.cos(t), math.sin(t), 0); tube(b, [d * .14 + Z * 1.70, d * .055 + Z * 5.12], .018, 'steel', 6); e = A(math.cos(t + 2.094), math.sin(t + 2.094), 0); [tube(b, [lerp(d * .14 + Z * 1.70, d * .055 + Z * 5.12, k / 5), lerp(e * .14 + Z * 1.70, e * .055 + Z * 5.12, (k + .9) / 5)], .009, 'steel', 4) for k in range(5)]
    [lathe(b, (0, 0, z), Z, [(r, 0), (r + .02, .006), (r + .02, .034), (r, .04)], 'brass', 12) for z, r in ((2.9, .10), (4.05, .075), (5.08, .06))]
    c = A(.35, .02, 4.40); dd = unit(A(.35, 1, .30)); tube(b, [A(.06, 0, 4.30), c - dd * .10], .028, 'steel', 6); lathe(b, c, dd, [(0, -.14), (.07, -.13), (.10, -.09), (.24, -.050), (.38, .035), (.445, .115), (.452, .10), (.39, .022), (.24, -.066), (.10, -.105)], 'steel', 46); torus(b, c + dd * .108, dd, .447, .014, 'brass', 46, 9); [tube(b, [c + (gl.unit(np.cross(dd, Z)) * math.cos(t) + np.cross(dd, unit(np.cross(dd, Z))) * math.sin(t)) * .40 + dd * .06, c + dd * .30], .008, 'brass', 4) for t in (.5, 2.6, 4.7)]; crystal(b, c + dd * .30, dd, .036, .13, 3, 6, .5, 1.)
    lathe(b, (0, 0, 5.12), Z, [(.05, 0), (.075, .02), (.075, .05), (.05, .06)], 'dark', 12); ball(b, (0, 0, 5.27), .085, 'beacon', 12, (1, 1, 1.15)); [tube(b, curve([A(math.cos(t) * .075, math.sin(t) * .075, 5.17), A(math.cos(t) * .105, math.sin(t) * .105, 5.27), A(0, 0, 5.40)], 5), .007, 'steel', 4) for t in (0, 1.571, 3.142, 4.712)]


def gem(b):
    """A great crystal in a brass clasp; its middle is the origin."""
    crystal(b, (0, 0, 0), Z, .200, 1.10, 5, 7, .46, .96); crystal(b, (.125, .05, .10), unit(A(.22, .08, 1)), .068, .54, 8, 6, .42, 1.); crystal(b, (-.115, -.06, -.10), unit(A(-.20, -.12, 1)), .062, .50, 9, 6, .55, 1.)
    for z, r in ((-.055, .212), (.055, .206)): torus(b, (0, 0, z), Z, r, .0125, 'brass', 24, 6)
    for i in range(6): a = i * PI / 3; d = A(math.cos(a), math.sin(a), 0); bx(b, d * .214, (.030, .046, .125), 'brass', [d, np.cross(Z, d), Z], .007); stud(b, d * .230, d, .012, 'steel')
    for i in range(3): a = i * 2 * PI / 3 + .5; d = A(math.cos(a), math.sin(a), 0); [tube(b, curve([d * .214 + Z * s * .05, d * .222 + Z * s * .15, d * .150 + Z * s * .26, d * .088 + Z * s * .34], 6), (.013, .012, .009, .004), 'steel', 5) for s in (1, -1)]


def mote(b):
    """A loose spark of the Shard: a bright heart between splinters, held by one thin brass ring."""
    ball(b, (0, 0, 0), .058, 'core', 10); torus(b, (0, 0, 0), unit(A(.3, .2, 1)), .120, .0060, 'brass', 22, 5); crystal(b, (0, 0, .165), Z, .050, .25, 2, 6, .32, 1.); crystal(b, (0, 0, -.165), Z, .046, .25, 3, 6, .68, 1.)
    for i in range(6): a = i * PI / 3; d = A(math.cos(a), math.sin(a), 0); s = 1 if i % 2 else -1; crystal(b, d * .086 + Z * s * .055, unit(d * .75 + Z * s), .024, .13, 10 + i, 5, .4, 1.)


def feather(b):
    """A feather of thin crystal on a brass quill, lying along y."""
    Q = curve([A(0, -.45, .008), A(.006, -.10, .0), A(0, .20, .006), A(-.012, .455, .030)], 12); tube(b, Q, (.011, .008, .003), 'brass', 6); k, f = (17, 1.) if b.small else (9, 1.95)   # far off: half as many vanes, twice as broad
    for i in range(k):
        t = i / (k - 1); p = Q[0] + (Q[-1] - Q[0]) * (.24 + .74 * t); p = A(np.interp(p[1], Q[:, 1], Q[:, 0]), p[1], np.interp(p[1], Q[:, 1], Q[:, 2])); w = .105 * math.sin(PI * min(1, .16 + .86 * (1 - t) ** .75)) + .012
        for s in (1, -1): d = unit(A(s * .80, .72 + .5 * t, .10)); u = unit(np.cross(Z, d)); slab(b, [(0, -.010 * f), (w * .62, -.017 * f), (w, .004), (w * .66, .017 * f), (0, .012 * f)], .005, 'glow', p + Z * .001 * s, [d, u, np.cross(d, u)], .003)
    lathe(b, Q[0], Y, [(.014, .02), (.018, .024), (.018, .05), (.014, .054)], 'silver', 9)


def altar(b):
    """A carved altar: pillars with brass feet, a heavy top with a crystal seal let into it."""
    bx(b, (0, 0, .07), (1.98, 1.08, .14), 'stone', r=.022); bx(b, (0, 0, .45), (1.66, .80, .64), 'stone', r=.020); bx(b, (0, 0, .825), (2.04, 1.12, .15), 'stone', r=.026); bx(b, (0, 0, .735), (1.88, .98, .045), 'brass', r=.010)
    for x in (-.84, -.29, .29, .84):
        for s in (1, -1): lathe(b, (x, s * .41, .14), Z, [(.085, 0), (.085, .03), (.062, .045), (.055, .10), (.055, .46), (.062, .50), (.085, .53), (.085, .58)], 'stone', 10); torus(b, (x, s * .41, .185), Z, .066, .013, 'brass', 12, 5); torus(b, (x, s * .41, .640), Z, .066, .013, 'brass', 12, 5)
    for s in (1, -1): [slab(b, [(-.12, -.17), (.12, -.17), (.12, .10), (0, .19), (-.12, .10)], .035, 'dark', (x, s * .405, .43), bev=.012) for x in (-.565, 0, .565)]; crystal(b, (0, s * .425, .43), Z, .032, .20, 4, 6, .45, 1.)
    bx(b, (0, 0, .897), (1.70, .80, .012), 'dark', r=.003)
    for s in (1, -1): bx(b, (0, s * .345, .905), (1.60, .028, .014), 'glow', r=.005); bx(b, (s * .79, 0, .905), (.028, .70, .014), 'glow', r=.005)
    lathe(b, (0, 0, .898), Z, [(.27, 0), (.27, .013), (.235, .013), (.235, 0)], 'glow', 24); lathe(b, (0, 0, .898), Z, [(.13, 0), (.13, .018), (.11, .022), (0, .022)], 'brass', 16); crystal(b, (0, 0, .920), Z, .075, .05, 2, 8, .5, 1.)
    for i in range(4): a = i * PI / 2 + PI / 4; d = A(math.cos(a), math.sin(a) * .8, 0); bx(b, d * .42 + Z * .905, (.26, .024, .013), 'glow', [unit(d), np.cross(Z, unit(d)), Z], .005)
    for s in (1, -1): lathe(b, (s * .90, .44, .90), Z, [(.05, 0), (.05, .01), (.022, .02), (.022, .13), (.036, .14), (.036, .155), (0, .157)], 'brass', 11)


def anvil(b):
    """A smith's anvil on an iron bound stump, a glowing bar and a hammer on it. The horn points along y."""
    n = 14 if b.small else 8; g = np.random.default_rng(3); q = g.uniform(.95, 1.05, n); P = [[(math.cos(a) * r * q[i], math.sin(a) * r * q[i], z) for z, r in ((0, .305), (.03, .300), (.30, .275), (.63, .270), (.655, .262), (.655, .15), (.655, 0))] for i, a in enumerate(np.arange(n) * 2 * PI / n)]; grid(b, P, 'wood', close=True); [lathe(b, (0, 0, z), Z, [(r - .02, 0), (r + .012, .004), (r + .012, .046), (r - .02, .05)], 'steel', 16) for z, r in ((.10, .290), (.53, .272))]
    ring = lambda w, l, z, y=0.: np.array([A(-w / 2, y - l / 2, z), A(w / 2, y - l / 2, z), A(w / 2, y + l / 2, z), A(-w / 2, y + l / 2, z)])
    ar.loops(b, [ring(.30, .44, .655), ring(.30, .44, .690), ring(.17, .28, .735), ring(.15, .25, .765), ring(.20, .46, .80), ring(.22, .56, .825), ring(.22, .56, .895), ring(.21, .55, .902)], 'steel', None); [stud(b, (s * .125, t * .19, .690), Z, .014, 'brass') for s in (1, -1) for t in (1, -1)]
    H = []
    for t in np.linspace(0, 1, 6): r = .098 * (1 - t ** 1.6) + .010; a = np.arange(8) * PI / 4; H.append(np.stack([np.cos(a) * r, np.full(8, .265 + .335 * t), .845 + .045 * t + np.sin(a) * r * .62], 1))
    ar.loops(b, H, 'steel', None); bx(b, (0, -.375, .865), (.15, .23, .055), 'steel', r=.010, taper=(1, .9)); bx(b, (.030, .02, .913), (.042, .54, .022), 'hot', r=.005); tube(b, [A(-.075, -.27, .925), A(-.055, .03, .930)], .012, 'wood', 6); bx(b, (-.053, .055, .934), (.125, .046, .050), 'steel', turn(Z, -6), .008)
    tube(b, curve([A(.19, .22, .62), A(.32, .20, .56), A(.315, .19, .10)], 6), .009, 'steel', 5); tube(b, curve([A(.21, .16, .62), A(.335, .15, .55), A(.300, .15, .10)], 6), .009, 'steel', 5)


def hearth(b):
    """A stone forge fire: two courses of blocks, an iron pan heaped with coals, a brass air pipe with its valve."""
    g = np.random.default_rng(5)
    for c, z, h in ((0, 0, .34), (1, .34, .36), (0, .70, .32)):
        for s in (1, -1):
            e = np.array([-.70, -.26, .22, .70]) if c else np.array([-.70, -.10, .34, .70]); e = e * s; [bx(b, ((e[i] + e[i + 1]) / 2, s * .46, z + h / 2), (abs(e[i + 1] - e[i]) - .012, .28, h - .010), 'stone', r=.026, tone=g.random()) for i in range(3)]; bx(b, (s * .56, 0, z + h / 2), (.28, .635, h - .010), 'stone', r=.026, tone=g.random())
    bx(b, (0, 0, .5), (1.0, .8, .9), 'dark', r=0); [bx(b, (0, s * .585, 1.085), (1.42, .050, .15), 'steel', r=.008) for s in (1, -1)]; [bx(b, (s * .685, 0, 1.085), (.050, 1.20, .15), 'steel', r=.008) for s in (1, -1)]; [stud(b, (x, s * .612, 1.10), Y * s, .017, 'brass') for x in (-.62, -.31, 0, .31, .62) for s in (1, -1)]
    N = 7 if b.small else 4; P = [[A((u - .5) * 1.33, (v - .5) * 1.13, 1.10 + .11 * math.sin(PI * u) * math.sin(PI * v) + .02 * math.sin(9 * u + 5 * v)) for v in np.linspace(0, 1, N)] for u in np.linspace(0, 1, N + 1)]; P = np.array(P); b.wear(P.reshape(-1, 3), np.array([(i * N + j, (i + 1) * N + j, (i + 1) * N + j + 1, i * N + j + 1) for i in range(N) for j in range(N - 1)]), 'coals')
    for i in range(18 if b.small else 8): a, r = i * 2.4, math.sqrt((i + .5) / 18); rock(b, A(math.cos(a) * r * .50, math.sin(a) * r * .42, 1.165 + .05 * (1 - r)), g.uniform(.09, .17, 3), i + 60, 'coals' if i % 3 else 'dark', 4, False)
    tube(b, curve([A(-.56, .63, .10), A(-.40, .665, .16), A(-.34, .665, .55), A(-.12, .655, .70), A(0, .60, .72)], 9), .040, 'brass', 8); lathe(b, (0, .585, .72), Y, [(.085, 0), (.085, .02), (.06, .028), (.06, .05)], 'steel', 14); torus(b, (-.34, .712, .42), Y, .060, .011, 'signal', 14, 5); tube(b, [A(-.34, .665, .42), A(-.34, .712, .42)], .010, 'steel', 5)
    tube(b, [A(.20, .640, 1.03), A(.60, .640, 1.03)], .010, 'steel', 5); [tube(b, curve([A(x, .640, 1.045), A(x, .652, .99), A(x + .01, .652, .52)], 5), .009, 'steel', 5) for x in (.27, .33)]; tube(b, [A(.48, .645, 1.02), A(.47, .655, .56)], .009, 'steel', 5); lathe(b, (.47, .655, .56), -Z, [(.009, 0), (.045, .02), (.05, .08), (0, .082)], 'steel', 9)


def scaffold(b):
    """Tube scaffolding with plank decks, braces, a ladder and a tarpaulin hung from the back."""
    for x in (-1.5, 1.5):
        for y in (-.7, .7): tube(b, [A(x, y, .01), A(x, y, 5.0)], .032, 'steel', 8); bx(b, (x, y, .012), (.18, .18, .024), 'steel', r=.004); [lathe(b, (x, y, z), Z, [(.032, 0), (.050, .006), (.050, .064), (.032, .07)], 'brass', 9) for z in (2.08, 4.28)]
        for z in (.35, 2.10, 4.30, 4.92): tube(b, [A(x, -.7, z), A(x, .7, z)], .022, 'steel', 6)
        tube(b, [A(x, -.7, .40), A(x, .7, 2.05)], .017, 'steel', 5); tube(b, [A(x, .7, 2.35), A(x, -.7, 4.25)], .017, 'steel', 5)
    for y in (-.7, .7):
        for z in (2.10, 4.30): tube(b, [A(-1.62, y, z), A(1.62, y, z)], .024, 'steel', 6)
    tube(b, [A(-1.5, -.72, .40), A(1.5, -.72, 2.05)], .017, 'steel', 5); tube(b, [A(1.5, -.72, .40), A(-1.5, -.72, 2.05)], .017, 'steel', 5); tube(b, [A(-1.5, .7, 4.85), A(1.5, .7, 4.85)], .020, 'steel', 6)
    for z in (2.17, 4.37): boards(b, (0, 0, z), (3.20, 1.46, .050), 5, gap=.022, jit=.010)
    for s in (1, -1): tube(b, [A(1.12 + s * .19, .60, 0), A(1.12 + s * .19, .42, 4.75)], .024, 'wood', 6)
    for i in range(14): t = (i + .6) / 14.6; tube(b, [A(.93, .60 - .18 * t, 4.75 * t), A(1.31, .60 - .18 * t, 4.75 * t)], .015, 'wood', 5)
    nu, nv = (15, 8) if b.small else (8, 4); P = [[A((u - .5) * 3.06, -.77 - .05 * v + .055 * math.sin(u * 19 + 1.2 * v) * (.3 + v) - .10 * math.sin(PI * u) * v, 4.60 - 2.58 * v - .05 * abs(math.sin(u * PI * 4)) * (1 - v)) for v in np.linspace(0, 1, nv)] for u in np.linspace(0, 1, nu)]; grid(b, P, 'canvas', both=.012); tube(b, [A(-1.55, -.76, 4.60), A(1.55, -.76, 4.60)], .018, 'steel', 6); [torus(b, (x, -.77, 4.59), X, .035, .007, 'brass', 9, 4) for x in (-1.5, -.75, 0, .75, 1.5)]


def cones(b):
    """Four road cones and a striped barrier with an amber lamp."""
    for x in (-1.8, -.6, .6, 1.8):
        bx(b, (x, 0, .018), (.33, .33, .036), 'rubber', r=.010); lathe(b, (x, 0, .034), Z, [(.130, 0), (.122, .012), (.082, .27), (.0525, .47), (.030, .635), (.024, .66), (0, .662)], 'signal', 14); lathe(b, (x, 0, .034), Z, [(.0835, .27), (.0835, .272), (.0580, .44), (.0560, .442)], 'pale', 14); lathe(b, (x, 0, .034), Z, [(.0465, .52), (.0465, .522), (.0370, .59), (.0350, .592)], 'pale', 14)
    bx(b, (0, .80, .55), (3.14, .060, .28), 'signal', r=.010)
    for i in range(6): x = -1.30 + .52 * i; [slab(b, [(-.17, -.134), (.01, -.134), (.17, .134), (-.01, .134)], .006, 'pale', (x, .80 + s * .032, .55), bev=.002) for s in (1, -1)]
    for s in (1, -1): [tube(b, [A(s * 1.30, .80 + q * .24, .01), A(s * 1.30, .80 + q * .035, .66)], .020, 'steel', 6) for q in (1, -1)]; bx(b, (s * 1.30, .80, .19), (.045, .36, .030), 'steel', r=.006); lathe(b, (s * 1.30, .80, .70), Z, [(.045, 0), (.045, .02), (.036, .03)], 'dark', 10); ball(b, (s * 1.30, .80, .765), .046, 'glow', 9, (1, .8, 1.2))


def tracks(b):
    """Six clawed prints one after the other, glowing faintly on the ground."""
    for i in range(6):
        o = A(.25 * (1 if i % 2 else -1), -2 + i * .8, .010); a = np.arange(8) * PI / 4; M = turn(Z, 6 * (-1 if i % 2 else 1)); U = [M[0], M[1], Z]; slab(b, np.stack([np.cos(a) * .085, np.sin(a) * .066 - .070 - .012 * np.cos(2 * a)], 1), .012, 'glow', o, U, .006)
        for k, (x, y, r) in enumerate(((-.092, .020, .029), (-.034, .062, .033), (.034, .062, .033), (.092, .020, .029))): slab(b, np.stack([np.cos(a) * r * .85 + x, np.sin(a) * r * 1.15 + y], 1), .012, 'glow', o, U, .005); slab(b, [(x * 1.12 - .010, y + r * 1.45), (x * 1.12 + .010, y + r * 1.45), (x * 1.25, y + r * 1.45 + .055)], .010, 'glow', o, U, .003)


def soapbox(b):
    """A speaker's box of old boards and a painted sign with a watching eye of brass and crystal."""
    bx(b, (0, 0, .24), (.80, .60, .44), 'dark', r=0)
    for s in (1, -1): boards(b, (0, s * .330, .25), (.88, .48, .030), 3, ax=[X, Z, Y]); boards(b, (s * .430, 0, .25), (.63, .48, .030), 3, ax=[Y, Z, X]); [bx(b, (s * .43, q * .33, .25), (.055, .055, .50), 'wood', r=.008) for q in (1, -1)]; [stud(b, (s * .43, q * .358, z), Y * q, .010) for q in (1, -1) for z in (.07, .43)]
    boards(b, (0, 0, .485), (.90, .70, .032), 4); tube(b, [A(.885, 0, 0), A(.885, 0, 1.46)], .034, 'wood', 7); boards(b, (.915, 0, .92), (1.16, .80, .036), 4, ax=[Z, Y, X]); [bx(b, (.940, 0, z), (.018, .74, .05), 'steel', r=.005) for z in (.46, 1.38)]
    t = np.linspace(0, 2 * PI, 17)[:-1]; c = A(.938, 0, .94); E = np.stack([np.cos(t) * .30, np.sin(t) * .155 * (1 - .30 * np.cos(t) ** 2)], 1); slab(b, E, .016, 'pale', c, [Y, Z, X], .006); E = np.concatenate([E, E[:1]]); tube(b, [c + A(.008, u, v) for u, v in E], .015, 'brass', 6); lathe(b, c + X * .008, X, [(.125, 0), (.125, .010), (.108, .016), (.098, .010), (0, .010)], 'brass', 20); crystal(b, c + X * .020, X, .088, .050, 4, 8, .5, 1.); [tube(b, [c + A(.004, math.cos(q) * .33, math.sin(q) * .21), c + A(.004, math.cos(q) * .385, math.sin(q) * .285)], .011, 'brass', 5) for q in np.linspace(.5, PI - .5, 5)]


def stall(b):
    """A market stall: plank counter, striped awning, barrel, sack, jars and brass scales, a lit lantern."""
    boards(b, (0, .43, .47), (2.34, .92, .032), 6, ax=[X, Z, Y]); [boards(b, (s * 1.165, 0, .47), (.82, .92, .032), 5, ax=[Y, Z, X]) for s in (1, -1)]; boards(b, (0, 0, .975), (2.46, .96, .045), 5); bx(b, (0, 0, .46), (2.26, .80, .90), 'dark', r=0); [bx(b, (x, .452, .47), (.09, .022, .93), 'steel', r=.005) for x in (-1.12, 0, 1.12)]; bx(b, (0, .455, .90), (2.40, .022, .030), 'brass', r=.006)
    for s in (1, -1): bx(b, (s * 1.30, .90, 1.12), (.070, .070, 2.24), 'wood', r=.010); bx(b, (s * 1.30, -.50, 1.20), (.070, .070, 2.40), 'wood', r=.010); bx(b, (s * 1.30, .90, .06), (.095, .095, .12), 'steel', r=.008); tube(b, [A(s * 1.30, -.52, 2.36), A(s * 1.30, .98, 2.20)], .024, 'wood', 6)
    tube(b, [A(-1.38, .97, 2.205), A(1.38, .97, 2.205)], .022, 'wood', 6); tube(b, [A(-1.38, -.56, 2.375), A(1.38, -.56, 2.375)], .022, 'wood', 6); k = 9
    for i in range(k):
        x0, x1 = -1.40 + 2.80 * i / k, -1.40 + 2.80 * (i + 1) / k; nv = 7 if b.small else 4; P = [[A(x, lerp(-.60, 1.00, v), 2.40 - .17 * v - .06 * math.sin(PI * v) - .012 * math.cos((x - x0) / (x1 - x0) * PI * 2)) for v in np.linspace(0, 1, nv)] for x in np.linspace(x0, x1, 3)]; grid(b, P, 'cloth' if i % 2 == 0 else 'pale', both=.012); m = (x0 + x1) / 2; w = (x1 - x0) / 2; slab(b, [(-w, .02), (w, .02), (w, -.10), (w * .55, -.165), (0, -.185), (-w * .55, -.165), (-w, -.10)][::-1], .012, 'cloth' if i % 2 == 0 else 'pale', (m, 1.003, 2.22), bev=.004)
    b.at((0, .90, 1.84)); lantern(b); b.at((0, 0, 0)); tube(b, [A(0, .97, 2.20), A(0, .90, 2.19)], .008, 'steel', 5)
    for i, x in enumerate((-1.02, -.86, -.70)): h = (.20, .26, .17)[i]; lathe(b, (x, .12 + .10 * (i % 2), 1.0), Z, [(.052, 0), (.058, .012), (.058, h * .72), (.036, h * .90), (.036, h)], 'glass', 11); lathe(b, (x, .12 + .10 * (i % 2), 1.004), Z, [(.050, 0), (.050, h * .52), (0, h * .53)], ('gem', 'cloth', 'coin')[i], 9); lathe(b, (x, .12 + .10 * (i % 2), 1.0 + h), Z, [(.042, -.004), (.042, .020), (0, .024)], 'brass', 10)
    c = A(-.28, .12, 1.0); lathe(b, c, Z, [(.07, 0), (.07, .014), (.016, .03), (.011, .30), (.02, .31), (0, .33)], 'brass', 12); tube(b, [c + A(-.16, 0, .275), c + A(0, 0, .30), c + A(.16, 0, .285)], .007, 'brass', 5)
    for s, z in ((-1, .105), (1, .115)): p = c + A(s * .16, 0, z); lathe(b, p, Z, [(0, 0), (.045, .006), (.068, .028), (.064, .030), (.04, .010)], 'brass', 13); [tube(b, [p + A(math.cos(t) * .064, math.sin(t) * .064, .028), p + Z * (.17)], .0022, 'steel', 3, keep=0) for t in (0, 2.09, 4.19)]
    [coin(b, c + A(.16 + .02 * (i - 1), .012 * (i % 2), .124 + .005 * i), unit(A(.1 * i, .1, 1)), .018) for i in range(3)]; b.at((.60, .06, 1.0)); radio(b); b.at((0, 0, 0)); sack(b, (.98, -.02, 1.0), .52, 3); [ball(b, A(.22 + .075 * (i % 3) + .03 * (i // 3), .20 + .065 * (i // 3), 1.034 + (.05 if i > 5 else 0)), .037, 'signal' if i % 3 else 'coin', 8) for i in range(7)]


def totem(b):
    """A carved pole with three crystal bands, tusks and feathers, a horned skull keeping watch on top."""
    n = 10; L = []
    for z, r in ((0, .20), (.05, .20), (.10, .165), (.70, .155), (.74, .175), (.86, .175), (.90, .150), (1.20, .170), (1.45, .165), (1.60, .150), (1.64, .175), (1.76, .175), (1.80, .150), (2.10, .165), (2.35, .160), (2.50, .145), (2.54, .170), (2.66, .170), (2.70, .145), (3.05, .150), (3.12, .185), (3.20, .185)): a = np.arange(n) * 2 * PI / n + .3; L.append(np.stack([np.cos(a) * r, np.sin(a) * r, np.full(n, z)], 1))
    ar.loops(b, L if b.small else L[::2] + L[-1:], 'wood', None)
    for z in (.80, 1.70, 2.60): lathe(b, (0, 0, z - .045), Z, [(.170, 0), (.206, .010), (.206, .080), (.170, .090)], 'glow', 10); [torus(b, (0, 0, z + s * .058), Z, .186, .012, 'brass', 16, 5) for s in (1, -1)]
    for z in (1.17, 2.07):   # carved faces: heavy brow, ringed eyes, a mouth full of teeth, tusks
        bx(b, (0, .160, z + .185), (.26, .11, .055), 'wood', r=.014)
        for s in (1, -1): bx(b, (s * .082, .185, z + .150), (.150, .085, .045), 'wood', [unit(A(1, 0, s * .42)), Y, unit(A(-s * .42, 0, 1))], .012); lathe(b, (s * .078, .150, z + .080), unit(A(s * .25, 1, 0)), [(.050, 0), (.050, .026), (.038, .034), (.032, .022), (0, .022)], 'brass', 11); crystal(b, A(s * .086, .184, z + .080), unit(A(s * .25, 1, 0)), .026, .022, 2, 6, .5, 1.); tube(b, curve([A(s * .100, .140, z - .130), A(s * .155, .235, z - .125), A(s * .150, .285, z - .020)], 6), (.027, .022, .004), 'bone', 6); bx(b, (s * .150, .070, z + .02), (.050, .11, .20), 'wood', r=.014, taper=(.7, .7))
        bx(b, (0, .195, z + .025), (.075, .110, .19), 'wood', r=.016, taper=(.55, .45)); bx(b, (0, .165, z - .125), (.24, .060, .100), 'dark', r=.010); bx(b, (0, .175, z - .185), (.25, .080, .035), 'wood', r=.010); [bx(b, (x, .196, z - .095), (.028, .022, .042), 'bone', r=.005) for x in (-.078, -.026, .026, .078)]; [bx(b, (x, .196, z - .155), (.026, .020, .030), 'bone', r=.005) for x in (-.052, 0, .052)]
    W = [(0, .06), (.12, .20), (.30, .31), (.45, .30), (.38, .19), (.43, .13), (.32, .06), (.36, -.02), (.24, -.05), (.24, -.14), (0, -.12)]
    for s in (1, -1): O = [(s * x, z) for x, z in W][::s]; slab(b, O, .055, 'wood', (s * .10, -.02, 2.26), bev=.012); [tube(b, [A(s * (.10 + x0), .015, 2.26 + z0), A(s * (.10 + x1), .015, 2.26 + z1)], .009, 'brass', 4) for x0, z0, x1, z1 in ((.06, .06, .38, .26), (.06, .0, .36, .11), (.06, -.06, .29, -.02))]
    for i in range(5): a = -.9 + i * .45 - PI / 2; d = A(math.cos(a), math.sin(a), 0); s = np.cross(Z, d); p = d * .19 + Z * 3.10; slab(b, [(-.012, 0), (.012, 0), (.034, -.16), (.024, -.31), (0, -.37), (-.024, -.31), (-.034, -.16)][::-1], .008, 'cloth' if i % 2 else 'pale', p + d * .02, [s, unit(Z - d * .22), d], .003)
    ball(b, (0, -.02, 3.44), .170, 'bone', 14, (.95, 1.12, .95)); bx(b, (0, .165, 3.345), (.155, .20, .145), 'bone', r=.030, taper=(1.1, 1.)); bx(b, (0, .235, 3.300), (.120, .13, .07), 'bone', r=.018); [bx(b, (x, .300, 3.268), (.018, .014, .036), 'bone', r=.004, keep=0) for x in (-.042, -.014, .014, .042)]
    for s in (1, -1): lathe(b, (s * .078, .135, 3.445), unit(A(s * .35, 1, .05)), [(.048, -.02), (.044, .016), (.034, .006), (0, -.004)], 'dark', 10); crystal(b, A(s * .080, .150, 3.445), unit(A(s * .3, 1, 0)), .018, .028, 3, 6, .5, 1.); tube(b, curve([A(s * .12, -.05, 3.53), A(s * .22, -.07, 3.56), A(s * .265, -.02, 3.62), A(s * .24, .04, 3.71)], 8), (.045, .038, .022, .005), 'dark', 7)


def busstop(b):
    """A night bus shelter: dark steel posts with brass feet, glass back, a plank bench, a lit route sign."""
    for x in (-1.75, 0, 1.75): bx(b, (x, -.66, 1.28), (.075, .075, 2.56), 'dark', r=.010); bx(b, (x, -.66, .06), (.12, .12, .12), 'brass', r=.012); tube(b, curve([A(x, -.62, 2.10), A(x, -.30, 2.44), A(x, .45, 2.545)], 6), .026, 'dark', 6)
    bx(b, (0, 0, 2.60), (3.60, 1.50, .075), 'steel', r=.014); bx(b, (0, 0, 2.648), (3.44, 1.36, .030), 'dark', r=.006); [bx(b, (0, s * .745, 2.60), (3.62, .024, .110), 'brass', r=.006) for s in (1, -1)]; bx(b, (0, .50, 2.555), (3.20, .050, .022), 'lens', r=.004)
    for s in (1, -1): bx(b, (s * .875, -.68, 1.32), (1.66, .016, 1.90), 'glass', r=0); [bx(b, (s * .875, -.68, z), (1.68, .050, .050), 'dark', r=.008) for z in (.36, 1.30, 2.28)]
    [boards(b, (0, y, z), (2.80, w, .045), k, ax=ax, gap=.014) for y, z, w, k, ax in ((-.35, .455, .43, 3, None), (-.60, .82, .24, 2, [X, Z, Y]))]
    for x in (-1.15, 0, 1.15): tube(b, curve([A(x, -.12, .02), A(x, -.16, .30), A(x, -.30, .42), A(x, -.58, .44), A(x, -.625, .95)], 8), .020, 'dark', 6); bx(b, (x, -.12, .014), (.08, .12, .028), 'brass', r=.006)
    tube(b, [A(2.20, 0, 0), A(2.20, 0, 2.62)], .040, 'dark', 8); lathe(b, (2.20, 0, 0), Z, [(.13, 0), (.13, .03), (.07, .05), (.06, .16), (.042, .18)], 'brass', 14); bx(b, (2.20, 0, 2.20), (.075, .74, .74), 'dark', r=.020)
    for s in (1, -1): q = 2.20 + s * .038; bx(b, (q, 0, 2.20), (.012, .64, .64), 'glow', r=.004); [bx(b, (q + s * .007, 0, 2.20 + k * .345), (.016, .72, .034), 'brass', r=.005) for k in (1, -1)]; [bx(b, (q + s * .007, k * .345, 2.20), (.016, .034, .72), 'brass', r=.005) for k in (1, -1)]; bx(b, (q + s * .008, 0, 2.26), (.010, .34, .24), 'dark', r=.004); bx(b, (q + s * .012, 0, 2.285), (.010, .27, .10), 'lens', r=.003); [lathe(b, (q + s * .006, k * .10, 2.125), X * s, [(.036, 0), (.036, .010), (0, .012)], 'dark', 9) for k in (1, -1)]
    ball(b, (2.20, 0, 2.66), .045, 'brass', 9)


def boat(b):
    """A smuggler's river boat: planked hull with brass rails, wheelhouse with lit panes, a lamp on the mast."""
    S = np.array([-3.75, -3.0, -1.6, 0, 1.6, 2.9, 3.9, 4.6, 4.95]); W = np.array([1.10, 1.24, 1.30, 1.30, 1.20, .92, .56, .22, .03]); K = np.array([.18, .06, .0, 0, .0, .06, .20, .42, .66]); T = np.array([1.12, 1.12, 1.12, 1.13, 1.17, 1.25, 1.36, 1.46, 1.52])
    if not b.small: S, W, K, T = S[::2], W[::2], K[::2], T[::2]
    pf = [(0, 0), (.62, .05), (.88, .30), (.975, .60), (1., .84), (1.02, 1.)]
    for s in (1, -1): b.wear(np.array([[s * w * q, y, lerp(k, t, h)] for y, w, k, t in zip(S, W, K, T) for q, h in pf]), np.array([((i + 1) * 6 + j, (i + 1) * 6 + j + 1, i * 6 + j + 1, i * 6 + j)[::1 if s < 0 else -1] for i in range(len(S) - 1) for j in range(5)]), 'wood')
    slab(b, [(-1.10, .18), (1.10, .18), (1.12, 1.12), (-1.12, 1.12)], .05, 'wood', (0, -3.74, 0), bev=.01)
    for s in (1, -1): tube(b, [A(s * (w + .02), y, t) for y, w, t in zip(S, W, T)], .042, 'brass', 7); tube(b, [A(s * (w * .985 + .012), y, lerp(k, t, .62)) for y, w, k, t in zip(S, W, K, T)], .030, 'steel', 6)
    tube(b, [A(-1.12, -3.74, 1.12), A(1.12, -3.74, 1.12)], .042, 'brass', 7); L, R_ = [A(w - .05, y, t - .11) for y, w, t in zip(S, W, T)], [A(-(w - .05), y, t - .11) for y, w, t in zip(S, W, T)]; b.wear(np.array(L + R_), np.array([(i, i + 1, len(S) + i + 1, len(S) + i) for i in range(len(S) - 1)]), 'wood')
    bx(b, (0, -1.80, 1.66), (1.80, 2.00, 1.22), 'wood', r=.03); bx(b, (0, -1.80, 2.30), (2.02, 2.24, .08), 'dark', r=.02); [bx(b, (s * .91, -1.80, 1.22), (.03, 2.02, .06), 'brass', r=.006) for s in (1, -1)]
    for s in (1, -1): [bx(b, (s * .905, -1.80 + y, 1.86), (.022, .50, .44), 'brass', r=.006) or bx(b, (s * .915, -1.80 + y, 1.86), (.012, .42, .36), 'glow', r=.003) for y in (-.62, 0, .62)]
    for x in (-.45, .45): bx(b, (x, -.795, 1.88), (.62, .022, .48), 'brass', r=.006); bx(b, (x, -.785, 1.88), (.54, .012, .40), 'glow', r=.003)
    tube(b, [A(0, -1.8, 2.33), A(0, -1.8, 2.52)], .035, 'steel', 7); b.at((0, -1.80, 2.46), np.eye(3) * .82); lantern(b); b.at((0, 0, 0)); lathe(b, (.62, -2.45, 2.34), Z, [(.09, 0), (.09, .30), (.11, .31), (.11, .35), (.08, .35)], 'steel', 11)
    lathe(b, (0, 2.45, 1.10), Z, [(.13, 0), (.13, .03), (.07, .05), (.07, .19), (.12, .21), (.12, .25), (0, .26)], 'brass', 12); torus(b, (.45, 1.7, 1.12), Z, .20, .040, 'canvas', 18, 6); torus(b, (.45, 1.7, 1.19), Z, .18, .038, 'canvas', 18, 6)
    for x, y, s, h in ((-.45, 1.10, .52, .44), (-.55, .45, .44, .38), (.52, .55, .50, .40)): bx(b, (x, y, 1.05 + h / 2), (s, s, h), 'wood', turn(Z, 9 * y), .012); [bx(b, (x, y, 1.05 + h * q), (s + .02, s + .02, .035), 'steel', turn(Z, 9 * y), .005) for q in (.18, .82)]
    for s in (1, -1): torus(b, (s * 1.32, .3, .86), X, .20, .060, 'rubber', 16, 6); torus(b, (s * 1.32, -2.6, .86), X, .20, .060, 'rubber', 16, 6)


# ---------------------------------------------------------------- stations, home and collectibles

def ledger(b):
    """The reward ledger: a dark steel desk with brass keys and a crystal screen that leans to the reader (who stands at -y)."""
    bx(b, (0, 0, .040), (.50, .40, .080), 'brass', r=.012); bx(b, (0, .02, .52), (.40, .28, .92), 'dark', r=.016); bx(b, (0, 0, .990), (.46, .36, .045), 'brass', r=.010); [bx(b, (s * .195, -.115, .52), (.034, .034, .90), 'steel', r=.008) for s in (1, -1)]; bx(b, (0, -.122, .55), (.30, .014, .60), 'steel', r=.006); lathe(b, (0, -.126, .66), -Y, [(.075, 0), (.075, .010), (.062, .016), (.054, .008), (0, .008)], 'brass', 18); crystal(b, (0, -.140, .66), Y, .040, .034, 3, 8, .5, 1.)
    [bx(b, (0, -.128, .30 + .05 * i), (.22, .012, .016), 'brass', r=.004) for i in range(4)]; d = unit(A(0, -1, -.0)); bx(b, (0, -.165, 1.000), (.40, .11, .026), 'dark', [X, unit(A(0, 1, .30)), unit(A(0, -.30, 1))], .006)
    for i in range(3 if b.small else 0):
        for k in range(8): bx(b, (-.154 + .044 * k, -.198 + .032 * i, 1.006 + .010 * i), (.030, .020, .016), 'brass' if (i + k) % 5 else 'silver', [X, unit(A(0, 1, .30)), unit(A(0, -.30, 1))], .004)
    U = [X, unit(A(0, .47, .88)), unit(A(0, -.88, .47))]; bx(b, (0, -.030, 1.180), (.46, .34, .034), 'dark', U, .012); bx(b, A(0, -.030, 1.180) + U[2] * .016, (.40, .28, .014), 'screen', U, .005); [bx(b, A(0, -.030, 1.180) + U[2] * .018 + U[1] * s * .155, (.45, .024, .018), 'brass', U, .005) for s in (1, -1)]; [bx(b, A(s * .215, -.030, 1.180) + U[2] * .018, (.024, .31, .018), 'brass', U, .005) for s in (1, -1)]
    [bx(b, A(-.04, -.030, 1.180) + U[2] * .024 + U[1] * (.09 - .045 * i), (.26 - .05 * (i % 3), .010, .003), 'dark', U, .0, keep=0) for i in range(5)]; tube(b, curve([A(-.10, .13, .98), A(-.10, .17, 1.08), A(-.06, .06, 1.17)], 5), .014, 'rubber', 6)


def trophycase(b):
    """A cabinet for four trophies: dark wood, brass fittings, red cloth under glass."""
    bx(b, (0, 0, .040), (1.22, .43, .080), 'brass', r=.010); bx(b, (0, 0, .38), (1.18, .40, .62), 'wood', r=.014); bx(b, (0, 0, .715), (1.24, .45, .045), 'brass', r=.010); bx(b, (0, 0, 1.325), (1.24, .45, .045), 'dark', r=.012); [bx(b, (0, s * .222, 1.325), (1.24, .014, .030), 'brass', r=.004) for s in (1, -1)]
    for x in (-.295, .295): bx(b, (x, -.203, .39), (.54, .016, .52), 'wood', r=.008); [bx(b, (x, -.213, .39 + s * .225), (.50, .010, .018), 'brass', r=.003) for s in (1, -1)]; [bx(b, (x + s * .24, -.213, .39), (.018, .010, .45), 'brass', r=.003) for s in (1, -1)]; ball(b, (x * .12, -.222, .40), .018, 'brass', 8)
    [bx(b, (s * .600, q * .205, 1.02), (.026, .026, .58), 'brass', r=.006) for s in (1, -1) for q in (1, -1)]; bx(b, (0, 0, .742), (1.14, .38, .012), 'cloth', r=.004); bx(b, (0, .205, 1.02), (1.17, .012, .57), 'cloth', r=.003); bx(b, (0, -.214, 1.02), (1.16, .006, .57), 'glass', r=0); [bx(b, (s * .606, 0, 1.02), (.006, .38, .57), 'glass', r=0) for s in (1, -1)]; bx(b, (0, .12, 1.296), (1.05, .030, .014), 'lens', r=.003)
    [lathe(b, (-.45 + .3 * i, 0, .748), Z, [(.072, 0), (.072, .012), (.055, .020), (.055, .044), (.066, .050), (.066, .058), (0, .058)], 'brass', 16) for i in range(4)]


def trophy_0(b): lathe(b, (0, .014, -.055), Z, [(.034, 0), (.034, .012), (.012, .026), (.009, .180), (.015, .188), (.015, .218), (0, .221)], 'steel', 11); ar.valve(b, A(0, -.010, .150), -Y, .072, 'brass', None); lathe(b, (0, .012, .150), -Y, [(.016, 0), (.016, .035), (0, .036)], 'steel', 9); crystal(b, (0, -.052, .150), Y, .014, .020, 2, 6, .5, 1.)
def trophy_1(b): rock(b, A(0, 0, -.030), (.13, .11, .055), 3); [shard(b, A((s - 2) * .020, .012 * (-1) ** s, -.020), unit(A((s - 2) * .28, .25 * (-1) ** s, 1)), .017 - .002 * abs(s - 2), .17 - .032 * abs(s - 2), s + 3) for s in range(5)]
def trophy_2(b): [bx(b, (s * .034, 0, .055), (.052, .100, .150), 'dark', turn(Y, s * 8), .012) for s in (1, -1)]; [bx(b, (s * .040, 0, .055 + z), (.054, .106, .016), 'brass', turn(Y, s * 8), .004) for s in (1, -1) for z in (-.045, .045)]; crystal(b, (0, 0, .060), Z, .026, .175, 5, 6, .5, 1.6); bx(b, (0, 0, -.040), (.13, .10, .024), 'brass', r=.006)
def trophy_3(b):
    crystal(b, (0, 0, .040), Z, .046, .150, 6, 8, .58, 1.); lathe(b, (0, 0, -.055), Z, [(.040, 0), (.040, .010), (.020, .020), (.020, .034), (.034, .046)], 'brass', 12); torus(b, (0, 0, .100), Z, .050, .007, 'coin', 18, 6)
    for s in range(5): a = s * 2 * PI / 5; d = A(math.cos(a), math.sin(a), 0); tube(b, [d * .050 + Z * .100, d * .060 + Z * .150], (.009, .003), 'coin', 5); ball(b, d * .061 + Z * .153, .0065, 'brass', 6)


def listener(b):
    """The Frequency Order's plinth: ribbed dark stone, brass rings and three arms that never touch the crystal above."""
    lathe(b, (0, 0, 0), Z, [(0, 0), (.300, 0), (.300, .060), (.270, .085), (.215, .115), (.195, .20), (.195, .50), (.215, .575), (.270, .605), (.300, .630), (.300, .690), (.24, .700), (.22, .670), (0, .665)], 'stone', 24); [torus(b, (0, 0, z), Z, r, .015, 'brass', 26, 6) for z, r in ((.075, .285), (.165, .205), (.535, .208), (.620, .290))]; lathe(b, (0, 0, .668), Z, [(.205, 0), (0, .010)], 'gem', 14)
    for i in range(8): a = i * PI / 4; d = A(math.cos(a), math.sin(a), 0); bx(b, d * .200 + Z * .35, (.030, .040, .30), 'dark', [d, np.cross(Z, d), Z], .008)
    for i in range(3): a = i * 2 * PI / 3 + PI / 2; d = A(math.cos(a), math.sin(a), 0); tube(b, curve([d * .265 + Z * .66, d * .330 + Z * .85, d * .345 + Z * 1.10, d * .270 + Z * 1.32], 8), (.020, .017, .013, .005), 'brass', 6); crystal(b, d * .262 + Z * 1.345, unit(A(-d[0] * .4, -d[1] * .4, 1)), .018, .075, i, 6, .4, 1.)


def menders(b):
    """The Menders' street sign: an iron post, a cross of healing crystal in a brass frame, a medicine case at its foot."""
    lathe(b, (0, 0, 0), Z, [(0, 0), (.16, 0), (.16, .025), (.10, .040), (.060, .10), (.060, .13), (.042, .15), (.040, 1.92), (.062, 1.94), (.062, 1.99), (.040, 2.00), (.034, 2.04), (0, 2.05)], 'dark', 12); [torus(b, (0, 0, z), Z, .046, .010, 'brass', 12, 5) for z in (.62, 1.30)]
    C = [(-.10, -.30), (.10, -.30), (.10, -.10), (.30, -.10), (.30, .10), (.10, .10), (.10, .30), (-.10, .30), (-.10, .10), (-.30, .10), (-.30, -.10), (-.10, -.10)]; c = A(0, 0, 2.35)
    for q in ((.52, .050, .125), (.125, .0505, .52)): bx(b, c, q, 'glow', r=.018)
    for s in (1, -1): P = [c + A(x, s * .026, z) for x, z in C + C[:1]]; [bx(b, (P[i] + P[i + 1]) / 2, (np.linalg.norm(P[i + 1] - P[i]) + .020, .026, .024), 'brass', [unit(P[i + 1] - P[i]), Y, np.cross(unit(P[i + 1] - P[i]), Y)], .005) for i in range(12)]
    for s in (1, -1): tube(b, curve([A(s * .04, 0, 1.70), A(s * .20, 0, 1.78), A(s * .255, 0, 1.94), A(s * .17, 0, 2.03), A(s * .12, 0, 1.96)], 10), .013, 'dark', 6)
    b.at((.30, .06, 0), turn(Z, 12)); medcase(b); b.at((0, 0, 0))


def bench(b):
    """A work bench: plank top on steel legs, a vice, a rack of tools, a drawer of crystals."""
    boards(b, (0, 0, .87), (1.60, .66, .060), 4); [bx(b, (s * .70, q * .26, .42), (.075, .075, .84), 'steel', r=.010) for s in (1, -1) for q in (1, -1)]; [bx(b, (0, q * .26, .80), (1.40, .040, .08), 'steel', r=.008) for q in (1, -1)]; [bx(b, (s * .70, 0, .22), (.050, .50, .05), 'steel', r=.006) for s in (1, -1)]; boards(b, (0, 0, .255), (1.36, .54, .030), 3); bx(b, (.42, .22, .72), (.46, .26, .14), 'wood', r=.010); ball(b, (.42, .362, .72), .017, 'brass', 8)
    c = A(-.52, .30, .90); bx(b, c + Z * .020, (.20, .20, .040), 'steel', r=.008); bx(b, c + A(0, -.02, .10), (.12, .14, .13), 'steel', r=.016); [bx(b, c + A(0, y, .165), (.20, .045, .10), 'steel', r=.010) for y in (-.06, .085)]; rod(b, c + A(0, .06, .11), c + A(0, .24, .11), .018, 'brass'); tube(b, [c + A(-.11, .225, .11), c + A(.11, .225, .11)], .008, 'steel', 5); bx(b, c + A(0, .015, .19), (.050, .10, .16), 'gem', r=.012)
    boards(b, (0, -.31, 1.24), (1.50, .54, .028), 3, ax=[X, Z, Y]); [bx(b, (s * .72, -.31, 1.20), (.05, .05, .66), 'steel', r=.008) for s in (1, -1)]
    for i, x in enumerate((-.55, -.38, -.20, .02, .20, .42)): tube(b, [A(x, -.275, 1.42), A(x, -.275, 1.13)], .011, 'wood' if i % 2 else 'steel', 6); (bx(b, (x, -.275, 1.42), (.11, .035, .045), 'steel', r=.008) if i % 2 else torus(b, (x, -.275, 1.11), Y, .024, .008, 'steel', 10, 5))
    b.at((.60, -.20, .90)); lantern(b); b.at((.18, -.02, .90), turn(Z, 20) * .8); toolbox(b); b.at((0, 0, 0)); [shard(b, A(.42 + .05 * i, .12, .90), unit(A(.2 * (i - 1), .1, 1)), .018, .09 + .02 * i, i) for i in range(3)]


def datachip(b):
    """A data crystal: a flat cut plate in a brass clasp with gold contacts along one side. Its middle is the origin."""
    slab(b, [(-.125, -.075), (.125, -.075), (.140, -.055), (.140, .055), (.125, .075), (-.125, .075), (-.140, .055), (-.140, -.055)], .026, 'glow', (0, 0, 0), np.eye(3), .008); [bx(b, (0, s * .098, 0), (.340, .046, .034), 'dark', r=.008) for s in (1, -1)]; [bx(b, (s * .160, 0, 0), (.040, .180, .034), 'brass', r=.008) for s in (1, -1)]
    [bx(b, (s * .148, q * .092, 0), (.058, .066, .044), 'brass', r=.010) for s in (1, -1) for q in (1, -1)]; [bx(b, (-.105 + .035 * i, .124, .004), (.018, .022, .018), 'coin', r=.004) for i in range(7)]; [tube(b, curve([A(s * .10, q * .078, .016), A(s * .085, q * .052, .022), A(s * .070, q * .034, .014)], 4), (.007, .006, .003), 'silver', 5) for s in (1, -1) for q in (1, -1)]; [stud(b, (s * .148, q * .092, .022), Z, .009, 'steel') for s in (1, -1) for q in (1, -1)]


def spellstone(b):
    """A standing stone, chipped and leaning a little, an old rune of crystal in both faces, bound with brass at the foot."""
    g = np.random.default_rng(12); n = 14; L = []
    for z, k in ((0, 1.), (.10, 1.), (.40, .98), (.72, .94), (.95, .82), (1.06, .60), (1.10, .34)): o = oval(.58 * k, .33 * (k * .6 + .4), n, 4.2, z + 0., (.02 * z, 0)); o[:, :2] *= 1 + .035 * g.uniform(-1, 1, (n, 1)); o[:, 2] += .030 * g.uniform(-1, 1, n) * (z > .3) * (z < 1.); L.append(o)
    ar.loops(b, L, 'stone', None); lathe(b, (0, 0, 0), Z, [(0, 0), (.02, 0)], 'stone', 6)
    for s in (1, -1):
        for x0, z0, x1, z1 in ((0, .40, 0, .90), (0, .86, .13, .70), (0, .86, -.13, .70), (-.14, .56, .14, .56), (0, .42, .10, .50), (0, .42, -.10, .50)): p, q = A(x0 + .012, s * .160, z0), A(x1 + .012, s * .160, z1); d = unit(q - p); bx(b, (p + q) / 2, (np.linalg.norm(q - p) + .02, .034, .026), 'glow', [d, np.cross(Y, d), Y], .007)
        lathe(b, (.012, s * .150, .63), Y * s, [(.075, 0), (.075, .018), (.058, .022), (.052, .012), (0, .012)], 'brass', 14); crystal(b, (.012, s * .172, .63), Y, .040, .034, 4, 8, .5, 1.)
    ar.loops(b, [oval(.625, .375, n, 4.2, .055), oval(.640, .390, n, 4.2, .060), oval(.640, .390, n, 4.2, .125), oval(.620, .370, n, 4.2, .130)], 'brass', None); [stud(b, (x, s * .193, .092), Y * s, .013, 'steel') for x in (-.2, 0, .2) for s in (1, -1)]


def relic(b):
    """The heart of an Echo Relic: two dark stone claws round a burning crystal, tied with brass."""
    crystal(b, (0, 0, 0), Z, .090, .34, 4, 7, .5, 1.); [torus(b, (0, 0, 0), unit(A(math.cos(t), math.sin(t), .25)), .150, .009, 'brass', 24, 5) for t in (.2, 1.77)]
    for i in range(4): a = i * PI / 2 + .4; d = A(math.cos(a), math.sin(a), 0); [ar.loops(b, [np.array([d * (r - w) + s * h * Z + np.cross(Z, d) * w * .9, d * (r + w) + s * h * Z + np.cross(Z, d) * w * .5, d * (r + w) + s * h * Z - np.cross(Z, d) * w * .5, d * (r - w) + s * h * Z - np.cross(Z, d) * w * .9])[::s] for r, h, w in ((.125, .035, .030), (.122, .12, .030), (.082, .195, .022), (.020, .262, .006))], 'dark', None) for s in (1, -1)]
    for s in (1, -1): lathe(b, (0, 0, s * .215), Z * s, [(.050, 0), (.050, .012), (.030, .022), (.012, .050), (0, .052)], 'brass', 10)


def relic_ring(b):
    for i in range(7): a = i * 2 * PI / 7; p = A(math.cos(a) * .55, math.sin(a) * .55, math.sin(2 * a) * .06); t = A(-math.sin(a), math.cos(a), 0); crystal(b, p, unit(Z + t * .47), .036, .20, i + 2, 6, .42, 1.); torus(b, p, unit(Z + t * .47), .036, .0055, 'brass', 10, 4)


def gearcase(b):
    """A slim case for a piece of gear: dark steel, brass corners, the rarity's light in the seam and the lock."""
    bx(b, (0, 0, -.055), (.40, .27, .110), 'dark', r=.018); bx(b, (0, 0, .060), (.40, .27, .070), 'steel', r=.018); bx(b, (0, 0, .013), (.392, .262, .020), 'glow', r=.004)
    for s in (1, -1):
        for q in (1, -1): [bx(b, (s * .182, q * .117, z), (.052, .052, h), 'brass', r=.010) for z, h in ((-.090, .046), (.076, .044))]
        bx(b, (0, s * .137, .010), (.090, .014, .080), 'brass', r=.006); crystal(b, (0, s * .146, .010), Y, .024, .024, 3, 6, .5, 1.); [bx(b, (x, 0, .097), (.030, .20, .010), 'brass', r=.003) for x in (-.10, .10)]
    handle(b, A(-.06, .0, .096), A(.06, .0, .096), A(0, 0, .040), .009, 'leather')


def key(b):
    """A chest key: a brass bow round a crystal, a turned shaft, a cut bit, on a ring with a small tag."""
    c = A(0, 0, .185); lathe(b, c, Y, [(.112, -.012), (.122, -.004), (.122, .004), (.112, .012), (.080, .012), (.072, .004), (.072, -.004), (.080, -.012), (.112, -.012)], 'coin', 20); crystal(b, c, Z, .046, .150, 4, 6, .5, .8); [ball(b, c + A(math.cos(a) * .118, 0, math.sin(a) * .118), .020, 'coin', 8) for a in (0, PI)]
    lathe(b, (0, 0, .078), -Z, [(0, -.01), (.030, 0), (.030, .014), (.020, .022), (.028, .034), (.018, .046), (.0165, .20), (.025, .206), (.025, .222), (.0165, .228), (.0165, .322), (.010, .334), (0, .335)], 'coin', 12); bx(b, (.058, 0, -.185), (.095, .020, .100), 'coin', r=.005); [bx(b, (.092, 0, -.185 + z), (.034, .024, .014), 'dark', r=.002) for z in (-.022, .022)]; bx(b, (.030, 0, -.110), (.050, .018, .024), 'coin', r=.004)
    torus(b, c + Z * .150, X, .050, .0065, 'steel', 18, 5); slab(b, [(-.024, -.045), (.024, -.045), (.024, .030), (0, .048), (-.024, .030)], .007, 'leather', c + A(.020, .055, .110), [unit(A(1, .3, 0)), Z, unit(A(.3, -1, 0))], .002)


# ---------------------------------------------------------------- chests: body and lid (the lid's origin is the hinge at the back edge)

def arch(d, h, n, o=0.): return [A(0, d / 2 - math.cos(t) * (d / 2 + o), math.sin(t) * (h + o)) for t in np.linspace(0, PI, n)]


def chest_1(b):
    """Common: oak and iron, open it and coins shine."""
    w, h, d = 1.05, .42, .66; bx(b, (0, 0, .11), (w - .08, d - .08, .18), 'dark', r=0); bx(b, (0, 0, .025), (w + .03, d + .03, .05), 'steel', r=.010)
    for s in (1, -1): boards(b, (0, s * (d / 2 - .026), h / 2 + .01), (w - .02, h - .03, .040), 3, ax=[X, Z, Y]); boards(b, (s * (w / 2 - .026), 0, h / 2 + .01), (d - .09, h - .03, .040), 3, ax=[Y, Z, X]); bx(b, (0, s * (d / 2 - .010), h - .028), (w + .03, .030, .052), 'steel', r=.007); bx(b, (s * (w / 2 - .005), 0, h - .028), (.030, d + .01, .052), 'steel', r=.007)
    for x in (-.33, .33): [bx(b, (x, s * (d / 2 + .004), h / 2), (.070, .018, h - .02), 'steel', r=.005) for s in (1, -1)]; [stud(b, (x, s * (d / 2 + .012), z), Y * s, .013, 'brass') for s in (1, -1) for z in (.09, .21, .33)]
    for s in (1, -1): [bx(b, (s * (w / 2 - .02), q * (d / 2 - .02), h / 2), (.075, .075, h - .03), 'steel', r=.008) for q in (1, -1)]; handle(b, A(s * (w / 2 + .004), -.11, .27), A(s * (w / 2 + .004), .11, .27), A(s * .050, 0, -.05), .012, 'steel')
    bx(b, (0, d / 2 + .002, h * .45), (.84, .012, .034), 'glow', r=.004); lathe(b, (0, d / 2 + .004, h * .56), Y, [(.080, 0), (.080, .014), (.066, .022), (.056, .012), (0, .012)], 'brass', 18); crystal(b, (0, d / 2 + .022, h * .56), Y, .040, .036, 4, 8, .5, 1.)
    g = np.random.default_rng(3); N = 7 if b.small else 4; P = [A((u - .5) * (w - .10), (v - .5) * (d - .10), .29 + .11 * math.sin(PI * u) * math.sin(PI * v)) for u in np.linspace(0, 1, N) for v in np.linspace(0, 1, N)]; b.wear(np.array(P), np.array([(i * N + j, (i + 1) * N + j, (i + 1) * N + j + 1, i * N + j + 1) for i in range(N - 1) for j in range(N - 1)]), 'coin')
    for i in range(12 if b.small else 0): x, y = g.uniform(-.38, .38), g.uniform(-.20, .20); coin(b, A(x, y, .30 + .11 * math.cos(x * 3.1) * math.cos(y * 4.8)), unit(A(g.uniform(-.6, .6), g.uniform(-.6, .6), 1)), .026, 'coin' if i % 3 else 'silver')
    [crystal(b, A(x, y, .43), unit(A(x * 2, y * 3, 1)), .040, .16, i, 6, .45, 1.) for i, (x, y) in enumerate(((0, .02), (.09, -.05), (-.10, .04)))]


def chest_1_lid(b):
    w, d, h = 1.06, .67, .265; n = 7
    for i in range(n): t0, t1 = PI * i / n, PI * (i + 1) / n; p, q = A(0, d / 2 - math.cos(t0) * d / 2, math.sin(t0) * h), A(0, d / 2 - math.cos(t1) * d / 2, math.sin(t1) * h); v = unit(q - p); bx(b, (p + q) / 2 - np.cross(X, v) * .016, (w - .02, np.linalg.norm(q - p) + .012, .034), 'wood', [X, v, np.cross(X, v)], .007)
    O = [(p[1], p[2]) for p in arch(d - .02, h - .02, 9)]; [slab(b, O, .030, 'wood', (s * (w / 2 - .030), 0, 0), [Y, Z, X], .004) for s in (1, -1)]
    for x in (-w / 2 + .03, -.33, .33, w / 2 - .03): strip(b, [p + X * x for p in arch(d, h, 11, .006)], X, .070, .014, 'steel'); [stud(b, A(x, 0, 0) + p, unit(p - A(0, d / 2, -.05)), .013, 'brass') for p in arch(d, h, 7, .012)[1:-1]]
    [bx(b, (0, y, .012), (w + .01, .034, .034), 'steel', r=.007) for y in (.010, d - .006)]; [bx(b, (s * (w / 2 - .006), d / 2, .012), (.034, d, .034), 'steel', r=.007) for s in (1, -1)]; bx(b, (0, d + .010, .0), (.10, .022, .13), 'brass', r=.008); crystal(b, (0, d + .022, .025), Y, .022, .024, 3, 6, .5, 1.); [tube(b, [A(x - .06, -.004, 0), A(x + .06, -.004, 0)], .018, 'brass', 7) for x in (-.33, .33)]
    P = [A(0, d / 2, 0) + (p - A(0, d / 2, 0)) * .90 for p in arch(d, h, 7)]; b.wear(np.array([p + X * x for x in (-w / 2 + .05, w / 2 - .05) for p in P]), np.array([(j + 1, j, 7 + j, 7 + j + 1) for j in range(6)])[:, ::-1], 'dark')


def chest_2(b):
    """Sealed: riveted dark steel, brass bands and lion feet; the lock is a part of its own."""
    w, h, d = 1.20, .55, .75; bx(b, (0, 0, .30), (w - .02, d - .02, h - .09), 'steel', r=.020); bx(b, (0, 0, .055), (w + .08, d + .08, .06), 'brass', r=.016); bx(b, (0, 0, h - .022), (w + .03, d + .03, .044), 'brass', r=.010)
    for x in (-.384, .384): [bx(b, (x, s * (d / 2 + .006), .31), (.085, .022, h - .12), 'brass', r=.007) for s in (1, -1)]; [stud(b, (x, s * (d / 2 + .016), z), Y * s, .015, 'steel') for s in (1, -1) for z in (.14, .26, .38, .48)]
    for s in (1, -1):
        [bx(b, (s * (w / 2 - .010), q * (d / 2 - .010), .30), (.080, .080, h - .08), 'dark', r=.012) for q in (1, -1)]; [ball(b, (s * (w / 2 - .01), q * (d / 2 - .01), .030), .062, 'brass', 10, (1, 1, .7)) for q in (1, -1)]; [slab(b, [(-.115, -.115), (.115, -.115), (.115, .115), (-.115, .115)], .014, 'dark', (x, s * (d / 2 - .004), .30), bev=.008) for x in (-.21, .21)]; [crystal(b, (x, s * (d / 2 + .004), .30), Z, .030, .15, 5, 6, .5, .8) for x in (-.21, .21)]
        handle(b, A(s * (w / 2), -.13, .37), A(s * (w / 2), .13, .37), A(s * .055, 0, -.07), .014, 'brass'); [lathe(b, (s * (w / 2 - .006), q * .13, .37), X * s, [(.032, 0), (.032, .010), (0, .014)], 'brass', 10) for q in (1, -1)]; [stud(b, (s * (w / 2 - .008), y, z), X * s, .013, 'brass') for y in (-.25, 0, .25) for z in (.14, .47)]
    bx(b, (0, 0, h - .010), (w - .12, d - .12, .030), 'dark', r=0); bx(b, (0, 0, h + .004), (w - .22, d - .22, .012), 'cloth', r=.004); [crystal(b, A(x, y, h + .045), unit(A(x, y, 1.2)), .036, .13, i, 6, .45, 1.) for i, (x, y) in enumerate(((-.12, 0), (0, .07), (.13, -.03)))]


def chest_2_seal(b):
    """The lock over the front (y is d/2 + .03 at height .34): a brass plate, a ring of teeth, an eye that glows."""
    c = A(0, .375, .341); slab(b, [(-.11, -.155), (.11, -.155), (.155, -.10), (.155, .10), (.11, .155), (-.11, .155), (-.155, .10), (-.155, -.10)], .040, 'brass', c + Y * .022, bev=.012); gear(b, c + Y * .042, Y, .115, .018, 'steel', 16); lathe(b, c + Y * .050, Y, [(.074, 0), (.074, .016), (.062, .022), (.054, .012), (0, .012)], 'brass', 18); crystal(b, c + Y * .070, Y, .052, .044, 6, 8, .5, 1.)
    [stud(b, c + A(s * .118, .042, q * .118), Y, .013, 'steel') for s in (1, -1) for q in (1, -1)]; [bx(b, c + A(s * .20, .014, 0), (.12, .024, .050), 'dark', r=.007) for s in (1, -1)]


def chest_2_lid(b):
    w, d = 1.22, .77; L = [(.0, 1.), (.045, 1.), (.120, .86), (.165, .62), (.172, .30)]; ar.loops(b, [np.array([A(x * w / 2 * lerp(1, k, .35), d / 2 + y * d / 2 * k, z) for x, y in ((-1, -1), (1, -1), (1, 1), (-1, 1))]) for z, k in L], 'steel', None); bx(b, (0, d / 2, .018), (w + .02, d + .02, .044), 'brass', r=.010)
    for x in (-.384, .384): strip(b, [A(x, d / 2 + y * d / 2 * k, z + .006) for (z, k), y in [(l, -1) for l in L[1:]] + [(l, 1) for l in L[1:][::-1]]], X, .085, .018, 'brass'); [stud(b, (x, d / 2 + s * d * .37, .098), unit(A(0, s, .8)), .014, 'steel') for s in (1, -1)]; tube(b, [A(x - .07, -.006, 0), A(x + .07, -.006, 0)], .022, 'steel', 7)
    bx(b, (0, d / 2, .176), (.34, .20, .020), 'brass', r=.006); crystal(b, (0, d / 2, .196), Z, .060, .050, 3, 8, .5, 1.6); [bx(b, (s * .13, d / 2, .186), (.05, .15, .012), 'dark', r=.004) for s in (1, -1)]


def chest_3(b):
    """Vault: slabs of violet crystal in a dark frame edged with brass, tall shards growing round it."""
    w, h, d = 1.50, .60, .95; bx(b, (0, 0, .30), (w - .10, d - .10, h - .12), 'gem', r=.030); bx(b, (0, 0, .045), (w + .02, d + .02, .09), 'dark', r=.018); bx(b, (0, 0, .105), (w - .02, d - .02, .030), 'brass', r=.008)
    for s in (1, -1):
        for q in (1, -1): bx(b, (s * (w / 2 - .035), q * (d / 2 - .035), .31), (.11, .11, .46), 'dark', r=.022); [bx(b, (s * (w / 2 - .035), q * (d / 2 - .035), z), (.125, .125, .030), 'brass', r=.008) for z in (.14, .50)]
        [bx(b, (x, s * (d / 2 - .035), .31), (.075, .060, .44), 'dark', r=.014) for x in (-.25, .25)]; [bx(b, (x, s * (d / 2 - .004), .31), (.024, .012, .42), 'brass', r=.004) for x in (-.25, .25)]; bx(b, (s * (w / 2 - .035), 0, .31), (.060, .075, .44), 'dark', r=.014)
        bx(b, (0, s * (d / 2 - .012), h - .028), (w - .02, .024, .036), 'glow', r=.006); bx(b, (s * (w / 2 - .012), 0, h - .028), (.024, d - .02, .036), 'glow', r=.006)
        for x in (-.49, 0, .49): crystal(b, (x, s * (d / 2 - .040), .31), Z, .085, .36, 3 + int(x * 4) + s, 7, .48, .45)
    lathe(b, (0, d / 2 - .02, .33), Y, [(.135, 0), (.135, .030), (.115, .042), (.098, .042), (.088, .024), (0, .024)], 'brass', 22); crystal(b, (0, d / 2 + .022, .33), Y, .076, .070, 6, 9, .5, 1.); bx(b, (0, 0, h - .060), (w - .14, d - .14, .03), 'dark', r=0); [crystal(b, A(x, y, h - .01), unit(A(x, y, 1)), .050, .16, i, 6, .4, 1.) for i, (x, y) in enumerate(((-.3, .1), (-.05, -.12), (.2, .12), (.42, -.08)))]
    for i in range(5):
        a = i / 5 * 2 * PI + .4; p = A(math.cos(a) * 1.25, math.sin(a) * .95, 0); o = unit(A(math.cos(a) * .32, math.sin(a) * .32, 1)); k = 1.12 + .25 * (i % 3); shard(b, p - o * .05, o, .105, k + .05, i + 2); shard(b, p + A(.10, .05, -.03), unit(o + A(.35, .1, 0)), .055, k * .42, i + 20); shard(b, p + A(-.08, -.08, -.03), unit(o + A(-.3, -.3, 0)), .048, k * .34, i + 30); rock(b, p + Z * .015, (.34, .30, .13), i + 9)


def chest_3_lid(b):
    w, d = 1.52, .97; bx(b, (0, d / 2, .030), (w, d, .056), 'dark', r=.014); bx(b, (0, d / 2, .062), (w - .06, d - .06, .018), 'brass', r=.006); bx(b, (0, d / 2, .098), (w - .22, d - .22, .070), 'gem', r=.030, taper=(.86, .80)); [bx(b, (x, d / 2, .100), (.055, d - .10, .090), 'dark', r=.014, taper=(1, .82)) for x in (-.40, .40)]; [bx(b, (x, d / 2, .147), (.020, d - .24, .010), 'brass', r=.003) for x in (-.40, .40)]
    g = np.random.default_rng(4); [shard(b, A(g.uniform(-.28, .28), d / 2 + g.uniform(-.22, .22), .12), unit(A(g.uniform(-.6, .6), g.uniform(-.6, .6), 1)), g.uniform(.030, .052), g.uniform(.09, .19), i + 40) for i in range(8)]; [tube(b, [A(x - .08, -.004, 0), A(x + .08, -.004, 0)], .024, 'brass', 7) for x in (-.40, .40)]; bx(b, (0, d + .004, .020), (.16, .026, .10), 'brass', r=.008)


# name: (builder, accent light, scale of the bake, reach of the shade, stands on ground)
THIN = dict(jammer=.42, stall=.45, totem=.48, altar=.55, boat=.60, shrine=.9, hearth=.8, board=.8, scaffold=.95, menders=.9, chest_1=.9)   # large things with many parts get rounder shapes of fewer sides
P1, SMALL, MID, BIG = '#9f7bff', (4., .09), (2., .16), (1., .34)
PARTS = {
    'pouch': (pouch, '#ffc25a', *SMALL), 'vial': (vial, '#ff2a2a', *SMALL), 'shield': (shield, '#4f8dff', *SMALL), 'crate': (crate, '#56e0d0', *MID), 'crystal': (gem, P1, *MID), 'jammer': (jammer, '#7a6bff', *BIG), 'campfire': (campfire, '#ff8a3a', *MID), 'cache': (cache, '#56e0d0', *SMALL), 'satchel': (satchel, '#ffb347', *SMALL), 'board': (board, '#ffc25a', *MID),
    'chest_1': (chest_1, '#58d6ff', *MID), 'chest_1_lid': (chest_1_lid, '#58d6ff', *MID), 'chest_2': (chest_2, '#ffb03a', *MID), 'chest_2_seal': (chest_2_seal, '#ffb03a', *SMALL), 'chest_2_lid': (chest_2_lid, '#ffb03a', *MID), 'chest_3': (chest_3, '#b06aff', *MID), 'chest_3_lid': (chest_3_lid, '#b06aff', *MID), 'key': (key, '#ffb84a', *SMALL),
    'mote': (mote, P1, *SMALL), 'feather': (feather, '#8fd8ff', *SMALL), 'stall': (stall, '#ffb84a', *BIG), 'totem': (totem, '#56e0a0', *MID), 'brazier': (brazier, '#ff8a3a', *MID), 'shrine': (shrine, '#7fc8ff', *BIG), 'crate_open': (crate_open, '#ffb84a', *MID), 'lantern': (lantern, '#ffb84a', *SMALL), 'toolbox': (toolbox, '#ffb84a', *SMALL),
    'scaffold': (scaffold, '#ffb84a', *BIG), 'cones': (cones, '#ffa52a', *MID), 'soapbox': (soapbox, '#56e0d0', *MID), 'altar': (altar, '#c06aff', *BIG), 'anvil': (anvil, '#ff8a3a', *MID), 'hearth': (hearth, '#ff8a3a', *BIG), 'busstop': (busstop, '#4fa8ff', *BIG), 'boat': (boat, '#56e0d0', *BIG), 'tracks': (tracks, '#8fe0a0', *MID),
    'ledger': (ledger, '#ffc25a', *MID), 'trophycase': (trophycase, '#ffd9a0', *MID), 'trophy_0': (trophy_0, '#ffb84a', *SMALL), 'trophy_1': (trophy_1, '#ff6a2a', *SMALL), 'trophy_2': (trophy_2, '#6fbcff', *SMALL), 'trophy_3': (trophy_3, '#ff9a3a', *SMALL), 'listener': (listener, P1, *MID), 'menders': (menders, '#5affa0', *MID), 'bench': (bench, '#ffb84a', *MID),
    'datachip': (datachip, '#3f9bff', *SMALL), 'spellstone': (spellstone, '#ff7a3a', *MID), 'relic': (relic, '#6fe0ff', *SMALL), 'relic_ring': (relic_ring, '#6fe0ff', *SMALL), 'gearcase': (gearcase, '#ff9a2a', *SMALL), 'barrel': (barrel, '#ffb84a', *MID), 'sack': (sack, '#ffb84a', *MID), 'radio': (radio, '#ffb84a', *SMALL), 'medcase': (medcase, '#5affa0', *SMALL),
}


def shade(V, T, N, reach, samples, pc):
    """Occlusion taken a little inside every face (its corners often lie under a trim), then shared by the faces that meet there."""
    from mathutils.bvhtree import BVHTree
    P = V[T]; Q = P * .58 + P.mean(1, keepdims=True) * .42; q, n = Q.reshape(-1, 3), N.reshape(-1, 3); bv = BVHTree.FromPolygons([Vector(v) for v in V], [tuple(int(i) for i in t) for t in T]); z = (np.arange(samples) + .5) / samples; ph = np.arange(samples) * 2.39996; L = np.stack([np.sqrt(z) * np.cos(ph), np.sqrt(z) * np.sin(ph), np.sqrt(1 - z)], 1)
    up = np.where(np.abs(n[:, 2:]) < .9, np.array([[0, 0, 1.]]), np.array([[1., 0, 0]])); t = np.cross(up, n); t /= np.linalg.norm(t, axis=1, keepdims=True) + 1e-9; w = np.cross(n, t); ao = np.ones(len(q)); hid = np.zeros(len(q), bool); cast = bv.ray_cast; o = q + n * .004
    for i in range(len(q)):
        h = bk = 0.; p = Vector(o[i]); D = L[:, :1] * t[i] + L[:, 1:2] * w[i] + L[:, 2:] * n[i]
        for d in D:
            r = cast(p, Vector(d), reach)
            if r[3] is not None: h += 1 - .6 * r[3] / reach; bk += r[1].dot(Vector(d)) > 0
        ao[i] = 1 - h / samples; hid[i] = bk > samples * .4
    k = np.round(np.concatenate([P.reshape(-1, 3) * 800, n * 6, np.repeat(pc, 3)[:, None]], 1)).astype(np.int64); _, v = np.unique(k, axis=0, return_inverse=True); v = v.ravel(); c = np.bincount(v, (~hid).astype(float)); m = np.bincount(v, np.where(hid, 0., ao)) / np.maximum(c, 1); m = np.where(c > 0, m, .55)
    return np.clip(m[v], .16, 1).reshape(-1, 3)


def make(name, folder, samples=16):
    fn, _, scale, reach = PARTS[name]; res = []
    for lod in range(2):
        k = kitlib.Kit(3, lod); g = G(k); g.q = THIN.get(name, 1.); g.n = lambda n, q=g.q * (1, .5)[lod]: max(5, int(n * q + .5)); fn(g); V, T, rnd, sm, sl, uv, pc = k.arrays(); nm = np.concatenate(k.nm); e = np.cross(V[T[:, 1]] - V[T[:, 0]], V[T[:, 2]] - V[T[:, 0]]); ok = np.linalg.norm(e, axis=1) > 1e-10; T, sm, sl, pc = T[ok], sm[ok], sl[ok], pc[ok]
        N, _n = kitlib._corner(V * scale, T, sm); own = np.isfinite(nm[T[:, 0], 0]); N[own] = nm[T[own]]; N = np.nan_to_num(N); _a, w = kitlib.bake(V * scale, T, N, .02, 1, False, pc); a = shade(V, T, N, reach, samples if lod == 0 else 8, pc); C = np.ones((len(T), 3, 4)); tone = np.where(np.isin(np.array(k.slots)[sl], TONED)[:, None], .74 + .26 * rnd[T], 1.)
        C[..., 0] = (a ** 1.2 if lod == 0 else .3 + .7 * a) * tone; C[..., 1] = w if lod == 0 else .5 + (w - .5) * .4; C[..., 2] = rnd[T]; res.append((V, T, N, C, sl, k.slots, uv))
    os.makedirs(folder, exist_ok=True); p = os.path.join(folder, 'prop_' + name + '.bytes'); kitlib.write(p, res); print('KIT', name, 'tris', [len(r[1]) for r in res], 'kb', os.path.getsize(p) // 1024, 'lo', res[0][0].min(0).round(3), 'hi', res[0][0].max(0).round(3), 'nan', int(np.isnan(V).sum()), flush=True); return res


BASE = dict(steel='steel#3b4047', brass='trim#8a6430', dark='dark#1f2024', leather='leather#55331c', rubber='rubber#18181a', canvas='cloth#6d6a55', wood='leather2#6a4a2c', stone='stone#85817a', cloth='cloth#7d2a2c', pale='cloth#cdbb98', paper='linen#dccba6', coin='metal#c79a44', silver='metal#b9bdc4', bone='cloth#d5c8a8', signal='cloth#c4501c')


def picture(name, r, folder, spp=20, px=480, view=(.95, 1.45, .75)):
    sc = bpy.context.scene; tint = PARTS[name][1]
    for o in list(bpy.data.objects): bpy.data.objects.remove(o, do_unlink=True)
    V, T, N, C, sl, names, uv = r[0]; me = bpy.data.meshes.new('m'); me.from_pydata(V.tolist(), [], T.tolist()); me.update(); me.polygons.foreach_set('use_smooth', [True] * len(T)); at = me.color_attributes.new('c', 'FLOAT_COLOR', 'CORNER'); col = C.reshape(-1, 4).copy(); col[:, 2] = .35; at.data.foreach_set('color', col.astype(np.float32).ravel())
    for n in names:
        if n == 'glass': m = bpy.data.materials.new('g'); m.use_nodes = True; q = m.node_tree.nodes['Principled BSDF']; q.inputs['Base Color'].default_value = (.8, .9, .95, 1); q.inputs['Roughness'].default_value = .06; q.inputs['Alpha'].default_value = .16
        else: m = gl.paint(BASE[n] if n in BASE else {'glow': 'crystal' + tint, 'gem': 'crystal#4a2a7a', 'core': 'glow' + tint, 'lens': 'crystal' + tint, 'screen': 'glow#3f6fd0', 'liquid': 'crystal#ff1c1c', 'hot': 'glow#ff6a1a', 'coals': 'glow#e0420e', 'beacon': 'glow#ff2010'}[n], 1.5)
        me.materials.append(m)
    me.polygons.foreach_set('material_index', sl.astype(np.int32)); me.normals_split_custom_set(N.reshape(-1, 3).tolist()); sc.collection.objects.link(bpy.data.objects.new('o', me)); lo, hi = V.min(0), V.max(0); look = (lo + hi) / 2; k = max(np.linalg.norm(hi - lo) * .74, .1)
    fl = bpy.data.meshes.new('f'); z = lo[2] - .002; fl.from_pydata([(-30, -30, z), (30, -30, z), (30, 30, z), (-30, 30, z)], [], [(0, 1, 2, 3)]); sc.collection.objects.link(bpy.data.objects.new('f', fl)); m = bpy.data.materials.new('fl'); m.use_nodes = True; m.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (.17, .17, .175, 1); fl.materials.append(m)
    wo = bpy.data.worlds.new('w'); sc.world = wo; wo.use_nodes = True; wo.node_tree.nodes['Background'].inputs[0].default_value = (.22, .225, .235, 1)
    for loc, e, sz in (((1.6, 2.2, 2.6), 46, .9), ((-2.4, 1.6, 1.6), 22, 1.4), ((-.4, -2.4, 2.2), 34, 1.)): l = bpy.data.lights.new('l', 'AREA'); l.energy = e * k * k; l.size = sz * k; q = bpy.data.objects.new('l', l); q.location = Vector(loc) * k + Vector(look); q.rotation_euler = (Vector(look) - q.location).to_track_quat('-Z', 'Y').to_euler(); sc.collection.objects.link(q)
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.lens = 70; cam.location = Vector(look) + Vector(view).normalized() * k * 2.75; cam.rotation_euler = (Vector(look) - cam.location).to_track_quat('-Z', 'Y').to_euler()
    sc.render.engine = 'CYCLES'; sc.cycles.device = 'CPU'; sc.cycles.samples = spp; sc.cycles.use_denoising = True; sc.render.threads_mode = 'FIXED'; sc.render.threads = 4; sc.cycles.max_bounces = 4; sc.render.resolution_x = sc.render.resolution_y = px; sc.view_settings.view_transform = 'Standard'; sc.render.image_settings.file_format = 'JPEG'; sc.render.image_settings.quality = 90; sc.render.filepath = os.path.join(folder, 'prop_' + name + '.jpg'); bpy.ops.render.render(write_still=True)


if __name__ == '__main__':
    a = sys.argv[sys.argv.index('--') + 1:]; todo = [x for x in a[2:] if not x.startswith('+')] or list(PARTS)
    for n in todo:
        try:
            r = make(n, a[0], 8 if '+fast' in a else 16)
            if a[1] != '-': os.makedirs(a[1], exist_ok=True); picture(n, r, a[1], view=(.95, -1.45, .75) if n in ('ledger', 'trophycase') else (.95, 1.45, .75))
        except Exception as e:
            import traceback; print('FAIL', n, repr(e), traceback.format_exc()[-900:], flush=True)
    print('DONE', len(todo), flush=True)
