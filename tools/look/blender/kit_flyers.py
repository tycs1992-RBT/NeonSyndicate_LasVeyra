"""Flying life of sprint F4 (runs inside Blender, numpy only): the glass ray, the lantern moth with the glass dragonfly,
and the great drifter. Writes Kit/fly_ray.bytes, fly_small.bytes (level 0 moth, level 1 dragonfly) and fly_drifter.bytes
in the LKM1 format of kitlib, one slot named "flyer", drawn by Resources/Look/Shaders/LookFlyer.shader.
Axes while modelling: X right, Y forward (the nose), Z up; metres at the size they have in the game.
What the corners carry (the shader reads exactly this):
  colour r  shade (baked occlusion and a tone per piece)
  colour g  what it is made of: 0 dark keratin, 1/3 stone, 2/3 moss and leaf, 1 glass in the colour of the family
  colour b  own light (crystal ridge, lantern, belly)
  colour a  how far the wing beat bends it (0 the body, 1 the wing tip)
  uv.x      the place across the span, signed: 0 the spine, 1 the tip (the drifter's wings go on to 2.5)
  uv.y      the place along the body, 0 nose to 1 tail root; over 1 it is a tail or ribbon that trails and sways
Run:  blender -b --factory-startup -t 4 -P kit_flyers.py -- <Kit folder> [<picture folder>]
The pictures are painted with the same maths as the shader (shade() below mirrors Frag), one flat colour a corner."""
import bpy, sys, os, math, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import kitlib
from kitlib import fbm

DARK, STONE, MOSS, GLASS = 0., 1 / 3., 2 / 3., 1.


class Body:
    """Collects triangles; every face is turned outward as it is added (the game draws what looks at the eye)."""
    def __init__(s, seed):
        s.rng = np.random.default_rng(seed); s.V = []; s.T = []; s.C = []; s.U = []; s.S = []; s.n = 0; s.wrong = 0

    def add(s, V, F, col, uv, out, smooth=False):
        """col: (r, g, b, a) per vertex or one for all; uv per vertex or one; out: 'up', 'down' or a centre point."""
        V = np.asarray(V, float); F = np.asarray(F, int)
        if F.shape[1] == 4: F = np.concatenate([F[:, [0, 1, 2]], F[:, [0, 2, 3]]])
        e = np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]]); ok = np.linalg.norm(e, axis=1) > 1e-10; F = F[ok]; e = e[ok]
        if isinstance(out, str): want = np.array([0, 0, 1. if out == 'up' else -1.])[None].repeat(len(F), 0)
        else: want = V[F].mean(1) - np.asarray(out, float)
        bad = (e * want).sum(1) < 0; F[bad] = F[bad][:, ::-1]
        col = np.broadcast_to(np.asarray(col, float), (len(V), 4)); uv = np.broadcast_to(np.asarray(uv, float), (len(V), 2))
        s.V.append(V); s.T.append(F + s.n); s.C.append(col.copy()); s.U.append(uv.copy()); s.S.append(np.full(len(F), smooth)); s.n += len(V)

    def arrays(s):
        return np.concatenate(s.V), np.concatenate(s.T), np.concatenate(s.C), np.concatenate(s.U), np.concatenate(s.S)

    # ---- small shapes
    def spike(s, foot, tip, r, sides, col, uv, tipcol=None):
        """a cut crystal: a ring at the foot, a ring near the tip and a point"""
        foot = np.asarray(foot, float); tip = np.asarray(tip, float); ax = tip - foot; L = np.linalg.norm(ax); ax /= L
        a = np.cross(ax, [0, 0, 1.] if abs(ax[2]) < .9 else [1., 0, 0]); a /= np.linalg.norm(a); b = np.cross(ax, a)
        an = np.arange(sides) * 2 * math.pi / sides + s.rng.random() * 3
        ring = np.cos(an)[:, None] * a + np.sin(an)[:, None] * b
        V = np.concatenate([foot + ring * r, foot + ax * L * .72 + ring * r * .78, [tip]])
        F = [(i, (i + 1) % sides, sides + (i + 1) % sides, sides + i) for i in range(sides)]
        T3 = [(sides + i, sides + (i + 1) % sides, 2 * sides) for i in range(sides)]
        c = np.broadcast_to(np.asarray(col, float), (len(V), 4)).copy()
        if tipcol is not None: c[sides:] = tipcol
        s.add(V, F, c, uv, foot + ax * L * .4); s.add(V, T3, c, uv, foot + ax * L * .4)

    def lump(s, c, size, col, uv, fine=1):
        """a rough stone: a cut octahedron pushed about by noise"""
        V = np.array([(1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0, 0, 1), (0, 0, -1)], float)
        F = np.array([(0, 2, 4), (2, 1, 4), (1, 3, 4), (3, 0, 4), (2, 0, 5), (1, 2, 5), (3, 1, 5), (0, 3, 5)])
        for _ in range(fine):
            m = {}; V = list(V); G = []
            def mid(i, j):
                k = (min(i, j), max(i, j))
                if k not in m: p = (V[i] + V[j]) / 2; m[k] = len(V); V.append(p / np.linalg.norm(p))
                return m[k]
            for a, b, d in F: ab, bd, da = mid(a, b), mid(b, d), mid(d, a); G += [(a, ab, da), (ab, b, bd), (da, bd, d), (ab, bd, da)]
            V = np.array(V); F = np.array(G)
        V = V * (1 + .28 * fbm(V + s.rng.random(3) * 20, 1.1, 2)[:, None]) * np.asarray(size, float) + np.asarray(c, float)
        s.add(V, F, col, uv, c)


def finish(b, ao=None, samples=20):
    """corner normals, baked shade, and the tuple kitlib.write wants"""
    V, T, C, U, S = b.arrays()
    N, fn = kitlib._corner(V, T, S); Cc = C[T].copy()
    if ao:
        a, _ = kitlib.bake(V, T, N, ao, samples, False); Cc[..., 0] *= .35 + .65 * a
    # the proof the brief asks for: no face may be without area, every normal has a length
    assert np.isfinite(N).all() and (np.linalg.norm(N, axis=2) > .9).all()
    return (V, T, N, Cc, np.zeros(len(T), int), ['flyer'], U)


# ------------------------------------------------------------------ the glass ray
RAY_SPAN = 2.0   # half the span in metres at size 1

def ray_le(u): return 1.15 - 1.5 * u ** 1.5
def ray_te(u): return -.95 + .60 * u ** .6

def ray():
    b = Body(7)
    us = np.array([0, .10, .25, .45, .65, .85, 1.]); cs = np.array([0, .12, .55, 1.])
    for side in (1, -1):
        V = []; C = []; U = []
        for u in us:
            for c in cs:
                y = ray_le(u) + (ray_te(u) - ray_le(u)) * c
                z = .21 * math.exp(-(u / .17) ** 2) * math.sin(math.pi * min(c * 1.15, 1)) ** .7 * (1.25 - c) - .10 * u * u
                V.append((side * RAY_SPAN * u, y, z))
                glass = min(max((u - .10) / .15, 0), 1) * (.12 if c == 0 else 1.)      # dark spine, dark leading edge
                rim = .25 + .5 * u if c == 1 and u > .2 else 0.                                          # the trailing edge carries light
                C.append((.80 + .2 * c if u > .08 else .9, glass, rim, min(max((u - .08) / .92, 0), 1) ** 1.3)); U.append((side * u, c))
        n = len(cs); F = [(i * n + j, (i + 1) * n + j, (i + 1) * n + j + 1, i * n + j + 1) for i in range(len(us) - 1) for j in range(n - 1)]
        b.add(V, F, C, U, 'up', smooth=True)
        # the horn fin beside the mouth
        b.add([(side * .13, 1.02, .03), (side * .34, .86, .02), (side * .27, 1.50, -.05)], [(0, 1, 2)], (.8, DARK, 0, 0), (side * .1, 0), 'up')
    # the crystal ridge down the spine, raked back
    for y, h in ((.62, .26), (.30, .40), (-.04, .34), (-.36, .25), (-.64, .16)):
        b.spike((0, y, .10 if y > -.5 else .04), (0, y - h * .55, .16 + h), h * .26, 3, (.95, GLASS, .85, 0), (0, (1.15 - y) / 2.1), tipcol=(1, GLASS, 1, 0))
    # the tail: a long thin whip, a flat and an upright strip, with a small blade at its end
    n = 7; L = 3.4
    for k in range(2):
        V = []; C = []; U = []
        for i in range(n):
            t = i / (n - 1); w = .075 * (1 - t) ** .8 + .012; y = -.93 - L * t
            d = (w, 0, 0) if k == 0 else (0, 0, w)
            V += [(-d[0], y, .02 - d[2]), (d[0], y, .02 + d[2])]; C += [(.85, DARK, .25 * t, 0)] * 2; U += [(0, 1 + 2 * t)] * 2
        F = [(2 * i, 2 * i + 1, 2 * i + 3, 2 * i + 2) for i in range(n - 1)]
        b.add(V, F, C, U, 'up' if k == 0 else (-9, 0, 0))
    y = -.93 - L
    b.add([(0, y + .12, .02), (.11, y - .12, .02), (0, y - .55, .02), (-.11, y - .12, .02)], [(0, 1, 2, 3)], (1, GLASS, .9, 0), (0, 3.1), 'up')
    b.add([(0, y + .12, .02), (0, y - .12, .13), (0, y - .55, .02), (0, y - .12, -.09)], [(0, 1, 2, 3)], (1, GLASS, .9, 0), (0, 3.1), (-9, 0, 0))
    return b


# ------------------------------------------------------------------ the lantern moth and the glass dragonfly
def spindle(b, y0, y1, r, sides, rings, col, uv, fat=.5):
    """a body along Y: points at both ends, fattest at the share `fat`"""
    V = [(0, y0, 0)]
    for i in range(rings):
        t = (i + 1) / (rings + 1); k = math.sin(math.pi * t ** (math.log(.5) / math.log(fat)))
        for j in range(sides): a = j * 2 * math.pi / sides + .4; V.append((r * k * math.cos(a), y0 + (y1 - y0) * t, r * k * math.sin(a)))
    V.append((0, y1, 0)); e = len(V) - 1; F = []
    for j in range(sides): F.append((0, 1 + j, 1 + (j + 1) % sides)); F.append((e, e - sides + j, e - sides + (j + 1) % sides))
    Q = [(1 + i * sides + j, 1 + i * sides + (j + 1) % sides, 1 + (i + 1) * sides + (j + 1) % sides, 1 + (i + 1) * sides + j) for i in range(rings - 1) for j in range(sides)]
    c = ((0, (y0 + y1) / 2, 0)); b.add(V, F, col, uv, c)
    if Q: b.add(V, Q, col, uv, c)

def moth():
    b = Body(11)
    spindle(b, -.012, -.125, .026, 4, 2, (1, GLASS, 1, 0), (0, .6), fat=.42)           # the lantern
    spindle(b, .040, -.016, .019, 4, 1, (.8, DARK, 0, 0), (0, .2))                      # thorax and head
    for side in (1, -1):
        x = lambda v: side * v
        b.add([(x(.012), .034, .004), (x(.125), .085, .004), (x(.108), -.004, .004), (x(.012), .004, .004)], [(0, 1, 2, 3)],
              [(.75, GLASS * .80, .06, .2), (.55, GLASS * .86, .012, 1), (.55, GLASS * .86, .012, 1), (.75, GLASS * .80, .06, .2)], [(side * .1, 0), (side, 0), (side * .9, .6), (side * .1, .5)], 'up')
        b.add([(x(.012), .002, .002), (x(.090), -.022, .002), (x(.062), -.086, .002), (x(.012), -.034, .002)], [(0, 1, 2, 3)],
              [(.75, GLASS * .80, .07, .2), (.6, GLASS * .88, .015, 1), (.6, GLASS * .88, .015, 1), (.75, GLASS * .80, .07, .2)], [(side * .1, .5), (side * .75, .6), (side * .5, 1), (side * .1, .9)], 'up')
        b.add([(x(.006), .038, .006), (x(.012), .040, .006), (x(.034), .090, .022)], [(0, 1, 2)], (.7, DARK, 0, 0), (0, 0), 'up')   # feeler
    return b

def dragonfly():
    b = Body(12)
    spindle(b, .020, -.170, .0085, 3, 3, (.9, GLASS, .30, 0), (0, .6), fat=.22)        # the long glass tail
    spindle(b, .046, .012, .014, 4, 1, (.9, DARK, .0, 0), (0, .1))                      # head
    for side in (1, -1):
        x = lambda v: side * v
        for y0, y1, tip in ((.018, .004, .145), (-.002, -.018, .130)):
            b.add([(x(.007), y0, .004), (x(tip), y0 + .022, .004), (x(tip), y1 + .006, .004), (x(.007), y1, .004)], [(0, 1, 2, 3)],
                  [(1, GLASS * .93, .08, .15), (1, GLASS * .93, .18, 1), (1, GLASS * .93, .18, 1), (1, GLASS * .93, .08, .15)], [(side * .1, 0), (side, 0), (side, 1), (side * .1, 1)], 'up')
    return b


# ------------------------------------------------------------------ the great drifter (60 m)
D_NOSE, D_END, D_TAIL = 30., -16., -30.
def d_s(y): return (D_NOSE - y) / (D_NOSE - D_END)
def d_w(s): return 9.5 * math.sin(math.pi * min(max(s, 0), 1) ** .75) ** .7 + .15
def d_t(s): return 5.6 * math.sin(math.pi * min(max(s, 0), 1) ** .70) ** .6 + .12
def d_b(s): return 4.2 * math.sin(math.pi * min(max(s, 0), 1) ** .80) ** .8 + .12
def d_top(x, y):
    s = d_s(y); w = d_w(s); return d_t(s) * max(1 - (x / w) ** 2, 0) ** .4 if abs(x) < w else 0.

def drifter():
    b = Body(23); rng = b.rng
    seg = 20; rings = 22
    # the body: a wide flat hull, stone and moss above, pleats of light below
    V = []; C = []; U = []
    ss = np.concatenate([[.012], np.linspace(.05, 1, rings - 1)])
    for s in ss:
        y = D_NOSE - (D_NOSE - D_END) * s; w, t, bb = d_w(s), d_t(s), d_b(s)
        if s == 1: w, t, bb = 1.9, 1.5, 1.3
        for j in range(seg):
            a = j * 2 * math.pi / seg; sn = math.sin(a); x = w * math.cos(a); z = (t if sn > 0 else bb) * math.copysign(abs(sn) ** .8, sn)
            p = np.array([[x, y, z]]); bump = float(fbm(p, .16, 3, 3)[0])
            if sn > .15: z += bump * 1.1 * min(1, sn * 2);
            moss = STONE + (MOSS - STONE) * min(max(.5 + 1.6 * float(fbm(p, .09, 2, 9)[0]) + .4 * sn, 0), 1) if sn > .05 else STONE * (.30 if sn < -.2 else .8)
            belly = min(max((-sn - .12) / .45, 0), 1)
            V.append((x, y, z)); C.append((.78 + .22 * max(sn, 0) + .08 * bump, moss, .95 * belly, 0)); U.append((x / 9.6, s))
    F = [(i * seg + j, i * seg + (j + 1) % seg, (i + 1) * seg + (j + 1) % seg, (i + 1) * seg + j) for i in range(rings - 1) for j in range(seg)]
    b.add(V + [(0, D_NOSE + .4, 0)], F + [(j, (j + 1) % seg, rings * seg, rings * seg) for j in range(seg)], C + [(.8, STONE, 0, 0)], U + [(0, 0)], (0, 6, 0), smooth=True)
    # the tail stalk and the flukes: they sway (uv.y over 1)
    V = []; C = []; U = []; st = 5
    for i in range(st):
        t = i / (st - 1); y = D_END + (D_TAIL + 3 - D_END) * t; w = 1.9 - 1.2 * t; h = 1.5 - 1.0 * t
        for j in range(8): a = j * math.pi / 4; V.append((w * math.cos(a), y, h * math.sin(a) + .1)); C.append((.8, STONE if math.sin(a) > 0 else STONE * .55, .5 * max(-math.sin(a), 0), 0)); U.append((0, 1 + .45 * t))
    F = [(i * 8 + j, i * 8 + (j + 1) % 8, (i + 1) * 8 + (j + 1) % 8, (i + 1) * 8 + j) for i in range(st - 1) for j in range(8)]
    b.add(V, F, C, U, (0, -22, .1), smooth=True)
    for side in (1, -1):
        P = [(0, -24.5, .1), (side * 5.2, -27.0, .1), (side * 10.5, -33.5, .1), (side * 5.0, -30.2, .1), (0, -28.6, .1)]
        Uv = [(0, 1.38), (side * .5, 1.45), (side, 1.7), (side * .5, 1.56), (0, 1.5)]
        for up in (1, -1):
            Q = [(p[0], p[1], p[2] + up * (.45 if i in (0, 4) else .16 if i != 2 else 0)) for i, p in enumerate(P)]
            b.add(Q, [(0, 1, 3, 4), (1, 2, 3, 3)], (.85, STONE if up > 0 else STONE * .55, .0 if up > 0 else .6, 0), Uv, 'up' if up > 0 else 'down', smooth=True)
    # the two great wings: slabs of stone that thin to an edge, pleats of light below
    us = np.linspace(0, 1, 7); cs = np.linspace(0, 1, 5)
    for side in (1, -1):
        for up in (1, -1):
            V = []; C = []; U = []
            for u in us:
                for c in cs:
                    le = 21. - 19. * u ** 1.25; te = 1.5 - 6.5 * u ** .7 + 3.0 * u ** 3; y = le + (te - le) * c
                    x = side * (7.2 + 23. * u); thick = 1.7 * (1 - u) ** 1.2 * math.sin(math.pi * min(c * 1.1 + .05, 1)) ** .6 + .04
                    z = .6 - 1.6 * u * u + up * thick * (.9 if up > 0 else .6)
                    if up > 0 and 0 < u < 1 and 0 < c < 1: z += .5 * float(fbm(np.array([[x, y, 0.]]), .2, 2, 5)[0]) * (1 - u)
                    m = STONE + (MOSS - STONE) * min(max(.35 + 1.5 * float(fbm(np.array([[x, y, 3.]]), .08, 2, 9)[0]), 0), 1) * (1 - u * .6) if up > 0 else STONE * .30
                    if c >= .5: m = m + (GLASS - m) * min((c - .25) / .5, 1) * (.55 + .45 * u)      # the trailing half is membrane
                    V.append((x, y, z)); C.append((.85 if up > 0 else .8, m, (.12 * c if up > 0 else .9 - .5 * c) + (.35 if c == 1 else 0), u ** 1.5)); U.append((side * (1 + 1.5 * u), .25 + .4 * c + .15 * u))
            n = len(cs); F = [(i * n + j, (i + 1) * n + j, (i + 1) * n + j + 1, i * n + j + 1) for i in range(len(us) - 1) for j in range(n - 1)]
            b.add(V, F, C, U, 'up' if up > 0 else 'down', smooth=True)
    # what grows and stands on the back
    def on(x, y, sink=.25): return np.array([x, y, d_top(x, y) - sink])
    def uvat(x, y): return (x / 9.6, d_s(y))
    for x, y, sz in ((-4.5, 14, 2.2), (3.8, 17.5, 1.7), (5.6, 4, 2.6), (-6.0, -2, 2.0), (1.5, -8, 2.4), (-2.5, 21.5, 1.4), (6.2, 11, 1.5)):
        b.lump(on(x, y, -.2 * sz), np.array([1.25, 1.0, .8]) * sz, (.85 + .15 * rng.random(), STONE + .18 * rng.random(), 0, 0), uvat(x, y))
    for x, y, n, h in ((-3.2, 8.5, 5, 6.5), (4.6, -3.5, 4, 5.2), (-5.2, -8.5, 3, 4.0), (2.2, 22.5, 3, 3.2)):
        for k in range(n):
            a = rng.random() * 6.28; r = rng.random() * 1.6; f = on(x + r * math.cos(a), y + r * math.sin(a), .5); hh = h * (1 - .55 * k / n) * (.8 + .4 * rng.random())
            lean = np.array([math.cos(a), math.sin(a), 0]) * hh * (.12 + .3 * rng.random() * (k > 0))
            b.spike(f, f + lean + [0, 0, hh], hh * .11 + .16, 5, (.8, GLASS, .35, 0), uvat(x, y), tipcol=(1, GLASS, .75, 0))
    trees = [(-1.2, 12.5, 4.6), (1.6, 14.2, 3.8), (-0.4, 16.2, 3.2), (3.0, 9.2, 4.2), (-6.2, 6.0, 3.4), (-2.2, 1.2, 5.0), (0.8, -0.6, 4.0), (-3.6, -3.4, 3.6),
             (3.4, 0.8, 3.2), (-1.0, -11.5, 3.6), (2.6, -12.8, 3.0), (-4.2, 17.0, 3.0), (6.4, 7.4, 2.8), (0.4, 6.0, 3.4)]
    for x, y, h in trees:
        f = on(x, y, .4); lean = np.array([rng.normal(0, .25), rng.normal(0, .25), 0]); tone = .62 + .3 * rng.random()
        P = [f, f + lean * .5 + [0, 0, h * .5], f + lean + [0, 0, h * .78]]; V = []
        for i, p in enumerate(P):
            for j in range(3): a = j * 2.094 + i; r = .26 * (1 - .3 * i) * h / 4; V.append(p + [r * math.cos(a), r * math.sin(a), 0])
        b.add(V, [(i * 3 + j, i * 3 + (j + 1) % 3, (i + 1) * 3 + (j + 1) % 3, (i + 1) * 3 + j) for i in range(2) for j in range(3)], (.55, DARK + .12, 0, 0), uvat(x, y), f + [0, 0, h * .4])
        for cx, cz, sz in ((0, .80, 1.0), (.55, .62, .62), (-.45, .66, .56)):
            c = f + lean + [cx * h * .34, cx * h * .12, h * cz]
            b.lump(c, np.array([.36, .36, .27]) * h * sz, (tone * (.75 + .25 * sz), MOSS + .12 * rng.random() - .04, 0, 0), uvat(x, y), fine=1 if sz == 1 else 0)
    # the broken tower: three storeys, one corner fallen, dark windows, a fallen stone beside it
    tx, ty = -1.6, -5.6; base = on(tx, ty, 1.0); hw = 2.3; tops = (15.5, 9.0, 12.5, 6.5); storeys = (0, 5.2, 10.4)
    cor = [(-1, -1), (1, -1), (1, 1), (-1, 1)]
    for k in range(4):
        a, c = cor[k], cor[(k + 1) % 4]; ha, hc = tops[k], tops[(k + 1) % 4]; mid = ((a[0] + c[0]) / 2, (a[1] + c[1]) / 2); hm = min(ha, hc) - 1.6 - 1.2 * (k % 2)
        cols = [(a, ha), (mid, hm), (c, hc)]; V = []
        for (px, py), top in cols:
            for z in (0, min(storeys[1], top), min(storeys[2], top), top):
                taper = 1 - .012 * z; V.append(base + [px * hw * taper, py * hw * taper, z])
        F = [(i * 4 + j, (i + 1) * 4 + j, (i + 1) * 4 + j + 1, i * 4 + j + 1) for i in range(2) for j in range(3)]
        tone = (1., .82, .92, .74)[k]
        b.add(V, F, (tone, STONE - .02, 0, 0), uvat(tx, ty), base + [0, 0, 5])
        n = np.array([mid[0], mid[1], 0.]); sd = np.array([-mid[1], mid[0], 0.])
        for z in (2.6, 7.4):
            if z + 1.6 > hm: continue
            c0 = base + n * (hw * (1 - .012 * z) + .06) + [0, 0, z]
            b.add([c0 - sd * .42, c0 + sd * .42, c0 + sd * .42 + [0, 0, 1.3], c0 + [0, 0, 1.9], c0 - sd * .42 + [0, 0, 1.3]], [(0, 1, 2, 4), (4, 2, 3, 3)], (.16, DARK, 0, 0), uvat(tx, ty), base + [0, 0, z])
        for z in storeys[1:]:   # a string course that catches the light
            if z + .3 > hm: continue
            p0 = base + np.array([a[0], a[1], 0]) * hw * 1.07 + [0, 0, z]; p1 = base + np.array([c[0], c[1], 0]) * hw * 1.07 + [0, 0, z]
            b.add([p0, p1, p1 + [0, 0, .35], p0 + [0, 0, .35]], [(0, 1, 2, 3)], (1., STONE + .05, 0, 0), uvat(tx, ty), base + [0, 0, z])
    b.lump(on(tx + 4.4, ty - 1.4, -.5), (1.6, 1.1, .9), (.9, STONE + .03, 0, 0), uvat(tx, ty), fine=0)
    b.lump(on(tx + 3.2, ty + 2.6, -.3), (.9, 1.2, .7), (.8, STONE + .03, 0, 0), uvat(tx, ty), fine=0)
    # roots of stone hanging under the rim, and the eyes
    for i in range(16):
        s = .16 + .68 * rng.random(); y = D_NOSE - (D_NOSE - D_END) * s; side = 1 if i % 2 else -1; w = d_w(s); x = side * w * (.80 + .16 * rng.random())
        z = -d_b(s) * max(1 - (x / w) ** 2, 0) ** .4 * .55; L = 2.0 + 3.6 * rng.random()
        b.spike((x, y, z + .5), (x * 1.02, y - .8, z - L), .5 + .35 * rng.random(), 4, (.6, STONE * .6, .0, 0), (x / 9.6, s), tipcol=(.75, GLASS, .5, 0))
    for side in (1, -1):
        s = .10; y = D_NOSE - (D_NOSE - D_END) * s; x = side * d_w(s) * .93
        b.add([(x, y + .9, .5), (x + side * .35, y, 1.1), (x, y - .9, .5), (x + side * .35, y, -.1)], [(0, 1, 2, 3)], (1, GLASS, 1, 0), (side * .5, 5.0), (0, y, .5))
    # the long ribbons that trail behind: from the flukes, the wing tips, the wing roots and the chin
    def ribbon(p0, length, width, drop, v0, side):
        n = 11; V = []; C = []; U = []; p0 = np.asarray(p0, float)
        for i in range(n):
            t = i / (n - 1); c = p0 + [side * 1.5 * math.sin(t * 3.) * t, -length * t, -drop * t * t]; w = width * .55 * (1 - .8 * t) + .08
            V += [c - [w, 0, 0], c + [w, 0, 0]]; C += [(.9, GLASS * .96, .12 + .3 * t, 0)] * 2; U += [(side * .2, v0 + 2.2 * t)] * 2
        b.add(V, [(2 * i, 2 * i + 1, 2 * i + 3, 2 * i + 2) for i in range(n - 1)], C, U, 'up')
    ribbon((10.2, -33.0, .1), 34, .9, 5, 1.7, 1); ribbon((-10.2, -33.0, .1), 34, .9, 5, 1.7, -1); ribbon((0, -28.4, .1), 44, 1.1, 8, 1.5, 1)
    ribbon((30.0, -3.2, -1.0), 30, .8, 7, 1.25, 1); ribbon((-30.0, -3.2, -1.0), 30, .8, 7, 1.25, -1)
    ribbon((16.5, -1.0, -.6), 24, .7, 9, 1.15, -1); ribbon((-16.5, -1.0, -.6), 24, .7, 9, 1.15, 1)
    ribbon((2.2, 24.0, -2.2), 20, .5, 10, 1.05, 1); ribbon((-2.2, 24.0, -2.2), 20, .5, 10, 1.05, -1)
    return b


# ------------------------------------------------------------------ pictures with the maths of the shader
FAMILY = {'ember': (1.0, .36, .05), 'storm': (.08, .85, .80), 'void': (.52, .20, 1.0), 'glass': (.20, .58, 1.0), 'amber': (1.0, .62, .16)}
MAT = {'ray': dict(dark=(.030, .032, .040), stone=(.30, .28, .26), moss=(.15, .24, .07), K=2.2, tail=.22, tailK=1.6, travel=0, ribs=5., day=.50, night=1.25, eye=.75),
       'small': dict(dark=(.035, .030, .028), stone=(.30, .28, .26), moss=(.15, .24, .07), K=.3, tail=0, tailK=0, travel=0, ribs=3., day=.9, night=1.7, eye=.8),
       'drifter': dict(dark=(.040, .038, .036), stone=(.42, .40, .37), moss=(.13, .23, .06), K=1.3, tail=1.6, tailK=1.5, travel=1, ribs=7., day=.5, night=1.5, eye=.75)}

def bend(V, C, U, m, t, phase, speed, amp, glide):
    """Vert of LookFlyer.shader, in modelling axes (the shader turns about its forward axis; here that is Y)."""
    u = U[:, 0]; v = U[:, 1]; w = C[:, 3]
    ang = (amp * np.sin(speed * t + phase - m['K'] * np.abs(u)) + glide) * w * np.sign(u)
    c, s = np.cos(ang), np.sin(ang); P = V.copy(); P[:, 0] = V[:, 0] * c - V[:, 2] * s; P[:, 2] = V[:, 0] * s + V[:, 2] * c
    k = np.maximum(v - 1, 0) * m['tail']
    P[:, 2] += k * np.sin(speed * t + phase - m['tailK'] * v); P[:, 0] += .6 * k * np.cos(speed * .7 * t + phase * 1.7 - m['tailK'] * v)
    return P, ang

def shade(P, N, C, U, m, tint, view, sun, sunc, amb, night, eye, t, gain=1.):
    """Frag of LookFlyer.shader per corner. P, N in the world of the picture; view is the unit direction to the eye."""
    tint = np.asarray(tint); N = N / np.maximum(np.linalg.norm(N, axis=1, keepdims=True), 1e-9)
    N = np.where(((N * view).sum(1) < 0)[:, None], -N, N)
    g = C[:, 1]; u = U[:, 0]; v = U[:, 1]
    solid = np.where((g < 1 / 3.)[:, None], np.asarray(m['dark']) + (np.asarray(m['stone']) - m['dark']) * np.clip(g * 3, 0, 1)[:, None], np.asarray(m['stone']) + (np.asarray(m['moss']) - m['stone']) * np.clip(g * 3 - 1, 0, 1)[:, None])
    solid = solid * (1 + .35 * fbm(P, .5, 2, 4))[:, None]
    share = np.clip(g * 3 - 2, 0, 1)
    d = np.abs(((v * m['ribs'] - np.abs(u) * 1.5) % 1.) - .5) * 2 if m['ribs'] else np.ones(len(P))
    glass = tint[None] * (.10 + .36 * np.clip(d / .5, 0, 1) ** 2 * (3 - 2 * np.clip(d / .5, 0, 1)))[:, None]
    alb = (solid * (1 - share[:, None]) + glass * share[:, None]) * C[:, :1]
    ndl = (N * sun).sum(1); lam = np.clip(ndl, 0, 1); wrap = np.clip(ndl * .5 + .5, 0, 1) * .55 + np.clip(-ndl, 0, 1) * .9
    lit = alb * (np.asarray(amb)[None] + np.asarray(sunc)[None] * (lam * (1 - share) + wrap * share)[:, None])
    fres = (1 - np.clip((N * view).sum(1), 0, 1)) ** 4
    lit += (share * fres)[:, None] * (np.asarray(amb) * 1.5 + np.asarray(sunc) * .25)[None] * (.5 + .5 * tint)[None]
    H = sun + view; H = H / np.linalg.norm(H, axis=1, keepdims=True)
    lit += (share * np.clip((N * H).sum(1), 0, 1) ** 60 * .6)[:, None] * np.asarray(sunc)[None]
    glow = C[:, 2].copy()
    if m['travel']:
        pulse = (.5 + .5 * np.sin(6.2832 * (v * 1.6 - t * .07))) ** 10; groove = (.5 + .5 * np.cos(u * 44.)) ** 2
        glow = glow * (.05 + pulse) * (.15 + .85 * groove)
    own = tint[None] * (glow * gain * (m['day'] * (1 - night) + m['night'] * night * eye ** -m['eye']))[:, None]
    col = lit * (1 - .6 * np.clip(glow, 0, 1))[:, None] + own
    return col

def tonemap(c, eye):
    """the picture's eye and a soft shoulder, then the screen curve"""
    c = c * eye; c = c / (1 + c * .45) * 1.25
    return np.clip(c, 0, 1) ** (1 / 2.2)

class Scene:
    """Things to draw: (mesh tuple, material name, tint, place, yaw, pitch, bank, size, beat phase, beat size, glide)."""
    def __init__(s): s.items = []
    def put(s, res, mat, tint, at, yaw=0., pitch=0., bank=0., size=1., phase=0., amp=.4, glide=.05, speed=1.6):
        s.items.append((res, mat, tint, np.asarray(at, float), yaw, pitch, bank, size, phase, amp, glide, speed))

def render(scene, path, eye_at, look_at, fov, night, sky, ground=None, size=(1600, 900), t=3.0, sun=(.35, -.45, .82), black=False):
    """One still. sky: (zenith, horizon) colours before the eye; ground: (height, colour) for a stone court."""
    sc = bpy.context.scene
    for o in list(sc.objects): bpy.data.objects.remove(o)
    for me in list(bpy.data.meshes): bpy.data.meshes.remove(me)
    eye = 1 + 2.5 * night; sunv = np.asarray(sun, float); sunv /= np.linalg.norm(sunv)
    sunc = np.array([1.0, .95, .86]) * 1.0 * (1 - night) + np.array([.10, .13, .22]) * night
    amb = np.array([.34, .42, .56]) * (1 - night) + np.array([.022, .028, .05]) * night
    eye_at = np.asarray(eye_at, float)
    for res, mat, tint, at, yaw, pitch, bank, sz, phase, amp, glide, speed in scene.items:
        V, T, N, C, sl, names, U = res; m = MAT[mat]; tint = FAMILY[tint] if isinstance(tint, str) else tint
        # corners: bend each corner with its own weight (corners of one vertex share weight and uv)
        idx = T.reshape(-1); Pc = V[idx]; Cc = C.reshape(-1, 4); Uc = U[idx]; Nc = N.reshape(-1, 3)
        Pb, ang = bend(Pc, Cc, Uc, m, t, phase, speed, amp, glide)
        c, s_ = np.cos(ang), np.sin(ang); Nb = Nc.copy(); Nb[:, 0] = Nc[:, 0] * c - Nc[:, 2] * s_; Nb[:, 2] = Nc[:, 0] * s_ + Nc[:, 2] * c
        def turn(Q):
            Q = Q.copy()
            cb, sb = math.cos(bank), math.sin(bank); x = Q[:, 0] * cb - Q[:, 2] * sb; z = Q[:, 0] * sb + Q[:, 2] * cb; Q[:, 0], Q[:, 2] = x, z
            cp, sp = math.cos(pitch), math.sin(pitch); y = Q[:, 1] * cp - Q[:, 2] * sp; z = Q[:, 1] * sp + Q[:, 2] * cp; Q[:, 1], Q[:, 2] = y, z
            cy, sy = math.cos(yaw), math.sin(yaw); x = Q[:, 0] * cy + Q[:, 1] * sy; y = -Q[:, 0] * sy + Q[:, 1] * cy; Q[:, 0], Q[:, 1] = x, y
            return Q
        W = turn(Pb * sz) + at; Nw = turn(Nb); view = eye_at - W; view /= np.linalg.norm(view, axis=1, keepdims=True)
        col = shade(W, Nw, Cc, Uc, m, tint, view, sunv[None].repeat(len(W), 0), sunc, amb, night, eye, t)
        dist = np.linalg.norm(eye_at - W, axis=1); haze = (1 - np.exp(-dist / 2600.))[:, None]
        col = col * (1 - haze) + np.asarray(sky[1])[None] * haze
        col = tonemap(col, eye)
        if black: col = col * 0
        me = bpy.data.meshes.new('m'); me.from_pydata(W.tolist(), [], np.arange(len(W)).reshape(-1, 3).tolist()); me.update()
        a = me.color_attributes.new('Col', 'FLOAT_COLOR', 'POINT'); rgba = np.ones((len(W), 4)); rgba[:, :3] = col ** 2.2; a.data.foreach_set('color', rgba.astype(np.float32).ravel())
        sc.collection.objects.link(bpy.data.objects.new('o', me))
    if ground is not None:
        h, gc = ground; g = 900.; q = np.array([(-g, -g, h), (g, -g, h), (g, g, h), (-g, g, h)]); me = bpy.data.meshes.new('g'); me.from_pydata(q.tolist(), [], [(0, 1, 2, 3)]); me.update()
        a = me.color_attributes.new('Col', 'FLOAT_COLOR', 'POINT'); c = tonemap(np.asarray(gc, float)[None] * (amb + sunc * .7), eye)[0] ** 2.2; a.data.foreach_set('color', np.tile(np.append(c, 1), 4).astype(np.float32))
        sc.collection.objects.link(bpy.data.objects.new('g', me))
    sc.render.engine = 'BLENDER_WORKBENCH'; sh = sc.display.shading; sh.light = 'FLAT'; sh.color_type = 'VERTEX'; sh.show_cavity = False; sh.show_shadows = False; sh.show_backface_culling = False
    sc.display.render_aa = '8'; sc.view_settings.view_transform = 'Standard'
    if sc.world is None: sc.world = bpy.data.worlds.new('w')
    sc.world.color = tuple(float(x) for x in tonemap(np.asarray(sky[0], float)[None], eye)[0] ** 2.2)
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam
    from mathutils import Vector
    d = Vector(tuple(np.asarray(look_at, float) - eye_at)).normalized(); cam.location = tuple(eye_at); cam.rotation_euler = d.to_track_quat('-Z', 'Y').to_euler()
    cam.data.sensor_fit = 'HORIZONTAL'; cam.data.angle = 2 * math.atan(math.tan(math.radians(fov) / 2) * size[0] / size[1]); cam.data.clip_start = .02; cam.data.clip_end = 6000
    sc.render.resolution_x, sc.render.resolution_y = size; sc.render.resolution_percentage = 100; sc.render.film_transparent = False
    sc.render.image_settings.file_format = 'PNG'; sc.render.filepath = path; bpy.ops.render.render(write_still=True)

DAY_SKY = ((.20, .36, .70), (.55, .66, .80)); NIGHT_SKY = ((.004, .005, .014), (.008, .008, .02)); STONE_COURT = (.42, .38, .32)

def pictures(folder, R, S, D):
    os.makedirs(folder, exist_ok=True); p = lambda n: os.path.join(folder, n)
    fams = ['storm', 'ember', 'glass', 'void', 'amber']
    def flock(sc, centre, n, fam, t0=0., r=26., wave=1.):
        for i in range(n):
            k = (i + 1) // 2; side = 1 if i % 2 else -1; a = t0 - k * .22
            rr = r + side * k * 4.6; at = np.asarray(centre, float) + [rr * math.cos(a), rr * math.sin(a), side * k * .9]
            sc.put(R, 'ray', fam, at, yaw=-a, bank=-.30, pitch=.03 * side, size=1.0 + .06 * (i % 5), phase=i * 1.3, amp=.26 * wave, glide=.05)
    # 1 the ray close: four families from above and below, day
    sc = Scene()
    for i, f in enumerate(fams[:4]): sc.put(R, 'ray', f, (i * 5.2 - 7.8, 0, 3.2), yaw=.5, bank=-.25, phase=i * 1.6, amp=.28); sc.put(R, 'ray', f, (i * 5.2 - 7.8, 0, -2.2), yaw=.5, bank=2.6, phase=i * 1.6 + 2, amp=.28)
    render(sc, p('01_rays_close_day.png'), (0, -16, 1.2), (0, 0, .4), 40, 0, DAY_SKY)
    # 2 a flock at 100 m against the day sky and 3 against pale stone, 4 the same at night
    for name, night, sky, ground in (('02_flock_100m_sky_day.png', 0, DAY_SKY, None), ('03_flock_100m_stone_day.png', 0, DAY_SKY, (0., STONE_COURT)), ('04_flock_100m_night.png', 1, NIGHT_SKY, None)):
        sc = Scene(); flock(sc, (0, 0, 80 if ground is None else 15), 7, 'storm', .9); flock(sc, (60, 30, 95 if ground is None else 16), 6, 'ember', 2.2, 22.)
        eye = (0, -70, 2) if ground is None else (0, -85, 55); render(sc, p(name), eye, (15, 5, 78 if ground is None else 10), 60, night, sky, ground)
    # 5 the low sweep: 15 m over the eye
    sc = Scene(); flock(sc, (0, 8, 15), 7, 'glass', 1.4, 14.); render(sc, p('05_sweep_15m_day.png'), (0, -22, 1.7), (0, 4, 13), 60, 0, DAY_SKY)
    # 6 moths at night at a lamp, 7 dragonflies by day
    for name, night, part, fam, sky in (('06_moths_night.png', 1, S[0], 'amber', NIGHT_SKY), ('07_dragonflies_day.png', 0, S[1], 'storm', DAY_SKY)):
        sc = Scene(); rng = np.random.default_rng(3)
        for i in range(12):
            a = rng.random() * 6.28; r = .25 + rng.random() * .9
            sc.put((part), 'small', fam if i % 3 else ('storm' if night else 'glass'), (r * math.cos(a), r * math.sin(a) * .6 + .6, 1.6 + rng.random() * .9), yaw=rng.random() * 6.28, pitch=.5 if night else .05, phase=i * 2.1, amp=1.0, glide=.25, speed=55)
        render(sc, p(name), (0, -1.6, 1.7), (0, .6, 2.0), 50, night, sky, (0., STONE_COURT))
    # 8 to 11 the drifter: close from the side, from below at 300 m day and night, and far across the map
    def big(sc, at, yaw=0., t=0): sc.put(D, 'drifter', 'amber', at, yaw=yaw, size=1., phase=.6, amp=.16, glide=.03, speed=.5)
    sc = Scene(); big(sc, (0, 0, 0), .0); render(sc, p('08_drifter_side_day.png'), (-78, 22, 14), (0, -6, 1), 50, 0, DAY_SKY, t=7.)
    sc = Scene(); big(sc, (0, 0, 0), .0); render(sc, p('08b_drifter_top_day.png'), (-40, -52, 46), (0, -2, 0), 50, 0, DAY_SKY, t=7.)
    for name, night, sky in (('09_drifter_300m_day.png', 0, DAY_SKY), ('10_drifter_300m_night.png', 1, NIGHT_SKY)):
        sc = Scene(); big(sc, (60, 150, 300), 1.9); flock(sc, (-50, 90, 90), 7, 'storm', .5)
        render(sc, p(name), (0, 0, 1.7), (40, 150, 235), 60, night, sky, t=7.)
    sc = Scene(); big(sc, (300, 900, 300), 1.2); render(sc, p('11_drifter_far_day.png'), (0, 0, 1.7), (300, 900, 300), 60, 0, DAY_SKY, t=7.)
    # 12 the outline test: black on white, ray and drifter, as the eye meets them at 100 m and 300 m
    sc = Scene(); flock(sc, (0, 0, 80), 7, 'storm', .9); big(sc, (60, 150, 300), 1.9)
    render(sc, p('12_outline.png'), (0, -70, 2), (30, 40, 150), 60, 0, ((9, 9, 9), (9, 9, 9)), black=True)


def main():
    a = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    out = a[0] if a else os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', '..', 'Assets', 'NeonSyndicate', 'Resources', 'Look', 'Kit')
    os.makedirs(out, exist_ok=True)
    R = finish(ray()); M = finish(moth()); Dg = finish(dragonfly()); D = finish(drifter(), ao=6., samples=18)
    for name, lods in (('fly_ray', [R]), ('fly_small', [M, Dg]), ('fly_drifter', [D])):
        p = os.path.join(out, name + '.bytes'); kitlib.write(p, lods)
        print('KIT', name, 'tris', [len(l[1]) for l in lods], 'kb', os.path.getsize(p) // 1024, 'lo', lods[0][0].min(0).round(2), 'hi', lods[0][0].max(0).round(2), flush=True)
    if len(a) > 1: pictures(a[1], R, (M, Dg), D)

main()
