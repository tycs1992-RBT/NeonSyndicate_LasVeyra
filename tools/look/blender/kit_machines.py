"""Look Revamp, sprint F4: the two machines of the old kingdom and the plates of three plain beasts (read by LookMachines.cs).

blender -b --factory-startup -t 4 -P kit_machines.py -- <out folder for the .bytes> [picture folder] [folder with body dumps] [names]

One file a body (machine_sentinel, machine_construct, beast2_<species>), two levels (near, and a thin one from 25 m on).
Every piece is a closed solid whose faces look outwards and hangs stiff on ONE bone: it is written around that bone.
What a corner carries: red = baked shade, green = edge wear, blue = bone * 8 + group (LookMachineRules.Bones gives the
names; group 1 or 2 falls off when the first or second breakable part of the species breaks), alpha = 1, or 0.75 (root)
to 1 (tip) on crystal. uv = metres on the nearest flat side, so the scratches of the metal do not swim.
Slots are the paint: iron, brass, enamel, leather, soot, moss, slag, ash, horn, chitin (one solid surface, the colour
goes into the corners in the game), coals and lamp (light), crystal and glass (clear).
Numbers are in the game's space (x right, y up, z forward, metres) on the body the game builds with seed 61724.
"""
import sys, os, math, struct
import numpy as np
sys.dont_write_bytecode = True
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import kitlib

PI = math.pi
SENTINEL = dict(Hips=(0, 1.2605, 0), Spine=(0, 1.4545, 0), Chest=(0, 1.8274, 0), Neck=(0, 2.0214, .1044), Head=(0, 2.1258, .1641))
for _s, _n in ((-1, 'L'), (1, 'R')):
    SENTINEL.update({'UpperArm.' + _n: (_s * .5967, 2.081, 0), 'Forearm.' + _n: (_s * .5967, 1.5738, 0), 'Hand.' + _n: (_s * .5967, 1.0517, 0),
                     'Thigh.' + _n: (_s * .2088, 1.171, 0), 'Shin.' + _n: (_s * .2088, .634, 0), 'Foot.' + _n: (_s * .2088, .1119, 0)})


def sides(d):
    """bones written for the left side only get their right twin"""
    for k in list(d):
        if k.endswith('.L'): x, y, z = d[k]; d[k[:-1] + 'R'] = (-x, y, z)
    return d


CONSTRUCT = sides({'Root': (0, .5944, .0482), 'Pelvis': (0, .6265, -.3036), 'Spine': (0, .6104, .2161), 'Chest': (0, .6104, .3839), 'Head': (0, .6625, .4773), 'Tail1': (0, .7149, -.4241),
                   'ForeUpper.L': (-.1141, .4819, .3779), 'ForeLower.L': (-.3161, .3508, .2346), 'ForeFoot.L': (-.3319, .0904, .2589), 'ForeToe.L': (-.3424, .0241, .2774),
                   'HindUpper.L': (-.1134, .5462, -.2875), 'HindLower.L': (-.3645, .3956, -.126), 'HindFoot.L': (-.3871, .1243, -.2298), 'HindToe.L': (-.4018, .0241, -.1935)})
BURROWER = sides({'Pelvis': (0, .4717, -.3703), 'Spine': (0, .4481, .2323), 'Chest': (0, .4481, .4293), 'Neck3': (0, .5588, .5155), 'Head': (0, .5949, .553), 'Jaw': (0, .5642, .6088), 'Tail1': (0, .5248, -.4587), 'Tail2': (0, .4491, -.5345), 'Tail3': (0, .3876, -.6222),
                  'ForeUpper.L': (-.1518, .3538, .4175), 'ForeLower.L': (-.3601, .2763, .3254), 'ForeFoot.L': (-.3766, .0718, .3461), 'HindUpper.L': (-.1452, .4127, -.3585), 'HindLower.L': (-.4185, .3382, -.2343), 'HindFoot.L': (-.4441, .0902, -.2905)})
AMBUSHER = sides({'Pelvis': (0, .5869, -.2844), 'Spine': (0, .5718, .2024), 'Chest': (0, .5718, .3596), 'Neck2': (0, .72, .6281), 'Head': (0, .7829, .8796), 'Tail2': (0, .5019, -.5036), 'Tail4': (0, .2243, -.7861), 'Tail6': (0, .0752, -1.1389), 'Tail8': (0, .0752, -1.5295),
                  'WingArm.L': (-.0785, .5869, .3596), 'WingFore.L': (-.6216, .652, .2728), 'WingHand.L': (-1.3909, .6674, .4266), 'HindUpper.L': (-.0785, .5116, -.2694)})
CASTER = sides({'Pelvis': (0, .7248, -.3512), 'Spine': (0, .7062, .25), 'Chest': (0, .7062, .4442), 'Neck2': (0, .7856, .5733), 'Head': (0, .8082, .6633), 'Jaw': (0, .7826, .7241), 'Tail1': (0, .827, -.4906),
                'ForeUpper.L': (-.1592, .5575, .472), 'ForeLower.L': (-.1592, .3917, .3119), 'ForeFoot.L': (-.1592, .0935, .3327), 'HindUpper.L': (-.1857, .6319, -.3327), 'HindLower.L': (-.1857, .3911, -.1937), 'HindFoot.L': (-.1857, .1864, -.4057)})


def U(v):
    v = np.asarray(v, float); return v / (np.linalg.norm(v) + 1e-12)


def P(*a):
    return np.array(a, float)


def frame(d):
    d = U(d); up = np.array([0, 1., 0]) if abs(d[1]) < .9 else np.array([1., 0, 0]); a = U(np.cross(up, d)); return d, a, np.cross(d, a)


def volume(V, F):
    return float((V[F[:, 0]] * np.cross(V[F[:, 1]], V[F[:, 2]])).sum() / 6)


def closed(F):
    """true when every edge is walked once in each direction: a closed solid with one facing"""
    e = np.concatenate([F[:, [0, 1]], F[:, [1, 2]], F[:, [2, 0]]]); k = e[:, 0] * 100000 + e[:, 1]; r = e[:, 1] * 100000 + e[:, 0]
    return len(np.unique(k)) == len(k) and np.isin(r, k).all()


def orient(F):
    """turns the faces of a solid so that neighbours agree (which way is out is settled by the volume afterwards)"""
    F = F.copy(); edges = {}
    for i, f in enumerate(F):
        for a, b in ((f[0], f[1]), (f[1], f[2]), (f[2], f[0])): edges.setdefault((min(a, b), max(a, b)), []).append(i)
    seen = np.zeros(len(F), bool)
    for first in range(len(F)):
        if seen[first]: continue
        seen[first] = True; stack = [first]
        while stack:
            i = stack.pop(); f = F[i]
            for a, b in ((f[0], f[1]), (f[1], f[2]), (f[2], f[0])):
                for j in edges[(min(a, b), max(a, b))]:
                    if j == i or seen[j]: continue
                    g = F[j]
                    if any(g[k] == a and g[(k + 1) % 3] == b for k in range(3)): F[j] = g[::-1].copy()
                    seen[j] = True; stack.append(j)
    return F


def _ico(sub):
    t = (1 + 5 ** .5) / 2
    V = [(-1, t, 0), (1, t, 0), (-1, -t, 0), (1, -t, 0), (0, -1, t), (0, 1, t), (0, -1, -t), (0, 1, -t), (t, 0, -1), (t, 0, 1), (-t, 0, -1), (-t, 0, 1)]
    F = [(0, 11, 5), (0, 5, 1), (0, 1, 7), (0, 7, 10), (0, 10, 11), (1, 5, 9), (5, 11, 4), (11, 10, 2), (10, 7, 6), (7, 1, 8), (3, 9, 4), (3, 4, 2), (3, 2, 6), (3, 6, 8), (3, 8, 9), (4, 9, 5), (2, 4, 11), (6, 2, 10), (8, 6, 7), (9, 8, 1)]
    V = [U(v) for v in V]
    for _ in range(sub):
        mid = {}; G = []

        def m(a, b):
            key = (min(a, b), max(a, b))
            if key not in mid: V.append(U(V[a] + V[b])); mid[key] = len(V) - 1
            return mid[key]
        for a, b, c in F: ab, bc, ca = m(a, b), m(b, c), m(c, a); G += [(a, ab, ca), (b, bc, ab), (c, ca, bc), (ab, bc, ca)]
        F = G
    return np.array(V), np.array(F)


class Body:
    """The pieces of one body, placed in the game's space; each remembers its bone and its group."""

    def __init__(s, kit, bones, order):
        s.k = kit; s.far = kit.lod > 0; s.at = bones; s.order = order; s.bone = order[0]; s.group = 0; s.bad = 0; s.rng = np.random.default_rng(11)

    def on(s, bone, group=0):
        s.bone = bone; s.group = group; return s

    def n(s, seg):
        return seg if not s.far else min(seg, max(3, int(seg * .55)))

    def put(s, slot, V, F, smooth=False, alpha=None):
        V = np.asarray(V, float); F = orient(np.asarray(F, int))
        if not closed(F): s.bad += 1; print('OPEN', slot, s.bone, len(F), flush=True)
        if volume(V, F) < 0: F = F[:, ::-1]
        o = P(*s.at[s.bone]); fn = np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]])
        al = np.ones(len(V)) if alpha is None else np.asarray(alpha, float)
        if smooth:
            vn = np.zeros_like(V)
            for i in range(3): np.add.at(vn, F[:, i], fn)
            W, G, nrm = V, F, vn
        else:
            W = V[F].reshape(-1, 3); G = np.arange(len(W)).reshape(-1, 3); nrm = np.repeat(fn, 3, 0); al = al[F].reshape(-1)
        ax = np.abs(nrm).argmax(1); R = W - o
        uv = np.where((ax == 0)[:, None], R[:, [2, 1]], np.where((ax == 1)[:, None], R[:, [0, 2]], R[:, [0, 1]]))
        code = (s.order.index(s.bone) * 8 + s.group) / 255.
        # The game's space is left handed, the builder's right handed: swapping y and z mirrors, so the faces turn round.
        s.k.add(W[:, [0, 2, 1]], G[:, ::-1], code, smooth, slot, uv=uv, free=al)

    def sweep(s, slot, rings, smooth=False, tip0=None, tip1=None, alpha=None, loop=False):
        """rings of equally many points joined to a skin; the ends are closed flat or run to a tip"""
        R = [np.asarray(r, float) for r in rings]; n = len(R[0]); m = len(R); V = list(np.concatenate(R)); F = []
        for i in range(m if loop else m - 1):
            a0 = i * n; b0 = ((i + 1) % m) * n
            for j in range(n): k = (j + 1) % n; F += [(a0 + j, a0 + k, b0 + k), (a0 + j, b0 + k, b0 + j)]
        if not loop:
            V.append(R[0].mean(0) if tip0 is None else np.asarray(tip0, float)); c0 = len(V) - 1; V.append(R[-1].mean(0) if tip1 is None else np.asarray(tip1, float)); c1 = len(V) - 1; e = (m - 1) * n
            F += [((j + 1) % n, j, c0) for j in range(n)] + [(e + j, e + (j + 1) % n, c1) for j in range(n)]
        V = np.array(V); F = np.array(F)
        if alpha is not None: alpha = np.concatenate([np.repeat(np.asarray(alpha, float)[:m], n), [alpha[0], alpha[-1]] if not loop else []])
        if not smooth or loop or tip0 is not None or tip1 is not None: s.put(slot, V, F, smooth, alpha); return
        s._round(slot, V, F, n, m)

    def _round(s, slot, V, F, n, m):
        """a tube with smooth sides and hard flat ends: written as one solid for the check, shaded in two goes"""
        F = orient(F)
        if volume(V, F) < 0: F = F[:, ::-1]
        if not closed(F): s.bad += 1; print('OPEN', slot, s.bone, len(F), flush=True)
        k = 2 * n * (m - 1); o = P(*s.at[s.bone]); code = (s.order.index(s.bone) * 8 + s.group) / 255.
        for part, sm in ((F[:k], True), (F[k:], False)):
            fn = np.cross(V[part[:, 1]] - V[part[:, 0]], V[part[:, 2]] - V[part[:, 0]])
            if sm:
                vn = np.zeros_like(V)
                for i in range(3): np.add.at(vn, part[:, i], fn)
                W, G, nrm = V, part, vn
            else:
                W = V[part].reshape(-1, 3); G = np.arange(len(W)).reshape(-1, 3); nrm = np.repeat(fn, 3, 0)
            used = np.unique(G); back = np.zeros(len(W), int); back[used] = np.arange(len(used)); W = W[used]; G = back[G]; nrm = nrm[used]
            ax = np.abs(nrm).argmax(1); R = W - o
            uv = np.where((ax == 0)[:, None], R[:, [2, 1]], np.where((ax == 1)[:, None], R[:, [0, 2]], R[:, [0, 1]]))
            s.k.add(W[:, [0, 2, 1]], G[:, ::-1], code, sm, slot, uv=uv, free=np.ones(len(W)))

    def ring(s, c, d, r, seg, a=None, b=None, flat=1., roll=0.):
        d, x, y = frame(d)
        if a is not None: x = U(a); y = np.cross(d, x)
        an = roll + np.arange(seg) * 2 * PI / seg
        return np.asarray(c, float) + np.cos(an)[:, None] * x * r + np.sin(an)[:, None] * y * r * flat

    def tube(s, slot, path, rad, seg=8, smooth=True, flat=1.):
        Pth = np.asarray(path, float); m = len(Pth); rad = np.broadcast_to(np.asarray(rad, float), (m,)); T = np.gradient(Pth, axis=0); seg = s.n(seg)
        d0, x, _ = frame(T[0]); rings = []
        for i in range(m):
            t = U(T[i]); x = U(x - t * (x @ t)); rings.append(s.ring(Pth[i], t, rad[i], seg, a=x, flat=flat))
        s.sweep(slot, rings, smooth)

    def cyl(s, slot, p0, p1, r0, r1=None, seg=10, smooth=True):
        s.tube(slot, [p0, p1], [r0, r0 if r1 is None else r1], seg, smooth)

    def barrel(s, slot, ys, rx, rz, cx=0., cz=0., seg=14, smooth=True):
        seg = s.n(seg); an = np.arange(seg) * 2 * PI / seg
        s.sweep(slot, [np.stack([cx + np.sin(an) * a, np.full(seg, y), cz + np.cos(an) * b], 1) for y, a, b in zip(ys, rx, rz)], smooth)

    def box(s, slot, c, h, ax=None, top=1., smooth=False):
        """a block around c with half sizes h along the axes ax (rows); top < 1 narrows the upper end"""
        c = P(*c); A = np.eye(3) if ax is None else np.array([U(a) for a in ax]); q = [(-1, -1), (1, -1), (1, 1), (-1, 1)]
        lo = [c + A[0] * h[0] * i + A[2] * h[2] * j - A[1] * h[1] for i, j in q]; hi = [c + (A[0] * h[0] * i + A[2] * h[2] * j) * top + A[1] * h[1] for i, j in q]
        s.sweep(slot, [lo, hi], smooth)

    def dirs(s, th, ph):
        th, ph = np.broadcast_arrays(np.asarray(th, float), np.asarray(ph, float)); return np.stack([np.sin(th) * np.sin(ph), np.cos(th), np.sin(th) * np.cos(ph)], -1)

    def shell(s, slot, c, R, th, ph, thick=.022, nu=6, nv=8, rivets=0, rslot='iron', rr=.014, ax=None, smooth=True):
        """a bent plate: a patch of an egg around c with radii R, th from the top (degrees), ph around from the front"""
        nu = s.n(nu); nv = s.n(nv); c = P(*c); R = P(*R); t = np.radians(np.linspace(th[0], th[1], nu + 1)); p = np.radians(np.linspace(ph[0], ph[1], nv + 1)); full = abs(ph[1] - ph[0]) >= 359.9
        D = s.dirs(t[:, None], p[None, :]); A = np.eye(3) if ax is None else np.array([U(a) for a in ax]).T
        O = c + (D * R) @ A.T; I = c + (D * (R - thick)) @ A.T; w = nv + 1; V = np.concatenate([O.reshape(-1, 3), I.reshape(-1, 3)]); n = (nu + 1) * w; F = []
        for i in range(nu):
            for j in range(nv):
                a, b, e, f = i * w + j, i * w + j + 1, (i + 1) * w + j + 1, (i + 1) * w + j
                F += [(a, b, e), (a, e, f), (n + b, n + a, n + f), (n + b, n + f, n + e)]
        for j in range(nv):          # the two rims along th
            for i in (0, nu):
                a, b = i * w + j, i * w + j + 1; F += [(b, a, n + a), (b, n + a, n + b)] if i == 0 else [(a, b, n + b), (a, n + b, n + a)]
        for i in range(nu if not full else 0):          # the two rims along ph (a whole turn has none)
            for j in (0, nv):
                a, b = i * w + j, (i + 1) * w + j; F += [(a, b, n + b), (a, n + b, n + a)]
        V = np.array(V); F = np.array(F); q = np.round(V * 20000).astype(np.int64); _, first, inv = np.unique(q, axis=0, return_index=True, return_inverse=True); inv = inv.ravel()
        F = inv[F]; F = F[(F[:, 0] != F[:, 1]) & (F[:, 1] != F[:, 2]) & (F[:, 0] != F[:, 2])]; V = V[first]
        s.put(slot, V, F, smooth)
        if rivets and not s.far:
            tt = np.radians(th); pp = np.radians(ph); m = np.radians(5.)
            for k in range(rivets):
                f = (k + .5) / rivets * 4; e = int(f); u = f - e
                a, b = ((tt[0] + m, pp[0] + (pp[1] - pp[0]) * u), (tt[0] + (tt[1] - tt[0]) * u, pp[1] - m), (tt[1] - m, pp[1] - (pp[1] - pp[0]) * u), (tt[1] - (tt[1] - tt[0]) * u, pp[0] + m))[e]
                d = s.dirs(a, b); s.rivet(rslot, c + (d * R) @ A.T, (d / R) @ A.T, rr)

    def rivet(s, slot, p, d, r=.013):
        if s.far: return
        d = U(d); s.sweep(slot, [s.ring(p - d * r * .3, d, r, 5), s.ring(p + d * r * .55, d, r * .62, 5)])

    def torus(s, slot, c, d, R, r, seg=14, sec=5, flat=1., smooth=True):
        seg = s.n(seg); d, x, y = frame(d); rings = []
        for i in range(seg):
            a = i * 2 * PI / seg; o = np.cos(a) * x + np.sin(a) * y * flat; rings.append([P(*c) + o * (R + r * math.cos(b)) + d * r * math.sin(b) for b in np.arange(sec) * 2 * PI / sec])
        s.sweep(slot, rings, smooth, loop=True)

    def blob(s, slot, c, rad, sub=1, rough=.2, smooth=True, freq=1.7):
        V, F = _ico(0 if s.far else sub); rad = np.broadcast_to(np.asarray(rad, float), (3,))
        V = V * (1 + rough * kitlib.fbm(V * freq + s.rng.random(3) * 40, 1., 3))[:, None]; s.put(slot, P(*c) + V * rad, F, smooth)

    def shard(s, slot, p, d, L, r, n=5, tip=.35, foot=.7, flat=1., roll=0.):
        """a grown crystal: clear at the tip (alpha 1), milky at the root (alpha .75)"""
        p = P(*p); d = U(d); s.sweep(slot, [s.ring(p, d, r * foot, n, flat=flat, roll=roll), s.ring(p + d * L * (1 - tip), d, r, n, flat=flat, roll=roll)], False, tip0=p - d * r * .2, tip1=p + d * L, alpha=[.75, .9, 1.])

    def chain(s, slot, p0, p1, sag, links=10, R=.026, r=.008):
        p0 = P(*p0); p1 = P(*p1); t = (np.arange(links) + .5) / links; pts = p0 + (p1 - p0) * t[:, None] - P(0, 1, 0) * (4 * sag * t * (1 - t))[:, None]
        if s.far: s.tube(slot, [p0] + list(pts[1::3]) + [p1], r * 1.6, 4, False); return
        T = np.gradient(pts, axis=0)
        for i in range(links):
            d, x, y = frame(T[i]); s.torus(slot, pts[i], x if i % 2 else y, R, r, 6, 4, .62, False)

    def strap(s, slot, path, out, wide, thick=.016):
        """a band along a path; out is the way it faces at each point"""
        Pth = np.asarray(path, float); T = np.gradient(Pth, axis=0); rings = []
        for p, t, o in zip(Pth, T, out):
            t = U(t); o = U(np.asarray(o, float) - t * (np.asarray(o, float) @ t)); w = np.cross(t, o) * wide / 2; rings.append([p - w, p + w, p + w + o * thick, p - w + o * thick])
        s.sweep(slot, rings)


# ------------------------------------------------------------------ the extraction sentinel

def sentinel(b):
    B = SENTINEL
    # hips: a yoke of dark iron, brass hip caps, a belt and a riveted apron
    b.on('Hips'); b.box('iron', (0, 1.22, 0), (.29, .13, .19), top=.86)
    for s in (-1, 1): b.cyl('brass', (s * .29, 1.17, 0), (s * .365, 1.17, 0), .125, .105, 10)
    b.barrel('leather', [1.335, 1.39], [.30, .30], [.215, .215], seg=10, smooth=False); b.box('brass', (0, 1.362, .222), (.045, .04, .014))
    b.box('enamel', (0, 1.10, .205), (.15, .125, .02), ax=((1, 0, 0), (0, 1, .13), (0, -.13, 1)), top=.8)
    for x, y in ((-.11, 1.18), (.11, 1.18), (-.09, 1.02), (.09, 1.02)): b.rivet('iron', (x, y, .228 + (1.1 - y) * .13), (0, .1, 1), .016)
    # spine: a column with flanges and two pistons
    b.on('Spine'); b.tube('iron', [(0, 1.32, 0), (0, 1.62, -.02)], .135, 10)
    for y in (1.42, 1.53): b.cyl('brass', (0, y - .016, -.01), (0, y + .016, -.01), .17, None, 10)
    for s in (-1, 1): b.tube('brass', [(s * .19, 1.33, -.07), (s * .27, 1.62, -.07)], .028, 6)
    # chest: the kiln, hooped, with the firebox in front
    b.on('Chest'); b.barrel('iron', [1.56, 1.64, 1.90, 2.10, 2.19], [.36, .47, .52, .46, .30], [.27, .36, .40, .36, .24])
    for y, rx, rz in ((1.66, .49, .375), (2.07, .485, .375)): b.barrel('brass', [y - .022, y + .022], [rx, rx], [rz, rz], smooth=True)
    b.box('iron', (0, 1.84, .375), (.215, .205, .055))                      # the firebox, proud of the barrel
    for i, (x, y, r) in enumerate(((-.10, 1.76, .075), (.09, 1.75, .07), (0, 1.86, .085), (-.11, 1.93, .06), (.10, 1.94, .065), (0, 1.69, .06))):
        b.blob('coals', (x, y, .425), (r, r, .035), 1, .32, False, 2.4)     # the furnace heart: faceted coals, not a ball
    b.on('Chest', 2)                                                       # the hatch: breaks away with the tank plate
    for x in (-.12, -.06, 0, .06, .12): b.box('iron', (x, 1.84, .468), (.011, .185, .011))
    for y in (1.665, 2.015): b.box('enamel', (0, y, .462), (.235, .035, .026))
    for x in (-.215, .215): b.box('enamel', (x, 1.84, .462), (.032, .21, .026))
    for x in (-.215, .215):
        for y in (1.68, 1.84, 2.0): b.rivet('iron', (x, y, .49), (0, 0, 1), .017)
    b.on('Chest')
    for s in (-1, 1):                                                      # riveted cheek plates and the back plate
        b.shell('enamel', (0, 1.86, 0), (.555, .40, .435), (52, 118), (s * 34, s * 92) if s > 0 else (-92, -34), .028, 3, 3, 8, smooth=False)
    b.shell('enamel', (0, 1.88, 0), (.55, .40, .43), (50, 105), (118, 242), .028, 2, 5, 10, smooth=False)
    for s in (-1, 1):                                                      # leather over the shoulders, with buckles
        pts = [(s * .27, 1.98, -.37), (s * .29, 2.215, -.04), (s * .28, 2.13, .31), (s * .305, 1.74, .405)]
        b.strap('leather', pts, [(0, .3, -1), (0, 1, 0), (0, .5, 1), (s * .3, 0, 1)], .075); b.box('brass', (s * .30, 1.80, .42), (.05, .035, .014), ax=((1, 0, 0), (0, 1, .1), (0, -.1, 1)))
    b.tube('iron', [(-.22, 2.10, -.25), (-.245, 2.42, -.33), (-.25, 2.72, -.365)], [.09, .08, .092], 9)          # the flue
    b.cyl('brass', (-.222, 2.14, -.26), (-.228, 2.21, -.278), .105, None, 9); b.cyl('soot', (-.25, 2.70, -.362), (-.252, 2.755, -.368), .108, .10, 9)
    b.tube('iron', [(.20, 2.10, -.26), (.215, 2.44, -.33)], [.062, .058], 7); b.cyl('soot', (.215, 2.42, -.326), (.217, 2.465, -.334), .072, None, 7)
    b.cyl('brass', (-.27, 1.84, -.47), (.27, 1.84, -.47), .15, None, 10)                                          # the harvest tank
    for x in (-.285, .285): b.cyl('iron', (x - .02, 1.84, -.47), (x + .02, 1.84, -.47), .165, None, 10)
    for x in (-.12, .12): b.torus('leather', (x, 1.84, -.47), (1, 0, 0), .152, .014, 10, 4)
    b.chain('iron', (-.43, 2.0, .27), (-.33, 1.50, .30), .10, 11); b.chain('iron', (.31, 1.76, -.50), (.31, 1.36, -.17), .12, 9)
    # neck and head: a lantern under a yellow hood, one lamp eye
    b.on('Neck'); b.cyl('iron', (0, 2.0, .06), (0, 2.14, .11), .15, .115, 9)
    b.on('Head'); b.box('iron', (0, 2.29, .21), (.175, .135, .165), top=.84)
    b.shell('enamel', (0, 2.29, .20), (.25, .24, .255), (4, 76), (0, 360), .026, 3, 8, 0, smooth=False); b.torus('iron', (0, 2.348, .20), (0, 1, 0), .243, .017, 8, 4, 1.02, False)
    b.cyl('iron', (0, 2.27, .34), (0, 2.27, .392), .105, None, 10); b.torus('brass', (0, 2.27, .396), (0, 0, 1), .108, .024, 12, 5)
    for s in (-1, 1): b.cyl('brass', (s * .175, 2.25, .21), (s * .225, 2.25, .21), .055, .042, 7)
    b.box('brass', (0, 2.165, .36), (.10, .03, .028)); b.tube('iron', [(.10, 2.44, .10), (.105, 2.60, .08)], .016, 5); b.blob('brass', (.105, 2.615, .078), .03, 1, 0)
    b.on('Head', 1); an = np.arange(8) * 2 * PI / 8                          # the lens: the scanner the parts system breaks
    b.sweep('lamp', [np.stack([np.cos(an) * r, 2.27 + np.sin(an) * r, np.full(8, z)], 1) for r, z in ((.094, .39), (.086, .42), (.05, .438))], False, tip1=(0, 2.27, .446))
    for s, n in ((-1, 'L'), (1, 'R')):
        x = s * .5967
        # shoulders: a yellow dome with a brass rim, moss on top
        b.on('UpperArm.' + n); b.tube('iron', [(x, 2.03, 0), (x, 1.63, 0)], [.10, .09], 8); b.tube('brass', [(x + s * .085, 1.98, -.05), (x + s * .085, 1.66, -.05)], .024, 5)
        b.shell('enamel', (x + s * .02, 2.07, 0), (.255, .235, .265), (4, 78), (0, 360), .028, 3, 8, 0, smooth=False); b.torus('iron', (x + s * .02, 2.118, 0), (0, 1, 0), .252, .017, 8, 4, 1.04, False)
        b.shell('enamel', (x + s * .03, 2.05, 0), (.30, .27, .31), (74, 104), (s * 20, s * 200) if s > 0 else (-200, -20), .028, 1, 6, 8, smooth=False)
        b.strap('leather', [(x + s * .02, 2.10, -.265), (x + s * .02, 2.24, -.16), (x + s * .02, 2.31, 0), (x + s * .02, 2.24, .16), (x + s * .02, 2.10, .265)], [(0, .4, -1), (0, .8, -.6), (0, 1, 0), (0, .8, .6), (0, .4, 1)], .06, .014)
        for a in np.arange(8) * PI / 4 + .39: b.rivet('iron', (x + s * .02 + math.sin(a) * .236, 2.16, math.cos(a) * .245), (math.sin(a), .45, math.cos(a)), .019)
        b.blob('moss', (x - s * .07, 2.285, -.07), (.075, .028, .06), 1, .35); b.blob('moss', (x + s * .09, 2.265, .09), (.05, .022, .045), 1, .35)
        b.on('Forearm.' + n); b.cyl('brass', (x - .125, 1.574, 0), (x + .125, 1.574, 0), .112, None, 9)
        # thighs, knees, shins and feet
        lx = s * .2088
        b.on('Thigh.' + n); b.tube('iron', [(lx, 1.12, 0), (lx, .70, 0)], [.135, .115], 8)
        b.shell('enamel', (lx + s * .01, .93, 0), (.20, .28, .21), (30, 150), (-80, 80), .026, 3, 4, 6, smooth=False)
        b.on('Shin.' + n); b.cyl('brass', (lx - .145, .634, 0), (lx + .145, .634, 0), .12, None, 9); b.tube('iron', [(lx, .60, 0), (lx, .17, 0)], [.105, .12], 8)
        b.shell('enamel', (lx, .40, 0), (.18, .27, .19), (26, 152), (-82, 82), .026, 3, 4, 6, smooth=False); b.blob('moss', (lx + s * .05, .615, -.10), (.05, .035, .04), 1, .35)
        b.on('Foot.' + n); q = [(-1, -1), (1, -1), (1, 1), (-1, 1)]
        b.sweep('iron', [[(lx + i * .165, 0, .08 + j * .27) for i, j in q], [(lx + i * .125, .17, .03 + j * .19) for i, j in q]])
        b.box('brass', (lx, .07, .33), (.145, .068, .05)); b.blob('moss', (lx - s * .03, .18, .10), (.07, .025, .08), 1, .35)
    # the right arm drills, the left arm grips
    x = .5967; b.on('Forearm.R'); b.cyl('enamel', (x, 1.50, 0), (x, 1.19, 0), .15, .165, 10); b.cyl('brass', (x, 1.20, 0), (x, 1.135, 0), .18, None, 10)
    for a in np.arange(6) * PI / 3: b.rivet('iron', (x + math.sin(a) * .158, 1.44, math.cos(a) * .158), (math.sin(a), 0, math.cos(a)), .016)
    b.tube('leather', [(x + .13, 1.52, -.09), (x + .19, 1.36, -.12), (x + .155, 1.21, -.08)], .022, 5)
    b.on('Hand.R'); b.cyl('iron', (x, 1.14, 0), (x, 1.0, 0), .135, .10, 9); b.torus('brass', (x, 1.0, 0), (0, 1, 0), .098, .017, 10, 4)
    prof = ((1.02, .10), (.93, .128), (.82, .108), (.71, .084), (.62, .06))
    b.sweep('iron', [b.ring((x, y, 0), (0, -1, 0), r, 6, roll=i * .52) for i, (y, r) in enumerate(prof)], False)             # a cut, twisted bit
    b.shard('crystal', (x, .64, 0), (0, -1, 0), .27, .058, 6, .7, .9)                                                          # its point
    for i in range(6 if b.far else 12):                                                                                       # three spiral rows of crystal teeth
        t = (i // 3 + .5) / 4 if not b.far else (i // 3 + .5) / 2; a = (i % 3) * PI * 2 / 3 + t * 2.6; y = 1.0 - t * .36; r = .125 - t * .06
        b.shard('crystal', (x + math.sin(a) * r * .8, y, math.cos(a) * r * .8), (math.sin(a) * .85, -.75, math.cos(a) * .85), .12 - t * .03, .034 - t * .008, 4, .55, .8, .55, a)
    x = -.5967; b.on('Forearm.L'); b.box('enamel', (x, 1.335, 0), (.125, .185, .135), top=.9); b.box('brass', (x, 1.165, 0), (.135, .03, .145))
    for z in (-.139, .139):
        for y in (1.25, 1.42): b.rivet('iron', (x, y, z), (0, 0, z), .017)
    b.tube('brass', [(x - .13, 1.50, -.03), (x - .155, 1.22, -.03)], .026, 5)
    b.on('Hand.L'); b.cyl('iron', (x, 1.135, 0), (x, 1.03, 0), .12, .105, 9)
    for a in (PI / 2, PI * 7 / 6, PI * 11 / 6):
        ca, sa = math.cos(a), math.sin(a); p = P(x + ca * .085, 1.03, sa * .085)
        b.tube('iron', [p, p + (ca * .10, -.17, sa * .10), p + (ca * .075, -.33, sa * .075), p + (-ca * .02, -.44, -sa * .02)], [.042, .038, .03, .009], 5, False); b.blob('brass', p + (ca * .10, -.17, sa * .10), .045, 1, 0)


# ------------------------------------------------------------------ the repair construct

def construct(b):
    B = CONSTRUCT
    # the hull: two brass wing cases over an iron tray, hunched at the back, a seam of iron down the middle
    b.on('Spine'); c = (0, .565, -.02); R = (.30, .265, .43)
    b.shell('brass', c, R, (8, 90), (5, 175), .02, 6, 7, 9, 'iron', .011); b.shell('brass', c, R, (8, 90), (185, 355), .02, 6, 7, 9, 'iron', .011)
    t = np.radians(np.linspace(-84, 84, 9)); b.tube('iron', [(0, c[1] + math.cos(a) * (R[1] + .004), c[2] + math.sin(a) * (R[2] + .004)) for a in t], .017, 5)
    b.shell('iron', c, (.285, .085, .405), (95, 150), (0, 360), .02, 2, 10); b.torus('iron', (0, .552, -.02), (0, 1, 0), .30, .016, 14, 4, 1.43)
    b.shell('brass', (0, .655, -.22), (.21, .17, .22), (6, 86), (0, 360), .02, 4, 10); b.torus('iron', (0, .672, -.22), (0, 1, 0), .208, .013, 12, 4)
    # the round glass belly with its light
    b.blob('glass', (0, .40, .0), .215, 2, 0); b.blob('lamp', (0, .40, .0), (.07, .09, .07), 1, .25, False, 2.6); b.torus('brass', (0, .49, .0), (0, 1, 0), .195, .02, 12, 4)
    for a in (PI / 4, PI * 3 / 4, PI * 5 / 4, PI * 7 / 4): b.tube('brass', [(math.cos(a) * .197, .49, math.sin(a) * .197), (math.cos(a) * .215, .37, math.sin(a) * .215), (math.cos(a) * .12, .215, math.sin(a) * .12)], .011, 4)
    # a bundle of glowing rods in a quiver on the back
    d = U((0, .9, -.44)); o = P(0, .745, -.17); b.cyl('brass', o - d * .02, o + d * .11, .082, .09, 9); b.torus('iron', o + d * .11, d, .088, .012, 10, 4)
    for i, (u, v, L) in enumerate(((0, 0, .40), (.045, .01, .33), (-.045, .015, .35), (.012, .05, .30), (-.02, -.045, .28))):
        p = o + P(u, 0, 0) + np.cross(d, (1, 0, 0)) * v; b.tube('lamp', [p + d * .08, p + d * L], .0155, 5, False); b.cyl('brass', p + d * L, p + d * (L + .028), .021, None, 5)
    # the wind up key
    b.on('Tail1'); b.tube('brass', [(0, .70, -.43), (0, .725, -.535)], .014, 5); b.torus('brass', (0, .735, -.585), (1, 0, 0), .05, .012, 10, 4)
    # the head hangs low: two round eyes under lids that slope down at the outside (sad)
    b.on('Chest'); b.cyl('iron', (0, .585, .35), (0, .575, .455), .12, .10, 9)
    b.on('Head'); h = P(0, .575, .545); b.blob('brass', h, (.13, .118, .125), 2, 0); b.torus('iron', h + (0, 0, -.01), (0, .25, 1), .128, .011, 12, 4)
    for s in (-1, 1):
        e = h + (s * .058, .012, .108); d = U((s * .22, 0, 1)); an = np.arange(8) * 2 * PI / 8; d, ex, ey = frame(d)
        b.torus('iron', e, d, .046, .011, 10, 4); b.sweep('lamp', [e + (np.cos(an)[:, None] * ex + np.sin(an)[:, None] * ey) * r + d * z for r, z in ((.042, 0), (.036, .014))], False, tip1=e + d * .02)
        lid = (U((1, -s * .36, 0)), U((s * .36, 1, .35)), U((0, -.35, 1))); b.box('brass', e + (s * .004, .036, .02), (.058, .011, .03), ax=lid)
    b.tube('iron', [h + (0, .11, -.02), h + (.0, .22, -.07)], .008, 4); b.blob('lamp', h + (0, .235, -.075), .02, 1, 0, False)
    # two tool arms under the chin: the weld arm (it breaks) and a fork
    b.on('Chest', 1); b.tube('iron', [(-.12, .52, .40), (-.185, .43, .56), (-.14, .345, .70)], [.026, .023, .02], 5); b.blob('brass', (-.185, .43, .56), .034, 1, 0)
    b.cyl('brass', (-.14, .345, .70), (-.128, .315, .765), .03, .017, 6); b.blob('lamp', (-.126, .31, .772), .017, 1, 0, False)
    b.on('Chest'); b.tube('iron', [(.12, .52, .40), (.185, .44, .55), (.14, .385, .675)], [.026, .023, .02], 5); b.blob('brass', (.185, .44, .55), .034, 1, 0)
    for u in (-.035, .035): b.tube('iron', [(.14, .385, .675), (.14 + u, .375, .73), (.14 + u * .7, .37, .785)], [.014, .012, .006], 4, False)
    # four legs: iron struts, brass joints, pointed feet
    for leg in ('Fore', 'Hind'):
        for s, n in ((1, 'L'), (-1, 'R')):
            u, l, f, t = (P(*B[leg + k + '.' + n]) for k in ('Upper', 'Lower', 'Foot', 'Toe'))
            b.on(leg + 'Upper.' + n); b.blob('brass', u, .058, 1, 0); b.tube('iron', [u, l], [.04, .034], 6)
            b.on(leg + 'Lower.' + n); b.blob('brass', l, .052, 1, 0); b.tube('iron', [l, f], [.034, .028], 6); m = (l + f) / 2; out = U((m[0], 0, 0))
            b.box('brass', m + out * .03, (.012, .085, .04), ax=(out, U(f - l), np.cross(out, U(f - l))))
            b.on(leg + 'Foot.' + n); b.blob('brass', f, .038, 1, 0); b.tube('brass', [f, (f + t) / 2 + (0, -.01, 0), t + (0, -.02, 0)], [.03, .022, .006], 5, False)


# ------------------------------------------------------------------ three plain beasts

def burrower(b):
    """Ash Burrower: a roof of ash plates down the back, a shovel beak, digging claws, ember crystal between the plates."""
    b.on('Chest', 1); rows = (('Chest', .43, .47, .24, .19), ('Spine', .23, .485, .275, .21), ('Spine', .02, .49, .29, .22), ('Pelvis', -.19, .50, .28, .21), ('Pelvis', -.38, .50, .24, .18), ('Tail1', -.52, .48, .16, .13))
    for i, (bone, z, y, rx, rz) in enumerate(rows):
        b.on(bone, 1); b.shell('ash', (0, y - .14, z), (rx, .20 + .012 * (i % 2), rz), (6, 74), (0, 360), .026, 2, 7, ax=((1, 0, 0), (0, 1, -.28), (0, .28, 1)), smooth=False)
        for s in (-1, 1): b.shell('slag', (s * (rx * .82), y - .13, z - .02), (.085, .16, rz * .8), (20, 110), (s * 30, s * 150) if s > 0 else (-150, -30), .02, 3, 3)
    for bone, z, y, L in (('Chest', .34, .52, .16), ('Spine', .12, .545, .21), ('Pelvis', -.10, .555, .24), ('Pelvis', -.30, .55, .19), ('Tail1', -.46, .53, .13)):
        b.on(bone); b.shard('crystal', (0, y, z), (0, 1, -.45), L, .034, 5); b.shard('crystal', (.05, y - .02, z - .03), (.5, 1, -.5), L * .6, .024, 4); b.shard('crystal', (-.05, y - .02, z + .02), (-.5, 1, -.3), L * .55, .022, 4)
    b.on('Head', 2); h = P(0, .5949, .553)                                    # the digging beak
    b.sweep('horn', [[h + (-.085, .045, -.03), h + (.085, .045, -.03), h + (.07, -.03, -.02), h + (-.07, -.03, -.02)], [h + (-.06, .03, .10), h + (.06, .03, .10), h + (.05, -.035, .10), h + (-.05, -.035, .10)]], False, tip1=h + (0, -.055, .20))
    b.on('Head'); b.shell('slag', h + (0, -.03, -.02), (.105, .11, .12), (5, 80), (0, 360), .02, 3, 8)
    for s in (-1, 1): b.blob('lamp', h + (s * .075, .028, .035), (.014, .02, .022), 1, .1, False)
    for n, s in (('L', 1), ('R', -1)):
        f = P(*BURROWER['ForeFoot.' + n]); b.on('ForeFoot.' + n)
        for k in (-1, 0, 1): b.tube('horn', [f + (k * .035, -.02, .03), f + (k * .05, -.045, .12), f + (k * .055, -.07, .19)], [.02, .016, .004], 4, False)
        u = P(*BURROWER['ForeUpper.' + n]); b.on('ForeUpper.' + n); b.shell('ash', u + (-s * .04, .0, 0), (.10, .10, .11), (10, 95), (0, 360), .02, 3, 6)
        u = P(*BURROWER['HindUpper.' + n]); b.on('HindUpper.' + n); b.shell('ash', u + (-s * .05, .0, 0), (.11, .10, .12), (10, 95), (0, 360), .02, 3, 6)


def ambusher(b):
    """Glasswing Ambusher: fans of thin clear blades along the wing bones, a crest of blades (its shard gland), chitin on the back."""
    A = AMBUSHER
    for n, s in (('L', -1), ('R', 1)):
        a, f, h = (P(*A['Wing' + k + '.' + n]) for k in ('Arm', 'Fore', 'Hand'))
        for bone, p0, p1, cnt, L in (('WingArm.' + n, a, f, 4, .34), ('WingFore.' + n, f, h, 6, .50)):
            b.on(bone, 1); d = U(p1 - p0)
            for i in range(cnt):
                t = (i + .6) / cnt; p = p0 + (p1 - p0) * t + (0, .02, 0); back = U(P(s * (.15 + .35 * t), .62, -.78)); b.shard('crystal', p, back, L * (.9 + .6 * math.sin(t * PI)), .085, 4, .5, .5, .14, .2 * i)
            b.on(bone); b.tube('chitin', [p0 + (0, .03, 0), p1 + (0, .03, 0)], [.035, .028], 5, False)
            for i in range(3): b.shard('crystal', p0 + (p1 - p0) * (i + .5) / 3 + (0, .04, 0), (0, 1, -.3), .11, .022, 4)
        b.on('WingHand.' + n, 1)
        for i in range(4): ang = (i - 1.5) * .42; b.shard('crystal', h, U(P(s * math.cos(ang) * .9, .3, -math.sin(ang) - .55)), .62 - .07 * abs(i - 1.5), .075, 4, .5, .5, .14, i)
    b.on('Head', 2); h = P(*A['Head'])
    for i, (x, tilt, L) in enumerate(((0, 0, .46), (-.05, -.5, .34), (.05, .5, .34), (-.085, -.95, .22), (.085, .95, .22))): b.shard('crystal', h + (x, .06, -.03), (tilt * .7, 1, -.55), L, .045, 4, .5, .6, .22)
    b.on('Head')
    for s in (-1, 1): b.blob('lamp', h + (s * .062, .035, .075), (.013, .017, .02), 1, .1, False)
    for bone, z, y, rx in (('Chest', .34, .60, .15), ('Spine', .16, .60, .17), ('Spine', -.02, .61, .17), ('Pelvis', -.20, .615, .15)):
        b.on(bone); b.shell('chitin', (0, y - .12, z), (rx, .18, .14), (5, 72), (0, 360), .02, 3, 8, ax=((1, 0, 0), (0, 1, -.3), (0, .3, 1)))
        b.shard('crystal', (0, y + .04, z - .02), (0, 1, -.5), .26, .045, 4, .5, .6, .22)
    for bone in ('Tail2', 'Tail4', 'Tail6'):
        b.on(bone); p = P(*A[bone]); b.shard('crystal', p + (0, .03, 0), (0, 1, -.7), .24, .04, 4, .5, .6, .22)
    b.on('Tail8'); p = P(*A['Tail8']); b.shard('crystal', p, (0, .12, -1), .50, .08, 4, .5, .5, .16)
    for s in (-1, 1): b.shard('crystal', p, (s * .6, .1, -1), .32, .06, 4, .5, .5, .16)


def caster(b):
    """Furnace Caster: an iron mask with lit eyes, slag plates with ember vents on shoulders and haunches, bands and chains to the crucible."""
    C = CASTER; h = P(*C['Head']); b.on('Head')
    b.shell('iron', h + (0, -.05, .09), (.14, .15, .23), (8, 84), (0, 360), .022, 3, 8, 8, 'brass', .013, smooth=False); b.box('iron', h + (0, .03, .30), (.045, .022, .06), ax=((1, 0, 0), (0, 1, .35), (0, -.35, 1)), top=.7)
    for s in (-1, 1):
        b.blob('lamp', h + (s * .105, .04, .17), (.016, .022, .032), 1, .1, False); b.tube('horn', [h + (s * .10, .08, -.04), h + (s * .17, .15, -.08), h + (s * .19, .24, -.04)], [.032, .024, .006], 5, False)
    b.on('Jaw'); j = P(*C['Jaw']); b.box('iron', j + (0, -.045, .02), (.065, .018, .075), top=.8)
    for n, s in (('L', -1), ('R', 1)):
        for bone, dz, rr in (('ForeUpper.' + n, .0, .15), ('HindUpper.' + n, .0, .17)):
            u = P(*C[bone]); b.on(bone); c = u + (s * .03, .05, dz)
            b.shell('slag', c, (rr, rr * 1.15, rr * 1.2), (12, 110), (s * 20, s * 160) if s > 0 else (-160, -20), .03, 3, 4, 6, 'iron', .014, smooth=False)
            for k in range(3): b.box('coals', c + (s * rr * (.985 - .03 * abs(k - 1)), .05 - k * .05, -.045 + k * .045), (.008, .011, .042), ax=((1, 0, 0), (0, 1, .4), (0, -.4, 1)))
            b.shard('crystal', c + (s * rr * .5, rr * .8, 0), (s * .5, 1, -.2), .16, .03, 5)
        f = P(*C['ForeLower.' + n]); b.on('ForeLower.' + n); b.torus('iron', f + (0, -.10, .01), (0, 1, .1), .068, .014, 8, 4)
        f = P(*C['HindLower.' + n]); b.on('HindLower.' + n); b.torus('iron', f + (0, -.08, -.08), (0, 1, -.8), .07, .014, 8, 4)
    b.on('Chest'); b.torus('iron', (0, .70, .40), (0, .12, 1), .245, .022, 12, 4, 1.12); b.box('brass', (0, .975, .43), (.04, .03, .03))
    for a in np.arange(8) * PI / 4 + .4: b.rivet('brass', (math.cos(a) * .268, .70 + math.sin(a) * .30, .40 - math.sin(a) * .035), (math.cos(a), math.sin(a), 0), .014)
    b.on('Pelvis'); b.torus('iron', (0, .72, -.30), (0, .1, 1), .25, .022, 12, 4, 1.1)
    b.on('Spine')
    for s in (-1, 1): b.chain('iron', (s * .20, .93, .40), (s * .13, .99, .16), .03, 6, .022, .007); b.chain('iron', (s * .20, .95, -.28), (s * .13, .99, -.06), .03, 6, .022, .007)
    for z in (.30, .12, -.08, -.26): b.shell('slag', (0, .80, z), (.15, .13, .11), (8, 70), (0, 360), .024, 2, 6, ax=((1, 0, 0), (0, 1, -.25), (0, .25, 1)), smooth=False)


BODIES = {
    'machine_sentinel': (SENTINEL, sentinel, ['Hips', 'Spine', 'Chest', 'Neck', 'Head', 'UpperArm.L', 'Forearm.L', 'Hand.L', 'UpperArm.R', 'Forearm.R', 'Hand.R', 'Thigh.L', 'Shin.L', 'Foot.L', 'Thigh.R', 'Shin.R', 'Foot.R']),
    'machine_construct': (CONSTRUCT, construct, ['Spine', 'Chest', 'Head', 'Tail1', 'Pelvis', 'ForeUpper.L', 'ForeLower.L', 'ForeFoot.L', 'ForeUpper.R', 'ForeLower.R', 'ForeFoot.R', 'HindUpper.L', 'HindLower.L', 'HindFoot.L', 'HindUpper.R', 'HindLower.R', 'HindFoot.R']),
    'beast2_ash_burrower': (BURROWER, burrower, ['Chest', 'Spine', 'Pelvis', 'Tail1', 'Head', 'ForeFoot.L', 'ForeFoot.R', 'ForeUpper.L', 'ForeUpper.R', 'HindUpper.L', 'HindUpper.R']),
    'beast2_glasswing_ambusher': (AMBUSHER, ambusher, ['Chest', 'Spine', 'Pelvis', 'Head', 'Tail2', 'Tail4', 'Tail6', 'Tail8', 'WingArm.L', 'WingFore.L', 'WingHand.L', 'WingArm.R', 'WingFore.R', 'WingHand.R']),
    'beast2_furnace_caster': (CASTER, caster, ['Chest', 'Spine', 'Pelvis', 'Head', 'Jaw', 'ForeUpper.L', 'ForeLower.L', 'ForeUpper.R', 'ForeLower.R', 'HindUpper.L', 'HindLower.L', 'HindUpper.R', 'HindLower.R']),
}


def make(name, out, samples=18):
    """Bakes the shade on the whole body as it stands, then writes every piece around its own bone."""
    bones, fn, order = BODIES[name]; res = []; whole = []
    for lod in range(2):
        k = kitlib.Kit(7, lod); b = Body(k, bones, order); fn(b)
        V, T, rnd, sm, sl, uv, pc = k.arrays(); fr = np.concatenate(k.fr)
        e = np.cross(V[T[:, 1]] - V[T[:, 0]], V[T[:, 2]] - V[T[:, 0]]); ok = np.linalg.norm(e, axis=1) > 1e-10; T, sm, sl, pc = T[ok], sm[ok], sl[ok], pc[ok]
        N, _ = kitlib._corner(V, T, sm); AO, wear = kitlib.bake(V, T, N, .5, samples if lod == 0 else 10, True, pc)
        C = np.ones((len(T), 3, 4)); C[..., 0] = AO; C[..., 1] = wear; C[..., 2] = rnd[T]; C[..., 3] = fr[T]
        code = np.round(rnd * 255).astype(int); o = np.array([bones[order[c >> 3]] for c in code], float)[:, [0, 2, 1]]
        whole.append((V.copy(), T, N, C, sl, list(k.slots), uv)); res.append((V - o, T, N, C, sl, list(k.slots), uv))
        if b.bad: print('FAIL', name, 'pieces not closed:', b.bad, flush=True)
    os.makedirs(out, exist_ok=True); p = os.path.join(out, name + '.bytes'); kitlib.write(p, res)
    print('KIT', name, 'triangles', [len(r[1]) for r in res], 'kb', os.path.getsize(p) // 1024, 'slots', res[0][5], flush=True)
    return whole


if __name__ == '__main__':
    args = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    out = args[0] if args else os.path.join(HERE, '..', '..', '..', 'Assets', 'NeonSyndicate', 'Resources', 'Look', 'Kit')
    names = args[3].split(',') if len(args) > 3 else list(BODIES)
    made = {n: make(n, out) for n in names}
    if len(args) > 1 and args[1] != '-':
        import kit_machines_show
        kit_machines_show.sheets(made, args[1], args[2] if len(args) > 2 else None)
