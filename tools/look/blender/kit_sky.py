"""The crystal islands of the sky (F4, round 2): a few large sights instead of a cloud of scraps. Run inside Blender:
  blender -b --factory-startup -t 4 -P kit_sky.py -- <Resources/Look/Kit> [+fast]
Writes sky_isle.bytes. Its "levels" are four SHAPES, not levels of detail: 0 and 1 the two large islands (each with its
ring of small stones and one small island riding along), 2 and 3 the two middle ones.
Every island is a rock root (broken, wide on top, a ragged point below), fat six sided crystals with points and slanted
broken ends growing up out of it and thinner ones hanging under it like icicles. It is built the way the landmarks are
(fused prisms with flat sides, a bright bevel on the big facets) and drawn by the landmark crystal shader, so:
  - modelled with z up and the root plane at z = 0, then written ONE UNIT TALL WITH ITS LOWEST POINT AT 0 (as the shader
    wants it); the game scales it by the island's size. UNDER is the height of the root plane in the written shape.
  - vertex colours: R shade, G bright edge, B a number per facet, A 0.75 at the root to 1 at the clear tip. The rock is
    crystal of the darkest tone with no edge and no tip. Small dark crystals in the seams of the root (embers) carry a
    forced deep shade: by day they are dark, at night the shader lights exactly such clefts round the core.
  - UV: x along the crystal (0 root, 1 tip), y round it.
All faces look outward (the game draws one side only).
The last part mirrors SkyDriftRules.cs for the offline preview pictures (change both together)."""
import bpy, sys, os, math, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import kitlib
from kitlib import fbm

EDGE = 0.011     # width of the bright bevel on a big facet, in island sizes


def unit(v):
    v = np.asarray(v, float); return v / max(np.linalg.norm(v), 1e-9)


class Isle:
    """One island, modelled in island sizes (the whole thing is about 1 tall), x along, y depth, z up."""
    def __init__(s, seed):
        s.g = np.random.default_rng(seed); s.V = []; s.T = []; s.C = []; s.U = []; s.K = []; s.n = 0; s.force = 1.

    def add(s, V, T, g, a, rnd, uv=None, rock=False):
        V = np.asarray(V, float); T = np.asarray(T, int); n = len(V)
        a = np.full(n, .75) if rock else .75 + .25 * np.clip(np.broadcast_to(np.asarray(a, float), (n,)), 0, 1)
        C = np.stack([np.full(n, s.force), np.broadcast_to(g, (n,)), np.broadcast_to(rnd, (n,)), a], 1); s.K.append(np.full(len(T), rock))
        s.V.append(V); s.T.append(T + s.n); s.C.append(C); s.U.append(np.zeros((n, 2)) if uv is None else np.asarray(uv, float)); s.n += n

    def facet(s, P, a, rnd, inside, uv=None, g=None, bevel=True):
        """a flat face of 3 or 4 corners, turned away from the point `inside`; big sides get a bright bevel of one width"""
        P = np.asarray(P, float); k = len(P); a = np.broadcast_to(np.asarray(a, float), (k,)).copy(); c = P.mean(0)
        uv = np.zeros((k, 2)) if uv is None else np.asarray(uv, float); g = None if g is None else np.asarray(g, float)
        if np.cross(P[1] - P[0], P[2] - P[0]) @ (c - inside) < 0:
            P = P[::-1]; a = a[::-1]; uv = uv[::-1]; g = None if g is None else g[::-1]
        fan = [(0, j, j + 1) for j in range(1, k - 1)]
        if bevel and k == 4:
            Q = P.copy(); qa = a.copy(); qu = uv.copy(); T = []
            for j in range(k):
                for o in ((j + 1) % k, (j - 1) % k):
                    t = min(.30, EDGE / max(np.linalg.norm(P[o] - P[j]), 1e-9)); Q[j] += (P[o] - P[j]) * t; qa[j] += (a[o] - a[j]) * t; qu[j] += (uv[o] - uv[j]) * t
            for j in range(k):
                m = (j + 1) % k; T += [(j, m, k + m), (j, k + m, k + j)]
            T += [(k + x, k + y, k + z) for x, y, z in fan]
            s.add(np.concatenate([P, Q]), T, np.concatenate([np.full(k, .82), np.full(k, .40)]), np.concatenate([a, qa]), rnd, np.concatenate([uv, qu]))
        else:
            s.add(P, fan, .60 if g is None else g, a, rnd, uv)

    def prism(s, p0, p1, r0, r1=None, sides=6, wide=1., thin=1., rot=0., a0=.1, a1=1., tip='point', tl=1.5, hint=(0, 1, 0), bevel=True):
        """one straight grown crystal: flat sides, a point that sits a little off the middle or a slanted broken end.
        a0 and a1 say how clear it is at the root and near the end; only the very point is fully clear (1)"""
        p0 = np.asarray(p0, float); p1 = np.asarray(p1, float); d = unit(p1 - p0); r1 = r0 * .88 if r1 is None else r1; h = np.array(hint, float)
        A = h - d * (h @ d)
        if np.linalg.norm(A) < 1e-3: A = np.array([1., 0, 0]) - d * d[0]
        A = unit(A); Bn = np.cross(d, A); an = rot + np.arange(sides) * 2 * math.pi / sides
        off = np.cos(an)[:, None] * A * wide + np.sin(an)[:, None] * Bn * thin
        R0 = p0 + r0 * off; R1 = p1 + r1 * off; r = s.g.random(); q = s.g.uniform(0, 6.3)
        if tip == 'broken':
            sd = A * math.cos(q) + Bn * math.sin(q); R1 = R1 + d * ((R1 - p1) @ sd)[:, None] * s.g.uniform(.7, 1.3)
        mid = (p0 + p1) / 2; am = a1 * .9 + a0 * .1
        for j in range(sides):
            m = (j + 1) % sides; u0, u1 = j / sides, (j + 1) / sides
            s.facet([R0[j], R0[m], R1[m], R1[j]], [a0, a0, am, am], (r + j * .137) % 1, mid, [(0, u0), (0, u1), (.85, u1), (.85, u0)], bevel=bevel)
        if tip == 'broken': ap = R1.mean(0) + d * r1 * .12; ga = .45
        else: ap = p1 + d * r1 * tl * max(wide, thin) ** .5 + (A * math.cos(q) * wide + Bn * math.sin(q) * thin) * r1 * .30; ga = .62
        for j in range(sides):
            m = (j + 1) % sides; s.facet([R1[j], R1[m], ap], [am, am, am if tip == 'broken' else 1.], (r + j * .137 + .5) % 1, p1, [(.85, j / sides), (.85, (j + 1) / sides), (1, (j + .5) / sides)], g=[.82, .82, ga] if bevel else [.72, .72, .60])

    def lump(s, c, size, fine=False):
        """a broken block of rock: flat faces, sharp corners"""
        P = np.array([(1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0, 0, 1), (0, 0, -1)], float); F = [(0, 2, 4), (2, 1, 4), (1, 3, 4), (3, 0, 4), (2, 0, 5), (1, 2, 5), (3, 1, 5), (0, 3, 5)]
        V = list(P); T = []; mid = {}
        def m(i, j):
            key = (min(i, j), max(i, j))
            if key not in mid: mid[key] = len(V); V.append(unit(V[i] + V[j]))
            return mid[key]
        if fine:
            for x, y, z in F:
                p, q, r = m(x, y), m(y, z), m(z, x); T += [(x, p, r), (p, y, q), (r, q, z), (p, q, r)]
        else: T = F
        V = np.array(V); V = V * (1 + .55 * (s.g.random(len(V)) - .5))[:, None] * np.asarray(size, float); t = s.g.uniform(0, 6.3); c0, s0 = math.cos(t), math.sin(t)
        V = np.stack([V[:, 0] * c0 - V[:, 1] * s0, V[:, 0] * s0 + V[:, 1] * c0, V[:, 2]], 1) + np.asarray(c, float)
        s.add(V, T, .5, 0., s.g.uniform(.05, .30), rock=True)

    def root(s, c, R, depth, top, nA=18, lobes=4, rubble=14):
        """the rock the island grows from: a broken mound on top, wide at the root plane, a ragged point hanging below"""
        c = np.asarray(c, float); lv = [(top, .26), (top * .62, .66), (0., 1.0), (-.16 * depth, .93), (-.40 * depth, .70), (-.68 * depth, .40), (-.90 * depth, .15)]
        A = np.arange(nA) * 2 * math.pi / nA; ph = s.g.uniform(0, 6.3); V = []; off = unit([s.g.normal(), s.g.normal(), 0]) * R * .22
        for k, (z, m) in enumerate(lv):
            low = max(0., -z / depth)
            for a in A:
                lobe = (.5 + .5 * math.cos(a * lobes + ph)) ** 2
                V.append([math.cos(a) * R * m * (1 + .34 * lobe) + off[0] * low, math.sin(a) * R * m * (1 + .34 * lobe) + off[1] * low, z])
        V = np.array(V); nz = fbm(V / R * 9. + 31.7 + c[0] * 50, .13, 3, 7); d = V.copy(); d[:, 2] = 0; d /= np.linalg.norm(d, axis=1, keepdims=True) + 1e-9
        V = V + d * (nz * .26 * R)[:, None]; V[:, 2] += nz * depth * .10 * (V[:, 2] < -1e-6)
        F = []
        for k in range(len(lv) - 1):
            for j in range(nA):
                m = (j + 1) % nA; q = (k * nA + j, k * nA + m, (k + 1) * nA + m, (k + 1) * nA + j); F += [(q[0], q[2], q[1]), (q[0], q[3], q[2])]
        t = len(V); V = np.concatenate([V, [[0, 0, top * 1.05], [off[0], off[1], -depth]]]); o = (len(lv) - 1) * nA
        F += [(j, t, (j + 1) % nA) for j in range(nA)] + [(o + j, o + (j + 1) % nA, t + 1) for j in range(nA)]
        # every face is turned away from the middle line of the rock, whatever the noise did to it
        F = np.array(F); n = np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]]); cen = V[F].mean(1); lo = np.clip(-cen[:, 2] / depth, 0, 1)
        ax = np.stack([off[0] * lo, off[1] * lo, np.clip(cen[:, 2], -depth * .7, 0)], 1)
        flip = (n * (cen - ax)).sum(1) < 0; F[flip] = F[flip][:, [0, 2, 1]]
        s.add(V + c, F, .5, 0., .18, rock=True)
        for i in range(rubble):
            a = s.g.uniform(0, 6.3); k = s.g.uniform(.55, 1.12); r = s.g.uniform(.10, .24) * R; z = s.g.uniform(-.45, .10) * depth * (1.15 - k) * 2 + (top * .5 if k < .7 else 0)
            s.lump(c + [math.cos(a) * R * k, math.sin(a) * R * k, z], [r, r * s.g.uniform(.7, 1.), r * s.g.uniform(.7, 1.3)], fine=i % 3 == 0)

    def crown(s, c, R, tall, fat, n1, n2, lean=.42):
        """the crystals on top: one fat tall one a little off the middle, a ring of leaning ones, young ones at the rim"""
        c = np.asarray(c, float); g = s.g; a0 = g.uniform(0, 6.3)
        d = unit([g.uniform(-.12, .12), g.uniform(-.12, .12), 1.]); p = c + [math.cos(a0) * R * .12, math.sin(a0) * R * .12, -R * .25]
        s.prism(p, p + d * tall, fat, fat * .90, 6, rot=g.uniform(0, 1), a0=.0, a1=.5, tip='point', tl=1.25)
        for i in range(n1):
            a = a0 + .9 + i * 2 * math.pi / n1 + g.uniform(-.28, .28); k = g.uniform(.30, .62); h = tall * g.uniform(.42, .78) * (1.15 - k * .5); f = fat * g.uniform(.55, .82)
            d = unit([math.cos(a) * lean * g.uniform(.5, 1.4), math.sin(a) * lean * g.uniform(.5, 1.4), 1.]); p = c + [math.cos(a) * R * k, math.sin(a) * R * k, -R * .22]
            s.prism(p, p + d * h, f, f * g.uniform(.82, .95), 6, rot=g.uniform(0, 1), a0=.0, a1=.5, tip='broken' if i % 3 == 1 else 'point', tl=g.uniform(1.0, 1.5))
            # a smaller crystal fused to its side
            e = unit(d + np.array([math.cos(a + 1.4), math.sin(a + 1.4), 0]) * .45); q = p + np.array([math.cos(a + 1.4), math.sin(a + 1.4), 0]) * f * .9
            s.prism(q, q + e * h * g.uniform(.40, .62), f * .50, f * .42, 6 if i % 2 else 5, rot=i, a0=.0, a1=.45, tip='point', tl=1.6, bevel=False)
        for i in range(n2):
            a = a0 + i * 2 * math.pi / n2 + g.uniform(-.3, .3); k = g.uniform(.66, .98); h = tall * g.uniform(.12, .30); f = h * g.uniform(.15, .22)
            d = unit([math.cos(a) * lean * g.uniform(1.0, 2.2), math.sin(a) * lean * g.uniform(1.0, 2.2), 1.]); p = c + [math.cos(a) * R * k, math.sin(a) * R * k, -R * .12]
            s.prism(p, p + d * h, f, f * .85, 6 if i % 2 else 5, rot=g.uniform(0, 1), a0=.0, a1=.45, tip='broken' if i % 4 == 2 else 'point', tl=1.6, bevel=False)

    def icicles(s, c, R, depth, n, long, fat=0):
        """crystals hanging under the rock: thin, tapering, clear only towards the point"""
        c = np.asarray(c, float); g = s.g
        for i in range(n):
            a = g.uniform(0, 6.3); k = g.uniform(.10, .72); L = long * g.uniform(.45, 1.) * (1.1 - k * .6); f = L * g.uniform(.085, .13)
            p = c + [math.cos(a) * R * k, math.sin(a) * R * k, -depth * (1 - k) * .45]; d = unit([math.cos(a) * g.uniform(0, .22), math.sin(a) * g.uniform(0, .22), -1.])
            if i < fat: L *= 1.25; f = L * g.uniform(.15, .19); p[2] = -depth * .25
            s.prism(p, p + d * L, f, f * (.60 if i < fat else .42), 6 if i % 2 else 5, rot=g.uniform(0, 1), a0=.15, a1=.55, tip='point', tl=1.8 if i < fat else 2.6, bevel=i < max(fat, 3))

    def embers(s, c, R, depth, n):
        """small dark crystals in the seams: between the feet of the crown, along the rim of the rock and in its flanks"""
        c = np.asarray(c, float); g = s.g; s.force = .40
        for i in range(n):
            a = g.uniform(0, 6.3); kind = i % 3
            if kind == 0: k = g.uniform(.05, .55); p = c + [math.cos(a) * R * k, math.sin(a) * R * k, -R * .10]; d = unit([math.cos(a) * .5, math.sin(a) * .5, 1.]); L = R * g.uniform(.30, .55)
            elif kind == 1: k = g.uniform(.80, 1.05); p = c + [math.cos(a) * R * k, math.sin(a) * R * k, -depth * .06]; d = unit([math.cos(a), math.sin(a), g.uniform(-.5, .3)]); L = R * g.uniform(.20, .36)
            else: k = g.uniform(.35, .75); p = c + [math.cos(a) * R * k, math.sin(a) * R * k, -depth * (1.05 - k) * .55]; d = unit([math.cos(a) * .8, math.sin(a) * .8, -1.]); L = R * g.uniform(.20, .40)
            f = L * g.uniform(.20, .30); s.prism(p - d * L * .3, p + d * L * .7, f, f * .8, 5, rot=g.uniform(0, 1), a0=.0, a1=.2, tip='broken', tl=1.2, bevel=False)
        s.force = 1.

    def ring(s, c, radius, n, size, tilt=.20):
        """the small stones that keep their place round a large island: a loose tilted ring, some with a crystal on them"""
        c = np.asarray(c, float); g = s.g; t0 = g.uniform(0, 6.3); node = g.uniform(0, 6.3)
        for i in range(n):
            a = t0 + (i + g.uniform(-.32, .32)) * 2 * math.pi / n; k = radius * g.uniform(.86, 1.16); r = size * g.uniform(.55, 1.35)
            p = c + [math.cos(a) * k, math.sin(a) * k, math.sin(a - node) * k * tilt + g.uniform(-.5, .5) * size * 2 - size * 2.5]
            s.lump(p, [r, r * g.uniform(.6, 1.), r * g.uniform(.6, 1.1)], fine=i % 2 == 0)
            if i % 3 != 1:
                d = unit([g.uniform(-.3, .3), g.uniform(-.3, .3), 1.]); s.prism(p - d * r * .2, p + d * r * g.uniform(1.6, 2.8), r * .36, r * .30, 6, rot=g.uniform(0, 1), a0=.2, a1=.6, tip='point', tl=1.6, bevel=False)
            if i % 4 == 0:
                d = unit([g.uniform(-.2, .2), g.uniform(-.2, .2), -1.]); s.prism(p - d * r * .2, p + d * r * g.uniform(1.2, 2.0), r * .26, r * .10, 5, rot=g.uniform(0, 1), a0=.2, a1=.6, tip='point', tl=2.2, bevel=False)

    def small(s, c, size):
        """a small island of its own (8 to 18 m beside a large one): a stone with a handful of crystals"""
        s.root(c, size * .30, size * .42, size * .07, nA=9, lobes=3, rubble=3)
        s.crown(c, size * .30, size * .52, size * .085, 3, 4, lean=.5)
        s.icicles(c, size * .30, size * .42, 2, size * .30)

    def arrays(s):
        return np.concatenate(s.V), np.concatenate(s.T), np.concatenate(s.C), np.concatenate(s.U), np.concatenate(s.K)


# ---------------------------------------------------------------- the four shapes

def large_a(b):
    """the great one: a tall fat crown, a ragged root with fat crystals under it, ten stones round it"""
    b.root((0, 0, 0), .23, .22, .045); b.crown((0, 0, 0), .23, .60, .078, 7, 12); b.icicles((0, 0, 0), .23, .22, 9, .27, fat=3); b.embers((0, 0, 0), .23, .22, 30)
    b.ring((0, 0, 0), .46, 10, .027); b.small((.50, -.22, -.03), .095)

def large_b(b):
    """the wide one: two crowns on one long rock, long icicles, eight stones"""
    b.root((0, 0, 0), .29, .20, .04, lobes=3); b.crown((-.10, .02, 0), .19, .50, .070, 5, 8, lean=.5); b.crown((.15, -.04, 0), .13, .34, .052, 4, 6, lean=.6)
    b.icicles((0, 0, 0), .29, .20, 10, .36, fat=2); b.embers((0, 0, 0), .27, .20, 32); b.ring((0, 0, 0), .52, 8, .030, tilt=-.26); b.small((-.56, .18, -.08), .10)

def middle_a(b):
    """a middle one: a spray of crystals leaning one way"""
    b.root((0, 0, 0), .23, .24, .05, nA=12, rubble=8); b.crown((0, 0, 0), .23, .60, .082, 5, 7, lean=.55); b.icicles((0, 0, 0), .23, .24, 5, .28, fat=1); b.embers((0, 0, 0), .23, .24, 15)

def middle_b(b):
    """a middle one: squat, with one long icicle"""
    b.root((0, 0, 0), .27, .20, .05, nA=12, lobes=3, rubble=8); b.crown((0, 0, 0), .27, .46, .090, 4, 8, lean=.7); b.icicles((0, 0, 0), .27, .20, 6, .44, fat=1); b.embers((0, 0, 0), .27, .20, 15)

SHAPES = (large_a, large_b, middle_a, middle_b)
FILE = 'sky_isle.bytes'; MEASURE = '+measure' in sys.argv
UNDER = (.339, .418, .317, .473)   # height of the root plane in each written shape (mirror of SkyDriftRules.Under)


def shape(i, samples):
    """one shape, one unit tall with its lowest point at 0, with baked shade; also the height of its root plane"""
    b = Isle(4100 + i * 17); SHAPES[i](b); V, T, C, U, rock = b.arrays()
    e = np.cross(V[T[:, 1]] - V[T[:, 0]], V[T[:, 2]] - V[T[:, 0]]); ok = np.linalg.norm(e, axis=1) > 1e-9; T = T[ok]; rock = rock[ok]; sm = np.zeros(len(T), bool)
    tall = V[:, 2].max() - V[:, 2].min(); V = V / tall; under = -V[:, 2].min(); V[:, 2] += under
    N, fn = kitlib._corner(V, T, sm); Cc = C[T].copy(); force = Cc[..., 0].copy()
    ao, _ = kitlib.bake(V, T, N, .10, samples, False)
    # the lower a crystal face stands on the rock, the more of the rock's shade it keeps; the rock itself is only dark in its hollows
    low = np.clip(.55 + .45 * (V[T][..., 2] - under) / .28, .55, 1.)
    Cc[..., 0] = np.where(rock[:, None], .62 + .38 * ao, (.30 + .70 * ao) * low)
    Cc[..., 0] = np.where(force < 1., force, Cc[..., 0])
    return (V, T, N, Cc, np.zeros(len(T), int), ['crystal'], U), under


def make(out, samples):
    res = []
    for i in range(len(SHAPES)):
        r, under = shape(i, samples); res.append(r); V = r[0]
        print('SHAPE', i, SHAPES[i].__name__, 'tris', len(r[1]), 'root plane at', under.round(4), 'reach', np.hypot(V[:, 0], V[:, 1]).max().round(3), flush=True)
        assert MEASURE or abs(under - UNDER[i]) < .004, 'UNDER here and Under in SkyDriftRules.cs must follow the shape'
    os.makedirs(out, exist_ok=True); p = os.path.join(out, FILE); kitlib.write(p, res)
    print('KIT', FILE, 'tris', [len(r[1]) for r in res], 'kb', os.path.getsize(p) // 1024, flush=True)
    return res


# ---------------------------------------------------------------- mirror of SkyDriftRules.cs (preview pictures only)
# shape, family, size m, bearing deg, distance from the eye m (at full reach), elevation deg, drift m/s, yaw deg
ISLES = ((0, 0, 160., 20., 700., 25., .45, 30.), (1, 1, 120., 205., 760., 30., .35, 200.), (2, 1, 58., 47., 720., 36., .60, 110.),
         (3, 2, 44., 128., 860., 21., -.50, 300.), (2, 0, 36., 287., 1000., 40., .75, 250.))

def reach(view): return min(max(view / 1400., .64), 1.)
def distance(i, view): return ISLES[i][4] * reach(view)
def height(i, view): return distance(i, view) * math.sin(math.radians(ISLES[i][5]))
def flat(i, view): return distance(i, view) * math.cos(math.radians(ISLES[i][5]))
def bearing(i, view, clock): return ISLES[i][3] + math.degrees(ISLES[i][6] * clock / flat(i, view))
def position(i, view, clock):
    """the root of island i; its mesh hangs UNDER[shape] * size lower"""
    a = math.radians(bearing(i, view, clock)); d = flat(i, view); return np.array([math.sin(a) * d, height(i, view), math.cos(a) * d])


if __name__ == '__main__':
    a = sys.argv[sys.argv.index('--') + 1:]
    make(a[0], 8 if '+fast' in a else 18)
