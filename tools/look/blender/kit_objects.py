"""The 25 kinds of things a crystal gauntlet opens, wakes, breaks or grows (sprint F3, maker "objects").
Old worked stone and dark brass carry a crystal; the crystal says the family that opens the thing by colour and by habit:
Ember spikes, Storm rods, Void blocks, Glass panes. This script is the one source of truth: it writes the parts
(obj_*.bytes, read by LookKit), the table the game assembles them from (WorldObjectLook.Data.cs) and the proof pictures.

blender -b --factory-startup -t 4 -P kit_objects.py -- <kit folder> <cs folder or -> <picture folder or -> [+parts] [+cs] [+day] [+night] [+out] [+open] [Kind ...]

Space while modelling: x right, y to the FRONT (the game's +z), z up, metres. An object stands on z = 0 with its front to +y.
Slots: stone, rock, gild (dark brass), crystal (the family that opens it), ice (pale glass crystal that is not the key)."""
import sys, os, math
import numpy as np
sys.dont_write_bytecode = True
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
import bpy, bmesh, kitlib

PI = math.pi
FAMS = ('ember', 'storm', 'void', 'glass')
KINDS = ('GlassDoor', 'ColdBrazier', 'IcePlug', 'ThornHedge', 'WaxSeal', 'DeadLift', 'DeadGate', 'DeadBeacon', 'ChainPosts', 'DeadPump',
         'CrackedWall', 'PullSlab', 'Keystone', 'HollowBoulder', 'AnchorRing', 'BridgeSeed', 'Prism', 'BeamLock', 'MirrorStair', 'LightCage',
         'WheelLock', 'Node', 'Stele', 'Breakable', 'EchoChest')
SHAPES = ('cluster', 'spray', 'one')

# ------------------------------------------------------------------ small maths

def unit(v): v = np.asarray(v, float); return v / (np.linalg.norm(v) + 1e-12)
def rot(axis, deg):
    c, s = math.cos(math.radians(deg)), math.sin(math.radians(deg))
    return {'x': np.array([[1, 0, 0], [0, c, -s], [0, s, c]]), 'y': np.array([[c, 0, s], [0, 1, 0], [-s, 0, c]]), 'z': np.array([[c, -s, 0], [s, c, 0], [0, 0, 1]])}[axis]
def rmat(r):
    """('x', deg) one axis, or ('xz', tilt, yaw): lean over x first, then turn about the upright."""
    if r is None: return np.eye(3)
    return rot('z', r[2]) @ rot('x', r[1]) if r[0] == 'xz' else rot(r[0], r[1])
def euler_unity(r):
    """the same turn as Unity's Euler angles (x, y up, z front): y and z change places, so every angle changes sign"""
    if r is None: return (0., 0., 0.)
    if r[0] == 'xz': return (-r[1], -r[2], 0.)
    return {'x': (-r[1], 0., 0.), 'y': (0., 0., -r[1]), 'z': (0., -r[1], 0.)}[r[0]]
def tris(F):
    out = []
    for f in F: out += [(f[0], f[1], f[2])] if len(f) == 3 else [(f[0], f[1], f[2]), (f[0], f[2], f[3])]
    return np.array(out, int)
def orient(V, F, c=None):
    """turns every triangle so that it looks away from the middle (for shapes that are convex or nearly so)"""
    F = tris(F).copy(); c = V.mean(0) if c is None else np.asarray(c, float)
    n = np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]]); f = (n * (V[F].mean(1) - c)).sum(1) < 0; F[f] = F[f][:, ::-1]; return F

# ------------------------------------------------------------------ shapes (points, triangles)

def box(lo, hi, b=.035):
    """a cut stone: a box with broken edges (44 triangles), or a plain one (12) when b is 0"""
    lo = np.array(lo, float); hi = np.array(hi, float); lo, hi = np.minimum(lo, hi), np.maximum(lo, hi); c = (lo + hi) / 2; h = (hi - lo) / 2; b = min(b, h.min() * .45)
    if b <= 1e-4:
        V = np.array([[x, y, z] for x in (-1, 1) for y in (-1, 1) for z in (-1, 1)], float) * h + c
        return V, orient(V, [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)], c)
    V = []; idx = {}
    for k in range(3):
        u, v = (k + 1) % 3, (k + 2) % 3
        for s in (-1, 1):
            for a in (-1, 1):
                for d in (-1, 1):
                    p = np.zeros(3); p[k] = s * h[k]; p[u] = a * (h[u] - b); p[v] = d * (h[v] - b); idx[(k, s, a, d)] = len(V); V.append(p + c)
    def vid(k, s, sg): return idx[(k, s, sg[(k + 1) % 3], sg[(k + 2) % 3])]
    T = []
    for k in range(3):
        for s in (-1, 1): T.append([idx[(k, s, a, d)] for a, d in ((-1, -1), (1, -1), (1, 1), (-1, 1))])
    for e in range(3):
        p, q = (e + 1) % 3, (e + 2) % 3
        for s1 in (-1, 1):
            for s2 in (-1, 1):
                T.append([vid(p, s1, {q: s2, e: -1}), vid(p, s1, {q: s2, e: 1}), vid(q, s2, {p: s1, e: 1}), vid(q, s2, {p: s1, e: -1})])
    for sx in (-1, 1):
        for sy in (-1, 1):
            for sz in (-1, 1):
                sg = (sx, sy, sz); T.append([vid(k, sg[k], {(k + 1) % 3: sg[(k + 1) % 3], (k + 2) % 3: sg[(k + 2) % 3]}) for k in range(3)])
    V = np.array(V); return V, orient(V, T, c)

def prism(a, b, r, n=6, prof=((0, .8), (.62, 1.), (1, 0)), flat=1., turn=0., jag=0., rng=None, cap=False, wide=None):
    """a crystal: rings along a to b, prof is (share of the way, share of the radius), radius 0 ends in a point"""
    a = np.array(a, float); b = np.array(b, float); ax = b - a; L = np.linalg.norm(ax); ax /= L
    up = np.array(wide, float) if wide is not None else (np.array([0, 0, 1.]) if abs(ax[2]) < .9 else np.array([1., 0, 0]))
    u = up - ax * (up @ ax) if wide is not None else np.cross(up, ax); u = unit(u); w = np.cross(ax, u)
    ang = np.arange(n) * 2 * PI / n + turn; jr = 1 + (rng.uniform(-jag, jag, n) if (rng is not None and jag) else np.zeros(n))
    V = []; fr = []; rings = []
    for t, k in prof:
        if k <= 1e-6: rings.append([len(V)]); V.append(a + ax * L * t); fr.append(t)
        else:
            ids = []
            for j in range(n): ids.append(len(V)); V.append(a + ax * L * t + (u * math.cos(ang[j]) + w * math.sin(ang[j]) * flat) * r * k * jr[j]); fr.append(t)
            rings.append(ids)
    T = []
    for i in range(len(rings) - 1):
        A, B = rings[i], rings[i + 1]
        for j in range(n):
            j2 = (j + 1) % n
            if len(B) == 1: T.append((A[j], A[j2], B[0]))
            elif len(A) == 1: T.append((A[0], B[j], B[j2]))
            else: T += [(A[j], A[j2], B[j2]), (A[j], B[j2], B[j])]
    if cap and len(rings[-1]) > 1: R = rings[-1]; T += [(R[0], R[j], R[j + 1]) for j in range(1, n - 1)]
    V = np.array(V); return V, orient(V, T, (a + b) / 2), .75 + .25 * np.array(fr)

def lathe(c, prof, seg=10, sq=0., turn=0.):
    """turned about the upright: prof is (radius, height), from the outside foot upwards (and down the inside of a bowl)"""
    p = np.array(prof, float); p[:, 0] = np.maximum(p[:, 0], 1e-4); a = np.arange(seg) * 2 * PI / seg + turn; co, si = np.cos(a), np.sin(a)
    k = 1 / np.maximum(np.maximum(np.abs(co), np.abs(si)), 1e-6) * sq + (1 - sq)
    V = np.stack([c[0] + p[:, :1] * (co * k)[None], c[1] + p[:, :1] * (si * k)[None], c[2] + np.repeat(p[:, 1:2], seg, 1)], 2).reshape(-1, 3)
    F = [(i * seg + j, i * seg + (j + 1) % seg, (i + 1) * seg + (j + 1) % seg, (i + 1) * seg + j) for i in range(len(p) - 1) for j in range(seg)]
    return V, tris(F)

def tube(path, rad, seg=5, cap=True):
    P = np.asarray(path, float); n = len(P); rad = np.broadcast_to(np.asarray(rad, float), (n,)).copy()
    T = np.gradient(P, axis=0); T /= np.linalg.norm(T, axis=1, keepdims=True) + 1e-9
    up = np.array([0, 1., 0]) if abs(T[0, 1]) < .9 else np.array([1., 0, 0]); A = []
    for t in T: up = up - t * (up @ t); up /= np.linalg.norm(up) + 1e-9; A.append(up.copy())
    A = np.array(A); B = np.cross(T, A); an = np.arange(seg) * 2 * PI / seg
    V = (P[:, None] + rad[:, None, None] * (np.cos(an)[None, :, None] * A[:, None] + np.sin(an)[None, :, None] * B[:, None])).reshape(-1, 3)
    F = [(i * seg + j, i * seg + (j + 1) % seg, (i + 1) * seg + (j + 1) % seg, (i + 1) * seg + j) for i in range(n - 1) for j in range(seg)]
    F = list(tris(F))
    if cap:
        V = np.concatenate([V, P[:1], P[-1:]]); e0, e1 = len(V) - 2, len(V) - 1
        F += [((j + 1) % seg, j, e0) for j in range(seg)] + [((n - 1) * seg + j, (n - 1) * seg + (j + 1) % seg, e1) for j in range(seg)]
    return V, np.array(F, int)

def torus(c, R, r, axis='y', seg=12, sides=5, a0=0., a1=2 * PI):
    full = a1 - a0 > 2 * PI - 1e-6; n = seg if full else seg + 1; t = a0 + (a1 - a0) * np.arange(n) / seg
    ring = np.stack([np.cos(t), np.zeros(n), np.sin(t)], 1) * R
    if axis == 'z': ring = ring[:, [0, 2, 1]]
    if axis == 'x': ring = ring[:, [1, 0, 2]]
    V, F = tube(np.concatenate([ring, ring[:1]]) if full else ring, r, sides, cap=not full); return V + np.asarray(c, float), F

def extrude(poly, y0, y1):
    """a convex outline in x and z, pulled from y0 to y1"""
    p = np.asarray(poly, float); n = len(p)
    V = np.concatenate([np.stack([p[:, 0], np.full(n, y0), p[:, 1]], 1), np.stack([p[:, 0], np.full(n, y1), p[:, 1]], 1)])
    F = [(0, j, j + 1) for j in range(1, n - 1)] + [(n, n + j, n + j + 1) for j in range(1, n - 1)] + [(j, (j + 1) % n, n + (j + 1) % n, n + j) for j in range(n)]
    return V, orient(V, F)

_ICO = {}
def ico(sub):
    if sub not in _ICO:
        bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=sub + 1, radius=1.); bm.verts.ensure_lookup_table()
        _ICO[sub] = (np.array([v.co[:] for v in bm.verts]), np.array([[v.index for v in f.verts] for f in bm.faces])); bm.free()
    return _ICO[sub]

def rock(c, r3, seed, sub=2, amp=.16, sq=0.):
    V, F = ico(sub); V = V.copy()
    if sq: V = V / (np.abs(V).max(1, keepdims=True) ** sq)
    d = 1 + amp * kitlib.fbm(V + seed * 7.3, 1.3, 2, seed) + amp * .5 * kitlib.ridge(V + seed, 2.6, 2, seed)
    V = V * d[:, None] * np.asarray(r3, float) + np.asarray(c, float); return V, orient(V, F, c)

# ------------------------------------------------------------------ the four crystal habits (one unit tall, foot at 0)

EMB = ((0, .5), (.3, 1.), (.55, .82), (1, 0))
ROD = ((0, .8), (.88, 1.), (1, 0))
BLK = ((0, .95), (.8, 1.), (1, .7))
PAN = ((0, .85), (.74, 1.), (1, 0))

def crystal(fam, shape, seed):
    rng = np.random.default_rng(seed); P = []
    def ring(n, r0): return [(i * 2 * PI / n + rng.uniform(-.3, .3), r0) for i in range(n)]
    if fam == 'ember':
        def sp(base, d, L, r): P.append(prism(base, np.array(base) + unit(d) * L, r, 5, EMB, turn=rng.uniform(0, 6), jag=.16, rng=rng))
        sp((0, 0, -.05), (.07, -.04, 1), 1.05, .2 if shape != 'spray' else .17)
        for a, r0 in ring({'cluster': 7, 'spray': 3, 'one': 2}[shape], .11):
            le = rng.uniform(.5, .95); sp((math.cos(a) * r0, math.sin(a) * r0, -.04), (math.cos(a) * le, math.sin(a) * le, 1), rng.uniform(.48, .76) * (1 if shape != 'one' else .7), rng.uniform(.10, .15))
        if shape == 'cluster':
            for a, r0 in ring(6, .2): sp((math.cos(a) * r0, math.sin(a) * r0, -.03), (math.cos(a) * 1.4, math.sin(a) * 1.4, 1), rng.uniform(.22, .32), .075)
    elif fam == 'storm':
        def rod(base, d, L, r, br, k=3):
            base = np.array(base, float); d = unit(d); P.append(prism(base, base + d * L, r, 6, ROD, turn=rng.uniform(0, 6)))
            u = unit(np.cross(d, (0, 1, 0) if abs(d[1]) < .9 else (1, 0, 0))); w = np.cross(d, u)
            for t in br:
                for j in range(k):
                    a = j * 2 * PI / k + t * 9.; q = base + d * L * t; e = unit(d * .55 + (u * math.cos(a) + w * math.sin(a)) * .85); l = L * .36 * (1.2 - t)
                    P.append(prism(q, q + e * l, r * .62, 5, ROD, turn=a))
        if shape == 'one': rod((0, 0, -.05), (0, 0, 1), 1.05, .07, (.32, .52, .72))
        elif shape == 'spray':
            rod((0, 0, -.05), (0, 0, 1), 1.05, .065, (.35, .6))
            for a, r0 in ring(2, .06): rod((math.cos(a) * r0, math.sin(a) * r0, -.04), (math.cos(a) * .6, math.sin(a) * .6, 1), .62, .05, (.55,))
        else:
            rod((0, 0, -.05), (0, 0, 1), 1.05, .065, (.26, .45, .64, .8))
            for a, r0 in ring(4, .1): rod((math.cos(a) * r0, math.sin(a) * r0, -.04), (math.cos(a) * .62, math.sin(a) * .62, 1), rng.uniform(.55, .72), .05, (.42, .7), 2)
            for a, r0 in ring(5, .2): rod((math.cos(a) * r0, math.sin(a) * r0, -.03), (math.cos(a) * 1.3, math.sin(a) * 1.3, 1), rng.uniform(.2, .3), .04, ())
    elif fam == 'void':
        def blk(base, d, L, r): P.append(prism(base, np.array(base) + unit(d) * L, r, 4, BLK, turn=rng.uniform(0, 6), cap=True))
        def cube(c, s):
            V, F = box(-np.ones(3) * s, np.ones(3) * s, 0); R = rot('z', rng.uniform(0, 90)) @ rot('x', rng.uniform(0, 90)); P.append((V @ R.T + np.array(c), F, np.full(len(V), .93)))
        blk((0, 0, -.05), (.05, .03, 1), 1.05 if shape != 'spray' else .95, .3 if shape != 'spray' else .25)
        for a, r0 in ring({'cluster': 4, 'spray': 2, 'one': 0}[shape], .2):
            le = rng.uniform(.3, .65); blk((math.cos(a) * r0, math.sin(a) * r0, -.04), (math.cos(a) * le, math.sin(a) * le, 1), rng.uniform(.42, .68), rng.uniform(.16, .22))
        if shape == 'cluster':
            for a, r0 in ring(3, .34): blk((math.cos(a) * r0, math.sin(a) * r0, -.03), (math.cos(a) * .5, math.sin(a) * .5, 1), rng.uniform(.18, .26), .12)
        for i in range({'cluster': 4, 'spray': 2, 'one': 2}[shape]):
            a = rng.uniform(0, 6.28); cube((math.cos(a) * rng.uniform(.38, .5), math.sin(a) * rng.uniform(.38, .5), rng.uniform(.45, .95)), rng.uniform(.045, .08))
    else:
        def pane(base, d, L, r, yaw=0.): P.append(prism(base, np.array(base) + unit(d) * L, r, 6, PAN, flat=.4, wide=(math.cos(yaw), math.sin(yaw), 0)))
        pane((0, 0, -.05), (0, 0, 1), 1.05, .25, rng.uniform(-.15, .15))
        side = {'cluster': ((-.34, .8), (.3, .74), (-.78, .55), (.72, .5)), 'spray': ((-.42, .66), (.5, .56)), 'one': ((.55, .45),)}[shape]
        for le, L in side: pane((le * .2, rng.uniform(-.03, .03), -.04), (le, rng.uniform(-.1, .1), 1), L, .17, rng.uniform(-.3, .3))
        if shape == 'cluster':
            for sy in (-1, 1): pane((rng.uniform(-.1, .1), sy * .1, -.04), (rng.uniform(-.2, .2), sy * .6, 1), .42, .13, PI / 2 + rng.uniform(-.3, .3))
            for i in range(3): pane((rng.uniform(-.3, .3), rng.uniform(-.14, .14), -.03), (rng.uniform(-.9, .9), rng.uniform(-.5, .5), 1), .24, .08, rng.uniform(0, 3))
    return P

# ------------------------------------------------------------------ one kind of object

class Group:
    def __init__(s, name, show, pivot, mover, shut, open_, variant, ground):
        s.name = name; s.show = show; s.pivot = np.array(pivot, float); s.mover = mover; s.shut = shut; s.open = open_; s.variant = variant; s.ground = ground; s.pieces = []; s.part = None; s.res = None

class O:
    def __init__(s, kind):
        s.kind = kind; s.fam = -1; s.size = (1, 1, 1); s.groups = []; s.keys = []; s.solids = []; s.fars = []; s.stage = None; s.rng = np.random.default_rng(KINDS.index(kind) * 31 + 7); s.cur = None
    def g(s, name, show='both', pivot=(0, 0, 0), mover=False, shut=None, open=None, variant=-1, ground=True):
        s.cur = Group(name, show, pivot, mover, shut, open, variant, ground); s.groups.append(s.cur); return s.cur
    def add(s, V, F, slot, free=None):
        if free is None and slot in ('crystal', 'ice'):
            z = V[:, 2]; free = .75 + .25 * (z - z.min()) / max(z.max() - z.min(), 1e-6)
        s.cur.pieces.append((np.asarray(V, float), np.asarray(F, int), slot, free))
    def bx(s, lo, hi, slot='stone', b=.035, R=None, about=None, j=True):
        V, F = box(lo, hi, b); c = V.mean(0)
        if j and slot in ('stone', 'rock'): V = (V - c) @ (np.eye(3) + np.cross(np.eye(3), s.rng.normal(0, .007, 3))).T + c
        if R is not None: a = c if about is None else np.asarray(about, float); V = (V - a) @ np.asarray(R).T + a
        s.add(V, F, slot)
    def pr(s, a, b, r, n=5, prof=EMB, slot='crystal', **kw): V, F, fr = prism(a, b, r, n, prof, **kw); s.add(V, F, slot, fr)
    def la(s, c, prof, seg=10, slot='stone', sq=0., turn=0., R=None):
        V, F = lathe((0, 0, 0), prof, seg, sq, turn)
        if R is not None: V = V @ np.asarray(R).T
        s.add(V + np.asarray(c, float), F, slot)
    def tu(s, path, r, seg=5, slot='gild'): V, F = tube(path, r, seg); s.add(V, F, slot)
    def to(s, c, R, r, slot='gild', axis='y', seg=12, sides=5, **kw): V, F = torus(c, R, r, axis, seg, sides, **kw); s.add(V, F, slot)
    def ro(s, c, r3, seed, slot='rock', sub=2, amp=.16, sq=0.): V, F = rock(c, r3, seed, sub, amp, sq); s.add(V, F, slot)
    def ex(s, poly, y0, y1, slot='stone'): V, F = extrude(poly, y0, y1); s.add(V, F, slot)
    def key(s, shape, p, sc=1., r=None, fam=-1, lit=True):
        s.keys.append(dict(group=len(s.groups) - 1, shape=shape, p=np.array(p, float) - s.cur.pivot, s=(sc, sc, sc) if np.isscalar(sc) else tuple(sc), r=r, fam=fam, lit=lit))
    def sol(s, lo, hi, st='both'): s.solids.append((np.minimum(lo, hi).astype(float), np.maximum(lo, hi).astype(float), st))
    def far(s, lo, hi, col, st='both', taper=1.): s.fars.append((np.minimum(lo, hi).astype(float), np.maximum(lo, hi).astype(float), col, st, taper))
    def sf(s, lo, hi, col='stone', st='both'): s.sol(lo, hi, st); s.far(lo, hi, col, st)

E, S, V_, G_ = 0, 1, 2, 3

def GlassDoor(o):
    o.fam = E; o.size = (4.6, 6.7, 1.0); o.g('Body')
    for sx in (-1, 1):
        for i, (z0, z1) in enumerate(((0, 1.25), (1.25, 2.45), (2.45, 3.6))): o.bx((sx * 1.5, -.4 + .03 * i, z0), (sx * 2.08, .4 - .03 * i, z1), b=.05)
    o.bx((-2.3, -.46, 3.6), (2.3, .46, 4.0), b=.06); o.ex([(-2.2, 4.0), (2.2, 4.0), (.3, 5.3), (-.3, 5.3)], -.42, .42); o.bx((-2.1, -.5, 0), (2.1, .5, .12))
    o.key('spray', (0, 0, 5.25), 1.45); o.key('one', (-1.8, .42, .1), 1.0, ('xz', 28, 205)); o.key('one', (1.8, .42, .1), 1.0, ('xz', 28, 155))
    o.g('Slab', 'shut'); xs = [-1.5, -.62, .28, .95, 1.5]
    for i in range(4): o.bx((xs[i], -.13 + .03 * (i % 2), .12), (xs[i + 1], .13 + .02 * (i % 3), 3.6), 'ice', b=.06)
    o.g('Sill', 'open')
    for i in range(9): x = -1.36 + i * .34; h = .14 + .18 * ((i * 7) % 5) / 4; o.pr((x, 0, .08), (x + .05 * ((i % 3) - 1), .04 * ((i % 2) * 2 - 1), .1 + h), .14, turn=i * 1.3)
    for sx in (-1, 1): o.sf((sx * 1.5, -.4, 0), (sx * 2.08, .4, 3.6))
    o.sol((-2.3, -.46, 3.6), (2.3, .46, 4.6)); o.far((-2.3, -.46, 3.6), (2.3, .46, 5.3), 'stone', taper=.15); o.sf((-1.5, -.13, 0), (1.5, .13, 3.6), 'ice', 'shut'); o.far((-.5, -.3, 5.2), (.5, .3, 6.7), 'crystal', taper=.1)

def ColdBrazier(o):
    o.fam = E; o.size = (1.4, 2.6, 1.4); o.g('Body')
    o.la((0, 0, 0), [(.62, 0), (.62, .16), (.5, .2), (.5, .32), (.2, .42), (.15, .9), (.22, 1.0), (.001, 1.0)], 8, sq=.5, turn=PI / 8)
    o.la((0, 0, 0), [(.2, .98), (.3, 1.02), (.56, 1.22), (.68, 1.42), (.7, 1.5), (.62, 1.5), (.5, 1.3), (.001, 1.2)], 10, 'gild')
    for i in range(3):
        a = i * 2 * PI / 3 + .5; c, q = math.cos(a), math.sin(a); o.tu([(c * .5, q * .5, .3), (c * .62, q * .62, .7), (c * .46, q * .46, 1.0), (c * .6, q * .6, 1.3)], .035, 4)
    o.key('spray', (0, 0, 1.22), .62)
    o.g('Flame', 'open', pivot=(0, 0, 1.22)); o.key('cluster', (0, 0, 1.22), 1.3)
    o.sol((-.5, -.5, 0), (.5, .5, 1.5)); o.far((-.5, -.5, 0), (.5, .5, .3), 'stone'); o.far((-.17, -.17, .3), (.17, .17, 1.0), 'stone'); o.far((-.6, -.6, 1.0), (.6, .6, 1.5), 'gild')
    o.far((-.4, -.4, 1.4), (.4, .4, 2.6), 'crystal', 'open', .1); o.far((-.2, -.2, 1.4), (.2, .2, 1.7), 'crystal', 'shut', .3)

def IcePlug(o):
    o.fam = E; o.size = (3.4, 3.0, 3.4); o.g('Body')
    for i in range(6):
        a = i * PI / 3 + .2; c, q = math.cos(a), math.sin(a); o.bx((-.55, 1.15, 0), (.55, 1.75, .14), R=rot('z', math.degrees(a)), about=(0, 0, 0))
    o.to((0, 0, .16), 1.5, .07, 'gild', 'z', 12, 4)
    for i in range(4): a = i * PI / 2 + PI / 4; o.key('one', (math.cos(a) * 1.5, math.sin(a) * 1.5, .12), 1.2, ('xz', 24, math.degrees(a) - 90))
    o.g('Ice', 'shut'); o.ro((0, 0, 1.05), (1.1, 1.0, 1.08), 3, 'ice', 2, .08, .8)
    for x, y, h, le in ((-.3, .1, 3.0, -.2), (.45, -.2, 2.7, .3), (.1, .5, 2.5, .1)): o.pr((x, y, 1.6), (x + le, y, h), .34, 6, PAN, 'ice', flat=.5)
    for i in range(5): a = i * 1.3 + .4; o.pr((math.cos(a) * .7, math.sin(a) * .7, .05), (math.cos(a) * 1.25, math.sin(a) * 1.25, .75 + .1 * i), .3, 6, PAN, 'ice')
    o.sf((-1.1, -1.0, 0), (1.1, 1.0, 2.1), 'ice', 'shut'); o.far((-1.7, -1.7, 0), (1.7, 1.7, .14), 'stone')
    for sx, sy in ((1, 1), (-1, -1)): o.far((sx * 1.3 - .25, sy * 1.3 - .25, .1), (sx * 1.3 + .25, sy * 1.3 + .25, 1.35), 'crystal', taper=.1)

def ThornHedge(o):
    o.fam = E; o.size = (4.4, 2.4, 1.2); o.g('Body'); r = o.rng
    for i in range(4): o.bx((-2.1 + i * 1.05, -.55, 0), (-1.08 + i * 1.05, .55, .2))
    o.key('spray', (-2.05, 0, .18), .62, ('xz', 12, 90)); o.key('spray', (2.05, 0, .18), .62, ('xz', 12, -90))
    o.g('Hedge', 'shut')
    for i in range(9):
        x0 = -1.85 + i * .46; ph = i * 1.7; pts = []
        for t in np.linspace(0, 1, 7): pts.append((x0 + .5 * math.sin(ph + t * 4.2) * (.3 + t), .32 * math.cos(ph * 1.3 + t * 5.), .15 + t * (1.75 + .4 * math.sin(i * 2.3))))
        pts = np.array(pts); o.tu(pts, np.linspace(.085, .03, 7), 4)
        for k in range(1, 6):
            p = pts[k]; d = unit(r.normal(0, 1, 3) * (1, 1, .5)); o.pr(p, p + d * r.uniform(.22, .38), .05, 3, ((0, 1.), (1, 0)))
    o.g('Stubs', 'open')
    for i in range(9):
        x0 = -1.85 + i * .46; o.tu([(x0, .1 * math.cos(i * 2.2), .12), (x0 + .08 * math.sin(i), .12 * math.cos(i * 2.2), .34 + .12 * (i % 3))], (.085, .06), 4)
        o.pr((x0 + .05, .1 * math.cos(i * 2.2), .3), (x0 + .1 * math.sin(i * 3.), .1, .62 + .1 * (i % 2)), .075, 4, EMB)
    o.sf((-1.95, -.45, .2), (1.95, .45, 2.2), 'gild', 'shut'); o.far((-2.1, -.55, 0), (2.1, .55, .2), 'stone')
    for sx in (-1, 1): o.far((sx * 2.05 - .2, -.2, .2), (sx * 2.05 + .2, .2, .85), 'crystal', taper=.1)
    o.far((-1.9, -.2, .2), (1.9, .2, .55), 'gild', 'open')

def WaxSeal(o):
    o.fam = E; o.size = (1.7, 2.7, .9); o.g('Body')
    o.bx((-.8, -.42, 0), (.8, .42, .55), b=.05); o.bx((-.72, -.4, .55), (.72, -.22, 2.0)); o.bx((-.72, -.22, .55), (-.5, .36, 2.0)); o.bx((.5, -.22, .55), (.72, .36, 2.0))
    o.ex([(-.86, 1.98), (.86, 1.98), (.86, 2.12), (0, 2.62), (-.86, 2.12)], -.42, .4)
    o.la((0, .02, .55), [(.14, 0), (.24, .1), (.28, .45), (.16, .7), (.2, .82), (.001, .82)], 8, 'gild')
    o.key('one', (0, 0, 2.55), .75)
    o.g('Seal', 'shut', pivot=(0, .36, 1.25))
    o.la((0, .36, 1.25), [(.001, -.07), (.6, -.07), (.66, 0), (.6, .07), (.3, .13), (.001, .13)], 9, 'crystal', R=rot('x', -90))
    for i in range(5): x = -.42 + i * .21; o.pr((x, .4, 1.0 - .1 * abs(i - 2)), (x + .02, .42, .62 - .12 * ((i * 3) % 4) / 3 - .1 * abs(i - 2)), .09, 5, EMB)
    o.pr((0, .44, 1.25), (0, .78, 1.3), .2, 5, EMB)
    o.g('Drips', 'open')
    for i in range(4): x = -.36 + i * .24; o.pr((x, .34, .5), (x, .44, .78 + .1 * (i % 2)), .1, 5, EMB)
    o.sol((-.8, -.42, 0), (.8, .42, 2.1)); o.far((-.8, -.42, 0), (.8, .42, 2.0), 'stone'); o.far((-.86, -.42, 2.0), (.86, .4, 2.6), 'stone', taper=.05)
    o.far((-.5, .36, .75), (.5, .5, 1.75), 'crystal', 'shut'); o.far((-.3, .3, .5), (.3, .46, .8), 'crystal', 'open')

def DeadLift(o):
    o.fam = S; o.size = (4.4, 2.6, 4.4); o.g('Body')
    for sx in (-1, 1):
        for sy in (-1, 1): o.bx((sx * 1.75, sy * 1.75, 0), (sx * 2.25, sy * 2.25, .22), b=.05)
    o.la((0, 0, 0), [(.5, 0), (.5, .12), (.34, .16), (.34, .26), (.001, .26)], 8, 'gild')
    o.g('Lift', mover=True, pivot=(0, 0, .05), open=dict(p=(0, 0, .5)), ground=False)
    for sx in (-1, 1):
        for sy in (-1, 1):
            o.bx((sx * .01, sy * .01, .05), (sx * 2.0, sy * 2.0, .35), b=.04)
            o.tu([(sx * 1.88, sy * 1.88, .35), (sx * 1.88, sy * 1.88, 1.25)], .07, 5); o.la((sx * 1.88, sy * 1.88, 1.2), [(.07, 0), (.16, .06), (.16, .14), (.09, .2), (.001, .2)], 6, 'gild')
            o.key('one', (sx * 1.88, sy * 1.88, 1.38), .9)
    for a in range(4): o.bx((-2.04, 1.96, .1), (2.04, 2.06, .3), 'gild', b=.02, R=rot('z', a * 90), about=(0, 0, .2))
    o.sol((-2, -2, 0), (2, 2, .35), 'shut'); o.sol((-2, -2, .5), (2, 2, .85), 'open'); o.far((-2, -2, .05), (2, 2, .35), 'stone', 'shut'); o.far((-2, -2, .5), (2, 2, .85), 'stone', 'open')
    for sx, sy in ((1, 1), (-1, 1), (1, -1), (-1, -1)): o.far((sx * 1.88 - .1, sy * 1.88 - .1, .35), (sx * 1.88 + .1, sy * 1.88 + .1, 2.3), 'crystal', taper=.3)

def DeadGate(o):
    o.fam = S; o.size = (5.4, 6.6, 1.0); o.g('Body')
    for sx in (-1, 1):
        for i, (z0, z1) in enumerate(((0, 1.1), (1.1, 2.2), (2.2, 3.2), (3.2, 4.2))): o.bx((sx * 1.72, -.42 + .02 * i, z0), (sx * 2.45, .42 - .02 * i, z1), b=.05)
        o.bx((sx * 1.3, -.3, 4.75), (sx * 1.62, .3, 5.6), b=.04); o.la((sx * 1.2, 0, 5.2), [(.001, 0), (.46, 0), (.46, .08), (.001, .08)], 10, 'gild', R=rot('y', 90))
    o.bx((-2.7, -.5, 4.2), (2.7, -.12, 4.75), b=.06); o.bx((-2.7, .12, 4.2), (2.7, .5, 4.75), b=.06)
    o.tu([(-1.35, 0, 5.2), (1.35, 0, 5.2)], .26, 8); o.key('spray', (0, 0, 5.42), 1.15)
    o.g('Gate', mover=True, open=dict(p=(0, 0, 2.9)), ground=False)
    for i in range(7): x = -1.5 + i * .5; o.bx((x - .05, -.05, .25), (x + .05, .05, 3.7), 'gild', b=.015); o.pr((x, 0, .27), (x, 0, 0), .07, 4, ((0, 1.), (1, 0)), 'gild')
    for z in (.7, 1.9, 3.1): o.bx((-1.66, -.07, z - .06), (1.66, .07, z + .06), 'gild', b=.015)
    for sx in (-1, 1): o.sf((sx * 1.72, -.42, 0), (sx * 2.45, .42, 4.2))
    o.sf((-2.7, -.5, 4.2), (2.7, .5, 4.75)); o.sol((-1.66, -.07, 0), (1.66, .07, 3.7), 'shut'); o.far((-1.6, -.05, 0), (1.6, .05, 3.7), 'gild', 'shut'); o.far((-1.6, -.05, 2.9), (1.6, .05, 6.6), 'gild', 'open')
    o.far((-.25, -.25, 5.4), (.25, .25, 6.55), 'crystal', taper=.2)

def DeadBeacon(o):
    o.fam = S; o.size = (1.9, 7.6, 1.9); o.g('Body')
    o.la((0, 0, 0), [(.9, 0), (.9, .28), (.62, .34), (.62, .7), (.3, .82), (.001, .82)], 8, sq=.4, turn=PI / 8)
    o.tu([(0, 0, .8), (0, 0, 3.2), (0, 0, 5.7)], (.15, .11, .08), 6)
    o.bx((-.8, -.05, 4.5), (.8, .05, 4.62), 'gild', b=.02)
    for sx in (-1, 1): o.tu([(sx * .74, 0, 4.5), (sx * .74, 0, 4.1)], .03, 4); o.la((sx * .74, 0, 3.9), [(.001, 0), (.1, .06), (.1, .2), (.001, .22)], 5, 'gild')
    o.la((0, 0, 5.6), [(.1, 0), (.34, .1), (.36, .18), (.001, .18)], 8, 'gild')
    for i in range(4):
        a = i * PI / 2 + PI / 4; c, q = math.cos(a), math.sin(a); o.tu([(c * .32, q * .32, 5.75), (c * .44, q * .44, 6.3), (c * .3, q * .3, 6.85), (0, 0, 7.15)], .03, 4)
    o.la((0, 0, 7.1), [(.07, 0), (.11, .08), (.03, .2), (.08, .28), (.001, .42)], 6, 'gild')
    o.key('cluster', (0, 0, 5.78), .95)
    o.sol((-.62, -.62, 0), (.62, .62, .8)); o.sol((-.15, -.15, .8), (.15, .15, 5.7)); o.far((-.75, -.75, 0), (.75, .75, .75), 'stone'); o.far((-.12, -.12, .75), (.12, .12, 5.7), 'gild')
    o.far((-.8, -.05, 4.5), (.8, .05, 4.62), 'gild'); o.far((-.4, -.4, 5.7), (.4, .4, 7.4), 'crystal', taper=.25)

def ChainPosts(o):
    o.fam = S; o.size = (5.2, 2.9, .8); o.g('Body')
    hs = (1.45, 1.9, 1.45); xs = (-2.2, 0, 2.2)
    for x, h in zip(xs, hs):
        o.la((x, 0, 0), [(.36, 0), (.36, .2), (.24, .26), (.19, h), (.001, h)], 4, sq=0., turn=PI / 4)
        o.la((x, 0, h), [(.2, 0), (.27, .05), (.27, .14), (.14, .2), (.001, .2)], 6, 'gild'); o.to((x, 0, h - .25), .24, .03, 'gild', 'z', 6, 4)
        o.key('one', (x, 0, h + .16), .82)
    for i in range(2):
        a, b = np.array((xs[i] + .22, 0, hs[i] - .28)), np.array((xs[i + 1] - .22, 0, hs[i + 1] - .28))
        o.tu([a + (b - a) * t - np.array((0, 0, .55)) * math.sin(PI * t) for t in np.linspace(0, 1, 7)], .04, 4)
    for x, h in zip(xs, hs): o.sol((x - .26, -.26, 0), (x + .26, .26, h)); o.far((x - .22, -.22, 0), (x + .22, .22, h), 'stone');
    for x, h in zip(xs, hs): o.far((x - .1, -.1, h), (x + .1, .1, h + 1.0), 'crystal', taper=.3) if x >= 0 else None

def DeadPump(o):
    o.fam = S; o.size = (3.6, 3.9, 3.2); o.stage = 'hole'; o.g('Body')
    for i in range(10): o.bx((-.44, 1.1, 0), (.44, 1.55, .45), b=.05, R=rot('z', i * 36), about=(0, 0, 0))
    V, F = lathe((0, 0, 0), [(1.12, .44), (1.12, -1.7), (.001, -1.7)], 10, turn=PI / 10); o.add(V, F[:, ::-1], 'stone')
    for sx in (-1, 1): o.tu([(sx * 1.6, 0, 0), (sx * 1.6, 0, 1.4), (sx * 1.2, 0, 2.5)], (.1, .09, .08), 5)
    o.tu([(-1.3, 0, 2.5), (1.3, 0, 2.5)], .07, 5); o.tu([(0, 0, 2.5), (0, 0, -1.6)], .1, 6)
    o.to((.75, 0, 2.5), .62, .05, 'gild', 'x', 12, 4)
    for i in range(4): a = i * PI / 4; o.tu([(.75, math.cos(a) * .6, 2.5 + math.sin(a) * .6), (.75, -math.cos(a) * .6, 2.5 - math.sin(a) * .6)], .025, 3)
    o.la((0, 0, 2.5), [(.12, 0), (.24, .08), (.24, .26), (.1, .34), (.001, .34)], 6, 'gild'); o.key('spray', (0, 0, 2.8), .95)
    o.g('Water', mover=True, pivot=(0, 0, .3), open=dict(p=(0, 0, -2.05)), ground=False)
    V, F = lathe((0, 0, .3), [(1.11, -.3), (1.11, 0), (.8, .02), (.45, -.01), (.001, .02)], 10, turn=PI / 10); o.add(V, F, 'crystal', np.full(len(V), .82))
    for i in range(4): a = i * PI / 2 + PI / 4; o.sol((math.cos(a) * 1.3 - .45, math.sin(a) * 1.3 - .45, 0), (math.cos(a) * 1.3 + .45, math.sin(a) * 1.3 + .45, .45))
    o.sol((-1.1, -1.1, 0), (1.1, 1.1, .3), 'shut')
    o.far((-1.5, -1.5, 0), (1.5, 1.5, .45), 'stone'); o.far((-1.05, -1.05, .2), (1.05, 1.05, .47), 'crystal', 'shut'); o.far((-1.6, -.08, 2.42), (1.6, .08, 2.58), 'gild')
    o.far((-.09, -.09, .45), (.09, .09, 2.5), 'gild'); o.far((-.25, -.25, 2.7), (.25, .25, 3.85), 'crystal', taper=.2)

def CrackedWall(o):
    o.fam = V_; o.size = (5.4, 3.8, 1.0); o.g('Body')
    for sx, top in ((-1, (0, 1.3, 2.7, 4.2)), (1, (0, 1.2, 2.1, 2.6))):
        for i in range(3): o.bx((sx * 2.0, -.48 + .02 * i, top[i]), (sx * 2.7, .48 - .02 * i, top[i + 1]), b=.06)
    o.key('one', (-2.35, 0, 4.15), .8); o.key('one', (2.35, .1, 2.55), .55, ('xz', 20, -60))
    o.g('Wall', 'shut', pivot=(0, 0, 1.6)); rows = ((0, 1.05), (1.05, 2.15), (2.15, 3.2)); cuts = ((-2, -.9, .35, 1.2, 2), (-2, -1.3, -.15, .9, 2), (-2, -.6, .45))
    for (z0, z1), cs in zip(rows, cuts):
        for a, b in zip(cs, cs[1:]): o.bx((a + .01, -.34 + .06 * o.rng.random(), z0 + .01), (b - .01, .34, z1 - .01), b=.05)
    for p, q, r_ in (((.3, .3, .3), (.7, .75, .9), .2), ((-.2, .3, 1.2), (-.6, .8, 1.5), .22), ((.15, .3, 1.75), (.5, .85, 2.25), .2), ((.85, .0, 2.0), (1.0, .1, 3.5), .34), ((-.2, .3, 2.2), (-.75, .7, 2.3), .14)):
        o.pr(p, q, r_, 4, BLK, cap=True)
    o.key('spray', (.1, .36, 1.55), 1.0, ('xz', -62, 12))
    o.g('Rubble', 'open', pivot=(0, -1.2, 0))
    for i in range(7): a = i * 1.9; x = -1.6 + i * .52; y = -.9 - .75 * ((i * 5) % 3); o.bx((x - .4, y - .3, 0), (x + .4, y + .3, .3 + .1 * (i % 3)), b=.05, R=rot('z', a * 40) @ rot('x', 8 * (i % 3)))
    for sx, h in ((-1, 4.2), (1, 2.6)): o.sf((sx * 2.0, -.48, 0), (sx * 2.7, .48, h))
    o.sf((-2, -.34, 0), (2, .34, 3.2), 'stone', 'shut'); o.far((-.25, .3, .5), (.45, .6, 2.9), 'crystal', 'shut'); o.far((-1.8, -2.6, 0), (1.8, -.6, .3), 'stone', 'open'); o.far((-2.55, -.2, 4.2), (-2.15, .2, 4.95), 'crystal')

def PullSlab(o):
    o.fam = V_; o.size = (5.0, 2.3, 5.0); o.stage = 'pit'
    o.g('Slab', mover=True, shut=dict(p=(0, 0, -.3), r=('x', 5)), ground=False)
    for sx in (-1, 1):
        for sy in (-1, 1):
            o.bx((sx * .01, sy * .01, -.6), (sx * 2.5, sy * 2.5, 0), b=.05)
            o.bx((sx * 2.12, sy * 2.12, -.66), (sx * 2.56, sy * 2.56, .32), 'gild', b=.04)
    o.to((0, 2.56, -.3), .22, .045, 'gild', 'y', 8, 4)
    o.key('cluster', (0, 0, -.55), 1.55, ('x', 180)); o.key('one', (1.4, .9, -.55), .9, ('xz', 160, 40)); o.key('one', (-1.3, -1.1, -.55), .8, ('xz', 200, 10))
    o.sf((-2.5, -2.5, -.6), (2.5, 2.5, 0)); o.far((-.45, -.45, -2.1), (.45, .45, -.6), 'crystal', taper=.45)
    for sx, sy in ((1, 1), (-1, -1), (1, -1)): o.far((sx * 2.34 - .2, sy * 2.34 - .2, 0), (sx * 2.34 + .2, sy * 2.34 + .2, .32), 'gild')

def Keystone(o):
    o.fam = V_; o.size = (5.8, 7.9, 9.6); o.g('Body')
    for sx in (-1, 1): o.bx((sx * 2.0, -.55, 0), (sx * 2.85, .55, 1.2), b=.07)
    o.key('one', (-2.4, .3, 1.1), 1.0, ('xz', 16, 200)); o.key('one', (2.4, .3, 1.1), .8, ('xz', 20, 150))
    o.g('Arch', 'shut', pivot=(0, 0, 4.5))
    for sx in (-1, 1):
        for i, (z0, z1) in enumerate(((1.2, 2.5), (2.5, 3.8), (3.8, 5.0))): o.bx((sx * 2.05, -.5 + .02 * i, z0), (sx * 2.8, .5 - .02 * i, z1), b=.06)
    for i in range(10):
        if i in (4, 5): continue
        a = 9 + i * 18; o.bx((2.02, -.46, -.36), (2.78, .46, .36), b=.05, R=rot('y', -a), about=(0, 0, 0)); o.cur.pieces[-1] = (o.cur.pieces[-1][0] + (0, 0, 5.0), ) + o.cur.pieces[-1][1:]
    o.g('Keystone', 'shut', pivot=(0, 0, 7.2), mover=True, shut=dict(p=(0, 0, -.28), r=('y', 7)), ground=False)
    o.ex([(-.5, 7.8), (.5, 7.8), (.36, 6.98), (-.36, 6.98)], -.5, .5); o.key('spray', (0, .1, 7.0), .8, ('x', 180)); o.key('one', (.1, 0, 7.75), .5)
    o.g('Ramp', 'open', pivot=(0, 0, 0))
    for i in range(9):
        y = 4.3 - i * 1.07; z = .35 + i * .7; o.bx((-1.6, y - .75, z - .28), (1.6, y + .75, z + .28), b=.06, R=rot('x', -33 + 3 * ((i * 7) % 3 - 1)) @ rot('z', 3 * ((i * 5) % 3 - 1)))
    for y, h in ((-.6, 2.6), (-2.6, 4.0), (-4.2, 5.2)): o.bx((-1.3, y - .5, 0), (1.3, y + .5, h), b=.07)
    for sx in (-1, 1): o.sol((sx * 2.0, -.55, 0), (sx * 2.85, .55, 1.2)); o.sol((sx * 2.05, -.5, 1.2), (sx * 2.8, .5, 5.0), 'shut'); o.far((sx * 2.0, -.55, 0), (sx * 2.85, .55, 5.0), 'stone', 'shut'); o.far((sx * 2.0, -.55, 0), (sx * 2.85, .55, 1.2), 'stone', 'open')
    o.sf((-2.4, -.46, 6.2), (2.4, .46, 7.7), 'stone', 'shut'); o.far((-.3, -.3, 6.1), (.3, .3, 6.95), 'crystal', 'shut')
    for i in range(9): y = 4.3 - i * 1.07; z = .35 + i * .7; o.sol((-1.6, y - .6, max(0, z - .9)), (1.6, y + .6, z + .25), 'open')
    for i in range(3): y = 3.2 - i * 3.2; o.far((-1.6, y - 1.6, 0), (1.6, y + 1.6, 1.4 + i * 2.1), 'stone', 'open')

def HollowBoulder(o):
    o.fam = V_; o.size = (3.2, 2.6, 2.8)
    o.g('Boulder', 'shut', pivot=(0, 0, 1.0)); o.ro((0, 0, 1.0), (1.45, 1.25, 1.12), 11, 'rock', 2, .2)
    for p, q, r_ in (((.5, .8, 1.1), (.9, 1.5, 1.5), .26), ((-.9, .5, 1.2), (-1.7, .8, 1.5), .24), ((.2, .2, 1.8), (.35, .3, 2.55), .28), ((-.4, .9, .5), (-.6, 1.5, .6), .2), ((1.1, -.2, 1.2), (1.75, -.3, 1.6), .22)):
        o.pr(p, q, r_, 4, BLK, cap=True)
    o.key('spray', (-.25, .35, 1.85), 1.05, ('xz', 18, 160))
    o.g('Chunks', 'open')
    for i in range(6):
        a = i * 1.05 + .3; d = 1.45 + .25 * (i % 2); o.ro((math.cos(a) * d, math.sin(a) * d, .22), (.5 - .06 * (i % 3), .42, .3), 20 + i, 'rock', 1, .22)
    o.key('one', (math.cos(.3) * 1.45, math.sin(.3) * 1.45 + .1, .3), .5, ('xz', 35, 100)); o.key('one', (-1.3, .9, .25), .42, ('xz', 30, 230))
    o.sf((-1.3, -1.1, 0), (1.3, 1.1, 2.0), 'rock', 'shut'); o.far((.1, .1, 1.9), (.55, .5, 2.55), 'crystal', 'shut'); o.far((.5, .9, 1.0), (1.0, 1.5, 1.5), 'crystal', 'shut')
    for i in range(3): a = i * 2.1 + .3; o.far((math.cos(a) * 1.5 - .45, math.sin(a) * 1.5 - .4, 0), (math.cos(a) * 1.5 + .45, math.sin(a) * 1.5 + .4, .5), 'rock', 'open')

def AnchorRing(o):
    o.fam = V_; o.size = (1.4, 2.9, 1.7); o.stage = 'wall'; o.g('Body')
    o.bx((-.62, 0, 0), (.62, .2, 2.0), b=.05); o.bx((-.34, .2, .1), (.34, .6, .6)); o.bx((-.4, .2, .6), (.4, 1.0, 1.02)); o.bx((-.46, .2, 1.02), (.46, 1.4, 1.36), b=.05)
    o.tu([(0, 1.12, 1.05), (0, 1.12, .78)], .06, 5); o.to((0, 1.12, .72), .1, .035, 'gild', 'x', 8, 4)
    o.key('spray', (0, .75, 1.34), .75); o.key('one', (.3, 1.2, 1.34), .4, ('xz', 25, -140))
    o.g('Ring', mover=True, pivot=(0, 1.12, .66), open=dict(r=('x', -62)), ground=False); o.to((0, 1.12, .0), .62, .075, 'gild', 'y', 14, 5)
    o.sf((-.46, 0, 0), (.46, 1.4, 1.36)); o.far((-.62, 0, 0), (.62, .2, 2.0), 'stone'); o.far((-.66, 1.06, -.66), (.66, 1.18, .66), 'gild'); o.far((-.2, .55, 1.36), (.2, .95, 2.1), 'crystal', taper=.6)

def BridgeSeed(o):
    o.fam = G_; o.size = (2.8, 1.8, 1.4); o.stage = 'edge'; o.g('Body')
    o.bx((-1.35, -1.3, -.6), (1.35, 0, 0), b=.06)
    for sx in (-1, 1): o.bx((sx * .95, -.75, 0), (sx * 1.35, -.2, .85), b=.05); o.la((sx * 1.15, -.47, .85), [(.2, 0), (.26, .05), (.26, .13), (.001, .26)], 6, 'gild')
    for i in range(3): a = i * 2 * PI / 3 + PI / 2; c, q = math.cos(a), math.sin(a); o.tu([(c * .5, -.55 + q * .4, 0), (c * .6, -.55 + q * .5, .45), (c * .3, -.55 + q * .26, .95)], (.06, .05, .025), 4)
    o.g('Bud', 'shut', pivot=(0, -.55, .05)); o.key('spray', (0, -.55, .05), 1.15); o.key('one', (.12, -.4, .05), .6, ('xz', 14, 200))
    o.g('Bloom', 'open', pivot=(0, -.55, .05)); o.key('cluster', (0, -.55, .05), 1.5)
    o.g('Bridge', 'open', mover=True, shut=dict(s=(1, .02, 1)), ground=False)
    for i in range(12):
        y0 = i * 1.0; w = 1.2 - .08 * ((i * 5) % 3); sk = .12 * ((i % 2) * 2 - 1)
        o.ex([(-w, -.14), (w, -.14), (w + .05, 0), (-w - .05, 0)], y0 + .02, y0 + .98, 'crystal'); V = o.cur.pieces[-1][0]; V[:, 1] += V[:, 0] * sk; o.cur.pieces[-1] = (V,) + o.cur.pieces[-1][1:3] + (np.full(len(V), .86),)
    for i in range(6):
        y = 1.0 + i * 2.0
        for sx in (-1, 1): o.pr((sx * 1.18, y, -.1), (sx * (1.5 + .1 * (i % 2)), y + .25, .75 + .2 * ((i * 3) % 2)), .34, 6, PAN, flat=.3, wide=(0, 1, 0))
    for sx in (-1, 0, 1): o.pr((sx * .7, .1, -.12), (sx * .7, 11.9, -.12), .13, 4, ((0, .3), (.5, 1.), (1, .3)), cap=True)
    o.sf((-1.35, -1.3, -.6), (1.35, 0, 0)); o.sol((-1.2, 0, -.14), (1.2, 12, 0), 'open'); o.far((-1.2, 0, -.14), (1.2, 12, 0), 'crystal', 'open')
    for sx in (-1, 1): o.sol((sx * .95, -.75, 0), (sx * 1.35, -.2, .85))
    o.far((-.3, -.85, 0), (.3, -.25, 1.2), 'crystal', 'shut', .2); o.far((-.5, -1.05, 0), (.5, -.05, 1.55), 'crystal', 'open', .15); o.far((.95, -.75, 0), (1.35, -.2, 1.1), 'stone'); o.far((-1.35, -.75, 0), (-.95, -.2, 1.1), 'stone')

def Prism(o):
    o.fam = G_; o.size = (1.3, 3.1, 1.1); o.g('Body')
    o.bx((-.52, -.52, 0), (.52, .52, .24), b=.05); o.la((0, 0, .24), [(.3, 0), (.23, .9), (.001, .9)], 4, turn=PI / 4); o.bx((-.38, -.38, 1.14), (.38, .38, 1.3), b=.04)
    o.g('Head', mover=True, pivot=(0, 0, 1.3), open=dict(r=('z', 45)), ground=False)
    o.la((0, 0, 1.3), [(.3, 0), (.3, .06), (.001, .06)], 8, 'gild')
    for sx in (-1, 1): o.tu([(sx * .2, 0, 1.34), (sx * .56, 0, 1.5), (sx * .6, 0, 2.0), (sx * .5, 0, 2.5), (sx * .12, 0, 2.62)], .045, 5)
    o.la((0, 0, 1.44), [(.001, 0), (.3, 0), (.34, .05), (.001, .08)], 6, 'gild'); o.la((0, 0, 2.5), [(.001, 0), (.32, .02), (.26, .1), (.08, .16), (.001, .3)], 6, 'gild')
    V, F, fr = prism((0, 0, 1.5), (0, 0, 2.52), .42, 3, ((0, 1.), (1, 1.)), turn=PI / 2, cap=True); o.add(V, F, 'crystal', .86 + .12 * (V[:, 2] - 1.5))
    o.key('one', (0, 0, 2.74), .4)
    o.sol((-.52, -.52, 0), (.52, .52, 1.3)); o.sol((-.6, -.45, 1.3), (.6, .45, 2.8)); o.far((-.5, -.5, 0), (.5, .5, .24), 'stone'); o.far((-.26, -.26, .24), (.26, .26, 1.3), 'stone')
    o.far((-.36, -.3, 1.5), (.36, .3, 2.5), 'crystal'); o.far((-.64, -.05, 1.4), (-.54, .05, 2.5), 'gild'); o.far((.54, -.05, 1.4), (.64, .05, 2.5), 'gild')

def BeamLock(o):
    o.fam = G_; o.size = (2.9, 2.5, .8); o.g('Body')
    for sx in (-1, 1): o.bx((sx * .7, -.3, 0), (sx * 1.1, .3, .7), b=.05)
    o.bx((-1.25, -.34, .7), (1.25, .34, .9), b=.04)
    top = [(1.4 * math.cos(t), 1.65 + .78 * math.sin(t)) for t in np.linspace(0, PI, 9)]; bot = [(1.4 * math.cos(t), 1.65 + .78 * math.sin(t)) for t in np.linspace(PI, 2 * PI, 9)[1:-1]]
    pts = np.array(top + bot); pts[:, 0] *= 1 + .12 * (1 - np.abs(pts[:, 1] - 1.65) / .78)
    o.ex(pts, -.2, .16)
    o.to((0, .16, 1.65), .5, .06, 'gild', 'y', 12, 4); o.key('one', (-1.5, 0, 1.6), .45, ('xz', 62, 90)); o.key('one', (1.5, 0, 1.6), .45, ('xz', 62, -90))
    o.g('Eye', mover=True, pivot=(0, .18, 1.65), ground=False); o.la((0, .18, 1.65), [(.46, 0), (.4, .05), (.2, .09), (.001, .1)], 10, 'crystal', R=rot('x', -90))
    for nm, sg in (('LidUp', 1), ('LidDown', -1)):
        o.g(nm, mover=True, pivot=(0, .3, 1.65 + sg * .5), open=dict(r=('x', -sg * 78)), ground=False)
        arc = [(.56 * math.cos(t), 1.65 + sg * .5 * math.sin(t)) for t in np.linspace(0, PI, 7)]; o.ex(arc + [(-.56, 1.65), (.56, 1.65)][:0], .29, .37, 'gild')
    o.sol((-1.4, -.3, 0), (1.4, .3, 2.43)); o.far((-1.1, -.3, 0), (-.7, .3, .9), 'stone'); o.far((.7, -.3, 0), (1.1, .3, .9), 'stone'); o.far((-1.5, -.2, .95), (1.5, .16, 2.35), 'stone', taper=.55)
    o.far((-.5, .16, 1.2), (.5, .3, 2.1), 'gild', 'shut'); o.far((-.42, .16, 1.25), (.42, .34, 2.05), 'crystal', 'open')

def MirrorStair(o):
    o.fam = G_; o.size = (3.4, 5.0, .7); o.stage = 'wall'; o.g('Body')
    arch = lambda r, z0, zc: [(-r, z0), (r, z0)] + [(r * math.cos(t), zc + r * math.sin(t)) for t in np.linspace(0, PI, 9)]
    o.bx((-1.65, 0, 0), (1.65, .5, .4), b=.05); o.ex(arch(1.28, .4, 3.2), 0, .14)
    o.ex(arch(1.05, .5, 3.2), .13, .2, 'crystal'); o.cur.pieces[-1] = o.cur.pieces[-1][:3] + (np.full(len(o.cur.pieces[-1][0]), .86),)
    o.to((0, .18, 3.2), 1.14, .07, 'gild', 'y', 10, 4, a0=0., a1=PI)
    for sx in (-1, 1): o.bx((sx * 1.07, .1, .4), (sx * 1.21, .26, 3.2), 'gild', b=.02); o.tu([(sx * 1.48, .3, .4), (sx * 1.48, .3, 2.3)], .06, 5); o.la((sx * 1.48, .3, 2.3), [(.06, 0), (.15, .1), (.12, .24), (.001, .34)], 6, 'gild')
    o.key('one', (0, .16, 4.38), .7)
    o.g('Steps', 'open', mover=True, pivot=(1.6, 0, 0), shut=dict(s=(.02, 1, .02)), ground=False)
    for i in range(22):
        x = 1.6 + i * .45; z = .4 * (i + 1); o.bx((x, 0, z - .1), (x + .56, 1.5, z), 'crystal', b=.02); o.cur.pieces[-1] = o.cur.pieces[-1][:3] + (np.full(24, .86),)
        o.pr((x + .28, .05, z - .1), (x + .28, .1, z - .7), .2, 3, ((0, 1.), (1, 0)), flat=.3, wide=(0, 1, 0))
        o.sol((x, 0, z - .4), (x + .56, 1.5, z), 'open')
    o.sf((-1.65, 0, 0), (1.65, .5, .4)); o.sol((-1.28, 0, .4), (1.28, .26, 4.4)); o.far((-1.28, 0, .4), (1.28, .14, 4.45), 'stone', taper=.5); o.far((-1.05, .14, .5), (1.05, .2, 4.2), 'crystal', taper=.5)
    for i in range(2): x = 1.6 + i * 5.; o.far((x, 0, i * 4.4 + .2), (x + 5., 1.5, i * 4.4 + 4.6), 'crystal', 'open')

def LightCage(o):
    o.fam = G_; o.size = (2.8, 3.3, 2.8); o.g('Body')
    o.la((0, 0, 0), [(1.4, 0), (1.4, .16), (1.25, .22), (.001, .22)], 8, sq=.3, turn=PI / 8)
    for i in range(8): a = i * PI / 4; o.la((math.cos(a) * 1.12, math.sin(a) * 1.12, .2), [(.14, 0), (.16, .05), (.08, .1), (.001, .1)], 5, 'gild')
    for i in range(4): a = i * PI / 2 + PI / 4; c, q = math.cos(a), math.sin(a); o.tu([(c * 1.2, q * 1.2, .2), (c * 1.0, q * 1.0, 1.6), (c * .45, q * .45, 2.5)], .035, 4)
    o.to((0, 0, 2.5), .46, .05, 'gild', 'z', 8, 4); o.la((0, 0, 2.5), [(.2, 0), (.26, .08), (.1, .2), (.14, .3), (.001, .42)], 6, 'gild'); o.key('one', (0, 0, 2.86), .45)
    o.g('Bars', 'shut', mover=True, pivot=(0, 0, .2))
    for i in range(8):
        a = i * PI / 4; c, q = math.cos(a), math.sin(a); o.pr((c * 1.12, q * 1.12, .2), (c * .5, q * .5, 2.52), .16, 6, ((0, .9), (.9, 1.), (1, .3)), flat=.25, wide=(-q, c, 0), cap=True)
    o.sf((-1.1, -1.1, 0), (1.1, 1.1, 2.5), 'crystal', 'shut'); o.sol((-1.3, -1.3, 0), (1.3, 1.3, .22)); o.far((-1.3, -1.3, 0), (1.3, 1.3, .22), 'stone')
    o.far((-.25, -.25, 2.5), (.25, .25, 3.3), 'gild', taper=.3)
    o.fars[0] = o.fars[0][:4] + (.42,)

def WheelLock(o):
    o.fam = -1; o.size = (2.2, 3.7, .9); o.g('Body')
    o.bx((-.7, -.45, 0), (.7, .45, .3), b=.05); o.bx((-.32, -.32, .3), (.32, -.06, 1.95), b=.05); o.tu([(0, -.3, 1.95), (0, .26, 1.95)], .12, 6)
    o.g('Wheel', mover=True, pivot=(0, .1, 1.95), open=dict(r=('y', 45)), ground=False)
    for i in range(8): o.bx((-.38, -.06, .72), (.38, .26, 1.05), b=.04, R=rot('y', i * 45), about=(0, .1, 0)); o.cur.pieces[-1] = (o.cur.pieces[-1][0] + (0, 0, 1.95),) + o.cur.pieces[-1][1:]
    for i in range(4): o.bx((-.05, .04, .2), (.05, .18, .76), 'gild', b=.015, R=rot('y', 45 + i * 90), about=(0, .1, 0)); o.cur.pieces[-1] = (o.cur.pieces[-1][0] + (0, 0, 1.95),) + o.cur.pieces[-1][1:]
    o.la((0, .16, 1.95), [(.3, 0), (.3, .1), (.2, .14), (.001, .1)], 8, 'gild', R=rot('x', -90))
    o.key('spray', (0, .12, 2.93), .75); o.key('one', (0, .26, 1.95), .5, ('x', -72))
    o.sol((-.7, -.45, 0), (.7, .45, .3)); o.sol((-1.05, -.3, .9), (1.05, .36, 3.0)); o.far((-.7, -.45, 0), (.7, .45, .3), 'stone'); o.far((-.3, -.3, .3), (.3, -.06, 1.0), 'stone')
    o.far((-.74, -.06, 1.21), (.74, .26, 2.69), 'stone'); o.far((-.25, -.2, 2.9), (.25, .2, 3.7), 'crystal', taper=.2); o.far((-.2, .26, 1.75), (.2, .5, 2.15), 'crystal')

def Node(o):
    o.fam = -1; o.size = (1.2, 1.35, 1.2); o.g('Body'); o.ro((0, 0, .08), (.56, .52, .3), 5, 'rock', 2, .22)
    o.g('Crystals', 'shut', pivot=(0, 0, .22)); o.key('cluster', (0, 0, .22), 1.1)
    o.g('Stubs', 'open', pivot=(0, 0, .26)); o.key('one', (.05, 0, .26), .3, ('xz', 8, 40), lit=False); o.key('one', (-.2, .12, .22), .22, ('xz', 30, 140), lit=False); o.key('one', (.18, -.14, .22), .2, ('xz', 34, -60), lit=False)
    o.sol((-.45, -.45, 0), (.45, .45, 1.0), 'shut'); o.sol((-.45, -.45, 0), (.45, .45, .35), 'open'); o.far((-.5, -.5, 0), (.5, .5, .32), 'rock'); o.far((-.3, -.3, .3), (.3, .3, 1.32), 'crystal', 'shut', .15)
    o.far((-.42, -.2, .28), (-.1, .2, .85), 'crystal', 'shut', .15); o.far((.1, -.2, .28), (.42, .2, .8), 'crystal', 'shut', .15)

def Stele(o):
    o.fam = -1; o.size = (1.6, 2.9, .9); o.g('Body')
    o.bx((-.8, -.45, 0), (.8, .45, .22), b=.05); o.bx((-.62, -.34, .22), (.62, .34, .4), b=.04)
    o.ex([(-.48, .4), (.48, .4), (.4, 2.45), (.22, 2.78), (-.1, 2.9), (-.4, 2.6)], -.17, .17)
    o.bx((-.47, -.2, 2.0), (.47, .2, 2.12), 'gild', b=.02); o.bx((-.5, -.2, .5), (.5, .2, .6), 'gild', b=.02); o.bx((-.7, -.4, .38), (.7, .4, .44), b=.02); o.to((0, .19, 2.42), .17, .03, 'gild', 'y', 8, 4)
    for i in range(6): z = .72 + i * .21; w = .34 - .05 * (i % 3); o.pr((-w, .16, z), (w, .16, z), .075, 4, ((0, 0), (.5, 1.), (1, 0)), flat=.5); o.cur.pieces[-1] = o.cur.pieces[-1][:3] + (np.full(len(o.cur.pieces[-1][0]), .95),)
    o.pr((0, .15, 2.42), (0, .3, 2.42), .15, 4, ((0, 1.), (1, 0)))
    o.sol((-.62, -.34, 0), (.62, .34, 2.85)); o.far((-.8, -.45, 0), (.8, .45, .4), 'stone'); o.far((-.48, -.17, .4), (.48, .17, 2.85), 'stone', taper=.6); o.far((-.26, .17, .7), (.26, .21, 1.85), 'crystal')

def Breakable(o):
    o.fam = -1; o.size = (1.0, 1.3, 1.0)
    urn = [(.2, 0), (.24, .05), (.4, .35), (.44, .6), (.36, .85), (.2, 1.0), (.26, 1.1), (.2, 1.1), (.16, 1.0), (.001, .95)]
    cask = [(.34, 0), (.42, .25), (.45, .5), (.42, .78), (.34, 1.0), (.28, 1.0), (.28, .94), (.001, .94)]
    for v in (0, 1, 3):
        o.g('Whole', 'shut', variant=v, pivot=(0, 0, 0))
        if v == 1:
            o.la((0, 0, 0), cask, 10)
            for z, r_ in ((.2, .41), (.5, .455), (.8, .42)): o.to((0, 0, z), r_, .03, 'gild', 'z', 10, 4)
        else:
            sc = 1.0 if v == 0 else 1.18; o.la((0, 0, 0), [(r_ * (1 if v == 0 else .8), z * sc) for r_, z in urn], 10); o.to((0, 0, .6 * sc), .44 * (1 if v == 0 else .8), .03, 'gild', 'z', 10, 4)
            if v == 3:
                for sx in (-1, 1): o.tu([(sx * .2, 0, 1.12), (sx * .42, 0, 1.05), (sx * .4, 0, .8)], .03, 4)
        o.key('one', (0, 0, (.98 if v != 3 else 1.12)), .36 if v != 1 else .3)
        o.g('Pieces', 'open', variant=v, pivot=(0, 0, 0))
        o.la((0, 0, 0), (cask if v == 1 else urn)[:3] + [(.3, .2), (.001, .12)], 10)
        for i in range(5): a = i * 1.26 + v; d = .55 + .12 * (i % 2); o.bx((-.16, -.03, 0), (.16, .03, .26), b=.012, R=rot('z', math.degrees(a)) @ rot('x', 70 + 6 * i)); o.cur.pieces[-1] = (o.cur.pieces[-1][0] + (math.cos(a) * d, math.sin(a) * d, .05),) + o.cur.pieces[-1][1:]
        if v == 1: o.to((.5, .3, .04), .4, .03, 'gild', 'z', 10, 4)
    o.g('Whole', 'shut', variant=2)
    for i in range(5): a = i * 1.26; d = .0 if i == 0 else .32; o.ro((math.cos(a) * d, math.sin(a) * d, .16 + (.2 if i == 0 else 0)), (.3, .26, .2), 40 + i, 'rock', 1, .25)
    for i in range(4): a = i * 1.6 + .5; o.key('one', (math.cos(a) * .22, math.sin(a) * .22, .3), .5 + .12 * (i % 2), ('xz', 30 + 12 * i, math.degrees(a) + 90))
    o.g('Pieces', 'open', variant=2)
    for i in range(5): a = i * 1.26 + .4; d = .5 + .1 * (i % 2); o.ro((math.cos(a) * d, math.sin(a) * d, .08), (.2, .17, .1), 50 + i, 'rock', 1, .25)
    o.sol((-.4, -.4, 0), (.4, .4, 1.1), 'shut'); o.far((-.36, -.36, 0), (.36, .36, .95), 'stone', 'shut', .6); o.far((-.1, -.1, .95), (.1, .1, 1.3), 'crystal', 'shut', .2); o.far((-.5, -.5, 0), (.5, .5, .15), 'stone', 'open')

def EchoChest(o):
    o.fam = -1; o.size = (1.6, 1.15, 1.0); o.g('Body')
    o.bx((-.7, -.44, .1), (.7, .44, .66), b=.04)
    for sx in (-1, 1):
        for sy in (-1, 1): o.la((sx * .6, sy * .34, 0), [(.1, 0), (.12, .06), (.08, .12), (.001, .12)], 5, 'gild')
    for x in (-.52, 0, .52): o.bx((x - .06, -.46, .09), (x + .06, .46, .67), 'gild', b=.015)
    o.bx((-.14, .44, .36), (.14, .5, .62), 'gild', b=.02); o.key('one', (0, .48, .5), .36, ('x', -58))
    o.g('Lid', mover=True, pivot=(0, -.44, .66), open=dict(r=('x', 68)), ground=False)
    arc = [(-.7, .66)] + [(-.7 * math.cos(t), .66 + .34 * math.sin(t)) for t in np.linspace(0, PI, 7)[1:-1]] + [(.7, .66)]
    V, F = extrude([(y, z) for y, z in [(p[0] * .44 / .7, p[1]) for p in arc]], -.7, .7); o.add(V[:, [1, 0, 2]], F[:, ::-1], 'stone')
    for x in (-.52, 0, .52):
        V, F = extrude([(p[0] * .46 / .7, .66 + (p[1] - .66) * 1.06) for p in arc], x - .06, x + .06); o.add(V[:, [1, 0, 2]], F[:, ::-1], 'gild')
    o.g('Echo', 'open', pivot=(0, 0, .5)); o.key('spray', (0, 0, .5), .55)
    o.sol((-.7, -.44, 0), (.7, .44, 1.0)); o.far((-.7, -.44, .1), (.7, .44, .66), 'stone'); o.far((-.7, -.44, .66), (.7, .44, 1.0), 'stone', 'shut', .7); o.far((-.7, -.6, .66), (.7, -.44, 1.5), 'stone', 'open')
    o.far((-.06, -.46, .09), (.06, .46, .67), 'gild'); o.far((-.15, -.15, .6), (.15, .15, 1.1), 'crystal', 'open', .2)

# ------------------------------------------------------------------ building, writing

def build(kinds):
    out = {}
    for k in kinds: o = O(k); globals()[k](o); out[k] = o
    return out

def part_name(o, g): return 'obj_%s_%s%s' % (o.kind.lower(), g.name.lower(), '' if g.variant < 0 else '_%d' % g.variant)

def bake_parts(objs, outdir, write=True):
    """every group with a shape becomes one part; the crystals of the four habits are twelve parts of their own"""
    tmp = outdir if write else os.path.join(os.environ.get('TEMP', '.'), 'kit_objects_tmp')
    for o in objs.values():
        for g in o.groups:
            if not g.pieces: continue
            g.part = part_name(o, g)
            def fn(k, g=g):
                for V, F, slot, free in g.pieces: k.add(V - g.pivot, F, None, False, slot, free=free)
            g.res = kitlib.make(g.part, fn, tmp, seed=KINDS.index(o.kind) + 3, lods=1, ao=1.3, samples=16, ground=g.ground)[0]
    xt = {}
    for fi, fam in enumerate(FAMS):
        for si, shape in enumerate(SHAPES):
            def fn(k, fam=fam, shape=shape, seed=fi * 10 + si + 1):
                for V, F, free in crystal(fam, shape, seed): k.add(V, F, None, False, 'crystal', free=free)
            xt[(fi, shape)] = kitlib.make('obj_c_%s_%s' % (fam, shape), fn, tmp, seed=fi * 10 + si + 1, lods=1, ao=.7, samples=16)[0]
    return xt

def count(objs, xt):
    rows = []
    for k, o in objs.items():
        best = [0, 0]
        for fam in ([o.fam] if o.fam >= 0 else range(4)):
            for st in (0, 1):
                n = 0
                for gi, g in enumerate(o.groups):
                    if g.variant >= 0 and g.variant != fam: continue
                    if (g.show == 'shut' and st == 1) or (g.show == 'open' and st == 0): continue
                    n += len(g.res[1]) if g.res else 0
                    n += sum(len(xt[(fam if q['fam'] < 0 else q['fam'], q['shape'])][1]) for q in o.keys if q['group'] == gi)
                best[st] = max(best[st], n)
        rows.append((k, best[0], best[1]))
    return rows

# ------------------------------------------------------------------ the table for the game

def f(x): s = ('%.3f' % x).rstrip('0').rstrip('.'); return ('0' if s in ('-0', '') else s) + 'f'
def v3u(p): return '%s, %s, %s' % (f(p[0]), f(p[2]), f(p[1]))
def pose_u(g, pose):
    p = g.pivot + (np.array(pose['p'], float) if pose and 'p' in pose else 0); e = euler_unity(pose.get('r') if pose else None); s = pose.get('s', (1, 1, 1)) if pose else (1, 1, 1)
    return '%s, %s, %s, %s, %s' % (v3u(p), f(e[0]), f(e[1]), f(e[2]), v3u(s))

def write_cs(objs, rows, path):
    L = ['// Written by tools/look/blender/kit_objects.py. Do not edit by hand: change the script and run it again.', 'using UnityEngine;', '', 'namespace NeonSyndicate', '{',
         '    /// <summary>The table the 25 kinds of world objects are put together from: parts, poses, key crystals, solid boxes and far shapes.</summary>', '    public static partial class WorldObjectLook', '    {']
    A = L.append
    A('        /// <summary>Width, height and depth of every kind while shut, in metres.</summary>')
    A('        private static readonly Vector3[] Sizes = { %s };' % ', '.join('new Vector3(%s)' % ', '.join(f(x) for x in objs[k].size) for k in KINDS))
    A('        /// <summary>The family that opens a kind (0 Ember, 1 Storm, 2 Void, 3 Glass), or -1 when the object itself says it.</summary>')
    A('        private static readonly int[] Usual = { %s };' % ', '.join(str(objs[k].fam) for k in KINDS))
    A('        /// <summary>Triangles of every kind, shut and open (the largest family).</summary>')
    A('        private static readonly int[] TrisShut = { %s };' % ', '.join(str(r[1]) for r in rows)); A('        private static readonly int[] TrisOpen = { %s };' % ', '.join(str(r[2]) for r in rows))
    A('        /// <summary>The named children of every kind: name, part, when it shows, family variant, mover, family motion, pose shut, pose open.</summary>')
    A('        private static readonly Grp[][] Groups =\n        {')
    for k in KINDS:
        o = objs[k]; A('            new Grp[] // ' + k); A('            {')
        for g in o.groups:
            show = {'both': 0, 'shut': 1, 'open': 2}[g.show]; autoS = g.show == 'open' and g.shut is None; autoO = g.show == 'shut' and g.open is None
            A('                G("%s", %s, %d, %d, %s, %s, %s, %s, %s),' % (g.name, '"%s"' % g.part if g.part else 'null', show, g.variant, 'true' if g.mover else 'false', 'true' if autoS else 'false', 'true' if autoO else 'false', pose_u(g, g.shut), pose_u(g, g.open)))
        A('            },')
    A('        };')
    A('        /// <summary>The key crystals of every kind: group, shape, family (-1 the object\'s own), lit when open, place, turn, size.</summary>')
    A('        private static readonly Key[][] Keys =\n        {')
    for k in KINDS:
        o = objs[k]; A('            new Key[] // ' + k); A('            {')
        for q in o.keys:
            e = euler_unity(q['r']); A('                K(%d, %d, %d, %s, %s, %s, %s, %s, %s),' % (q['group'], SHAPES.index(q['shape']), q['fam'], 'true' if q['lit'] else 'false', v3u(q['p']), f(e[0]), f(e[1]), f(e[2]), v3u(q['s'])))
        A('            },')
    A('        };')
    def boxes(name, doc, pick, fmt):
        A('        /// <summary>%s</summary>' % doc); A('        private static readonly float[][] %s =\n        {' % name)
        for k in KINDS: A('            new float[] { %s }, // %s' % (', '.join(fmt(b) for b in pick(objs[k])), k))
        A('        };')
    def cs(b): c = (b[0] + b[1]) / 2; s = b[1] - b[0]; return '%s, %s' % (v3u(c), v3u(s))
    COL = {'stone': 0, 'rock': 0, 'gild': 1, 'crystal': 2, 'ice': 3}
    for st, nm in (('shut', 'Shut'), ('open', 'Open')):
        boxes('Solid' + nm, 'Boxes that block the way while %s: centre and size, six numbers each.' % st, lambda o, st=st: [b for b in o.solids if b[2] in ('both', st)], cs)
        boxes('Far' + nm, 'Boxes of the far shape while %s: centre, size, colour (0 stone, 1 brass, 2 key crystal, 3 pale glass) and how much the top narrows.' % st, lambda o, st=st: [b for b in o.fars if b[3] in ('both', st)], lambda b: '%s, %d, %s' % (cs(b), COL[b[2]], f(b[4])))
    L += ['    }', '}', '']
    open(path, 'w', newline='\n').write('\n'.join(L)); print('CS', path, flush=True)

# ------------------------------------------------------------------ motion (the same rules as WorldObjectLook.Open.cs)

def ease(fam, u):
    u = min(1., max(0., u))
    if fam == 0: return u * u * (3 - 2 * u)
    if fam == 1: return 1. if u >= 1 else math.floor(u * 4) / 4
    if fam == 2: return -.08 * math.sin(PI * u / .25) if u < .25 else ((u - .25) / .75) ** 3
    return 1 - (1 - u) ** 3
LIT_AT = (.15, .5, .85, .3)
VANISH = (dict(s=(1.06, 1.06, .03)), dict(s=(.04, .04, 1.)), dict(s=(.03, .03, .03), p=(0, -.7, 0)), dict(s=(1, 1, .03)))
APPEAR = (dict(s=(1, 1, .03)), dict(s=(1, 1, .03)), dict(s=(.03, .03, .03), p=(0, 0, 1.5)), dict(s=(.03, .03, .03)))

def pose_at(g, fam, u):
    """position, turn and size of a group at a share u of its opening"""
    S = g.shut if g.shut is not None else (APPEAR[fam] if g.show == 'open' else {}); Op = g.open if g.open is not None else (VANISH[fam] if g.show == 'shut' else {})
    e = ease(fam, u); lerp = lambda a, b: np.array(a, float) + (np.array(b, float) - np.array(a, float)) * e
    p = g.pivot + lerp(S.get('p', (0, 0, 0)), Op.get('p', (0, 0, 0))); s = lerp(S.get('s', (1, 1, 1)), Op.get('s', (1, 1, 1)))
    rs, ro = S.get('r'), Op.get('r'); r = ro or rs; R = np.eye(3)
    if r is not None:
        a0 = rs[1] if rs else 0.; a1 = ro[1] if ro else 0.; R = rmat((r[0], a0 + (a1 - a0) * e))
    return p, R, s

HEART = ((.22, .22), (.42, .36), (.30, .15), (.16, .30))

def assemble(o, xt, fam, u):
    """every triangle of an object at a share u of its opening, sorted by what it is made of"""
    B = {}
    def put(mat, V, T, ao, heart): B.setdefault(mat, []).append((V, T, ao, heart))
    lit = u >= LIT_AT[fam] if u > 0 else False
    for gi, g in enumerate(o.groups):
        if g.variant >= 0 and g.variant != fam: continue
        if (g.show == 'shut' and u >= 1) or (g.show == 'open' and u <= 0): continue
        p, R, s = pose_at(g, fam, u)
        if g.res:
            V, T, N, C, sl, names, uv = g.res; W = (V * s) @ R.T + p
            for i, nm in enumerate(names):
                t = T[sl == i]; ao = C[sl == i][:, :, 0]
                m = nm if nm in ('stone', 'rock', 'gild') else ('x3' if nm == 'ice' else 'x%d%s' % (fam, 'L' if lit else ''))
                put(m, W, t, ao, np.zeros_like(ao))
        for q in o.keys:
            if q['group'] != gi: continue
            kf = fam if q['fam'] < 0 else q['fam']; V, T, N, C, sl, names, uv = xt[(kf, q['shape'])]
            h, r = HEART[kf]; hv = np.exp(-((V[:, 0] ** 2 + V[:, 1] ** 2) / r ** 2 + ((V[:, 2] - h) / (1.7 * r)) ** 2))
            W = (((V * q['s']) @ rmat(q['r']).T + q['p']) * s) @ R.T + p
            put('x%d%s' % (kf, 'L' if (lit and q['lit']) else ''), W, T, C[:, :, 0], hv[T])
    return B

# ------------------------------------------------------------------ pictures

TINT = ((1., .27, .05), (.20, .93, .86), (.56, .22, 1.), (.68, .90, 1.))
BODY = ((.34, .026, .022), (.30, .66, .66), (.034, .020, .058), (.36, .55, .66))
HEARTC = ((1.75, .22, .022), (.03, .36, .38), (.34, .05, .95), (.10, .17, .21))
LIT_POWER = 2.6
def lin(c): return tuple(x ** 2.2 for x in c)

def material(name, night):
    m = bpy.data.materials.get(name + ('N' if night else 'D'))
    if m: return m
    m = bpy.data.materials.new(name + ('N' if night else 'D')); m.use_nodes = True; nt = m.node_tree; b = nt.nodes['Principled BSDF']
    at = nt.nodes.new('ShaderNodeAttribute'); at.attribute_name = 'Col'; sep = nt.nodes.new('ShaderNodeSeparateColor'); nt.links.new(at.outputs['Color'], sep.inputs['Color'])
    def mul(col, sock, power=1.):
        mx = nt.nodes.new('ShaderNodeMixRGB'); mx.blend_type = 'MULTIPLY'; mx.inputs[0].default_value = 1; mx.inputs[1].default_value = (*col, 1)
        nt.links.new(sep.outputs[0], mx.inputs[2]); nt.links.new(mx.outputs[0], sock)
    eye = 3.5 ** -.45 if night else 1.
    if name == 'stone': mul((.20, .20, .225), b.inputs['Base Color']); b.inputs['Roughness'].default_value = .78
    elif name == 'rock': mul((.23, .21, .2), b.inputs['Base Color']); b.inputs['Roughness'].default_value = .85
    elif name == 'gild': mul((.40, .27, .11), b.inputs['Base Color']); b.inputs['Roughness'].default_value = .42; b.inputs['Metallic'].default_value = .9
    elif name == 'ground': b.inputs['Base Color'].default_value = (.46, .40, .33, 1); b.inputs['Roughness'].default_value = .9
    elif name == 'wall': b.inputs['Base Color'].default_value = (.50, .47, .43, 1); b.inputs['Roughness'].default_value = .9
    elif name == 'black':
        m.node_tree.nodes.remove(b); e = nt.nodes.new('ShaderNodeEmission'); e.inputs[0].default_value = (0, 0, 0, 1); nt.links.new(e.outputs[0], nt.nodes['Material Output'].inputs[0])
    elif name.startswith('fx'):
        k = int(name[2]); m.node_tree.nodes.remove(b); e = nt.nodes.new('ShaderNodeEmission'); c = lin(TINT[k]); e.inputs[0].default_value = (*c, 1); e.inputs[1].default_value = 6 * eye; nt.links.new(e.outputs[0], nt.nodes['Material Output'].inputs[0])
    else:
        k = int(name[1]); lit = name.endswith('L'); body = BODY[k]
        if lit:
            c = TINT[k]; body = tuple(x * x * .6 for x in c); mul(body, b.inputs['Base Color']); b.inputs['Emission Color'].default_value = (*lin(c), 1); b.inputs['Emission Strength'].default_value = LIT_POWER * .85 * .6 * eye
        else:
            mul(body, b.inputs['Base Color'])
            mx = nt.nodes.new('ShaderNodeMixRGB'); mx.blend_type = 'MIX'; mx.inputs[1].default_value = (*[x * .1 for x in body], 1); mx.inputs[2].default_value = (*HEARTC[k], 1); nt.links.new(sep.outputs[1], mx.inputs[0])
            nt.links.new(mx.outputs[0], b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value = eye * (.55 if night and k == 2 else 1.) * .45
        b.inputs['Roughness'].default_value = .5 if k == 1 and not lit else .12
        b.inputs['Coat Weight'].default_value = .5
    return m

def scene_setup(night, res):
    sc = bpy.context.scene; sc.render.engine = 'CYCLES'; sc.cycles.device = 'CPU'; sc.cycles.samples = 28; sc.cycles.use_denoising = True; sc.cycles.max_bounces = 3
    sc.render.resolution_x, sc.render.resolution_y = res; sc.render.resolution_percentage = 100; sc.render.film_transparent = False; sc.render.image_settings.file_format = 'PNG'
    sc.view_settings.view_transform = 'AgX'; sc.view_settings.look = 'None'; sc.view_settings.exposure = 1.8 if night else 0.
    if sc.world is None: sc.world = bpy.data.worlds.new('w')
    sc.world.use_nodes = True; bg = sc.world.node_tree.nodes['Background']
    bg.inputs[0].default_value = (.012, .02, .06, 1) if night else (.30, .50, 1., 1); bg.inputs[1].default_value = .35 if night else 1.1
    for ob in list(sc.objects): bpy.data.objects.remove(ob)
    sun = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN')); sc.collection.objects.link(sun)
    sun.data.energy = .06 if night else 3.6; sun.data.color = (.6, .7, 1.) if night else (1., .82, .62); sun.data.angle = math.radians(2)
    d = unit((.62, -.62, -.45)); from mathutils import Vector
    sun.rotation_euler = Vector(d).to_track_quat('-Z', 'Y').to_euler()
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.lens = 50; cam.data.clip_end = 400
    return sc, cam

def mesh_obj(sc, name, V, T, col, mat):
    me = bpy.data.meshes.new(name); me.from_pydata(V.tolist(), [], T.tolist()); me.update()
    if col is not None:
        a = me.color_attributes.new('Col', 'FLOAT_COLOR', 'CORNER'); a.data.foreach_set('color', col.astype(np.float32).ravel())
    me.materials.append(mat); ob = bpy.data.objects.new(name, me); sc.collection.objects.link(ob); return ob

def put_object(sc, B, night, black=False):
    made = []
    for mat, parts in B.items():
        Vs = []; Ts = []; cols = []; n = 0
        for V, T, ao, heart in parts:
            Vs.append(V); Ts.append(T + n); n += len(V); c = np.ones((len(T), 3, 4)); c[..., 0] = np.clip(ao, 0, 1) ** 1.2; c[..., 1] = heart; cols.append(c.reshape(-1, 4))
        made.append(mesh_obj(sc, mat, np.concatenate(Vs), np.concatenate(Ts), np.concatenate(cols), material('black' if black else mat, night)))
    return made

def stage(sc, o, night, lo, hi):
    """the ground the thing stands on: flat, with a hole, at the edge of a pit or before a wall"""
    made = []; g = material('ground', night); w = material('wall', night); Q = np.array([(0, 1, 2), (0, 2, 3)])
    def quad(p, m): made.append(mesh_obj(sc, 'stage', np.array(p, float), Q, None, m))
    if o.stage == 'hole':
        n = 24; a = np.arange(n) * 2 * PI / n; V = np.concatenate([np.stack([np.cos(a), np.sin(a), 0 * a], 1) * 1.13, np.stack([np.cos(a), np.sin(a), 0 * a], 1) * 60])
        made.append(mesh_obj(sc, 'stage', V, np.array([(i, n + i, n + (i + 1) % n) for i in range(n)] + [(i, n + (i + 1) % n, (i + 1) % n) for i in range(n)]), None, g))
    elif o.stage == 'edge': quad([(-60, -60, 0), (60, -60, 0), (60, 0, 0), (-60, 0, 0)], g); quad([(-60, 0, 0), (60, 0, 0), (60, 0, -9), (-60, 0, -9)], w); quad([(-60, 0, -9), (60, 0, -9), (60, 80, -9), (-60, 80, -9)], g)
    elif o.stage == 'pit': quad([(-60, -60, -6), (60, -60, -6), (60, 60, -6), (-60, 60, -6)], g); quad([(-60, -60, 0), (60, -60, 0), (60, -2.7, 0), (-60, -2.7, 0)], g); quad([(-60, -2.7, 0), (60, -2.7, 0), (60, -2.7, -6), (-60, -2.7, -6)], w)
    elif o.stage == 'wall': quad([(-60, 0, -8), (60, 0, -8), (60, 0, 30), (-60, 0, 30)], w); quad([(-60, 0, -1.5 if o.kind == 'AnchorRing' else 0), (60, 0, -1.5 if o.kind == 'AnchorRing' else 0), (60, 60, -1.5 if o.kind == 'AnchorRing' else 0), (-60, 60, -1.5 if o.kind == 'AnchorRing' else 0)], g)
    else: quad([(-60, -60, 0), (60, -60, 0), (60, 60, 0), (-60, 60, 0)], g)
    return made

def bounds(B):
    P = np.concatenate([p[0] for parts in B.values() for p in parts]); return P.min(0), P.max(0)

def aim(cam, lo, hi, res, view=(.5, 1., .26)):
    from mathutils import Vector
    c = (lo + hi) / 2; r = np.linalg.norm(hi - lo) / 2; d = unit(view); fov = 2 * math.atan(18 / 50 * min(1, res[1] / res[0])); dist = r / math.sin(fov / 2) * 1.02
    cam.location = Vector(c + d * dist); cam.rotation_euler = Vector(-d).to_track_quat('-Z', 'Y').to_euler()

def shoot(sc, path):
    sc.render.filepath = path; bpy.ops.render.render(write_still=True)
    img = bpy.data.images.load(path); w, h = img.size; a = np.empty(w * h * 4, np.float32); img.pixels.foreach_get(a); bpy.data.images.remove(img); return a.reshape(h, w, 4)[::-1]

DIG = {'0': '111101101101111', '1': '010110010010111', '2': '111001111100111', '3': '111001111001111', '4': '101101111001001', '5': '111100111001111', '6': '111100111101111', '7': '111001010010010', '8': '111101111101111', '9': '111101111001111'}
def stamp(img, x, y, text, k=4, col=(1, 1, 1)):
    for ch in text:
        if ch in DIG:
            for i, bit in enumerate(DIG[ch]):
                if bit == '1': img[y + (i // 3) * k:y + (i // 3 + 1) * k, x + (i % 3) * k:x + (i % 3 + 1) * k, :3] = col
        x += 4 * k

def save(img, path):
    h, w = img.shape[:2]; im = bpy.data.images.new('sheet', w, h, alpha=False); im.pixels.foreach_set(np.clip(img[::-1], 0, 1).astype(np.float32).ravel()); im.filepath_raw = path; im.file_format = 'PNG'; im.save(); bpy.data.images.remove(im); print('PICTURE', path, flush=True)

def fam_of(o): return o.fam if o.fam >= 0 else (KINDS.index(o.kind) + 1) % 4

def sheet(objs, xt, folder, night, kinds):
    """every kind shut and open, side by side, five pairs in a row"""
    T = 288; res = (T, T); cols = 10; rows_ = (len(kinds) + 4) // 5; big = np.zeros((rows_ * T, cols * T, 4), np.float32); big[..., 3] = 1
    tmp = os.path.join(folder, '_tile.png')
    for n, k in enumerate(kinds):
        o = objs[k]; fam = fam_of(o); Bs = [assemble(o, xt, fam, 0.), assemble(o, xt, fam, 1.)]; bb = [bounds(b) for b in Bs]
        lo = np.minimum(bb[0][0], bb[1][0]); hi = np.maximum(bb[0][1], bb[1][1]); same = np.linalg.norm(hi - lo) < 2.1 * np.linalg.norm(bb[0][1] - bb[0][0])
        for st in (0, 1):
            sc, cam = scene_setup(night, res); put_object(sc, Bs[st], night); l2, h2 = (lo, hi) if same else bb[st]; stage(sc, o, night, l2, h2); aim(cam, l2, h2, res)
            x = (n % 5) * 2 * T + st * T; y = (n // 5) * T; big[y:y + T, x:x + T] = shoot(sc, tmp)
        stamp(big, (n % 5) * 2 * T + 6, (n // 5) * T + 6, str(n + 1))
        print('SHEET', k, flush=True)
    for i in range(1, 5): big[:, i * 2 * T - 1:i * 2 * T + 1, :3] = 1
    save(big, os.path.join(folder, 'night.png' if night else 'day.png'))
    for r in range(rows_): save(big[r * T:(r + 1) * T], os.path.join(folder, ('night' if night else 'day') + '_row%d.png' % (r + 1)))
    os.remove(tmp)

def outlines(objs, xt, folder, kinds):
    T = 200; res = (T, 260); cols = 13; rows_ = (len(kinds) + cols - 1) // cols; big = np.ones((rows_ * res[1], cols * T, 4), np.float32); tmp = os.path.join(folder, '_tile.png')
    for n, k in enumerate(kinds):
        o = objs[k]; B = assemble(o, xt, fam_of(o), 0.); sc, cam = scene_setup(False, res); sc.cycles.samples = 4; sc.cycles.use_denoising = False; sc.view_settings.view_transform = 'Standard'
        sc.world.node_tree.nodes['Background'].inputs[0].default_value = (1, 1, 1, 1); sc.world.node_tree.nodes['Background'].inputs[1].default_value = 1.
        put_object(sc, B, False, True); lo, hi = bounds(B); aim(cam, lo, hi, res, (.35, 1., .12))
        x = (n % cols) * T; y = (n // cols) * res[1]; big[y:y + res[1], x:x + T] = shoot(sc, tmp); stamp(big, x + 4, y + 4, str(n + 1), 3, (.8, 0, 0))
    save(big, os.path.join(folder, 'outlines.png')); os.remove(tmp)

def sparks(fam, lo, hi, u, seed=4):
    """a stand in for the family effects the game adds (BattleFx): small lit pieces around the thing while it opens"""
    rng = np.random.default_rng(seed); c = (lo + hi) / 2; h = (hi - lo) / 2; Vs = []; Ts = []; n = 0
    for i in range(46):
        d = unit(rng.normal(0, 1, 3)); s = rng.uniform(.04, .11) * (1 + np.linalg.norm(h) * .12)
        if fam == 0: p = c + d * h * rng.uniform(.3, 1.) + np.array((0, 0, 1.)) * u * 2.2 * rng.random()
        elif fam == 1: p = c + d * h * (1.0 + .5 * rng.random())
        elif fam == 2: p = c + d * h * 1.6 * max(.05, 1 - u * 1.4) * rng.uniform(.6, 1.)
        else: p = c + d * h * (.5 + u * .9) * rng.uniform(.7, 1.)
        V, F, _ = prism(p - d * s * (4 if fam == 1 else 1.2), p + d * s * (4 if fam == 1 else 1.2), s * (.25 if fam == 1 else .6), 3, ((0, 0), (.5, 1.), (1, 0)))
        Vs.append(V); Ts.append(F + n); n += len(V)
    return np.concatenate(Vs), np.concatenate(Ts)

def openings(objs, xt, folder):
    """one opening per family as start, middle and end"""
    picks = (('GlassDoor', 0), ('DeadGate', 1), ('CrackedWall', 2), ('BridgeSeed', 3)); res = (512, 400); big = np.zeros((4 * res[1], 3 * res[0], 4), np.float32); big[..., 3] = 1; tmp = os.path.join(folder, '_tile.png')
    for r, (k, fam) in enumerate(picks):
        o = objs[k]; Bs = [assemble(o, xt, fam, u) for u in (.04, .5, 1.)]; bb = [bounds(b) for b in Bs]; lo = np.min([b[0] for b in bb], 0); hi = np.max([b[1] for b in bb], 0)
        if k == 'BridgeSeed': hi = np.minimum(hi, (9, 6.5, 9))
        for i, u in enumerate((.04, .5, 1.)):
            sc, cam = scene_setup(False, res); put_object(sc, Bs[i], False); stage(sc, o, False, lo, hi); aim(cam, lo, hi, res)
            if u < 1:
                V, T = sparks(fam, bb[0][0], bb[0][1], u); mesh_obj(sc, 'fx', V, T, None, material('fx%d' % fam, False))
            big[r * res[1]:(r + 1) * res[1], i * res[0]:(i + 1) * res[0]] = shoot(sc, tmp)
        print('OPENING', k, flush=True)
    save(big, os.path.join(folder, 'openings.png')); os.remove(tmp)

if __name__ == '__main__':
    argv = sys.argv[sys.argv.index('--') + 1:]; kit, csdir, pics = argv[0], argv[1], argv[2]; flags = [a for a in argv[3:] if a.startswith('+')]; kinds = [a for a in argv[3:] if not a.startswith('+')] or list(KINDS)
    objs = build(KINDS)
    for k, o in objs.items():
        for st in ('shut', 'open'): assert sum(1 for b in o.fars if b[3] in ('both', st)) <= 5, (k, st)
    xt = bake_parts(objs, kit, '+parts' in flags); rows = count(objs, xt)
    for k, a, b in rows: print('TRIS %-14s shut %5d open %5d' % (k, a, b), flush=True)
    if '+cs' in flags and csdir != '-': write_cs(objs, rows, os.path.join(csdir, 'WorldObjectLook.Data.cs'))
    if pics != '-':
        os.makedirs(pics, exist_ok=True)
        if '+out' in flags: outlines(objs, xt, pics, kinds)
        if '+day' in flags: sheet(objs, xt, pics, False, kinds)
        if '+night' in flags: sheet(objs, xt, pics, True, kinds)
        if '+open' in flags: openings(objs, xt, pics)
