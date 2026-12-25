"""The old crystal viaduct of the Strip: pointed arches on piers, laid stone by stone, with a crystal in the round eye over every
pier. It takes the place of the bare beam that crossed the sky there. Run inside Blender:
  blender -b --factory-startup -t 4 -P kit_viaduct.py -- <Resources/Look/Kit or -> [+sheet <picture.jpg>] [names...]
Axes while modelling: X along the viaduct, Y across it, Z up; metres. The pieces meet at x = +-6 (BAY = 12):
  via_pier    a pier with a half arch to each side, the deck over it, pierced parapets
  via_worn    the same with gaps in the parapet and crystals that broke through the deck
  via_end     a pier whose left arch has fallen: torn stone, crystals grow out of the break
  via_stump   what is left of a pier, with fallen stones round it
  via_drift   three pieces of the deck that still hang in the air, held by the crystal under them
BAY, SPRING, CROWN and DECK are mirrored in ViaductRules.cs: change both together."""
import bpy, sys, os, math, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import kitlib
from kitlib import fbm

BAY, HALF = 12., 6.
P, W = .80, 1.15                       # half length of a pier along the viaduct, half thickness of the wall
SPRING, CROWN, DECK = 4., 10.5, 12.    # where the arch starts, its highest point, the floor on top
SPAN = HALF - P; RISE = CROWN - SPRING
C = (RISE * RISE - SPAN * SPAN) / (2 * SPAN); R0 = SPAN + C; R1 = R0 + .55; XC = P + R0      # the circle of a half arch
A1 = math.acos((XC - HALF) / R1)
EYE, ER = 8.95, .92                    # height and radius of the round eye
ext = lambda z: XC - math.sqrt(max(0., R1 * R1 - (z - SPRING) ** 2))      # where the back of the arch stands at a height

def solid(k, V, F, slot, smooth=False, free=None, rnd=None):
    """a convex piece whose faces are turned outwards"""
    V = np.asarray(V, float); mid = V.mean(0); T = []
    for f in F:
        q = V[list(f)]; n = np.cross(q[1] - q[0], q[2] - q[0]); f = list(f) if n @ (q.mean(0) - mid) >= 0 else list(f)[::-1]
        T += [[f[0], f[i], f[i + 1]] for i in range(1, len(f) - 1)]
    k.add(V, np.array(T), rnd, smooth, slot, free=free)

def gem(k, p, d, h, r, sides=6, keep=2, both=False, rnd=None):
    """a grown crystal: flat sides, a bevelled look from its own point; both = a point at each end"""
    if k.lod > keep: return
    p = np.array(p, float); d = np.array(d, float); d /= np.linalg.norm(d); u = np.cross(d, [0, 0, 1.] if abs(d[2]) < .9 else [1., 0, 0]); u /= np.linalg.norm(u); w = np.cross(d, u)
    n = sides if k.lod == 0 else 4; a = np.arange(n) * 2 * math.pi / n + k.rng.uniform(0, 1); ring = lambda t, s: p + d * h * t + r * s * (np.cos(a)[:, None] * u + np.sin(a)[:, None] * w * .86)
    V = [ring(.0 if not both else .22, .8), ring(.72, 1.), [p + d * h + u * r * .2], [p + (0 if both else .02) * d * h]]; V = np.concatenate(V); fr = np.concatenate([np.full(n, .1), np.full(n, .7), [1.], [0.]])
    F = [(i, (i + 1) % n, n + (i + 1) % n, n + i) for i in range(n)] + [(n + i, n + (i + 1) % n, 2 * n) for i in range(n)] + ([(i, (i + 1) % n, 2 * n + 1) for i in range(n)] if both else [])
    solid(k, V, F, 'crystal', free=.75 + .25 * fr, rnd=rnd)

def half(k, sx, upto=1., worn=False):
    """the half arch on one side: wedge stones, a roll along both edges, the wall above it"""
    a1 = A1 * upto; n = {0: 13, 1: 6, 2: 3}[k.lod]; n = max(2, int(round(n * upto))); rm = (R0 + R1) / 2
    for i in range(n):
        b0, b1 = a1 * i / n, a1 * (i + 1) / n
        if worn and i == n - 1 and k.lod < 2: b1 = b0 + (b1 - b0) * .6
        def warp(V):
            a = V[:, 0] / rm; r = V[:, 2]; x = np.minimum(XC - r * np.cos(a), HALF + .006)
            return np.stack([sx * x, V[:, 1], SPRING + r * np.sin(a)], 1)
        end = worn and i == n - 1
        k.block((b0 * rm + .003, -W - .05, R0), (b1 * rm - .003, W + .05, R1), cell=.55, faces='yYz' + ('XZ' if end else ''), warp=warp, flip=sx < 0, jit=.003)
    if k.lod < 2:      # the roll moulding under both edges
        t = np.linspace(0, a1 * (.93 if worn else 1.), 15 if k.lod == 0 else 7)
        for y in (-W + .02, W - .02):
            x = np.minimum(XC - (R0 - .02) * np.cos(t), HALF); k.tube(np.stack([sx * x, np.full(len(t), y), SPRING + (R0 - .02) * np.sin(t)], 1), .11, 6, keep=1, cap=False)

def core(k, sx, upto=1., cut=None):
    """a plain body just behind the stones, so no daylight comes through a joint: the round of the arch and both faces of the wall"""
    m = 14 if k.lod == 0 else 7; t = np.linspace(0, A1 * upto, m); r = R0 + .07; x = np.minimum(XC - r * np.cos(t), HALF); z = SPRING + r * np.sin(t)
    V = np.array([(sx * a, y, b) for a, b in zip(x, z) for y in (-W + .01, W - .01)]); F = np.array([(i * 2, i * 2 + 1, i * 2 + 3, i * 2 + 2) for i in range(m - 1)]); q = V[F[0]]; n = np.cross(q[1] - q[0], q[2] - q[0])
    k.add(V, F if n[0] * sx > 0 else F[:, ::-1], .4, True)
    zs = np.unique(np.concatenate([np.linspace(SPRING, 11.4, 16 if k.lod == 0 else 9), [EYE - ER - .14, EYE + ER + .14]])); L = []; R = []
    for z in zs:
        L.append(math.sqrt(max(0., (ER + .14) ** 2 - (z - EYE) ** 2))); d = r * r - (z - SPRING) ** 2; b = HALF if d <= 0 else min(HALF, XC - math.sqrt(d)); R.append(max(L[-1] + .01, b if cut is None else min(b, cut(z) - .12)))
    for y, sg in ((-W + .07, -1), (W - .07, 1)):
        V = np.array([(sx * a, y, z) for z, l, e in zip(zs, L, R) for a in (l, e)]); F = np.array([(i * 2, i * 2 + 1, i * 2 + 3, i * 2 + 2) for i in range(len(zs) - 1)]); q = V[F[0]]; n = np.cross(q[1] - q[0], q[2] - q[0]); k.add(V, F if n[1] * sg > 0 else F[:, ::-1], .4, False)

def clod(k, cx, cy, z, hx, hy, deep, seed):
    """the torn underside of a floating piece: broken stone that narrows downwards"""
    n, m = {0: (18, 7), 1: (10, 4), 2: (6, 2)}[k.lod]; a = np.arange(n) * 2 * math.pi / n; V = []
    for j in range(m):
        t = j / m; w = (1 - t) ** .72 * (1 + .0 * a); c, q = np.cos(a), np.sin(a); sq = 1 / np.maximum(np.abs(c), np.abs(q)) ** (.8 * (1 - t))
        P = np.stack([cx + hx * w * sq * c, cy + hy * w * sq * q, np.full(n, z - deep * t)], 1); P = P + (np.stack([fbm(P + seed, .9, 3, 5), fbm(P + seed, .9, 3, 23), .8 * fbm(P + seed, .9, 3, 41)], 1) * .42 * (0 if j == 0 else 1)); V.append(P)
    V = np.concatenate(V + [np.array([[cx + .1, cy, z - deep]])]); F = [(j * n + i, (j + 1) * n + i, (j + 1) * n + (i + 1) % n, j * n + (i + 1) % n) for j in range(m - 1) for i in range(n)]; T = [((m - 1) * n + i, m * n, (m - 1) * n + (i + 1) % n) for i in range(n)]
    T += [t for f in F for t in ((f[0], f[1], f[2]), (f[0], f[2], f[3]))]; k.add(V, np.array(T), k.rng.random(), False)

def rows(k, sx, z0, z1, x0, cut=None):
    """the wall between the arch and the cornice, in courses; cut(z) ends it earlier on a torn side"""
    n = max(1, int(round((z1 - z0) / (.5 if k.lod == 0 else 1.05))));
    if k.lod == 2: n = max(1, int(round((z1 - z0) / 1.6)))
    zs = np.linspace(z0, z1, n + 1)
    for i in range(n):
        a = x0(zs[i], zs[i + 1]) if callable(x0) else x0; b = min(ext(zs[i + 1]), HALF + .004); b = b if cut is None else min(b, cut((zs[i] + zs[i + 1]) / 2))
        x = a
        while x < b - 1e-3:
            e = x + k.rng.uniform(.55, 1.25) if k.lod == 0 else b; e = b if b - e < .4 else e
            lo, hi = sorted((sx * (x + .002), sx * (e - .002))); f = 'yY' + (('X' if sx > 0 else 'x') if cut is not None and e >= b - 1e-3 else '') + ('Z' if cut is not None else '')
            d = k.rng.normal(0, .008) if k.lod == 0 else 0
            k.block((lo, -W + d, zs[i] + .002), (hi, W + d, zs[i + 1] - .002), cell=.5, faces=f, keep=2); x = e

def eye(k):
    """stones that turn round the open eye over the pier, a ring moulding and the crystal in it"""
    n = {0: 16, 1: 8, 2: 8}[k.lod]; S = 1.6; za, zb = EYE - S, EYE + S
    for i in range(n):
        def warp(V):
            a = V[:, 0]; c, s = np.cos(a), np.sin(a); sq = S / np.maximum(np.abs(c), np.abs(s)); r = ER + .10 + (sq - ER - .10) * V[:, 2]
            return np.stack([r * c, V[:, 1], EYE + r * s], 1)
        a0, a1 = 2 * math.pi * i / n + math.pi / n * (k.lod == 2), 2 * math.pi * (i + 1) / n + math.pi / n * (k.lod == 2)
        A = np.linspace(a0, a1, 3 if k.lod < 2 else 2); Y = (-W, W); T = np.linspace(0, 1, 2); m = len(A); rr = k.rng.random()
        for y, sg in ((-W, 1), (W, -1)):
            V = warp(np.array([(a, y, t) for a in A for t in T])); F = [(j * 2, j * 2 + 1, j * 2 + 3, j * 2 + 2) for j in range(m - 1)]; q = V[list(F[0])]; nn = np.cross(q[1] - q[0], q[2] - q[0])
            k.add(V, np.array(F) if nn[1] * -sg > 0 else np.array(F)[:, ::-1], rr, False)
        V = warp(np.array([(a, y, 0.) for a in A for y in Y])); F = np.array([(j * 2, j * 2 + 1, j * 2 + 3, j * 2 + 2) for j in range(m - 1)]); q = V[F[0]]; nn = np.cross(q[1] - q[0], q[2] - q[0]); c = q.mean(0)
        k.add(V, F if nn @ (np.array([0, 0, EYE]) - c * [1, 0, 1]) > 0 else F[:, ::-1], rr, False)
    if k.lod < 2:
        a = np.linspace(0, 2 * math.pi, 25 if k.lod == 0 else 13)
        for y in (-W, W): k.tube(np.stack([(ER + .16) * np.cos(a), np.full(len(a), y), EYE + (ER + .16) * np.sin(a)], 1), .13, 6, keep=1, cap=False)
    gem(k, (0, 0, EYE - .86), (.05, 0, 1), 1.72, .30, both=True)
    for s, l in ((-1, .62), (1, .78)): gem(k, (s * .28, .05 * s, EYE - .86), (s * .38, 0, 1), l, .15, 5, keep=1)
    for i in range(4 if k.lod == 0 else 0):      # brass claws that hold it
        a = math.pi / 4 + i * math.pi / 2; c, s = math.cos(a), math.sin(a); k.tube([(c * (ER + .1), 0, EYE + s * (ER + .1)), (c * .66, .0, EYE + s * .74), (c * .40, 0, EYE + s * .52), (c * .27, 0, EYE + s * .30)], [.11, .09, .07, .03], 6, slot='gild', keep=0)

def pier(k, top=SPRING):
    """plinth, shaft of the pier with its corner columns, the moulding the arch springs from, a buttress on both faces"""
    L = k.lod
    k.block((-1.12, -1.62, -.4), (1.12, 1.62, .42), cell=.6, r=.06); k.block((-.98, -1.38, .42), (.98, 1.38, .80), cell=.6, r=.05, keep=1)
    n = 6 if L == 0 else 1; zs = np.linspace(.8 if L < 2 else .4, SPRING - .28, n + 1)
    for i in range(n):
        if L == 0 and i % 2: k.block((-P, -W, zs[i] + .003), (P, -.1, zs[i + 1] - .003), cell=.5, faces='xXy'); k.block((-P, -.094, zs[i] + .003), (P, W, zs[i + 1] - .003), cell=.5, faces='xXY')
        else: k.block((-P, -W, zs[i] + .003), (P, W, zs[i + 1] - .003), cell=.5, faces='xXyY')
    if L == 0: k.block((-P + .05, -W + .05, .5), (P - .05, W - .05, SPRING - .1), cell=2., faces='xXyY', amt=0, r=.01)      # no daylight through a joint
    for sx in (-1, 1):
        for sy in (-1, 1): k.shaft(sx * (P + .01), sy * (W - .22), .80, SPRING - .27, .13, 7, ring=False) if L < 2 else None
    k.block((-P - .16, -W - .15, SPRING - .28), (P + .16, W + .15, SPRING + .02), cell=.6, r=.05, faces='xXyYzZ')
    for s in (-1, 1): butt(k, s)

def butt(k, s, tall=True):
    """the stepped buttress in front of the pier with a small spire on its first step"""
    y = lambda a, b: (a, b) if s > 0 else (-b, -a); w = .46; f = 'xX' + ('Y' if s > 0 else 'y'); L = k.lod
    n = 7 if L == 0 else 1; zs = np.linspace(-.4, 5.0, n + 1)
    for i in range(n): a, b = y(W - .02, 1.92 if i < 2 and L == 0 else 1.82); k.block((-w, a, zs[i] + .003), (w, b, zs[i + 1] - .003), cell=.45, faces=f + ('Z' if i == n - 1 else ''))
    if L == 0: a, b = y(W - .1, 1.77); k.block((-w + .05, a, -.3), (w - .05, b, 4.95), cell=2., faces=f, amt=0, r=.01)
    if not tall: return
    a, b = y(W - .02, 1.98); k.block((-w - .07, a, 5.0), (w + .07, b, 5.2), cell=.5, faces=f + 'zZ', keep=1)
    k.pinnacle(0, s * 1.50, 5.2, 2.75, .56) if L < 2 else k.lathe(0, s * 1.5, [(.34, 5.0), (.30, 6.1), (.02, 7.9)], 4, smooth=False, rot=math.pi / 4)

def deck(k, x0, x1, worn=0., seam=True, ragged=0):
    """corbels, cornice, floor and pierced parapets from x0 to x1; ragged: -1 or 1 = that end is torn"""
    L = k.lod
    if L < 2:
        for x in np.arange(-HALF + .375, HALF, .75):
            if x0 + .15 < x < x1 - .15:
                for s in (-1, 1): a, b = sorted((s * (W - .02), s * 1.52)); k.block((x - .13, a, 10.86), (x + .13, b, 11.24), cell=.4, faces='xXz' + ('Y' if s > 0 else 'y'), r=.05)
    e = ('x' if ragged < 0 else '') + ('X' if ragged > 0 else '')
    for s in (-1, 1):
        a, b = sorted((s * (W - .3), s * 1.60)); k.course(x0, x1, a, b, 11.24, 11.46, 1.5, faces=('Y' if s > 0 else 'y') + 'z' + e, cell=.6) if L < 2 else None
        a, b = sorted((s * 1.30, s * 1.76)); k.course(x0, x1, a, b, 11.46, 11.74, 1.3, faces=('Y' if s > 0 else 'y') + 'z' + e, cell=.6) if L < 2 else k.block((x0, a, 11.24), (x1, b, 11.74), faces=('Y' if s > 0 else 'y') + 'zZ' + e)
    k.course(x0, x1, -1.46, 1.46, 11.5, DECK, 1.1, faces='Z' + e, cell=.8, amt=.02)
    if e and L < 2: k.block((x0 + (.05 if ragged < 0 else 0), -1.2, 10.9), (x1 - (.05 if ragged > 0 else 0), 1.2, 11.5), cell=.5, faces='xX')
    if seam: solid_flat(k, x0, x1, .21, DECK + .03)
    low = (11.74, 12.10); up = (12.62, 12.92); full = (x0, x1)
    for s in (-1, 1):
        x0, x1 = full[0] + ((1.15 if s > 0 else .55) if ragged < 0 else 0), full[1] - ((.55 if s > 0 else 1.15) if ragged > 0 else 0); n = int(round((x1 - x0) / 1.5)); xs = np.linspace(x0, x1, n + 1) if n else [x0, x1]
        a, b = sorted((s * 1.42, s * 1.70)); f = 'yY'
        k.course(x0, x1, a, b, low[0], low[1], 1.5, faces='yYZ' + e, cell=.6)
        for i in range(n):
            lost = L < 2 and worn and k.rng.random() < worn
            if not lost: k.block((xs[i], a - .03, up[0]), (xs[i + 1], b + .03, up[1]), cell=.6, faces='yYzZ' + ('xX' if worn else e), keep=2)
            if L < 2:
                h = up[0] if not lost else low[1] + k.rng.uniform(.05, .4); m = (xs[i] + xs[i + 1]) / 2
                k.block((xs[i] + .02, a, low[1]), (xs[i] + .30, b, h), cell=.5, faces='xXyY' + ('Z' if lost else '')); k.block((m + .02, a + .06, low[1]), (m + .16, b - .06, h), cell=.5, faces='xXyY' + ('Z' if lost else ''), keep=0)
    if full[0] < -.2 and full[1] > .2 and L < 2:
        for s in (-1, 1): k.block((-.27, s * 1.56 - .24, 11.74), (.27, s * 1.56 + .24, 13.15), cell=.5, faces='xXyYZ'); k.finial(0, s * 1.56, 13.15, 1.05, .20)

def solid_flat(k, x0, x1, w, z):
    """the light in the floor of the channel: a flat band that looks up"""
    n = max(1, int(round((x1 - x0) / (1.5 if k.lod == 0 else 6)))); x = np.linspace(x0, x1, n + 1)
    for i in range(n): k.add([(x[i], -w, z), (x[i + 1], -w, z), (x[i + 1], w, z), (x[i], w, z)], [(0, 1, 2, 3)], None, False, 'crystal', free=np.full(4, .92))

def upper(k, sx, cut=None):
    rows(k, sx, SPRING + .02, EYE - 1.6, 0. if cut is None else 0., cut); rows(k, sx, EYE - 1.6, 11.24 if k.lod == 2 else EYE + 1.6, 1.6, cut)
    if k.lod < 2: rows(k, sx, EYE + 1.6, 11.24, 0., cut)
    else: k.block((min(0, sx * 1.6), -W, EYE + 1.6), (max(0, sx * 1.6), W, 11.24), faces='yY')

def via_pier(k):
    pier(k); half(k, 1); half(k, -1); core(k, 1); core(k, -1); upper(k, 1); upper(k, -1); eye(k); deck(k, -HALF, HALF)

def via_worn(k):
    pier(k); half(k, 1); half(k, -1); core(k, 1); core(k, -1); upper(k, 1); upper(k, -1); eye(k); deck(k, -HALF, HALF, worn=.42)
    for x, y, h, r, l in ((-3.4, .5, 2.1, .30, -.35), (-2.8, .2, 1.3, .22, .2), (-3.9, .1, 1.1, .20, -.7), (2.6, -.7, 1.5, .24, .3), (3.1, -.4, .9, .17, .6)):
        gem(k, (x, y, DECK - .1), (l, y * .25, 1), h, r, 6, keep=1 if h < 2 else 2)

def torn(z):
    """how far the wall still reaches on the side whose arch fell"""
    return .95 + .35 * math.sin(z * 2.3) + max(0., 9.4 - z) * .16 + (0 if z < 9 else -.2)

def broken(k, sx):
    """the open end of a wall whose arch fell: a rough body from face to face with stones that stand out of it"""
    n = {0: 9, 1: 5, 2: 1}[k.lod]; zs = np.linspace(EYE - 2.2, 11.24, n + 1)
    for i in range(n):
        z = (zs[i] + zs[i + 1]) / 2; c = max(1.62, torn(z) + .75) + (.0 if k.lod == 2 else k.rng.uniform(-.02, .16)); m = k.rng.uniform(-.3, .3) if k.lod < 2 else 0
        for a, b in (((-W + .03, m), (m, W - .03)) if k.lod == 0 else ((-W + .03, W - .03),)):
            e = c + (k.rng.uniform(-.10, .14) if k.lod == 0 else 0); lo, hi = sorted((sx * 1.3, sx * e)); k.block((lo, a + .003, zs[i] + .003), (hi, b - .003, zs[i + 1] - .003), cell=.34, faces='xX'[sx > 0] + 'zZyY', chip=1.5, r=.06, amt=.05)

def via_end(k):
    broken(k, -1)
    pier(k); half(k, 1); half(k, -1, upto=.40, worn=True); core(k, 1); core(k, -1, .38, lambda z: torn(z) + .75); upper(k, 1); upper(k, -1, cut=lambda z: torn(z) + .75); eye(k); deck(k, -1.75, HALF, worn=.2, ragged=-1)
    for i, (y, z, dx, dz, h, r) in enumerate(((.1, 10.9, -1, .35, 2.5, .34), (-.6, 10.6, -1, -.1, 1.6, .25), (.7, 11.2, -.8, .9, 1.7, .24), (-.35, 11.7, -.45, 1, 1.9, .26), (.35, 9.7, -1, -.4, 1.3, .22), (-.1, 9.0, -1, .1, .9, .17), (.85, 10.2, -1, .2, 1.0, .18))):
        gem(k, (-1.35, y, z), (dx, y * .4, dz), h, r, 6, keep=2 if i < 2 else 1 if i < 5 else 0)
    if k.lod < 2: fallen(k, ((-3.6, .7, .45, .5), (-2.7, -1.3, .32, 1.1), (-4.6, -.5, .55, .2), (-3.2, 1.9, .28, .8)))

def fallen(k, L):
    """dressed stones lying about, half sunk"""
    for x, y, h, a in L:
        first = len(k.V); k.block((-h * 1.25, -h * .9, -h * .7), (h * 1.25, h * .9, h * .7), cell=.35, faces='xXyYzZ', chip=1.2, r=.07)
        for i in range(first, len(k.V)):
            V = k.V[i]; c, s = math.cos(a), math.sin(a); t = .22 * math.sin(a * 7); V = np.stack([V[:, 0], V[:, 1] * math.cos(t) - V[:, 2] * math.sin(t), V[:, 1] * math.sin(t) + V[:, 2] * math.cos(t)], 1)
            k.V[i] = np.stack([x + V[:, 0] * c - V[:, 1] * s, y + V[:, 0] * s + V[:, 1] * c, h * .35 + V[:, 2]], 1)

def via_stump(k):
    L = k.lod; top = lambda x: 3.6 + 1.6 * math.sin(x * 2.6 + .9)
    k.block((-1.12, -1.62, -.4), (1.12, 1.62, .42), cell=.6, r=.06); k.block((-.98, -1.38, .42), (.98, 1.38, .80), cell=.6, r=.05, keep=1)
    if L < 2:
        for y0, y1, sh in ((-W, -.35, .0), (-.34, .34, .55), (.35, W, -.5)): k.wall(-P, P, y0, y1, .8, 5.2 + sh, .42, .55, faces='yYxX', top=lambda x, sh=sh: top(x) + sh, cell=.4, chip=1.1)
    else: k.block((-P, -W, .4), (P, W, 3.9), faces='xXyYZ')
    for s in (-1, 1):
        n = 5 if L == 0 else 1; zs = np.linspace(-.4, 3.1 if s > 0 else 4.0, n + 1); a, b = sorted((s * (W - .02), s * 1.85))
        for i in range(n): k.block((-.46, a, zs[i] + .003), (.46, b, zs[i + 1] - .003), cell=.45, faces='xXyY' + ('Z' if i == n - 1 else ''))
    gem(k, (.1, .1, 2.9), (.25, .1, 1), 4.0, .46); gem(k, (-.3, -.2, 2.7), (-.45, -.2, 1), 2.8, .34, 6, keep=1); gem(k, (.35, -.35, 2.7), (.6, -.5, 1), 2.3, .27, 5, keep=1); gem(k, (-.1, .5, 2.7), (-.15, .7, 1), 2.0, .24, 5, keep=0); gem(k, (1.3, .9, -.2), (.35, .2, 1), 1.5, .22, 5, keep=1); gem(k, (1.55, .6, -.2), (.7, 0, 1), .9, .16, 5, keep=0)
    fallen(k, ((2.4, .8, .5, .4), (2.0, -1.7, .36, 1.2), (-2.6, .3, .58, 2.0), (-2.0, 2.0, .34, .9), (3.4, -.6, .30, 2.6), (-3.5, -1.2, .42, .1)))

def via_drift(k):
    """three pieces of the deck; every one is a slab with a torn underside and crystal grown through it"""
    for i, (cx, cz, l, tilt, turn) in enumerate(((-4.6, -.35, 3.3, .07, .05), (-.2, .55, 3.9, -.05, -.06), (4.5, -.1, 2.9, .09, .04))):
        first = len(k.V); h = l / 2
        k.course(-h, h, -1.46, 1.46, 11.55, DECK, 1.1, faces='ZxX', cell=.7, amt=.03)
        for s in (-1, 1):
            a, b = sorted((s * 1.1, s * 1.74)); k.course(-h + .1, h - .15, a, b, 11.30, 11.74, 1.2, faces='xXyYz', cell=.6)
            if k.lod < 2: a, b = sorted((s * 1.42, s * 1.70)); k.course(-h + .3, h * (.2 if (i + s) % 2 else .9), a, b, 11.74, 12.15, 1.2, faces='xXyYZ', cell=.6); k.block((-h + .3, a, 12.15), (-h + .62, b, 12.75), cell=.5, faces='xXyYZ')
        # the torn underside with a few whole stones still in it, and the crystal that holds the piece up
        clod(k, 0, 0, 11.5, h * .92, 1.28, 1.5 + .35 * (i == 1), 7. * i)
        if k.lod == 0:
            for j in range(5): q = k.rng.uniform(-1, 1, 2); k.block((q[0] * h * .6 - .3, q[1] * .7 - .22, 10.75 + .1 * j), (q[0] * h * .6 + .3, q[1] * .7 + .22, 11.1 + .1 * j), cell=.4, faces='xXyYz', chip=1.5, r=.06, rot=.12, keep=0)
        gem(k, (0, 0, 11.0), (.12, .05, -1), 3.3 + .6 * (i == 1), .52); gem(k, (.6, .3, 11.1), (.55, .25, -1), 1.9, .32, keep=1); gem(k, (-.65, -.3, 11.1), (-.5, -.3, -1), 2.2, .34, keep=1); gem(k, (-.2, -.5, 11.9), (-.3, -.2, 1), 1.3, .24, 5, keep=1); gem(k, (.95, -.2, 11.1), (1.1, -.3, -1), 1.3, .22, 5, keep=0); gem(k, (-.3, .6, 11.1), (-.35, .9, -1), 1.5, .25, 5, keep=0)
        solid_flat(k, -h + .1, h - .1, .21, DECK + .03)
        c, s = math.cos(tilt), math.sin(tilt); cy, sy = math.cos(turn), math.sin(turn)
        for q in range(first, len(k.V)):
            V = k.V[q] - [0, 0, DECK]; V = np.stack([V[:, 0] * c - V[:, 2] * s, V[:, 1], V[:, 0] * s + V[:, 2] * c], 1); k.V[q] = np.stack([cx + V[:, 0] * cy - V[:, 1] * sy, V[:, 0] * sy + V[:, 1] * cy, DECK + cz + V[:, 2]], 1)

PARTS = (('via_pier', via_pier), ('via_worn', via_worn), ('via_end', via_end), ('via_stump', via_stump), ('via_drift', via_drift))

# ------------------------------------------------------------------ proof picture

def sheet(res, out):
    """a stretch of the viaduct as it will stand, drawn one-sided like the game does"""
    sc = bpy.context.scene
    for o in list(sc.objects): bpy.data.objects.remove(o)
    sc.render.engine = 'BLENDER_WORKBENCH'; sh = sc.display.shading; sh.light = 'STUDIO'; sh.color_type = 'VERTEX'; sh.show_cavity = True; sh.cavity_type = 'WORLD'; sh.show_shadows = True; sh.show_backface_culling = True
    if sc.world is None: sc.world = bpy.data.worlds.new('w')
    sc.world.color = (.20, .26, .36); ME = {}; col = dict(kitlib._COL, crystal=(.10, .62, .60), gild=(.70, .48, .18))
    for n, r in res.items():
        for lod, (V, T, N, C, sl, names, uv) in enumerate(r):
            me = bpy.data.meshes.new(n); me.from_pydata(V.tolist(), [], T.tolist()); me.update(); a = me.color_attributes.new('Col', 'FLOAT_COLOR', 'CORNER'); base = np.array([col.get(x, (.6, .6, .6)) for x in names])[sl]
            c = np.ones((len(T) * 3, 4)); q = C.reshape(-1, 4); c[:, :3] = np.repeat(base, 3, 0) * (q[:, :1] ** 1.3) * (.8 + .4 * q[:, 2:3]) * (.75 + .5 * q[:, 1:2]); a.data.foreach_set('color', c.astype(np.float32).ravel()); me.normals_split_custom_set(N.reshape(-1, 3).tolist()); ME[n, lod] = me
    def put(n, x, y=0., turn=0., lod=0): o = bpy.data.objects.new(n, ME[n, lod]); o.location = (x, y, 0); o.rotation_euler = (0, 0, turn); sc.collection.objects.link(o)
    row = [('via_worn', 0, 0), ('via_pier', 12, 0), ('via_end', 24, math.pi), ('via_drift', 36, 0), ('via_stump', 42, 0), ('via_end', 54, 0), ('via_pier', 66, 0), ('via_worn', 78, 0), ('via_pier', -12, 0), ('via_worn', -24, math.pi), ('via_pier', -36, 0)]
    for n, x, t in row:
        if n in res: put(n, x, 0, t)
    for i, n in enumerate(res):
        for l in (0, 1, 2): put(n, -10 + i * 20, 60 + l * 16, 0, l)
    g = bpy.data.meshes.new('g'); g.from_pydata([(-400, -200, 0), (400, -200, 0), (400, 300, 0), (-400, 300, 0)], [], [(0, 1, 2, 3)]); a = g.color_attributes.new('Col', 'FLOAT_COLOR', 'CORNER'); a.data.foreach_set('color', np.tile([.40, .33, .22, 1.], 4).astype(np.float32)); sc.collection.objects.link(bpy.data.objects.new('g', g))
    from mathutils import Vector
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.clip_end = 1500; sc.render.resolution_x = 1400; sc.render.resolution_y = 760; sc.render.image_settings.file_format = 'PNG'
    views = [((-22, -30, 1.8), (22, 0, 8.5), 58), ((8, -13, 1.7), (13.5, 0, 7.5), 62), ((27, -20, 17), (30, 0, 10.5), 55), ((39, -24, 1.8), (38, 0, 8.), 55), ((38, 20, 44), (32, 76, 4), 60), ((-30, 6, 14.6), (30, -.5, 11.5), 60)]
    files = []
    for i, (p, t, f) in enumerate(views):
        cam.location = p; cam.data.angle = math.radians(f); cam.rotation_euler = (Vector(t) - Vector(p)).to_track_quat('-Z', 'Y').to_euler(); sc.render.filepath = out[:-4] + '_%d.png' % i; bpy.ops.render.render(write_still=True); files.append(sc.render.filepath)
    print('SHEET', len(files), flush=True)

if __name__ == '__main__':
    a = sys.argv[sys.argv.index('--') + 1:]; pic = None
    if '+sheet' in a: i = a.index('+sheet'); pic = a[i + 1]; del a[i:i + 2]
    want = a[1:]; import tempfile
    folder = a[0] if a[0] != '-' else tempfile.mkdtemp(); res = {}
    for i, (n, f) in enumerate(PARTS):
        if want and n not in want: continue
        res[n] = kitlib.make(n, f, folder, seed=61 + i, lods=3, ao=1.6, samples=18, ground=n != 'via_drift')
    if pic: sheet(res, pic)
