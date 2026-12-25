"""Snow land kit: nine things for the Rimewood and three drifts of snow with a sharp wind edge.

Writes snow2_*.bytes (LKM1, see kitlib.write). Modelled with x along, y depth (front = -y), z up; the ground is z = 0.
Ice is the slot "crystal" (.75 root to 1 tip in the fourth colour value), stone is "rock" or "stone", and snow is a skin of
"rock" whose normals are pulled up, so the game's own snow rule (snow on faces that look up, in the snow land) covers it.
Every piece is turned outward when it is added (kit_wilds.out), so the one sided game shader shows no hole.

Run: blender -b --factory-startup -t 4 -P kit_snow2.py -- <folder for .bytes> [names]
"""
import sys, os, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import numpy as np
from kitlib import make, fbm
from kit_nature import gem, needle
from kit_wilds import out, turn, check
from kit_land2 import stone, sweep, prism, shard, frame

UP = np.array([0, 0, 1.])


def unitv(N): return N / np.maximum(np.linalg.norm(N, axis=-1, keepdims=True), 1e-9)


def gfaces(nu, nv):
    i, j = np.meshgrid(np.arange(nu - 1), np.arange(nv - 1), indexing='ij'); a = (i * nv + j).ravel()
    return np.concatenate([np.stack([a, a + nv, a + nv + 1], 1), np.stack([a, a + nv + 1, a + 1], 1)])


def gnorm(G): return unitv(np.cross(np.gradient(G, axis=0), np.gradient(G, axis=1)))


class Moved:
    """A kit seen through a turn and a shift: whatever is added lands tilted, sunk or moved."""
    def __init__(s, k, yaw=0., pitch=0., roll=0., move=(0, 0, 0)): s.k = k; s.lod = k.lod; s.a = (yaw, pitch, roll); s.m = move
    def add(s, V, F, *a, **kw):
        if kw.get('nrm') is not None: kw['nrm'] = turn(kw['nrm'], *s.a)
        s.k.add(turn(V, *s.a, s.m), F, *a, **kw)


def curve(pts, n):
    """A smooth line through the points."""
    P = np.asarray(pts, float); m = len(P); E = np.concatenate([[2 * P[0] - P[1]], P, [2 * P[-1] - P[-2]]]); o = []
    for q in np.linspace(0, m - 1 - 1e-9, n):
        i = int(q); f = q - i; a, b, c, d = E[i], E[i + 1], E[i + 2], E[i + 3]
        o.append(.5 * (2 * b + (c - a) * f + (2 * a - 5 * b + 4 * c - d) * f * f + (3 * b - a - 3 * c + d) * f ** 3))
    return np.array(o)


def snow(k, G, up=1.1, rnd=.9):
    """A skin of snow over a grid of points, seen from above only; its normals are pulled up so the game snows all of it."""
    N = gnorm(G); N = np.where(N[..., 2:3] < 0, -N, N); N = unitv(N + UP * up); V = G.reshape(-1, 3)
    out(k, V, gfaces(*G.shape[:2]), V - UP * 30., rnd, True, 'rock', nrm=N.reshape(-1, 3))


def drift(k, c, Lx, W, H, seed, yaw=0., res=((20, 10), (11, 6), (6, 4)), vc=.5, bow=.3):
    """A drift: a long soft back to the wind (-y), a crest with a sharp edge, a short steep lee, horns swept downwind."""
    nu, nv = res[k.lod]; na = max(2, int(round(nv * .62))); u = np.linspace(-1, 1, nu)[:, None]
    X0 = np.stack([u[:, 0] * 1.7 + seed * 3.1, np.zeros(nu), np.full(nu, seed * 1.3)], 1)
    hg = H * (1 - u ** 2) ** .75 * (1 + .22 * fbm(X0, 1., 2)[:, None]); wd = W * (1 - u ** 2) ** .45 + .05; y0 = bow * W * u * u
    for part, v in ((0, np.linspace(-1, vc, na)), (1, np.linspace(vc, 1, max(2, nv - na + 1)))):
        v = v[None, :]; p = ((v + 1) / (vc + 1)) ** 1.15 if part == 0 else ((1 - v) / (1 - vc)) ** 2.4
        z = hg * p - .06
        if part == 0 and k.lod == 0: z = z + .035 * np.sin(v * wd * 6. + u * 3.) * (p > .15) * (p < .9)
        G = np.stack([u * Lx * .5 + 0 * v, y0 + v * wd, z], 2)
        snow(k, turn(G.reshape(-1, 3), yaw, 0, 0, c).reshape(nu, -1, 3), 1.0 if part == 0 else 1.5)


def cap(k, c, rx, ry, h, seed=0, res=((9, 4), (6, 3), (5, 2))):
    """A round heap of snow."""
    na, nr = res[k.lod]; a = np.linspace(0, 2 * math.pi, na + 1)[:, None]; rho = np.linspace(0, 1, nr + 1)[None, :]; w = 1 + .15 * np.sin(a * 3 + seed)
    snow(k, np.stack([rx * rho * np.cos(a) * w, ry * rho * np.sin(a) * w, h * (1 - rho ** 2) + 0 * a], 2) + np.asarray(c, float), 1.0)


def ridge(k, path, wid, hgt, m=5):
    """Snow lying along the top of a path."""
    P = np.asarray(path, float); n = len(P); T = unitv(np.gradient(P, axis=0)); S = unitv(np.cross(T, UP)); a = np.linspace(-1, 1, m)[None, :, None]
    e = np.sin(math.pi * np.linspace(.04, .96, n)) ** .4; w = (np.broadcast_to(wid, (n,)) * e)[:, None, None]; h = (np.broadcast_to(hgt, (n,)) * e)[:, None, None]
    snow(k, P[:, None] + S[:, None] * a * w + UP * np.sqrt(np.clip(1 - a * a, 0, 1)) * h, 1.1)


def shell(k, G, th, slot='crystal', free=None, rnd=None, smooth=True):
    """A sheet with two sides and a rim round a grid of points; th is its thickness per point."""
    nu, nv = G.shape[:2]; N = gnorm(G); th = np.broadcast_to(th, (nu, nv))[..., None] * .5; A = (G + N * th).reshape(-1, 3); B = (G - N * th).reshape(-1, 3); M = G.reshape(-1, 3)
    F = gfaces(nu, nv); fr = None if free is None else np.broadcast_to(free, (nu, nv)).ravel(); kw = lambda f: {} if f is None else {'free': f}
    out(k, np.concatenate([A, B]), np.concatenate([F, F + nu * nv]), np.concatenate([M, M]), rnd, smooth, slot, **kw(None if fr is None else np.concatenate([fr, fr])))
    b = [(i, 0) for i in range(nu)] + [(nu - 1, j) for j in range(1, nv)] + [(i, nv - 1) for i in range(nu - 2, -1, -1)] + [(0, j) for j in range(nv - 2, 0, -1)]
    bi = np.array([i * nv + j for i, j in b]); inn = np.array([min(max(i, 1), nu - 2) * nv + min(max(j, 1), nv - 2) for i, j in b]); m = len(bi); q = np.arange(m); q1 = (q + 1) % m
    out(k, np.concatenate([A[bi], B[bi]]), np.concatenate([np.stack([q, q1, m + q1], 1), np.stack([q, m + q1, m + q], 1)]), np.concatenate([M[inn], M[inn]]), rnd, False, slot,
        **kw(None if fr is None else np.concatenate([fr[bi], fr[bi]])))


def box(k, c, s, slot='stone', yaw=0., pitch=0., roll=0., rnd=None):
    V = np.array([[x, y, z] for x in (-.5, .5) for y in (-.5, .5) for z in (-.5, .5)]) * np.asarray(s, float)
    V = turn(V, yaw, pitch, roll, c); out(k, V, np.array([(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)]), V.mean(0), rnd, False, slot)


def pyr(k, c, half, h, slot='stone', mid=None, rnd=None):
    """A four sided roof; mid = (share of the width, share of the height) gives it a kink like a bell."""
    c = np.asarray(c, float); q = np.array([[-1, -1, 0], [1, -1, 0], [1, 1, 0], [-1, 1, 0.]]) * half; F = [(0, 1, 2), (0, 2, 3)]
    if mid is None: V = np.concatenate([c + q, [c + UP * h]]); F += [(i, (i + 1) % 4, 4) for i in range(4)]
    else:
        V = np.concatenate([c + q, c + q * mid[0] + UP * h * mid[1], [c + UP * h]])
        for i in range(4): j = (i + 1) % 4; F += [(i, j, 4 + j), (i, 4 + j, 4 + i), (4 + i, 4 + j, 8)]
    out(k, V, np.array(F), c + UP * h * .2, rnd, False, slot)


def lathe(k, prof, seg, slot, inner=False, rnd=None):
    P = np.asarray(prof, float); n = len(P); a = np.arange(seg) * 2 * math.pi / seg
    V = np.stack([P[:, None, 0] * np.cos(a)[None], P[:, None, 0] * np.sin(a)[None], P[:, None, 1] + 0 * a[None]], 2).reshape(-1, 3)
    i, j = np.meshgrid(np.arange(n - 1), np.arange(seg), indexing='ij'); i = i.ravel(); j = j.ravel(); j1 = (j + 1) % seg
    F = np.concatenate([np.stack([i * seg + j, i * seg + j1, (i + 1) * seg + j1], 1), np.stack([i * seg + j, (i + 1) * seg + j1, (i + 1) * seg + j], 1)])
    out(k, V, F, V * ([3., 3., 1.] if inner else [0, 0, 1.]), rnd, True, slot)


def heart(k, p, d, r, h, sides=6):
    """A bright double point of ice: the heart of the fins, the fruit of the tree."""
    u, w, d = frame(d); p = np.asarray(p, float); a = np.arange(sides) * 2 * math.pi / sides; R = p + (np.cos(a)[:, None] * u + np.sin(a)[:, None] * w) * r
    V = np.concatenate([R, [p + d * h], [p - d * h * .7]]); j = np.arange(sides); j1 = (j + 1) % sides
    out(k, V, np.concatenate([np.stack([j, j1, np.full(sides, sides)], 1), np.stack([j, j1, np.full(sides, sides + 1)], 1)]), p, .5, False, 'crystal', free=np.concatenate([np.full(sides, .93), [1., .85]]))


# ------------------------------------------------------------------ the nine parts
def wave(k):
    """A wave of ice frozen as it broke: one walks under its lip, icicles hang from it."""
    L = k.lod; g = np.random.default_rng(2); nu, nv = ((17, 11), (10, 7), (5, 4))[L]
    C = curve([(2.7, -.3), (2.3, 1.4), (1.7, 3.0), (.6, 4.4), (-.9, 5.1), (-2.4, 4.8), (-3.4, 4.0), (-3.9, 3.1), (-3.75, 2.55)], nv); t = np.linspace(0, 1, nv)
    u = np.linspace(-1, 1, nu)[:, None]; s = .66 + .36 * np.cos(u * 1.2) + .07 * np.sin(u * 5. + 1.)
    G = np.stack([u * 5.2 + .45 * np.sin(t * 3. + u * 2.) * t, C[None, :, 0] * (.5 + .5 * s) + 1.6 * u * u * t + .35 * np.sin(u * 3.1), C[None, :, 1] * s], 2)
    shell(k, G, (1. - .86 * t ** .7)[None] * (.95 - .3 * np.abs(u)), 'crystal', free=(.75 + .25 * t ** 3.)[None] + 0 * u, smooth=L < 2, rnd=.4)
    if L < 2:
        for q in range((16, 7)[L]):
            i = int(g.integers(1, nu - 1)); needle(k, G[i, -1] + [0, 0, .06], (g.uniform(-.08, .08), g.uniform(-.05, .12), -1.), g.uniform(.06, .1), g.uniform(.5, 1.5) * float(s[i, 0]), float(g.random()), (4, 3)[L])
    if L == 0:
        for q in range(4): shard(k, G[2 + q * 4, nv // 2 + 1], (g.uniform(-.2, .2), .7, .8), .13, g.uniform(.8, 1.3), g)
    drift(k, (-1., 3.3, 0), 9., 1.6, 1.1, 3, yaw=.1, res=((12, 6), (8, 5), (5, 3)))
    if L < 2: drift(k, (3.6, 1.0, 0), 4., 1.2, .6, 4, yaw=-.6, res=((10, 5), (6, 4), (5, 3)))


def hand(k):
    """The hand of a stone giant reaching out of the snow, ice on its fingers."""
    L = k.lod; g = np.random.default_rng(3); n, sg = ((8, 6), (5, 5), (3, 3))[L]; tips = []
    stone(k, (0, .75, .9), (1.2, 1.0, 2.0), 5, res=((14, 6), (10, 5), (6, 3)), planes=12, rough=.1, strata=.05, pitch=-.2, rnd=.3)
    stone(k, (0, .45, 3.0), (1.8, .72, 1.5), 6, res=((18, 8), (12, 6), (6, 3)), planes=14, rough=.09, strata=.05, pitch=-.28, rnd=.35)
    q = np.linspace(0, 1, n)
    for f, (x, ln, sp) in enumerate(((-1.25, 2.3, -.3), (-.45, 2.9, -.08), (.4, 3.0, .1), (1.2, 2.5, .32))):
        be = -.3 + (1.75 + .2 * (f % 2)) * q ** 1.15; d = unitv(np.stack([sp * .5 * np.ones(n), -np.sin(be), np.cos(be)], 1))
        P = np.array([x, .8, 4.0]) + np.concatenate([[[0, 0, 0]], np.cumsum(d[:-1], 0)]) * ln / (n - 1)
        sweep(k, P, (.36 - .12 * q) * (1 + .1 * np.cos(q * 6 * math.pi)) * (1.08 if f in (1, 2) else 1.), sg, 10 + f, 'rock', rough=.07, ref=(1., 0, 0), rnd=.4, caps=(False, True)); tips.append(P)
    P = np.array([1.75, .35, 2.5]) + np.stack([1.15 * np.sin(1.4 * q), -1.0 * q * q, 2.0 * q * (1 - .25 * q)], 1)
    sweep(k, P, .42 - .14 * q, sg, 15, 'rock', rough=.07, ref=(1., 0, 0), rnd=.4, caps=(False, True)); tips.append(P)
    for f, P in enumerate(tips):
        if L == 0 and f in (1, 2, 4): shard(k, P[-2], (0, -.25, 1.), .15, g.uniform(.9, 1.4), g)
        elif L < 2 or f % 2 == 0: needle(k, P[-2], (0, -.2, 1.), .13 * (1.4 if L == 2 else 1), g.uniform(.7, 1.1), float(g.random()), (5, 4, 3)[L])
        if L < 2:
            for m in ((-1, -3) if L == 0 else (-1,)): needle(k, P[m] - [0, 0, .12], (g.uniform(-.1, .1), 0, -1.), .07, g.uniform(.5, 1.2), float(g.random()), 3)
    drift(k, (.2, -1.3, 0), 6.5, 1.9, .9, 7, yaw=.15, res=((12, 6), (8, 5), (5, 3)))


def fins(k):
    """Fins of ice carved by the wind, opening like a fan round a bright blue heart."""
    L = k.lod; nu, nv = ((10, 7), (7, 5), (4, 3))[L]
    for f, (yaw, Lx, H) in enumerate(((-.5, 5.2, 4.4), (-.17, 6.6, 6.8), (.17, 6.0, 5.6), (.5, 4.6, 3.8))):
        u = np.linspace(0, 1, nu)[:, None]; v = np.linspace(0, 1, nv)[None, :]
        z = (H * u ** .7 * (1 - .5 * np.clip((u - .8) / .2, 0, 1) ** 2) + .15) * v - .2
        x = u * Lx + .22 * z * (.6 + u); y = .45 * np.sin(u * 2.4 + f * 1.7) * (z / H) + .22 * np.sin(z * 1.3 + f) * u
        G = turn(np.stack([x, y, z], 2).reshape(-1, 3), yaw, 0, 0, (-5., 0, 0)).reshape(nu, nv, 3)
        shell(k, G, (.5 * (1 - v) ** .8 + .05) * np.sin(math.pi * np.clip(u, .04, .96)) ** .5, 'crystal', free=.75 + .12 * v ** 2 + 0 * u, smooth=False, rnd=.2 + .2 * f)
    for i, (p, r, h, d) in enumerate((((1.2, 0, 1.7), .8, 2.1, (.1, 0, 1.)), ((-.6, .15, .5), .3, .8, (-.4, .2, 1.)), ((1.7, -.1, .5), .28, .7, (.5, -.2, 1.)))):
        if L < 2 or i == 0: heart(k, p, d, r, h, 6 if L == 0 else 4)
    if L < 2: drift(k, (-1.5, -2.6, 0), 7., 1.5, .7, 9, yaw=-.2, res=((12, 6), (8, 5), (5, 3)))


def tree(k):
    """A dead tree bowed to the ground under its snow, bright fruit of ice hanging from it."""
    L = k.lod; g = np.random.default_rng(9); n, sg = ((13, 7), (8, 5), (4, 3))[L]
    q = np.linspace(0, 1, n); a = q * 2.55; P = np.stack([2.7 * (1 - np.cos(a)) - 1.6, .3 * np.sin(q * 4.), 4.5 * np.sin(a) - .35], 1); r = .36 * (1 - q) ** .6 + .07
    sweep(k, P, r, sg, 1, 'bark', rough=.14, ref=(0, 1., 0), rnd=.5, caps=(False, True), flute=.05 if L == 0 else 0.)
    m = (5, 4, 2)[L]; tips = [P[-1]]
    for b, qq in enumerate(np.linspace(.4, .88, m)):
        i = int(qq * (n - 1)); T = unitv(P[min(i + 1, n - 1)] - P[i - 1]); side = 1 if b % 2 else -1; ln = 1.5 + 1.2 * g.random(); s = np.linspace(0, 1, (5, 4, 2)[L])[:, None]
        B = P[i] + T * (.9 * ln * s) + np.array([0, side, 0]) * (1.1 * ln * s ** .8) + UP * (.35 * ln * s - .95 * ln * s * s)
        sweep(k, B, .11 - .075 * s[:, 0], (4, 3, 3)[L], 20 + b, 'bark', rough=.1, rnd=.5, caps=(False, True)); tips.append(B[-1])
        if L == 0 and b < 3: ridge(k, B[:-1] + UP * .05, .16, .12, 3)
    if L < 2: ok = (q > .22) & (q < .93); ridge(k, P[ok] + UP * (r[ok] * .55)[:, None], r[ok] * 1.3, .16 + r[ok] * .5, (5, 3)[L])
    for i, p in enumerate(tips + [P[int(n * f)] - UP * .3 for f in (.55, .7, .82)]):
        if L == 2 and i % 2: continue
        c = g.uniform(.25, .6); p = np.asarray(p) - [0, 0, .05]
        if L == 0: sweep(k, [p, p - UP * c], .012, 3, 0, 'bark', rough=0., ref=(1., 0, 0), caps=(False, False), smooth=False)
        heart(k, p - UP * (c + .3), (0, 0, -1.), .17 * (1.3 if L == 2 else 1.), .36, (5, 4, 3)[L])
    if L < 2:
        for i, (c, s) in enumerate((((-1.9, .4, .15), (.7, .6, .5)), ((-1.2, -.7, .1), (.45, .5, .35)))): stone(k, c, s, 60 + i, res=((12, 5), (8, 3)), planes=10, rough=.1, yaw=i * 1.3, rnd=.3)
    drift(k, (.8, -.9, 0), 7., 2., .8, 5, yaw=.1, res=((12, 6), (8, 5), (5, 3)))


def belfry(k):
    """The top of a bell tower, the rest of it under the snow: four piers, a broken roof, the bell still hanging."""
    L = k.lod; g = np.random.default_rng(21); T = Moved(k, 0., .17, -.11, (0, .3, -1.0)); cube = lambda D, r: r / np.abs(D).max(1)
    for i, (sx, sy) in enumerate(((-1, -1), (1, -1), (1, 1), (-1, 1))):
        stone(T, (sx * 1.45, sy * 1.45, 2.3), (.44, .44, 2.3), 30 + i, 'stone', res=((12, 6), (8, 4), (4, 2)), planes=0, rough=.05, shape=cube, smooth=False, rnd=.35 + .1 * i)
    for s in (-1, 1):
        box(T, (0, s * 1.45, 4.55), (3.8, .9, .7), 'stone', rnd=.5); box(T, (s * 1.45, 0, 4.55), (.9, 3.8, .7), 'stone', rnd=.45)
        if L < 2:
            for e in (-1, 1): box(T, (e * .55, s * 1.45, 3.75), (1.4, .5, .3), 'stone', roll=e * .7, rnd=.4); box(T, (s * 1.45, e * .55, 3.75), (.5, 1.4, .3), 'stone', pitch=-e * .7, rnd=.4)
    pyr(T, (0, 0, 4.9), 2.2, 3.6, 'slate', mid=(.52, .3), rnd=.4)
    if L < 2: shard(T, (0, 0, 8.35), (.05, 0, 1.), .17, 1.2, g)
    B = Moved(T, 0., 0., .2, (0, 0, 3.6)); prof = np.array([(.1, .0), (.2, -.06), (.34, -.2), (.44, -.5), (.52, -.95), (.64, -1.3), (.82, -1.56), (.86, -1.66)]) * 1.1
    lathe(B, prof if L < 2 else prof[[0, 2, 4, 7]], (12, 8, 5)[L], 'gild', rnd=.5)
    if L < 2: lathe(B, prof[2:] * [.9, 1.], (12, 8)[L], 'gild', inner=True, rnd=.2)
    if L == 0: prism(B, (0, 0, -.6), (0, 0, -1.), .07, 1.25, 5, 'iron', taper=1.7, bottom=True)
    box(T, (0, 0, 3.7), (3.3, .3, .32), 'wood', rnd=.5)
    if L < 2:
        for i in range((8, 4)[L]): needle(T, (g.uniform(-1.3, 1.3), (-1, 1)[i % 2] * 1.45 + g.uniform(-.3, .3), 4.2), (0, 0, -1.), .06, g.uniform(.4, .9), float(g.random()), 3)
        cap(k, (.2, .3, -.3), 2.3, 2.3, .9, 2)
    drift(k, (-.4, -3.0, 0), 8., 2.4, 1.3, 8, yaw=.12, res=((14, 7), (8, 5), (5, 3)))


def lantern(K, h, g, lit=True):
    L = K.lod; z = h + .2
    if L < 2: box(K, (0, 0, .12), (.82, .82, .3), 'stone', rnd=.4); box(K, (0, 0, z + .06), (.8, .8, .13), 'stone', rnd=.45)
    prism(K, (0, 0, .2), (0, 0, 1.), .19, h, (6, 4, 4)[L], 'stone', taper=.8, rnd=.5)
    if L == 0:
        for sx in (-1, 1):
            for sy in (-1, 1): box(K, (sx * .3, sy * .3, z + .37), (.1, .1, .5), 'stone', rnd=.4)
    pyr(K, (0, 0, z + .62), .62, .5, 'stone', rnd=.5)
    if lit:
        if L == 0: gem(K, (0, 0, z + .12), (.06, .03, 1.), .12, .46, g); needle(K, (.1, -.05, z + .12), (.5, -.2, 1.), .05, .3, .3, 3); needle(K, (-.09, .06, z + .12), (-.4, .3, 1.), .05, .26, .7, 3)
        else: needle(K, (0, 0, z + .1), (0, 0, 1.), (.13, .17)[L - 1], .5, .4, (4, 3)[L - 1])
    if L < 2: cap(K, (0, 0, z + .78), .5, .5, .3, 1, res=((6, 3), (5, 2), (5, 2)))


def lanterns(k):
    """A row of stone lanterns along a lost road; a cold flame of ice still stands in four of them, the fifth has fallen."""
    L = k.lod; g = np.random.default_rng(31)
    for i, (x, sink, roll, pitch, h) in enumerate(((-5.2, .05, .03, 0, 1.25), (-2.6, .2, -.05, .04, 1.4), (0., .75, .1, -.06, 1.3), (2.6, .1, -.2, .05, 1.45), (5.3, 0, 0, 0, 1.2))):
        y = .025 * x * x
        if i == 4: lantern(Moved(k, .5, 1.42, 0., (x, y - .4, .28)), h, g, lit=False)
        else: lantern(Moved(k, i * .6, pitch, roll, (x, y, -sink)), h, g)
    drift(k, (-1.5, -1.5, 0), 9., 1.4, .55, 11, yaw=.06, res=((14, 6), (8, 5), (5, 3)))
    if L < 2: drift(k, (4.2, 1.2, 0), 4., 1.3, .5, 12, yaw=.5, res=((10, 5), (6, 4), (5, 3)))


def cairn(k):
    """A hunter's cairn: flat stones, a pole with a torn banner, a pair of antlers, ice wedged at its foot."""
    L = k.lod; g = np.random.default_rng(41); n = (6, 5, 3)[L]; z = -.15
    for i in range(n):
        f = i / (n - 1.); th = .56 * 6 / n * (1 - .25 * f); sx = 1.5 - .85 * f
        stone(k, (g.uniform(-.1, .1), g.uniform(-.1, .1), z + th * .5), (sx, sx * g.uniform(.78, .95), th * .62), 90 + i, res=((12, 5), (8, 4), (6, 2)), planes=12, rough=.07,
              yaw=g.uniform(0, 6), pitch=g.uniform(-.06, .06), smooth=False, rnd=g.uniform(.2, .8)); z += th * .9
    A = np.array([.9, .5, .3]); E = np.array([1.5, .7, 5.8]); c = A + (E - A) * .86
    sweep(k, [A + (E - A) * t for t in np.linspace(0, 1, (4, 3, 2)[L])], .075, (5, 4, 3)[L], 1, 'wood', rough=.1, ref=(0, 1., 0), rnd=.5, caps=(False, True))
    sweep(k, [c + [-1.05, -.12, 0], c + [1.05, -.12, .06]], .05, (4, 3, 3)[L], 2, 'wood', rough=0., ref=(0, 1., 0), rnd=.5, caps=(True, True))
    nu, nv = ((7, 7), (5, 4), (3, 3))[L]; u = np.linspace(-1, 1, nu)[:, None]; v = np.linspace(0, 1, nv)[None, :]; ln = 2.7 * (.5 + .5 * np.abs(np.sin(u * 4.1 + .8))) * (1 - .15 * u)
    shell(k, np.stack([c[0] + u * .95 + .2 * v * v * ln, c[1] - .14 + .22 * np.sin(u * 2.6 + v * 5.) * v, c[2] - .04 - ln * v], 2), .035, 'slate', rnd=.3)
    for side in (-1, 1):
        q = np.linspace(0, 1, (6, 4, 3)[L])[:, None]; at = lambda t: np.concatenate([side * (1.25 * t ** .8), -.35 * t + .5 * t * t, 1.5 * t ** 1.3 + .1 * t], -1); P0 = np.array([side * .12, -.4, z - .2])
        sweep(k, P0 + at(q), .075 - .045 * q[:, 0], (4, 3, 3)[L], 3, 'stone', rough=.05, ref=(0, 1., 0), rnd=.9, caps=(False, True))
        if L < 2:
            for t in (.3, .55, .8)[:(3, 2)[L]]: p = P0 + at(np.array([t])); sweep(k, [p, p + [side * .08, -.22, .3], p + [side * .1, -.3, .62]], [.045, .035, .012], 3, 4, 'stone', rough=0., ref=(1., 0, 0), rnd=.9, caps=(False, True))
    if L == 0: shard(k, (-.9, -.9, .0), (-.3, -.3, 1.), .12, .8, g); shard(k, (1.1, -.9, 0), (.3, -.2, 1.), .1, .6, g)
    if L < 2: heart(k, c + [-1.05, -.12, -.5], (0, 0, -1.), .13, .3, 5)
    drift(k, (.2, -1.9, 0), 6., 1.8, .8, 13, yaw=.1, res=((12, 6), (8, 5), (5, 3)))


def sledge(k):
    """The ribs of a sledge ship: keel, a prow that curls like a wave, runners, half of it under the snow."""
    L = k.lod; g = np.random.default_rng(51); T = Moved(k, 0., .13, -.04, (0, 0, -.3)); n, sg = ((14, 6), (8, 5), (5, 3))[L]
    K = curve([(-5.6, 1.0), (-2.5, .85), (.5, .85), (3.2, .9), (4.8, 1.4), (5.7, 2.5), (5.9, 3.7), (5.5, 4.7), (4.8, 5.1)], n); P = np.stack([K[:, 0], 0 * K[:, 0], K[:, 1]], 1)
    sweep(T, P, np.linspace(.22, .11, n), sg, 1, 'wood', rough=.1, ref=(0, 1., 0), rnd=.45, caps=(True, True))
    if L < 2: shard(T, P[-1], (-.7, 0, -.45), .16, 1.0, g)
    else: needle(T, P[-1], (-.7, 0, -.45), .2, 1., .3, 3)
    xs = (-4.8, -3.5, -2.2, -.9, .4, 1.7, 3.0) if L < 2 else (-4.2, -1.2, 1.8); m = (6, 4, 3)[L]; WH = lambda x: (2.0 * (1 - .45 * (x / 5.6) ** 2) * (.75 if x > 2.5 else 1.), 2.2 - .05 * abs(x))
    for i, x in enumerate(xs):
        W, H = WH(x)
        for side in (-1, 1):
            cutf = (.45, .6)[side > 0] if (i * 2 + (side > 0)) in (3, 8, 11) else 1.; a = np.linspace(0, 1.8 * cutf, max(2, int(round(m * cutf))))
            R = np.stack([x + .12 * a, side * W * np.sin(a), .85 + H * (1 - np.cos(a))], 1)
            sweep(T, R, np.linspace(.14, .14 - .07 * cutf, len(a)), (4, 4, 3)[L], 5 + i, 'wood', rough=.1, ref=(1., 0, 0), rnd=.5, caps=(False, True))
            if L < 2 and cutf == 1. and (i + (side > 0)) % 2 == 0: needle(T, R[-1] - [0, 0, .05], (0, -side * .1, -1.), .055, g.uniform(.4, 1.0), float(g.random()), 3)
    for side in (-1, 1):
        Rn = curve([(-5.4, .12), (-2, .1), (2.5, .1), (4.4, .35), (5.3, 1.1), (5.5, 1.9)], (8, 5, 3)[L])
        sweep(T, np.stack([Rn[:, 0], np.full(len(Rn), side * 1.35), Rn[:, 1]], 1), .13, (4, 4, 3)[L], 30, 'wood', rough=.08, ref=(0, 1., 0), rnd=.4, caps=(True, True))
        if L < 2:
            for x in (-4., -1., 2.): box(T, (x, side * 1.25, .65), (.16, .16, 1.2), 'wood', rnd=.4)
    if L < 2: sweep(T, [(x + .2, WH(x)[0] * .97, .85 + 1.2 * WH(x)[1]) for x in xs[:5]], .07, 4, 31, 'wood', rough=.08, ref=(0, 0, 1.), rnd=.5, caps=(True, True))
    drift(k, (-.8, .2, 0), 9., 2.2, 1.0, 14, yaw=.05, res=((14, 7), (8, 5), (5, 3)))


def pool(k):
    """A ring of ice needles round a dark pool that never froze; the gate of the ring is in front."""
    L = k.lod; sg = (20, 12, 6)[L]; a = np.arange(sg + 1) * 2 * math.pi / sg; R = 2.6 * (1 + .08 * np.sin(3 * a + 1.)); ca, sa = np.cos(a), np.sin(a)
    V = np.concatenate([[[0, 0, .04]], np.stack([R * ca, R * sa, np.full(sg + 1, .04)], 1)]); j = np.arange(sg) + 1
    out(k, V, np.stack([np.zeros(sg, int), j, j + 1], 1), V - UP * 9., .15, True, 'slate')
    ring = lambda r, z: np.stack([(R + r) * ca, (R + r) * sa, np.full(sg + 1, z)], 1)
    if L < 2: Vw = np.stack([ring(-.05, 0.), ring(.12, .42)], 1).reshape(-1, 3); out(k, Vw, gfaces(sg + 1, 2), Vw * [1.6, 1.6, 1.], .5, True, 'rock')
    snow(k, np.stack([ring(.12, .42), ring(.6, .5), ring(1.5, .3), ring(2.6, -.06)], 1), 1.1)
    m = 17
    for i in range(1, m - 1):
        if L == 2 and i % 2: continue
        g = np.random.default_rng(61 + i); an = -math.pi / 2 + (i + .5) * 2 * math.pi / m; back = .5 + .5 * math.sin(an); h = (1.7 + 3.9 * back) * g.uniform(.8, 1.1); r = .2 + .12 * back
        p = (3.75 * math.cos(an), 3.75 * math.sin(an), -.2); d = (-.16 * math.cos(an) + g.uniform(-.08, .08), -.16 * math.sin(an) + g.uniform(-.08, .08), 1.)
        if L == 0 and i % 2 == 0: gem(k, p, d, r, h, g)
        else: needle(k, p, d, r * (1., 1.1, 1.5)[L], h, float(g.random()), (5, 4, 3)[L])
        if L == 0: needle(k, (p[0] * 1.13 + g.uniform(-.3, .3), p[1] * 1.13 + g.uniform(-.3, .3), -.1), (g.uniform(-.2, .2), g.uniform(-.2, .2), 1.), .1, h * .3, float(g.random()), 4)


P = {'snow2_wave': wave, 'snow2_hand': hand, 'snow2_fins': fins, 'snow2_tree': tree, 'snow2_belfry': belfry, 'snow2_lanterns': lanterns, 'snow2_cairn': cairn,
     'snow2_sledge': sledge, 'snow2_pool': pool,
     'snow2_drift_1': lambda k: drift(k, (0, 0, 0), 4.5, 1.5, .9, 1), 'snow2_drift_2': lambda k: drift(k, (0, 0, 0), 8., 2.4, 1.5, 2, res=((22, 10), (12, 6), (6, 4))),
     'snow2_drift_3': lambda k: drift(k, (0, 0, 0), 13., 3.6, 2.3, 3, res=((26, 12), (14, 7), (7, 4)))}

if __name__ == '__main__':
    a = sys.argv[sys.argv.index('--') + 1:]; folder = a[0]
    for n in (a[1:] or sorted(P)):
        res = make(n, P[n], folder, seed=sum(map(ord, n)), samples=12)
        check(n, res)
