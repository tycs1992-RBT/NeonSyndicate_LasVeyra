"""Open land kit: ten things no real desert has, and two grounds to lay under them.

Writes land2_*.bytes (LKM1, see kitlib.write). Modelled with x along, y depth (front = -y), z up; the ground is z = 0 and
every part stands a little in it. Real sizes in metres (2 to 9 m). Stone is layered and broken, crystal is an accent only.
Every piece is turned outward when it is added (kit_wilds.out), so the one sided game shader shows no hole.
Crystal corners carry .75 (root) to 1 (tip) in the fourth colour value.

Run: blender -b --factory-startup -t 4 -P kit_land2.py -- <folder for .bytes> [names]
"""
import sys, os, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import numpy as np
from kitlib import make, fbm
from kit_nature import gem, needle
from kit_wilds import out, turn, check


def frame(d):
    d = np.asarray(d, float); d = d / np.linalg.norm(d); u = np.cross(d, [0, 0, 1.])
    if np.linalg.norm(u) < .1: u = np.array([1., 0, 0])
    u = u / np.linalg.norm(u); return u, np.cross(d, u), d


def stone(k, c, s, seed, slot='rock', res=((34, 15), (16, 8), (8, 4)), planes=22, rough=.10, strata=0., yaw=0., pitch=0., roll=0.,
          rnd=None, cut=(), shape=None, mid=(0, 0, 0), smooth=True, free=None):
    """A broken stone round one middle: flat planes knocked off a ball, roughness, layers that stand out or weather back,
    and flat cuts (normal, distance) made before it is turned. `mid` is a point inside what is left after the cuts."""
    g = np.random.default_rng(seed); na, nh = res[k.lod]; o = g.random(3) * 40
    th = np.linspace(-math.pi / 2, math.pi / 2, nh + 2)[1:-1]; a = np.arange(na) * 2 * math.pi / na; A, H = np.meshgrid(a, th)
    D = np.concatenate([np.stack([np.cos(A) * np.cos(H), np.sin(A) * np.cos(H), np.sin(H)], 2).reshape(-1, 3), [[0, 0, -1.], [0, 0, 1.]]])
    r = np.ones(len(D))
    if planes:
        P = g.normal(0, 1, (planes, 3)); P /= np.linalg.norm(P, axis=1, keepdims=True)
        r = np.minimum(np.min(g.uniform(.78, 1.05, planes)[None] / np.maximum(D @ P.T, .12), axis=1), 1.2)
    X = D * 1.3 + o; r = r * (1 + rough * fbm(X, 1.3, 3) + rough * .4 * fbm(X, 6., 2, 3))
    if strata:
        lz = np.sort(g.uniform(-1, 1, 11)); lh = g.uniform(-1, 1, 12); r = r * (1 + strata * lh[np.searchsorted(lz, D[:, 2] * r)])
    if shape is not None: r = shape(D, r)
    V = D * r[:, None] * np.asarray(s, float)
    for n, d in cut:
        n = np.asarray(n, float); n = n / np.linalg.norm(n); t = V @ n - d; V = np.where((t > 0)[:, None], V - t[:, None] * n, V)
    V = turn(V, yaw, pitch, roll, c); M = turn(np.array([mid], float), yaw, pitch, roll, c)[0]
    i, j = np.meshgrid(np.arange(nh - 1), np.arange(na), indexing='ij'); i = i.ravel(); j = j.ravel(); j1 = (j + 1) % na; q = np.arange(na); q1 = (q + 1) % na
    F = np.concatenate([np.stack([i * na + j, i * na + j1, (i + 1) * na + j1], 1), np.stack([i * na + j, (i + 1) * na + j1, (i + 1) * na + j], 1),
                        np.stack([np.full(na, na * nh), q, q1], 1), np.stack([np.full(na, na * nh + 1), (nh - 1) * na + q, (nh - 1) * na + q1], 1)])
    out(k, V, F, M, rnd, smooth, slot, **({} if free is None else {'free': np.full(len(V), free)}))


def sweep(k, path, rad, seg, seed=0, slot='rock', rough=.08, squash=1., ref=(0, 0, 1.), rnd=None, smooth=True, caps=(True, True), free=None, flute=0.):
    """A tube along a path with a radius per point; `ref` must never run along the path. free = (root, tip) for crystal."""
    P = np.asarray(path, float); n = len(P); T = np.gradient(P, axis=0); T /= np.linalg.norm(T, axis=1, keepdims=True) + 1e-9
    U = np.cross(T, np.asarray(ref, float)); U /= np.linalg.norm(U, axis=1, keepdims=True) + 1e-9; W = np.cross(U, T)
    a = np.arange(seg) * 2 * math.pi / seg; ca = np.cos(a)[None, :, None]; sa = np.sin(a)[None, :, None]
    Q = (P[:, None] * .9 + (U[:, None] * ca + W[:, None] * sa) * .8).reshape(-1, 3) + seed * 3.7
    R = np.broadcast_to(np.asarray(rad, float), (n,))[:, None] * (1 + rough * fbm(Q, 1.4, 3).reshape(n, seg) + flute * np.cos(a * 9)[None])
    V = (P[:, None] + (U[:, None] * ca + W[:, None] * sa * squash) * R[..., None]).reshape(-1, 3); I = np.repeat(P, seg, 0)
    i, j = np.meshgrid(np.arange(n - 1), np.arange(seg), indexing='ij'); i = i.ravel(); j = j.ravel(); j1 = (j + 1) % seg; q = np.arange(seg); q1 = (q + 1) % seg
    F = [np.stack([i * seg + j, i * seg + j1, (i + 1) * seg + j1], 1), np.stack([i * seg + j, (i + 1) * seg + j1, (i + 1) * seg + j], 1)]
    fr = None if free is None else np.repeat(np.linspace(free[0], free[1], n), seg)
    for end, on in ((0, caps[0]), (n - 1, caps[1])):
        if not on: continue
        V = np.concatenate([V, [P[end]]]); I = np.concatenate([I, [P[1 if end == 0 else n - 2]]]); F.append(np.stack([np.full(seg, len(V) - 1), end * seg + q, end * seg + q1], 1))
        if fr is not None: fr = np.concatenate([fr, [free[0] if end == 0 else free[1]]])
    out(k, V, np.concatenate(F), I, rnd, smooth, slot, **({} if fr is None else {'free': fr}))


def prism(k, p, d, r, h, sides=6, slot='rock', taper=1., a0=0., tip=0., rnd=None, crystal=False, bottom=False, slant=(0., 0.)):
    """A flat sided column or shard from p along d."""
    u, w, d = frame(d); p = np.asarray(p, float); a = a0 + np.arange(sides) * 2 * math.pi / sides; ring = np.cos(a)[:, None] * u + np.sin(a)[:, None] * w
    n = sides; j = np.arange(n); j1 = (j + 1) % n
    V = np.concatenate([p + ring * r, p + ring * r * taper + d * h + d * ((np.cos(a) * slant[0] + np.sin(a) * slant[1]) * r)[:, None], [p + d * (h + tip)], [p]])
    F = [np.stack([j, j1, n + j1], 1), np.stack([j, n + j1, n + j], 1), np.stack([n + j, n + j1, np.full(n, 2 * n)], 1)]
    if bottom: F.append(np.stack([j, j1, np.full(n, 2 * n + 1)], 1))
    out(k, V, np.concatenate(F), p + d * h * .5, rnd, False, slot, **({'free': np.concatenate([np.full(n, .75), np.full(n, .94), [1., .75]])} if crystal else {}))


def shard(k, p, d, r, h, g, sides=6):
    """A cut crystal near, a plain point far."""
    if k.lod == 0: gem(k, p, d, r, h, g, sides=sides)
    else: needle(k, p, d, r, h, float(g.random()), sides=4 if k.lod == 1 else 3)


# ------------------------------------------------------------------ the ten parts
def geode(k):
    """A geode as big as a cart, split: one half stands and leans back, the other lies with its face to the sky."""
    g = np.random.default_rng(11)
    for c, s, n, sd in (((-.45, .5, 1.2), (1.6, 1.15, 1.5), (.16, -.93, .33), 3), ((1.95, -1.0, .38), (1.3, 1.3, .8), (-.14, .1, .98), 7)):
        n = np.array(n) / np.linalg.norm(n); c = np.array(c)
        stone(k, c, s, sd, cut=((n, .10),), strata=.06, rough=.13, res=((40, 18), (18, 9), (8, 4)), rnd=.35)
        u, w, _ = frame(n); ru = np.linalg.norm(u * s) * .86; rw = np.linalg.norm(w * s) * .86; m = (26, 12, 5)[k.lod]
        for i in range(m):
            rho = .16 + .60 * math.sqrt((i + .5) / m); phi = i * 2.39996 + g.uniform(-.2, .2); e = u * math.cos(phi) * ru + w * math.sin(phi) * rw
            p = c + n * .03 + e * rho; d = n * 1. - e / np.linalg.norm(e) * (.15 + .5 * rho) + g.normal(0, .12, 3)
            shard(k, p, d, g.uniform(.085, .14) * (1.5 if k.lod else 1.), g.uniform(.25, .42) + .45 * rho, g)
    if k.lod < 2:
        for i, (x, y, sz) in enumerate(((.9, -1.9, .33), (-2.2, -.7, .42), (3.2, .3, .27), (.2, -2.6, .2))):
            stone(k, (x, y, sz * .3), (sz, sz * .8, sz * .55), 40 + i, res=((12, 5), (8, 3), (6, 2)), planes=10, yaw=i * 1.3, smooth=False)


def ribs(k):
    """Ribs, spine and skull of a huge beast with bones of pale stone that turn to crystal at the tips, half in the ground."""
    g = np.random.default_rng(5); L = k.lod; nr, sg = ((14, 8), (7, 6), (2, 3))[L]; top = []
    for i in range(5):
        y = -2.4 + i * 1.3; H = (3.5, 4.3, 4.7, 4.1, 3.0)[i]; W = (1.5, 1.95, 2.1, 1.8, 1.35)[i]; top.append((0, y + .55, H - .25))
        for side in (-1, 1):
            tm = .42 if (i, side) == (3, 1) else 1.; t = np.linspace(0, .74 * tm, nr + 1); th = t * 1.72
            f = lambda th, t: np.stack([side * (.3 + W * np.cos(th)) + .1 * np.sin(t * 7 + i), y + .75 * t + .08 * side, -.45 + (H + .45) * np.sin(th)], 1)
            sweep(k, f(th, t), .21 * (1 - t) ** .55 + .05, sg, i * 2 + side, 'stone', rough=.10, ref=(0, 1., 0), rnd=.6, caps=(False, L < 2))
            if tm == 1.:
                t2 = np.linspace(.72, 1., (5, 3, 2)[L]); sweep(k, f(t2 * 1.72, t2), .16 * (1 - t2) + .012, (5, 4, 3)[L], 0, 'crystal', rough=0., ref=(0, 1., 0), smooth=False, caps=(False, False), free=(.75, 1.))
            elif L < 2: shard(k, f(np.array([.72 * tm * 1.72]), np.array([.72 * tm]))[0], (side * .3, .2, 1.), .12, .5, g)
    top = np.array(top); n = (26, 12, 4)[L]; t = np.linspace(0, 1, n); P = np.stack([np.interp(t, np.linspace(0, 1, 5), top[:, a]) for a in range(3)], 1)
    sweep(k, P, .2 * (1 + (.28 * np.cos(t * 62) if L == 0 else 0)), (8, 6, 3)[L], 9, 'stone', rough=.08, rnd=.6, caps=(L < 2, L < 2))
    if L < 2:
        for q in range((9, 5)[L]): a = (q + .5) / (9, 5)[L]; shard(k, P[int(a * (n - 1))] + [0, 0, .1], (g.uniform(-.2, .2), .35, 1.), .08, g.uniform(.4, .8), g, 5)

    def face(D, r):   # two eye pits and a long snout
        for e in ((.55, -.5, .45), (-.55, -.5, .45)): r = r * (1 - .32 * np.exp(-((D - np.array(e) / np.linalg.norm(e)) ** 2).sum(1) / .035))
        return r * (1 + .25 * np.clip(-D[:, 1], 0, 1) ** 2)
    stone(k, (.15, -4.05, .5), (.85, 1.3, .72), 8, 'stone', res=((32, 15), (14, 7), (6, 3)), planes=0, rough=.08, shape=face, yaw=.25, pitch=.22, rnd=.6)
    if L < 2:
        for sx in (-1, 1): shard(k, (.15 + sx * .55, -3.5, .85), (sx * .7, .9, 1.), .13, 1.35, g)
        sweep(k, [(0, -1.9, 3.3), (.05, -2.6, 2.3), (.12, -3.3, 1.0)], [.2, .19, .22], (7, 5)[L], 3, 'stone', rough=.1, ref=(1., 0, 0), rnd=.6)


def fins(k):
    """Three thin walls of rock that the wind carved, the tallest split by a seam of glass between two layers."""
    L = k.lod; res = ((28, 15), (16, 9), (7, 4))

    def carve(i):
        def fn(D, r):
            z = D[:, 2] * r; a = np.arctan2(D[:, 1], D[:, 0])
            return r * (1 + .07 * np.sin(z * 15 + i * 2 + 2 * np.sin(a * 2))) * (1 - .22 * np.clip(-z - .55, 0, 1)) * (1 + .12 * np.clip(z - .3, 0, 1) * np.cos(a - .4))
        return fn
    n = (.22, 0, .975)
    for i, (c, s, yaw, sd, d) in enumerate((((0, 0, 3.0), (2.4, .46, 3.4), .10, 21, .35), ((1.9, 1.7, 2.0), (1.75, .38, 2.45), .34, 22, None), ((-2.2, -1.4, 1.45), (1.45, .34, 1.9), -.12, 23, -.2))):
        kw = dict(strata=.11, rough=.11, shape=carve(i), yaw=yaw, roll=.07 * (i - 1), res=res, planes=12, rnd=.3 + .2 * i)
        if d is None or L == 2: stone(k, c, s, sd, **kw); continue
        gap = .16
        stone(k, c, s, sd, cut=((n, d),), **kw)
        stone(k, c, s, sd, cut=(((-n[0], 0, -n[2]), -(d + gap)),), mid=(0, 0, d + gap + .5), **kw)
        kw.update(res=((28, 8), (16, 5), (7, 4)), strata=0.)
        stone(k, c, (s[0] * 1.035, s[1] * 1.22, s[2]), sd, 'crystal', cut=((n, d + gap + .02), ((-n[0], 0, -n[2]), -(d - .02))), mid=(0, 0, d + gap * .5), free=.9, **kw)
    if L < 2:
        for i, (x, y, sz) in enumerate(((1.2, -1.3, .5), (-.8, 1.4, .38), (3.3, .4, .3))):
            stone(k, (x, y, sz * .3), (sz * 1.3, sz, sz * .5), 60 + i, res=((12, 5), (8, 3)), planes=10, yaw=i * 1.7, smooth=False, strata=.1)


def tree(k):
    """A tree turned to stone: the stump stands, the trunk lies in three pieces, crystal grew in every break."""
    g = np.random.default_rng(17); L = k.lod; sg = (14, 8, 4)[L]
    t = np.linspace(0, 1, (12, 6, 3)[L]); P = np.stack([.28 * t, .05 * np.sin(t * 3), -.35 + 3.0 * t], 1)
    sweep(k, P, .5 + .55 * (1 - t) ** 3 + .05 * np.sin(t * 9), sg, 1, 'rock', rough=.14, flute=.05 if L == 0 else 0, ref=(0, 1., 0), rnd=.45, caps=(False, True))
    for i in range((7, 4, 2)[L]): a = i * 2.4; shard(k, P[-1] + [.25 * math.cos(a), .25 * math.sin(a), -.1], (.5 * math.cos(a), .5 * math.sin(a), 1.), g.uniform(.12, .18), g.uniform(.8, 1.7), g)
    if L < 2:
        for i in range(5):   # roots
            a = i * 1.26 + .3; q = np.linspace(0, 1, 5)[:, None]; R = np.array([math.cos(a), math.sin(a), 0])
            sweep(k, R * (.55 + 1.9 * q) + [0, 0, 1.] * (.55 - 1.0 * q ** .7), .26 * (1 - q[:, 0]) + .06, (6, 4)[L], 20 + i, 'rock', rough=.15, rnd=.45, caps=(False, True))
    for i, (a, b, r0, r1) in enumerate((((1.5, .35, .5), (4.3, 1.5, .42), .5, .44), ((4.9, 1.8, .40), (6.6, 2.7, .30), .42, .34), ((7.0, 3.1, .24), (7.9, 3.4, .2), .3, .25))):
        if i == 2: continue   # the third piece made the part longer than 9 m
        a = np.array(a); b = np.array(b); q = np.linspace(0, 1, (9, 5, 2)[L])[:, None]
        sweep(k, a + (b - a) * q + [0, 0, .06] * np.sin(q * 5), r0 + (r1 - r0) * q[:, 0] + .03 * np.sin(q[:, 0] * 14), sg, 5 + i, 'rock', rough=.13, flute=.05 if L == 0 else 0, rnd=.45)
        if L < 2:
            d = (b - a) / np.linalg.norm(b - a)
            for e, s in ((a, -1), (b, 1)):
                for j in range((4, 2)[L]): shard(k, e - d * s * .08 + g.normal(0, .12, 3), d * s + g.normal(0, .35, 3) + [0, 0, .3], g.uniform(.07, .11), g.uniform(.3, .65), g)
    if L < 2:
        for i, (p, d) in enumerate((((.3, .1, 1.7), (-1., .3, .7)), ((.2, 0, 2.2), (.6, -.8, .8)), ((3.0, 1.0, .7), (-.3, 1., .9)))):
            p = np.array(p); d = np.array(d) / np.linalg.norm(d); q = np.linspace(0, 1, 4)[:, None]
            sweep(k, p + d * q * 1.1, .17 - .08 * q[:, 0], (6, 4)[L], 30 + i, 'rock', rough=.12, ref=(.3, .3, .9), rnd=.45)


def waystones(k):
    """Three leaning waystones with carved bands; one band of the tallest is inlaid with crystal."""
    L = k.lod; n = (24, 11, 4)[L]; sg = (16, 8, 4)[L]
    for i, (x, y, h, r, lean, yaw) in enumerate(((0, 0, 5.6, .62, (.10, .05), .3), (2.3, .9, 4.2, .52, (-.14, .08), 1.1), (-1.7, 1.5, 3.2, .47, (.06, -.17), 2.0))):
        t = np.linspace(0, 1, n); P = np.stack([x + lean[0] * h * t, y + lean[1] * h * t, -.4 + (h + .4) * t], 1)
        band = sum(np.exp(-((t - b) / .022) ** 4) for b in (.34, .56, .76)) if L < 2 else 0.
        R = r * (1 - .34 * t ** 1.5) * (1 - .10 * band) * np.clip((1 - t) / .08, .02, 1) ** .5
        ref = (math.cos(yaw), math.sin(yaw), 0)
        sweep(k, P, R, sg, 70 + i, 'stone', rough=.07, squash=.62, ref=ref, rnd=.3 + .2 * i, caps=(False, True))
        if i == 0 and L < 2:
            t2 = np.array([.545, .575]); P2 = np.stack([x + lean[0] * h * t2, y + lean[1] * h * t2, -.4 + (h + .4) * t2], 1)
            sweep(k, P2, r * (1 - .34 * t2 ** 1.5) * .985, sg, 70, 'crystal', rough=.07, squash=.62, ref=ref, smooth=True, caps=(False, False), free=(.85, .95))
    if L < 2:
        for i, (x, y, sz) in enumerate(((1.0, -.9, .4), (-.9, -.6, .3), (3.1, -.2, .25))):
            stone(k, (x, y, sz * .3), (sz * 1.2, sz, sz * .5), 80 + i, 'stone', res=((12, 5), (8, 3)), planes=10, yaw=i * 1.9, smooth=False)


def stair(k):
    """The stair of an old road, tilted and half swallowed by the ground, and the broken arch it led through."""
    g = np.random.default_rng(23); L = k.lod; G = lambda V: turn(V, .0, -.09, .05, (0, 0, -.2)); kw = dict(slot='stone', cell=.52, r=.04, chip=.8)
    for i in range(8): k.block((-1.35 + .03 * (i % 3), i * .45, -.6), (1.35 - .04 * (i % 2), (i + 1) * .45 + .01, .23 * (i + 1)), warp=G, **kw)
    k.block((-1.6, 3.6, -.6), (1.6, 5.5, 2.02), warp=G, **kw)
    for sx in (-1, 1):
        for c in range((4, 2, 1)[L]):
            n = (4, 2, 1)[L]; z0 = 2.02 + c * 2.2 / n
            k.block((sx * 1.05 - .42, 4.1, z0), (sx * 1.05 + .42, 4.95, z0 + 2.2 / n - .015), warp=G, **kw)

    def vous(th, lift=0.):
        c, s = math.cos(th), math.sin(th)
        return lambda V: G(np.stack([c * V[:, 0] + s * V[:, 2], V[:, 1], 4.22 + lift - s * V[:, 0] + c * V[:, 2]], 1))
    for j in range(5): k.block((-.19, 4.12, .68), (.19, 4.93, 1.42), warp=vous(-1.4 + j * .36), **kw)
    k.block((-.19, 4.12, .68), (.19, 4.93, 1.42), warp=vous(1.36, -2.2 * (L > 0) * 0), **kw)
    for i, (x, y, a) in enumerate(((2.4, 3.2, .5), (2.9, 4.6, 1.9), (2.0, 2.2, 2.6))):
        k.block((-.37, -.4, 0), (.37, .4, .38), warp=lambda V, x=x, y=y, a=a: turn(V, a, .12, 0, (x, y, -.05)), keep=1 if i else 2, **kw)
    if L < 2:
        tip = G(np.array([[.42, 4.5, 4.22 + 1.05]]))[0]
        for i in range((5, 3)[L]): shard(k, tip + g.normal(0, .1, 3), (.8 + g.uniform(-.3, .3), g.uniform(-.4, .4), .5), g.uniform(.07, .11), g.uniform(.35, .7), g)
        for i in range((4, 2)[L]): shard(k, (-1.5 - .15 * i, 1.0 + .5 * i, 0), (-.5, g.uniform(-.3, .3), 1.), g.uniform(.07, .1), g.uniform(.3, .6), g)


def basalt(k):
    """Six sided columns of dark rock in steps, a few fallen, with crystal stubs between them."""
    g = np.random.default_rng(29); L = k.lod; R = .5; cols = []
    for q in range(-4, 5):
        for r in range(-3, 4):
            x = 1.5 * R * q; y = math.sqrt(3) * R * (r + q / 2.)
            if (x / 3.3) ** 2 + (y / 2.6) ** 2 > 1 + g.uniform(-.2, .15): continue
            h = .35 + 5.2 * np.clip((y + 1.8) / 4.2, 0, 1) ** 1.4 * (1 - .12 * abs(x)) + g.uniform(-.5, .5)
            cols.append((x, y, max(.3, round(h / .4) * .4 + g.uniform(-.06, .06))))
    if L == 2: cols = sorted(cols, key=lambda c: -c[2])[:13]
    for i, (x, y, h) in enumerate(cols):
        sl = (g.uniform(-.12, .12), g.uniform(-.12, .12)); rn = g.uniform(.2, .8)
        if L == 0 and h > 1.6:
            hb = h * g.uniform(.45, .7); prism(k, (x, y, -.3), (0, 0, 1.), R * .97, hb + .3, 6, 'rock', rnd=rn)
            prism(k, (x + g.uniform(-.02, .02), y, hb), (g.uniform(-.02, .02), 0, 1.), R * .91, h - hb, 6, 'rock', tip=.04, rnd=rn, slant=sl)
        else: prism(k, (x, y, -.3), (0, 0, 1.), R * (.96 if L < 2 else 1.02), h + .3, 6, 'rock', tip=.04, rnd=rn, slant=sl)
    if L < 2:
        for i, (x, y, a, ln) in enumerate(((-1.2, -3.3, .3, 2.4), (1.6, -3.0, -.5, 1.7), (3.9, -1.2, 1.2, 2.0), (-3.8, -1.6, 1.9, 1.3))):
            prism(k, (x, y, .36), (math.cos(a), math.sin(a), -.05), R * .9, ln, 6, 'rock', bottom=True, a0=.5, rnd=.5)
        for i, (x, y) in enumerate(((-.75, -2.1), (1.5, -1.75), (2.6, -.4), (-2.6, -.9), (0, -2.5))):
            shard(k, (x, y, 0), (g.uniform(-.25, .25), -.3, 1.), g.uniform(.13, .19), g.uniform(.6, 1.2), g)


def spring(k):
    """A bowl of worn stone with a notch in its rim; the spring in it dried and froze into crystal."""
    g = np.random.default_rng(31); L = k.lod; na = (44, 20, 9)[L]
    prof = np.array(((2.8, -.3), (2.72, .1), (2.55, .45), (2.38, .78), (2.18, .97), (1.95, 1.0), (1.76, .84), (1.5, .52), (1.1, .3), (.55, .2), (0, .22)) if L < 2 else ((2.8, -.3), (2.4, .8), (1.95, .98), (1.2, .32), (0, .22)))
    prof[:, 1] = np.where(prof[:, 1] > 0, prof[:, 1] * 1.5, prof[:, 1])   # a rim a player has to climb
    a = np.arange(na) * 2 * math.pi / na; A, I = np.meshgrid(a, np.arange(len(prof))); r = prof[I, 0]; z = prof[I, 1]
    X = np.stack([np.cos(A) * r, np.sin(A) * r, z * 1.5], 2).reshape(-1, 3) * .7 + 9
    notch = np.exp(-((np.angle(np.exp(1j * (A + 1.35)))) / .26) ** 2)
    r = r * (1 + .07 * fbm(X, 1.2, 3).reshape(A.shape) * (r > .1)) + .05 * np.sign(np.sin(z * 17 + 2 * fbm(X, .6, 2, 4).reshape(A.shape))) * (r > 2.2) * (L == 0)
    z = np.where(z > .35, .35 + (z - .35) * (1 - .8 * notch) * (1 + .12 * fbm(X, .9, 2, 2).reshape(A.shape)), z)
    V = np.stack([np.cos(A) * r, np.sin(A) * r, z], 2).reshape(-1, 3); m = len(prof)
    i, j = np.meshgrid(np.arange(m - 1), np.arange(na), indexing='ij'); i = i.ravel(); j = j.ravel(); j1 = (j + 1) % na
    F = np.concatenate([np.stack([i * na + j, i * na + j1, (i + 1) * na + j1], 1), np.stack([i * na + j, (i + 1) * na + j1, (i + 1) * na + j], 1)])
    out(k, V, F, np.stack([np.cos(A) * 2.0, np.sin(A) * 2.0, 0 * A - 1.6], 2).reshape(-1, 3), .4, True, 'stone')
    stone(k, (0, 0, .3), (.5, .5, .42), 33, 'stone', res=((14, 6), (9, 4), (6, 2)), planes=9, smooth=False, rnd=.4)
    for i in range((10, 6, 3)[L]):
        ph = i * 2.39996; e = np.array([math.cos(ph), math.sin(ph), 0]); w = .25 + .5 * ((i * 7) % 10) / 10.
        shard(k, e * .22 + [0, 0, .6], e * w + [0, 0, 1.], g.uniform(.12, .19) * (1.4 if L else 1), g.uniform(1.5, 2.9) * (1.15 - w), g)
    if L < 2:
        for i in range((12, 6)[L]):
            ph = i * .55 + g.uniform(-.1, .1); e = np.array([math.cos(ph), math.sin(ph), 0]); needle(k, e * g.uniform(.6, 1.2) + [0, 0, .27], e + [0, 0, .12], .05, g.uniform(.3, .6), float(g.random()), 4)
        e = np.array([math.cos(-1.35), math.sin(-1.35), 0])
        for i in range((6, 3)[L]): shard(k, e * (1.8 + .32 * i) + [g.uniform(-.2, .2), g.uniform(-.2, .2), max(.0, .5 - .13 * i)], e + [0, 0, .25 - .12 * i], g.uniform(.07, .11), g.uniform(.4, .7), g)
        stone(k, tuple(e * 3.5 + [.5, 0, .2]), (.55, .4, .32), 35, 'stone', res=((12, 5), (8, 3)), planes=10, smooth=False)


def glasscrest(k):
    """The crest of a dune that lightning froze: sand below, a ridge of clear glass and thin blades on top."""
    g = np.random.default_rng(37); L = k.lod; nu, nv = ((60, 20), (28, 10), (12, 4))[L]
    u, v = np.meshgrid(np.linspace(-1, 1, nu), np.linspace(-1, 1, nv), indexing='ij'); vc = .2
    cx = 3.8 * u; cy = 1.6 * u * u; ln = np.sqrt(3.8 ** 2 + (3.2 * u) ** 2); nx = -3.2 * u / ln; ny = 3.8 / ln
    w = 2.5 * np.sqrt(np.clip(1 - u * u, 0, 1)) + .25; H = 3.1 * np.clip(1 - u * u, 0, 1) ** .7
    X = np.stack([cx * .3, v, u * 2], 2).reshape(-1, 3) + 5; H = H * (1 + .18 * fbm(X * [1, 0, 1], 1.1, 2).reshape(u.shape))
    p = np.where(v < vc, ((v + 1) / (vc + 1)) ** 1.6, ((1 - v) / (1 - vc)) ** .75); off = v * w * np.where(v < 0, 1.7, 1.)
    z = H * p - .14 + .035 * np.sin(off * 9 + 3 * fbm(X, 1., 2, 3).reshape(u.shape)) * (v < 0) * (p < .6) * (L == 0)
    V = np.stack([cx + nx * off, cy + ny * off, z], 2).reshape(-1, 3); pv = p.ravel()
    i, j = np.meshgrid(np.arange(nu - 1), np.arange(nv - 1), indexing='ij'); i = i.ravel(); j = j.ravel(); a = i * nv + j
    F = np.concatenate([np.stack([a, a + nv, a + nv + 1], 1), np.stack([a, a + nv + 1, a + 1], 1)]); glass = pv[F].mean(1) > .66
    out(k, V, F[~glass], V - [0, 0, 20.], .5, True, 'rock')
    out(k, V, F[glass], V - [0, 0, 20.], .5, True, 'crystal', free=.75 + .25 * np.clip((pv - .6) / .4, 0, 1))
    m = (30, 14, 6)[L]
    for q in range(m):
        uu = -.82 + 1.64 * (q + g.uniform(.2, .8)) / m; l2 = math.hypot(3.8, 3.2 * uu); n2 = np.array([-3.2 * uu / l2, 3.8 / l2, 0]); hh = 3.1 * (1 - uu * uu) ** .7
        o2 = vc * (2.5 * math.sqrt(1 - uu * uu) + .25); p0 = np.array([3.8 * uu, 1.6 * uu * uu, hh - .3]) + n2 * o2
        needle(k, p0, n2 * g.uniform(.2, .9) + [g.uniform(-.25, .25), 0, 1.], g.uniform(.09, .17) * (1.6 if L == 2 else 1), g.uniform(.8, 2.4) * (.5 + .5 * hh / 3.1), float(g.random()), (4, 3, 3)[L])


def cairn(k):
    """A cairn of flat stones with three dead poles; shards of crystal hang from them on cords."""
    g = np.random.default_rng(41); L = k.lod; n = (8, 8, 4)[L]; z = -.1
    for i in range(n):
        f = i / (n - 1.); th = .46 * 8 / n * (1 - .3 * f); sx = 1.35 - .8 * f
        stone(k, (g.uniform(-.08, .08), g.uniform(-.08, .08), z + th * .5), (sx, sx * g.uniform(.78, .95), th * .62), 90 + i, res=((24, 8), (12, 5), (6, 2)), planes=14, rough=.07,
              yaw=g.uniform(0, 6), pitch=g.uniform(-.05, .05), smooth=False, rnd=g.uniform(.2, .8)); z += th * .93
    stone(k, (0, 0, z + .3), (.3, .26, .55), 99, res=((14, 6), (8, 4), (5, 2)), planes=10, smooth=False, roll=.12)
    for i in range(3):
        a = .5 + i * 2.1; e = np.array([math.cos(a), math.sin(a), 0]); q = np.linspace(0, 1, (7, 4, 2)[L])[:, None]; ln = (2.9, 2.4, 2.7)[i]
        P = e * (.25 + ln * q) + np.array([0, 0, 1.]) * (1.9 + (1.9 + .3 * i) * q - .5 * q * q)
        sweep(k, P, .075 - .04 * q[:, 0], (6, 4, 3)[L], 50 + i, 'wood', rough=.12, rnd=.5, caps=(False, True))
        for f in ((.55, 1.), (1.,))[L == 2] if True else ():
            p = e * (.25 + ln * f) + np.array([0, 0, 1.]) * (1.9 + (1.9 + .3 * i) * f - .5 * f * f); c = g.uniform(.5, 1.3)
            if L < 2: sweep(k, [p, p - np.array([0, 0, c])], .014, 3, 0, 'wood', rough=0., ref=(1., 0, 0), caps=(False, False), smooth=False)
            shard(k, p - [0, 0, c - .03], (g.uniform(-.06, .06), g.uniform(-.06, .06), -1.), g.uniform(.07, .11) * (1.5 if L == 2 else 1), g.uniform(.4, .7), g)


# ------------------------------------------------------------------ two grounds
def gravel(k):
    """A fan of flat river stones, thick in the middle and thin at the rim."""
    g = np.random.default_rng(43)
    for i in range((72, 34, 12)[k.lod]):
        rho = 5.2 * g.random() ** .7; a = g.uniform(0, 6.283); sz = g.uniform(.16, .42) * (1.15 - rho / 7.) * (1.5 if k.lod == 2 else 1.)
        stone(k, (rho * math.cos(a) * 1.25, rho * math.sin(a) * .85, sz * .1), (sz, sz * g.uniform(.6, .9), sz * .3), 200 + i, res=((7, 3), (6, 2), (5, 2)), planes=7, rough=.05, yaw=a * 3, smooth=False)


def splinter(k):
    """Glass splinters: thin clear blades lying where they fell, a few still standing."""
    g = np.random.default_rng(47)
    for i in range((70, 32, 12)[k.lod]):
        rho = 3.6 * g.random() ** .8; a = g.uniform(0, 6.283); b = g.uniform(0, 6.283); up = i % 6 == 0
        needle(k, (rho * math.cos(a), rho * math.sin(a), .0), (math.cos(b), math.sin(b), 1.6 if up else g.uniform(.06, .3)), g.uniform(.035, .06) * (1.7 if k.lod == 2 else 1), g.uniform(.6, 1.2) if up else g.uniform(.3, .9), float(g.random()), 3)


P = {'land2_geode': geode, 'land2_ribs': ribs, 'land2_fins': fins, 'land2_tree': tree, 'land2_waystones': waystones, 'land2_stair': stair,
     'land2_basalt': basalt, 'land2_spring': spring, 'land2_glasscrest': glasscrest, 'land2_cairn': cairn, 'land2_gravel': gravel, 'land2_splinter': splinter}

if __name__ == '__main__':
    a = sys.argv[sys.argv.index('--') + 1:]; folder = a[0]
    for n in (a[1:] or sorted(P)):
        res = make(n, P[n], folder, seed=sum(map(ord, n)), samples=12)
        check(n, res)
