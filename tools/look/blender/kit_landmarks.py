"""The seven giant crystal landmarks, one for every land: Dawnneedle, Emberbloom, Hollow Tusk, Stormcomb, Prism Gate,
Skyroot and Rime Crown. Run inside Blender:
  blender -b --factory-startup -t 4 -P kit_landmarks.py -- <Resources/Look/Kit> <picture folder or -> [name ...] [+nobake] [+sheets] [+proof]
Every landmark is modelled in metres (x along, y depth, z up), then written ONE UNIT TALL, so the light in the heart of the
crystal shader fits it; LookLandmarks scales it back by the height in LandmarkRules (change both tables together).
Flat shapes (tusk, comb, gate) lie in the x z plane: in the game their flat side looks along Unity z, which the code turns
towards the middle of the map. Two levels of detail: near with a bright bevel on every facet, far without.
Vertex colours of crystal: R shade, G bright edge, B a number per facet, A 0.75 at the root to 1 at the clear tip
(under 0.7: lightning, three sets). Rock: R shade, the rest plain."""
import bpy, sys, os, math, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import kitlib
from kitlib import fbm

# name: height in metres, half size of the rock foot along x and along y (mirror of LandmarkRules.Specs)
SPEC = {'dawnneedle': (140., 16., 16.), 'emberbloom': (90., 17., 17.), 'hollow_tusk': (120., 36., 14.), 'stormcomb': (110., 22., 13.),
        'prism_gate': (100., 24., 12.), 'skyroot': (100., 13., 13.), 'rime_crown': (130., 36., 36.)}
SINK = 3.0      # the rock goes this far under the ground, so uneven ground never shows its lower rim
EDGE = 0.55     # width of the bright bevel on a facet, metres


def unit(v):
    v = np.asarray(v, float); return v / max(np.linalg.norm(v), 1e-9)


class B:
    """One level of detail of one landmark."""
    def __init__(s, lod, seed):
        s.lod = lod; s.g = np.random.default_rng(seed); s.V = []; s.T = []; s.C = []; s.U = []; s.sm = []; s.sl = []; s.n = 0; s.slots = ['crystal', 'rock']

    def add(s, V, T, g, a, rnd, slot, smooth=False, arc=False, uv=None):
        V = np.asarray(V, float); T = np.asarray(T, int); n = len(V)
        if slot == 'crystal' and not arc: a = .75 + .25 * np.clip(a, 0, 1)
        C = np.stack([np.ones(n), np.broadcast_to(g, (n,)), np.broadcast_to(rnd, (n,)), np.broadcast_to(a, (n,))], 1)
        s.V.append(V); s.T.append(T + s.n); s.C.append(C); s.U.append(np.zeros((n, 2)) if uv is None else np.asarray(uv, float)); s.sm.append(np.full(len(T), smooth)); s.sl.append(np.full(len(T), s.slots.index(slot))); s.n += n

    def facet(s, P, a, rnd, inside, slot='crystal', uv=None, g=None, bevel=True):
        """a flat face of 3 or 4 corners, turned away from the point `inside`; near crystal sides get a bright bevel"""
        P = np.asarray(P, float); k = len(P); a = np.broadcast_to(np.asarray(a, float), (k,)).copy(); c = P.mean(0)
        uv = np.zeros((k, 2)) if uv is None else np.asarray(uv, float); g = None if g is None else np.asarray(g, float)
        if np.cross(P[1] - P[0], P[2] - P[0]) @ (c - inside) < 0:
            P = P[::-1]; a = a[::-1]; uv = uv[::-1]; g = None if g is None else g[::-1]
        fan = [(0, j, j + 1) for j in range(1, k - 1)]
        if s.lod == 0 and slot == 'crystal' and bevel and k == 4:
            size = np.linalg.norm(P - c, axis=1).mean(); f = 1 - min(.40, max(.07, EDGE / max(size, 1e-6)))
            Q = c + (P - c) * f; qa = a.mean() + (a - a.mean()) * f; qu = uv.mean(0) + (uv - uv.mean(0)) * f; T = []
            for j in range(k):
                m = (j + 1) % k; T += [(j, m, k + m), (j, k + m, k + j)]
            T += [(k + x, k + y, k + z) for x, y, z in fan]
            s.add(np.concatenate([P, Q]), T, np.concatenate([np.ones(k), np.full(k, .40)]), np.concatenate([a, qa]), rnd, slot, uv=np.concatenate([uv, qu]))
        else:
            s.add(P, fan, (.78 if g is None else g) if slot == 'crystal' else .5, a, rnd, slot, uv=uv)

    def prism(s, p0, p1, r0, r1=None, sides=6, wide=1., thin=1., rot=0., a0=.1, a1=1., tip='point', tl=1.8, hint=(0, 1, 0), keep=1, root=False, slot='crystal'):
        """one straight grown crystal: flat sides, a point that sits a little off the middle or a slanted broken end"""
        if s.lod > keep: return
        p0 = np.asarray(p0, float); p1 = np.asarray(p1, float); d = unit(p1 - p0); r1 = r0 * .88 if r1 is None else r1; h = np.array(hint, float)
        A = h - d * (h @ d)
        if np.linalg.norm(A) < 1e-3: A = np.array([1., 0, 0]) - d * d[0]
        A = unit(A); Bn = np.cross(d, A); an = rot + np.arange(sides) * 2 * math.pi / sides
        off = np.cos(an)[:, None] * A * wide + np.sin(an)[:, None] * Bn * thin
        R0 = p0 + r0 * off; R1 = p1 + r1 * off; r = s.g.random(); q = s.g.uniform(0, 6.3)
        if tip == 'broken':
            sd = A * math.cos(q) + Bn * math.sin(q); R1 = R1 + d * ((R1 - p1) @ sd)[:, None] * s.g.uniform(.5, 1.1)
        mid = (p0 + p1) / 2
        for j in range(sides):
            m = (j + 1) % sides; u0, u1 = j / sides, (j + 1) / sides
            s.facet([R0[j], R0[m], R1[m], R1[j]], [a0, a0, a1 * .9 + a0 * .1, a1 * .9 + a0 * .1], (r + j * .137) % 1, mid, slot, [(0, u0), (0, u1), (.85, u1), (.85, u0)], bevel=r0 >= 1.5)
        if tip == 'broken': ap = R1.mean(0) + d * r1 * .12; ga = .45
        else: ap = p1 + d * r1 * tl * max(wide, thin) ** .5 + (A * math.cos(q) * wide + Bn * math.sin(q) * thin) * r1 * .30; ga = .62
        for j in range(sides):
            m = (j + 1) % sides; s.facet([R1[j], R1[m], ap], [a1 * .9 + a0 * .1, a1 * .9 + a0 * .1, a1], (r + j * .137 + .5) % 1, p1, slot, [(.85, j / sides), (.85, (j + 1) / sides), (1, (j + .5) / sides)], g=[1., 1., ga])
        if root:
            ap = p0 - d * r0 * tl
            for j in range(sides):
                m = (j + 1) % sides; s.facet([R0[j], R0[m], ap], [a0, a0, a0], (r + j * .137 + .8) % 1, p0, slot, [(0, j / sides), (0, (j + 1) / sides), (0, (j + .5) / sides)], g=[1., 1., .62])

    def grown(s, path, rad, sides=6, wide=1., thin=1., a0=0., a1=1., hint=(0, 1, 0), sats=1, over=.30, keep=1, broken=.35, satkeep=0):
        """a limb grown from straight crystals fused end to end: every piece ends in its own point that stands out where the
        limb bends, the next one starts thinner (a terrace), and smaller crystals lie fused along its sides"""
        P = np.asarray(path, float); n = len(P); rad = np.broadcast_to(np.asarray(rad, float), (n,)).copy(); h = np.array(hint, float)
        L = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))]); L = L / max(L[-1], 1e-9)
        for i in range(n - 1):
            d = unit(P[i + 1] - P[i]); seg = np.linalg.norm(P[i + 1] - P[i]); fin = i == n - 2; g = s.g
            st = P[i] - d * min(rad[i] * .9, seg * .3) * (i > 0); en = P[i + 1] - d * rad[i + 1] * 1.8 if fin else P[i + 1] + d * seg * over * g.uniform(.6, 1.25)
            ta, tb = a0 + (a1 - a0) * L[i], a0 + (a1 - a0) * L[i + 1]; br = (not fin) and g.random() < broken
            s.prism(st, en, rad[i] * g.uniform(.96, 1.08), rad[i + 1] if fin else rad[i] + (rad[i + 1] - rad[i]) * g.uniform(.15, .45), sides, wide, thin, g.uniform(-.2, .2), ta, tb, 'broken' if br else 'point', 1.8 if fin else g.uniform(1.0, 1.7), hint, keep)
            A = h - d * (h @ d)
            if np.linalg.norm(A) < 1e-3: A = np.array([1., 0, 0]) - d * d[0]
            A = unit(A); Bn = np.cross(d, A)
            for k in range(sats):
                q = g.uniform(0, 6.3); o = (A * math.cos(q) * wide + Bn * math.sin(q) * thin) * rad[i] * g.uniform(.62, .9); f0, f1 = g.uniform(-.05, .3), g.uniform(.5, 1.1)
                lean = unit(d + (A * math.cos(q) + Bn * math.sin(q)) * g.uniform(.0, .16)); rr = rad[i] * g.uniform(.34, .55)
                s.prism(st + o + d * seg * f0, st + o + d * seg * f0 + lean * seg * (f1 - f0), rr, rr * .9, 6 if k % 2 else 5, min(wide, 1.3), max(thin, .7), q, ta, ta + (tb - ta) * f1, 'broken' if g.random() < .3 else 'point', g.uniform(1.2, 2.), hint, satkeep)

    def shard(s, c, d, length, r, sides=5, wide=1., thin=1., a0=.35, a1=1., hint=(0, 1, 0), keep=1, slot='crystal'):
        """a loose crystal with a point at both ends"""
        c = np.asarray(c, float); d = unit(d)
        s.prism(c - d * length * .28, c + d * length * .22, r, r * .9, sides, wide, thin, s.g.uniform(0, 6.3), a0, a1, 'point', length * .28 / max(r * .9, 1e-6) / max(wide, thin) ** .5, hint, keep, True, slot)

    def cluster(s, cx, cy, rx, ry, n, h0, h1, z=1.5, lean=.55, r=.11, start=0.):
        """young crystals where the landmark leaves the ground, leaning away from the middle, each with a smaller one at its side"""
        for i in range(n):
            a = start + i * 2 * math.pi / n + s.g.uniform(-.25, .25); k = s.g.uniform(.72, 1.02); p = np.array([cx + math.cos(a) * rx * k, cy + math.sin(a) * ry * k, z])
            h = s.g.uniform(h0, h1); d = unit([math.cos(a) * lean * s.g.uniform(.5, 1.3), math.sin(a) * lean * s.g.uniform(.5, 1.3), 1.])
            s.prism(p - d * 3., p + d * h * .78, h * r, h * r * .85, 6, rot=s.g.uniform(0, 6.3), a0=.0, a1=.8, tip='broken' if i % 4 == 3 else 'point', keep=0 if i % 3 else 1)
            if s.lod == 0:
                e = unit(d + np.array([math.cos(a + 1.3), math.sin(a + 1.3), 0]) * .5); s.prism(p - e * 2. + [math.cos(a + 1.3) * h * r, math.sin(a + 1.3) * h * r, 0], p + e * h * .42, h * r * .6, h * r * .5, 5, rot=i, a0=.0, a1=.7, keep=0)

    def fallen(s, rx, ry, n, l0=6., l1=13.):
        """broken shards lying on the ground round the foot"""
        if s.lod > 0: return
        for i in range(n):
            a = s.g.uniform(0, 6.3); k = s.g.uniform(1.0, 1.45); L = s.g.uniform(l0, l1); r = L * s.g.uniform(.10, .15); y = s.g.uniform(0, 6.3)
            d = unit([math.cos(y), math.sin(y), s.g.uniform(-.08, .16)]); c = np.array([math.cos(a) * rx * k, math.sin(a) * ry * k, r * .55])
            s.prism(c - d * L * .4, c + d * L * .3, r, r * .9, 6 if i % 2 else 5, rot=y, a0=.1, a1=.6, tip='broken' if i % 2 else 'point', keep=0, root=i % 3 == 0)

    def foot(s, rx, ry, top, lobes=5, cx=0., cy=0., nA=20, rubble=26):
        """the mound of broken rock the landmark grows from: a low heap that is wider under the ground, with broken blocks
        piled on it and scattered round it"""
        nA = nA if s.lod == 0 else max(8, nA // 2); lv = [(-SINK, 1.22), (-.4, 1.08), (.34 * top, .80), (.68 * top, .50), (top, .16)] if s.lod == 0 else [(-SINK, 1.22), (.34 * top, .80), (top, .2)]
        A = np.arange(nA) * 2 * math.pi / nA; ph = s.g.uniform(0, 6.3); V = []
        for k, (z, m) in enumerate(lv):
            low = 1 - k / (len(lv) - 1.)
            for a in A:
                lobe = (.5 + .5 * math.cos(a * lobes + ph)) ** 2
                V.append([math.cos(a) * rx * m * (1 + .30 * lobe * low), math.sin(a) * ry * m * (1 + .30 * lobe * low), z])
        V = np.array(V); nz = fbm(V * [1, 1, 2.] + 31.7 + cx, .13, 3, 7); d = V.copy(); d[:, 2] = 0; d /= np.linalg.norm(d, axis=1, keepdims=True) + 1e-9
        V = V + d * (nz * .22 * max(rx, ry))[:, None]; V[:, 2] += np.where(V[:, 2] > 0, nz * top * .30, 0); V[:, 0] += cx; V[:, 1] += cy
        F = []
        for k in range(len(lv) - 1):
            for j in range(nA):
                m = (j + 1) % nA; q = (k * nA + j, k * nA + m, (k + 1) * nA + m, (k + 1) * nA + j); F += [(q[0], q[1], q[2]), (q[0], q[2], q[3])]
        c = len(V); V = np.concatenate([V, [[cx, cy, top * 1.04]]]); o = (len(lv) - 1) * nA
        F += [(o + j, o + (j + 1) % nA, c) for j in range(nA)]
        s.add(V, F, .5, 1., .5, 'rock', False)
        for i in range(rubble if s.lod == 0 else rubble // 6):
            a = s.g.uniform(0, 6.3); k = s.g.uniform(.35, 1.30); r = s.g.uniform(.10, .26) * min(rx, ry) * (1.25 - .5 * k) * (1.5 if s.lod else 1.)
            z = max(0., top * (1 - k) * .8) - r * .25
            s.lump([cx + math.cos(a) * rx * k, cy + math.sin(a) * ry * k, z], [r * s.g.uniform(.8, 1.3), r * s.g.uniform(.7, 1.2), r * s.g.uniform(.6, 1.1)], fine=False)

    def boulders(s, rx, ry, n, r0=1.2, r1=3.0):
        if s.lod > 0: return
        for i in range(n):
            a = s.g.uniform(0, 6.3); k = s.g.uniform(1.15, 1.6); r = s.g.uniform(r0, r1)
            s.lump([math.cos(a) * rx * k, math.sin(a) * ry * k, .1 * r], [r, r * s.g.uniform(.7, 1.), r * s.g.uniform(.6, 1.)])

    def lump(s, c, size, slot='rock', a=1., fine=True):
        """a broken block: flat faces, sharp corners"""
        P = np.array([(1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0, 0, 1), (0, 0, -1)], float); F = [(0, 2, 4), (2, 1, 4), (1, 3, 4), (3, 0, 4), (2, 0, 5), (1, 2, 5), (3, 1, 5), (0, 3, 5)]
        V = list(P); T = []; mid = {}
        def m(i, j):
            key = (min(i, j), max(i, j))
            if key not in mid: mid[key] = len(V); V.append(unit(V[i] + V[j]))
            return mid[key]
        if s.lod == 0 and fine:
            for x, y, z in F:
                p, q, r = m(x, y), m(y, z), m(z, x); T += [(x, p, r), (p, y, q), (r, q, z), (p, q, r)]
        else: T = F
        V = np.array(V); V = V * (1 + .55 * (s.g.random(len(V)) - .5))[:, None] * np.asarray(size, float); t = s.g.uniform(0, 6.3); c0, s0 = math.cos(t), math.sin(t)
        V = np.stack([V[:, 0] * c0 - V[:, 1] * s0, V[:, 0] * s0 + V[:, 1] * c0, V[:, 2]], 1) + np.asarray(c, float)
        if slot == 'rock': s.add(V, T, .5, 1., s.g.random(), 'rock', False)
        else:
            for t in T: s.facet(V[list(t)], a, s.g.random(), np.asarray(c, float), slot, g=[1., 1., .6])

    def arc(s, p, q, wild, rad, group, forks=2):
        """one thick lightning arc between two tips with side branches (each of the three sets jumps on its own)"""
        n = 7 if s.lod == 0 else 5; p = np.asarray(p, float); q = np.asarray(q, float); P = p + (q - p) * np.linspace(0, 1, n)[:, None]
        P[1:-1] += s.g.normal(0, wild, (n - 2, 3)) * [1, .35, 1]; P[1:-1, 2] += wild * 1.6 * np.sin(np.linspace(0, math.pi, n)[1:-1])
        s.bolt(P, rad, group)
        for f in range(forks):
            i = 1 + f * 2 if n > 5 else 1 + f; o = P[i]; e = o + unit(s.g.normal(0, 1, 3) * [1, .3, 1] + [0, 0, .8]) * np.linalg.norm(q - p) * s.g.uniform(.25, .4)
            B2 = o + (e - o) * np.linspace(0, 1, 4)[:, None]; B2[1:-1] += s.g.normal(0, wild * .5, (2, 3)) * [1, .35, 1]; s.bolt(B2, rad * .6, group, True)

    def bolt(s, P, rad, group, taper=False):
        n = len(P); T = np.gradient(P, axis=0); T /= np.linalg.norm(T, axis=1, keepdims=True) + 1e-9; V = []
        for i in range(n):
            A = unit(np.cross(T[i], (0, 1, .3))); Bn = np.cross(T[i], A); r = rad * (.3 if i == n - 1 and taper else .45 if i in (0, n - 1) else 1.)
            V += [P[i] + r * (math.cos(t) * A + math.sin(t) * Bn) for t in (0, 1.571, 3.142, 4.712)]
        F = []
        for i in range(n - 1):
            for j in range(4):
                m = (j + 1) % 4; F += [(i * 4 + j, i * 4 + m, (i + 1) * 4 + m), (i * 4 + j, (i + 1) * 4 + m, (i + 1) * 4 + j)]
        s.add(V, F, .5, (.1, .3, .5)[group % 3], s.g.random(), 'crystal', True, True)

    def arrays(s):
        return np.concatenate(s.V), np.concatenate(s.T), np.concatenate(s.C), np.concatenate(s.sm), np.concatenate(s.sl), np.concatenate(s.U)


# ---------------------------------------------------------------- the seven

def dawnneedle(b):
    """Core, Glass, 140 m: one needle with a split tip and a halo of six loose shards"""
    g = b.g; b.foot(16, 16, 9, 6); b.boulders(16, 16, 6); b.fallen(15, 15, 7)
    z = np.array([2., 30, 56, 80, 100, 110]); sway = np.stack([1.0 * np.sin(z * .03), .8 * np.cos(z * .025) - .8, z], 1)
    b.grown(sway, [7.6, 6.9, 6.2, 5.6, 5.4, 5.2], 6, a0=.0, a1=.55, sats=2, over=.10, broken=.6, satkeep=0)
    top = sway[-2]
    b.grown([top + [1.0, 0, -6], top + [4.6, .6, 14], top + [8.0, 1.2, 40.]], [3.9, 3.2, 2.2], 6, a0=.5, a1=1., sats=1, over=.2)
    b.grown([top + [-1.2, 0, -6], top + [-4.8, -.6, 10], top + [-8.6, -1.4, 28.]], [3.5, 2.9, 1.9], 6, a0=.5, a1=1., sats=1, over=.2)
    for i in range(5):   # buttress crystals that lean on the shaft
        a = i * 1.257 + .4; h = (60, 34, 47, 26, 40)[i]; d = np.array([math.cos(a), math.sin(a), 0]); p = d * 10. + [0, 0, 1]
        b.prism(p, p * [.45, .45, 0] + [0, 0, h * .82], 4.6, 3.2, 6, rot=a, a0=.0, a1=.8, tip='broken' if i == 1 else 'point')
        e = np.array([math.cos(a + .5), math.sin(a + .5), 0]); b.prism(e * 12. + [0, 0, 1], e * 7.5 + [0, 0, h * .42], 2.6, 2.0, 5, rot=a, a0=.0, a1=.7, keep=0)
    for i in range(6):   # the halo
        a = i * 1.047 + .5; R = 21 + 3 * (i % 2); zz = 92 + (6, -5, 2, -8, 9, -2)[i]; L = (18, 14, 20, 13, 17, 15)[i]
        b.shard([math.cos(a) * R, math.sin(a) * R, zz], [math.cos(a) * .22, math.sin(a) * .22, 1.], L, 2.5, 6, a0=.45)
    b.cluster(0, 0, 14, 14, 8, 7, 16, lean=.75)

def emberbloom(b):
    """Mirage Strip, Ember, 90 m: an open flower of seven curved plates round a low dark heart, a broken arch at its foot"""
    g = b.g; b.foot(17, 17, 8, 7); b.boulders(17, 17, 6); b.fallen(17, 17, 7)
    for i in range(7):
        a = i * 2 * math.pi / 7 + .2; k = (1., .86, .93, .80, .97, .84, .90)[i]; d = np.array([math.cos(a), math.sin(a), 0]); t = np.array([-d[1], d[0], 0])
        u = np.linspace(0, 1, 6); r = 5.5 + 37 * np.sin(u * 1.85) * k ** .5; z = 3 + 85 * k * u ** 1.55
        P = d * r[:, None] + np.array([0, 0, 1.]) * z[:, None]; w = 3.2 + 9.6 * np.sin(math.pi * u ** .75); w[-1] = 2.4
        b.grown(P, w, 6, wide=1., thin=.52, a0=.0, a1=.9, hint=t, sats=1, over=.22, broken=.3)
    for i in range(5):   # the heart: stout crystals in the bowl
        a = i * 1.257 + .9; h = (30, 22, 26, 18, 24)[i]; d = unit([math.cos(a) * .35, math.sin(a) * .35, 1.]); p = np.array([math.cos(a) * 3.5, math.sin(a) * 3.5, 3.])
        b.prism(p, p + d * h * .72, h * .17, h * .14, 6, rot=a, a0=0., a1=.30, tip='broken' if i == 3 else 'point')   # dark: the heart of the flower
    b.cluster(0, 0, 15, 15, 7, 6, 13, lean=.9)
    arch_ruin(b, 13.5, -14.5, -.5)

def hollow_tusk(b):
    """Redspire Badlands, Void, 120 m: two horns bent to each other, rubble hanging in the gap"""
    g = b.g; b.foot(36, 14, 7, 4, rubble=34); b.boulders(36, 14, 8, 1.5, 3.5); b.fallen(34, 14, 8)
    for sd, tall, base in ((-1, 118., 27.), (1, 103., 25.)):
        u = np.linspace(0, 1, 8); x = sd * (base + 17 * np.sin(math.pi * u * .92) - (base - 4.5) * u ** 2.0); z = 1 + (tall - 1) * np.sin(u * math.pi / 2) ** .92
        P = np.stack([x, sd * -3.5 * u, z], 1); r = 11.5 * (1 - u) ** .62 + 1.2
        b.grown(P, r, 6, wide=1., thin=.80, a0=.0, a1=.75, sats=2, over=.26, broken=.45)
        for i in range(4):   # thorns on the back of the horn
            j = 1 + i * 2 if i < 3 else 6; p = P[j]; out = unit([sd * 1., .25 * (-1) ** i, .75]); h = (15, 12, 9, 6)[i]
            b.prism(p, p + out * h * .7, h * .17, h * .13, 5, rot=i, a0=.2, a1=.9, keep=0 if i % 2 else 1)
    for i in range(11):   # what hangs in the gap
        p = np.array([g.uniform(-11, 11), g.uniform(-3, 3), g.uniform(44, 96)]); r = g.uniform(1.6, 4.2)
        if i % 3 == 0: b.shard(p, [g.uniform(-.4, .4), g.uniform(-.3, .3), 1.], r * 3.4, r * .55, 6, a0=.3)
        elif b.lod == 0 or i % 2: b.lump(p, [r, r * .8, r * g.uniform(.8, 1.4)], 'crystal' if i % 2 else 'rock', .78)
    b.cluster(-24, 0, 12, 11, 5, 6, 15, lean=.8); b.cluster(24, 0, 12, 11, 5, 6, 15, lean=.8, start=1.)

def block(b, c, half, yaw=0., tilt=0., slot='rock', a=1.):
    """a dressed stone: a box turned about the up axis and tipped along its own length"""
    c = np.asarray(c, float); cy, sy = math.cos(yaw), math.sin(yaw); ct, st = math.cos(tilt), math.sin(tilt)
    X = np.array([cy, sy, 0.]); Y = np.array([-sy, cy, 0.]); Z = np.array([0, 0, 1.]); X2 = X * ct + Z * st; Z2 = Z * ct - X * st
    ax = (X2 * half[0], Y * half[1], Z2 * half[2]); rnd = b.g.random()
    for i in range(3):
        j, k = (i + 1) % 3, (i + 2) % 3
        for sg in (-1, 1):
            o = c + sg * ax[i]; b.facet([o - ax[j] - ax[k], o + ax[j] - ax[k], o + ax[j] + ax[k], o - ax[j] + ax[k]], a, rnd, c, slot, bevel=False)

def arch_ruin(b, cx, cy, yaw, span=3.2, h=7., w=1.5, upto=118., slot='rock', low=.5):
    """a broken arch of dressed stone, as tall as a small house: the thing beside a landmark whose size the eye knows.
    One pier stands whole and carries the arch stones past the crown, the other is a stump."""
    X = np.array([math.cos(yaw), math.sin(yaw), 0.]); c0 = np.array([cx, cy, 0.])
    block(b, c0 - X * span + [0, 0, h / 2 - .5], (w / 2, w / 2, h / 2 + .5), yaw, slot=slot)
    block(b, c0 + X * span + [0, 0, h * low / 2 - .5], (w / 2, w / 2, h * low / 2 + .5), yaw + .12, slot=slot)
    if b.lod > 0: return
    block(b, c0 - X * span + [0, 0, h + .2], (w * .62, w * .62, .2), yaw, slot=slot)
    for t in np.arange(9., upto, 18.):
        q = math.radians(t); p = c0 + X * (-span * math.cos(q)) + [0, 0, h + .4 + span * math.sin(q)]
        block(b, p, (span * .165, w * .42, w * .30), yaw, math.pi / 2 - q, slot=slot)
    for i in range(3):
        p = c0 + X * (span * (.2 + .5 * i)) + [math.sin(i * 2.1) * 1.4, math.cos(i * 1.7) * 1.6, .35]
        block(b, p, (.75, .5, .42), yaw + i * 1.1, .2 * i, slot=slot)

def grow(b, p0, p1, r0, r1=None, keep=1, **k):
    """B.prism, but a piece left out of the far level still uses up its random numbers, so near and far stay one shape"""
    if b.lod > keep:
        b.g.random(); b.g.uniform(0, 6.3)
        if k.get('tip') == 'broken': b.g.uniform(.5, 1.1)
        return
    b.prism(p0, p1, r0, r1, keep=keep, **k)

def stormcomb(b):
    """Whispering Dune Sea, Storm, 110 m: a comb of seven thick storm crystals in a row on dark rock, the tallest in the
    middle, one leaning far out, two broken with their tops lying at the foot; thin spikes fork off the upper thirds and
    three arcs jump between the tips. A broken arch, rocks and small shards at the foot give the eye its scale."""
    # x at the foot, lean along the comb, length, root radius, tip
    rows = [(-18., -.16, 56, 6.5, 'point'), (-11.5, -.06, 82, 8.0, 'point'), (-5., .02, 60, 8.6, 'broken'), (1.5, -.02, 102, 10.5, 'point'),
            (8., .07, 90, 9.0, 'point'), (14., .15, 46, 7.6, 'broken'), (19., .40, 72, 6.6, 'point')]
    tips = []
    for i, (x, lean, L, r0, tip) in enumerate(rows):
        d = unit([math.sin(lean), (.05, -.06, .08, 0., -.05, .07, -.03)[i], math.cos(lean)]); p = np.array([x, (-1.5, 1.2, -.8, 0, 1.0, -1.2, .6)[i], 1.])
        k = .44 + .09 * math.sin(i * 1.7); m = p + d * L * k; r1 = r0 * .80; r2 = r0 * .62; top = p + d * L; side = unit(np.cross(d, (0, 1, 0)))
        # a stout lower crystal with a shoulder, and a thinner clear one grown out of it
        grow(b, p - d * 4, m, r0, r1, sides=6, wide=1.12, thin=.80, rot=i * .5, a0=0., a1=k * .8, tl=.9)
        if tip == 'broken': grow(b, m - d * 3 + side * r0 * .12, top, r2 * 1.15, r2 * 1.05, sides=6, wide=1.12, thin=.80, rot=i * .5 + .2, a0=k * .7, a1=.80, tip='broken')
        else: grow(b, m - d * 3 + side * r0 * .12, top - d * r2 * .55 * 2.4, r2 * 1.15, r2 * .55, sides=6, wide=1.12, thin=.80, rot=i * .5 + .2, a0=k * .7, a1=1., tl=2.4)
        tips.append(top)
        # a smaller crystal fused to the flank
        o = side * (1 if i % 2 else -1) * r0 * .85 + np.array([0, (-1) ** i * r0 * .45, 0]); h = L * (.30 + .06 * (i % 3))
        grow(b, p + o - d * 3, p + o + unit(d + o / r0 * .10) * h, r0 * .46, r0 * .36, sides=5, rot=i, a0=0., a1=.7, tip='broken' if i % 3 == 1 else 'point', tl=2., keep=1 if i % 2 == 0 else 0)
        # thin spikes fork off the upper part (the Storm language)
        for j in range(2):
            if tip == 'broken' and j == 1: continue
            q = p + d * L * (.56 + .16 * j); e = unit(d * .8 + side * (1 if (i + j) % 2 else -1) * .62 + np.array([0, .28 * (-1) ** j, 0])); h = L * (.20 - .05 * j)
            grow(b, q, q + e * h, r0 * .30, r0 * .20, sides=5, rot=j, a0=.55, a1=1., tl=3., keep=1 if j == 0 and i in (1, 3, 4) else 0) if (j == 0 and i in (0, 1, 3, 4, 6)) else None
    # the broken tops lie at the foot
    grow(b, [-12., -17., 4.2], [10., -21., 3.6], 4.6, 3.8, sides=6, wide=1.12, thin=.80, rot=.4, a0=.5, a1=.9, tl=2.2, hint=(0, 0, 1))
    grow(b, [22., -13., 3.6], [35., -20., 3.2], 4.0, 3.5, sides=6, wide=1.12, thin=.80, rot=1.1, a0=.5, a1=.85, tip='broken', hint=(0, 0, 1))
    b.arc(tips[1], tips[3], 2.4, .75, 0); b.arc(tips[3], tips[4], 2.2, .75, 1); b.arc(tips[4], tips[6], 2.6, .75, 2)
    arch_ruin(b, -27., -21., .35)
    b.g = np.random.default_rng(4711 + b.lod)
    b.foot(22, 13, 9, 7); b.boulders(22, 13, 10, 1.0, 2.5); b.fallen(23, 15, 10, 2.5, 7.); b.cluster(0, 0, 20, 11, 9, 5, 11, lean=.7)

def prism_gate(b):
    """Glasslight Barrens, Glass, 100 m: a ring standing on its edge, grown from straight crystals"""
    g = b.g; b.foot(24, 12, 7, 4, rubble=30); b.boulders(24, 12, 7); b.fallen(24, 12, 8)
    cz, R, n = 50.5, 38.0, 14
    for i in range(n):
        a0 = -math.pi / 2 + (i + .15 * math.sin(i * 2.1)) * 2 * math.pi / n; a1 = a0 + 2 * math.pi / n * (1.25 if i % 2 else 1.05); sg = 1 if i % 3 else -1
        if sg < 0: a0, a1 = a1 + .12, a0 - .12
        r = (6.8, 5.4, 7.4, 6.0)[i % 4]; rr = R + (0, 1.8, -1.4, 1.0)[i % 4]; y = (1.2, -1.2, .5, -.7)[i % 4]
        p0 = np.array([math.cos(a0) * rr, y, cz + math.sin(a0) * rr]); p1 = np.array([math.cos(a1) * (rr + 2.5), y, cz + math.sin(a1) * (rr + 2.5)])
        hz = .15 + .5 * (p0[2] + p1[2]) / 200.
        b.prism(p0 - unit(p1 - p0) * r, p1, r, r * .86, 6, rot=.52, a0=hz, a1=hz + .35, tip='broken' if i % 4 == 2 else 'point', tl=1.5)
        q0 = p0 + (p1 - p0) * g.uniform(.1, .3) + [0, -y * 3.2, 0] + unit([p0[0], 0, p0[2] - cz]) * g.uniform(-2, 3.5)
        b.prism(q0, q0 + (p1 - p0) * g.uniform(.5, .85), r * .5, r * .42, 6 if i % 2 else 5, rot=i, a0=hz, a1=hz + .3, tip='broken' if i % 3 == 0 else 'point', keep=0 if i % 2 else 1)
    for i in range(7):   # shards that stand out from the crown of the ring
        a = math.radians((38, 62, 84, 101, 122, 147, 20)[i]); h = (7, 9, 8, 10, 8, 9, 6)[i]; d = np.array([math.cos(a), .12 * (-1) ** i, math.sin(a)]); p = np.array([math.cos(a) * (R + 3), 0, cz + math.sin(a) * (R + 3)])
        b.prism(p, p + d * h * .7, h * .17, h * .13, 5, rot=i, a0=.5, a1=1., keep=0 if i % 2 else 1)
    b.cluster(-15, 0, 9, 9, 5, 8, 20, lean=.6); b.cluster(15, 0, 9, 9, 5, 8, 20, lean=.6, start=.5)

def skyroot(b):
    """Saltbrush Steppe, Ember, 100 m: a thin trunk that breaks into a wide crown of slabs drifting apart"""
    g = b.g; b.foot(13, 13, 7, 5); b.boulders(13, 13, 6); b.fallen(13, 13, 7)
    z = np.array([1., 16, 30, 44, 56, 66]); P = np.stack([2.2 * np.sin(z * .05), 1.2 * np.sin(z * .04 + 1), z], 1)
    b.grown(P, [4.8, 4.0, 3.5, 3.2, 3.0, 3.4], 6, a0=.0, a1=.5, sats=1, over=.12, broken=.6); top = P[-1]
    for i in range(5):   # roots
        a = i * 1.257 + .2; d = np.array([math.cos(a), math.sin(a), 0])
        b.prism(d * 1.5 + [0, 0, 17], d * 12.5 + [0, 0, 2.], 2.8, 1.9, 6, rot=a, a0=.25, a1=.0, hint=(0, 0, 1), tl=2.2)
    # the crown: thick slabs that grow out of the top of the trunk, then break off and drift outwards and upwards
    tiers = ((66, 5, 4, 30, .22, .0), (79, 4, 3, 24, .34, .7), (90, 3, 2, 16, .55, .3))
    for zz, n, r0, L, rise, ph in tiers:
        for i in range(n):
            a = ph + i * 2 * math.pi / n + g.uniform(-.2, .2); d = np.array([math.cos(a), math.sin(a), 0]); t = np.array([-d[1], d[0], 0]); k = g.uniform(.85, 1.1)
            ax = unit(d + np.array([0, 0, rise])); c = top * [1, 1, 0] + [0, 0, zz - 6] + ax * r0
            b.prism(c, c + ax * L * .62 * k, L * .16, L * .30, 6, wide=1., thin=.50, rot=0., a0=.35, a1=.8, tip='broken', hint=t)          # grown on
            c2 = c + ax * L * (.62 * k + .22) + [0, 0, g.uniform(1, 4)]; ax2 = unit(ax + np.array([0, 0, g.uniform(.0, .25)]) + t * g.uniform(-.2, .2))
            b.prism(c2, c2 + ax2 * L * .38, L * .29, L * .20, 6, wide=1., thin=.50, rot=0., a0=.6, a1=1., hint=t, tl=1.3, root=False)     # broken off
            if b.lod == 0:
                for q in range(2):   # crumbs in the gap
                    cc = c + ax * L * (.62 * k + .06 + .08 * q) + g.normal(0, 1.2, 3); b.lump(cc, [1.1, .9, .7], 'crystal', .8, False)
    b.grown([top + [0, 0, 4], top + [.6, 0, 22], top + [1., 0, 34.]], [3.2, 2.6, 1.8], 6, a0=.5, a1=1., sats=1, over=.1)
    for i in range(7):   # splinters drifting off the crown
        a = g.uniform(0, 6.3); R = g.uniform(40, 48); zz = g.uniform(68, 98)
        b.shard([top[0] + math.cos(a) * R, top[1] + math.sin(a) * R, zz], [math.cos(a), math.sin(a), g.uniform(-.2, .5)], g.uniform(6, 10), g.uniform(1.4, 2.0), 6, wide=1., thin=.6, hint=(0, 0, 1), keep=0 if i % 2 else 1)
    b.cluster(0, 0, 11, 11, 6, 5, 11, lean=.9)

def rime_crown(b):
    """Rimewood, frosted Glass, 130 m: a crown of five blades round an empty middle"""
    g = b.g
    for i in range(5):
        a = math.pi / 2 + i * 2 * math.pi / 5; H = (130., 112., 121., 104., 117.)[i]; d = np.array([math.cos(a), math.sin(a), 0]); t = np.array([-d[1], d[0], 0])
        b.foot(14, 12, 7, 4, d[0] * 26, d[1] * 26, 10, 9)
        u = np.linspace(0, 1, 6); r = 25 + 13 * np.sin(u * 2.2) ** 1.2 - 3.5 * u ** 3; z = 1 + (H - 1) * u
        P = d * r[:, None] + np.array([0, 0, 1.]) * z[:, None]; w = 6.6 * (1 - u) ** .55 + 1.7
        b.grown(P, w, 6, wide=1., thin=.55, a0=.0, a1=.9, hint=t, sats=0, over=.18, broken=.3)
        for k in range(3):   # frost spikes on the outer side
            q = P[1 + k]; o = unit(d * 1. + np.array([0, 0, .55]) + t * .3 * (-1) ** k); h = (13, 10, 7)[k]
            b.prism(q, q + o * h * .7, h * .16, h * .12, 5, rot=k, a0=.4, a1=1., keep=0)
    for i in range(10):   # the circlet between the blades
        a = math.pi / 2 + i * 2 * math.pi / 10 + .1; h = g.uniform(8, 17) if i % 3 else g.uniform(5, 8); d = np.array([math.cos(a), math.sin(a), 0]); p = d * 26. + [0, 0, 1.]
        up = unit(d * .22 + np.array([0, 0, 1.]))
        b.prism(p - up * 3, p + up * h * .7, h * .14 + .9, h * .11 + .7, 6, rot=a, a0=.0, a1=.8, tip='broken' if i % 5 == 0 else 'point', keep=0 if i % 2 else 1)
    b.boulders(34, 34, 5); b.fallen(33, 33, 6)

MAKE = {'dawnneedle': dawnneedle, 'emberbloom': emberbloom, 'hollow_tusk': hollow_tusk, 'stormcomb': stormcomb, 'prism_gate': prism_gate, 'skyroot': skyroot, 'rime_crown': rime_crown}
ORDER = ('dawnneedle', 'emberbloom', 'hollow_tusk', 'stormcomb', 'prism_gate', 'skyroot', 'rime_crown')
# the colours the game gives them (LookLandmarks.Crystal), for the pictures only
# The colours LookLandmarks gives each one (mirror of LookLandmarks.Looks; used only by the proof pictures here):
# body, deep, light of the core at night, light through thin edges, core height and reach (shares of the height)
LOOK = {'dawnneedle': ((.10, .26, .66), (.02, .05, .16), (.25, .55, 1.0), (.55, .75, 1.), .62, .42),
        'emberbloom': ((.62, .10, .04), (.10, .01, .01), (1.0, .32, .06), (1., .50, .20), .30, .40),
        'hollow_tusk': ((.30, .10, .52), (.03, .01, .08), (.62, .18, 1.0), (.80, .45, 1.), .50, .45),
        'stormcomb': ((.06, .42, .44), (.01, .07, .10), (.12, .85, .90), (.50, 1., .95), .40, .45),
        'prism_gate': ((.20, .22, .70), (.04, .04, .18), (.45, .50, 1.0), (.70, .75, 1.), .50, .50),
        'skyroot': ((.70, .36, .05), (.12, .04, .01), (1.0, .55, .08), (1., .75, .30), .72, .35),
        'rime_crown': ((.34, .62, .78), (.04, .10, .18), (.45, .85, 1.0), (.80, .95, 1.), .45, .50)}
ROCK = {'dawnneedle': (.34, .33, .33), 'emberbloom': (.36, .31, .27), 'hollow_tusk': (.40, .24, .18), 'stormcomb': (.44, .38, .30), 'prism_gate': (.33, .33, .37), 'skyroot': (.36, .33, .28), 'rime_crown': (.50, .53, .58)}
CRUST = 12.     # metres of rock crust and dust up the crystal (LookLandmark.shader _Crust)


def build(name, bake=True):
    H = SPEC[name][0]; res = []
    for lod in (0, 1):
        b = B(lod, sum(map(ord, name))); MAKE[name](b); V, T, C, sm, sl, U = b.arrays()
        e = np.cross(V[T[:, 1]] - V[T[:, 0]], V[T[:, 2]] - V[T[:, 0]]); ok = np.linalg.norm(e, axis=1) > 1e-7; T, sm, sl = T[ok], sm[ok], sl[ok]
        N, fn = kitlib._corner(V, T, sm); Cc = C[T].copy(); arcs = Cc[..., 3] < .7
        if bake:
            ao, _ = kitlib.bake(V, T, N, H * .10, 20 if lod == 0 else 12, True)
            Cc[..., 0] = np.where(arcs, 1., .30 + .70 * ao)
        # the lower a crystal face stands, the more of the rock's shade it keeps
        Cc[..., 0] *= np.where(sl[:, None] == 0, np.clip(.72 + .28 * V[T][..., 2] / (H * .35), .72, 1.), 1.)
        res.append((V / H, T, N, Cc, sl, b.slots, U))
    return res


def check(name, res):
    """numbers of one landmark and its outline, to compare the seven"""
    H = SPEC[name][0]; out = []
    for V, T, N, C, sl, names, uv in res:
        out.append('%d (%d crystal, %d rock)' % (len(T), (sl == 0).sum(), (sl == 1).sum()))
    V = res[0][0] * H; print('LANDMARK', name, 'tris', ' / '.join(out), 'lo', V.min(0).round(1), 'hi', V.max(0).round(1), flush=True)


# ---------------------------------------------------------------- pictures

def aces(x):
    return np.clip(x * (2.51 * x + .03) / (x * (2.43 * x + .59) + .14), 0, 1)

def mesh_of(name, res, lod, mode, at=(0, 0, 0), yaw=0., eye=None):
    """mode black: the outline. day or night: LookLandmark.shader worked out per facet in numpy for one eye point (body
    tone per facet, crust, bevel, sun or moon, sky in the gloss, light of the core, edges and tips). The growth lines and
    the inner fractures are drawn per pixel in the game and are NOT in these pictures."""
    V, T, N, C, sl, names, uv = res[lod]; H = SPEC[name][0]; c, s = math.cos(yaw), math.sin(yaw)
    P = V * H; P = np.stack([P[:, 0] * c - P[:, 1] * s, P[:, 0] * s + P[:, 1] * c, P[:, 2]], 1) + np.asarray(at, float)
    me = bpy.data.meshes.new(name); me.from_pydata(P.tolist(), [], T.tolist()); me.update()
    col = np.ones((len(T) * 3, 4)); cc = C.reshape(-1, 4); cry = np.repeat(sl == 0, 3)
    if mode == 'black': col[:, :3] = 0
    else:
        night = 1. if mode == 'night' else 0.; body, deep, glow, rim, ch, cr = [np.array(x, float) for x in LOOK[name]]; rock = np.array(ROCK[name])
        Q = P[T]; fn = np.cross(Q[:, 1] - Q[:, 0], Q[:, 2] - Q[:, 0]); fn /= np.linalg.norm(fn, axis=1, keepdims=True) + 1e-12; n = np.repeat(fn, 3, 0); pos = Q.reshape(-1, 3)
        e = np.array([0, -3000., 0]) if eye is None else np.asarray(eye, float); v = e - pos; v /= np.linalg.norm(v, axis=1, keepdims=True); nv = np.clip((n * v).sum(1), 0, 1)
        z = pos[:, 2] - at[2]; up = np.clip(z / H, 0, 1); shade = cc[:, 0]; edge = np.clip((cc[:, 1] - .56) * 2.6, 0, 1); idn = cc[:, 2]; tip = np.clip(cc[:, 3] * 4 - 3, 0, 1)
        tone = np.clip(.50 + (idn - .5) * .55 + tip * .35 - .12, 0, 1)[:, None]; a = (deep + (body - deep) * tone) * (.70 + .45 * tip)[:, None] * (.50 + .50 * shade)[:, None] * (1 - .65 * night)
        crust = np.clip(1.15 - (z + (idn - .5) * 6) / CRUST, 0, 1); crust = np.clip((crust - .15) / .6, 0, 1); crust = crust * crust * (3 - 2 * crust) * (1 - tip)
        a = a + (rock * .9 - a) * (crust * .9)[:, None]; a = np.clip(a + (edge * (1 - crust))[:, None] * body * .55, 0, 1)
        if night: sun = unit(np.array([-.45, -.25, .55])); sc_ = np.array([.20, .25, .40]); amb = np.array([.07, .09, .15]); sky = np.array([.05, .06, .12])
        else: sun = unit(np.array([-.55, -.45, .60])); sc_ = np.array([3.0, 2.8, 2.5]); amb = np.array([.45, .55, .75]); sky = np.array([.9, 1.2, 1.7])
        ndl = np.clip((n * sun).sum(1), 0, 1); occ = (.50 + .50 * shade)
        fres = .04 + .96 * (1 - nv) ** 5; smooth = .62 + (.22 - .62) * crust
        lit = a * (sc_ * (ndl * np.clip(shade * 1.6 - .3, 0, 1))[:, None] + amb * (occ * (.55 + .45 * n[:, 2]))[:, None]) + sky * (fres * smooth * smooth * occ)[:, None] * .7
        back = np.clip((v * -unit(sun + fn.repeat(3, 0) * .35 if False else sun)).sum(1), 0, 1) ** 3; thin = np.clip(edge * .6 + tip * .5 + (1 - nv) ** 3 * .5, 0, 1) * (1 - crust)
        through = np.minimum(rim * sc_ * ((.10 + .55 * back) * thin * (.6 + .4 * shade))[:, None], .9)
        hh = (up - ch) / cr; band = np.exp(-hh * hh); cleft = np.clip((.58 - shade) * 3.0, 0, 1); core = band * (cleft * (.45 + .55 * nv) * 1.05 + nv ** 3 * .14 * .8)
        inner = (core + (edge * .20 + tip * tip * .34) * (.30 + .70 * nv)) * (1 - crust) * np.clip(up / .30, 0, 1) ** 2 * (.10 + .90 * night)
        em = np.minimum(glow * inner[:, None], 1.5) + through
        crs = lit + em; arc = cc[:, 3] < .7; crs[arc] = (.5, 1.4, 1.5)
        rk = rock * (.35 + .65 * cc[:, :1]); rk = rk * (sc_ * ndl[:, None] * cc[:, :1] + amb * (.55 + .45 * n[:, 2:3]) * cc[:, :1])
        col[:, :3] = aces(np.where(cry[:, None], crs, rk) * (1.5 if night else .62))
    a = me.color_attributes.new('Col', 'FLOAT_COLOR', 'CORNER'); a.data.foreach_set('color', col.astype(np.float32).ravel())
    o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o); return o

def scene(mode, sky):
    sc = bpy.context.scene
    for o in list(sc.objects): bpy.data.objects.remove(o)
    sc.render.engine = 'BLENDER_WORKBENCH'; sh = sc.display.shading; sh.color_type = 'VERTEX'; sh.light = 'FLAT'
    sh.show_shadows = False; sh.show_cavity = False; sh.show_specular_highlight = False; sc.view_settings.view_transform = 'Standard'
    if sc.world is None: sc.world = bpy.data.worlds.new('w')
    sc.world.color = sky; sc.render.film_transparent = False
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.clip_end = 6000; return sc, cam

def ground(colour, size=4000.):
    me = bpy.data.meshes.new('ground'); me.from_pydata([(-size, -size, 0), (size, -size, 0), (size, size, 0), (-size, size, 0)], [], [(0, 1, 2, 3)])
    a = me.color_attributes.new('Col', 'FLOAT_COLOR', 'CORNER'); a.data.foreach_set('color', np.tile(list(colour) + [1], 4).astype(np.float32))
    o = bpy.data.objects.new('ground', me); bpy.context.scene.collection.objects.link(o)

def hero(at):
    """a man of 1.8 m for scale"""
    x, y = at; me = bpy.data.meshes.new('hero'); w = .25
    V = [(x - w, y - w, 0), (x + w, y - w, 0), (x + w, y + w, 0), (x - w, y + w, 0), (x - w, y - w, 1.8), (x + w, y - w, 1.8), (x + w, y + w, 1.8), (x - w, y + w, 1.8)]
    me.from_pydata(V, [], [(0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7), (4, 5, 6, 7)]); a = me.color_attributes.new('Col', 'FLOAT_COLOR', 'CORNER'); a.data.foreach_set('color', np.tile([.9, .1, .1, 1.], 20).astype(np.float32))
    o = bpy.data.objects.new('hero', me); bpy.context.scene.collection.objects.link(o)

def sheet_far(all_res, folder, mode, lod=1, file='sheet_800m'):
    """every landmark as the game shows it from 800 m at 1920 x 1080 and 55 degrees (one pixel = 0.77 m), four sides each"""
    px = 2 * 800 * math.tan(math.radians(27.5)) / 1080.; sky = (1, 1, 1) if mode == 'black' else (.50, .66, .88)
    sc, cam = scene(mode, sky); gap = 200.; row = 170.; yaws = (0, 45, 90, 135)
    for i, n in enumerate(ORDER):
        for j, y in enumerate(yaws): mesh_of(n, all_res[n], lod, mode, (i * gap, j * 600., -j * row), math.radians(y))
    cam.data.type = 'ORTHO'; W = gap * 7; Hh = row * len(yaws); sc.render.resolution_x = int(W / px); sc.render.resolution_y = int(Hh / px); cam.data.ortho_scale = W
    cam.location = (gap * 3, -3000, -Hh / 2 + row - 12); cam.rotation_euler = (math.pi / 2, 0, 0)
    sc.render.filepath = os.path.join(folder, file + ('_outline' if mode == 'black' else '') + '.png'); bpy.ops.render.render(write_still=True)

def look_at(cam, eye, to):
    cam.location = eye; look = np.asarray(to, float) - np.asarray(eye, float); cam.rotation_euler = __import__('mathutils').Vector(-look).to_track_quat('Z', 'Y').to_euler()

def shot(name, res, mode, eye, to, size, lod=0, man=None):
    """one picture as numpy (rows from the top), with the night light laid over it the way LookLandmarkGlow does"""
    W, Hp = size; H, rx, ry = SPEC[name]; out = []
    for m in (mode, 'black'):
        sky = (1, 1, 1) if m == 'black' else (.016, .022, .05) if m == 'night' else (.42, .60, .86)
        sc, cam = scene(m, sky); cam.data.type = 'PERSP'; cam.data.sensor_fit = 'VERTICAL'; cam.data.angle = math.radians(55); look_at(cam, eye, to)
        ground((1, 1, 1) if m == 'black' else (.016, .018, .028) if m == 'night' else (.50, .40, .28))
        if m != 'black' and man is not None: hero(man)
        mesh_of(name, res, lod, m, eye=eye); sc.render.resolution_x = W; sc.render.resolution_y = Hp; sc.render.resolution_percentage = 100
        f = os.path.join(bpy.app.tempdir, 'lm_shot.png'); sc.render.filepath = f; bpy.ops.render.render(write_still=True)
        im = bpy.data.images.load(f); px = np.array(im.pixels[:], np.float32).reshape(Hp, W, 4)[::-1, :, :3]; bpy.data.images.remove(im); out.append(px)
    img, mask = out[0].astype(float), (out[1].mean(2) < .5).astype(float)
    if mode == 'night':
        img = img ** 2.2; glow = np.array(LOOK[name][2]); e = np.asarray(eye, float); f = unit(np.asarray(to, float) - e); r = unit(np.cross(f, (0, 0, 1))); u = np.cross(r, f)
        t = math.tan(math.radians(27.5)); ys, xs = np.mgrid[0:Hp, 0:W]; d = f + r[:, None, None].T.reshape(1, 1, 3) * 0
        d = f[None, None] + r[None, None] * ((xs + .5) / W * 2 - 1)[..., None] * t * W / Hp + u[None, None] * (1 - (ys + .5) / Hp * 2)[..., None] * t
        # the pool: a soft round light on the ground and a low haze standing in it
        R = (max(rx, ry) + 4) * 2.6; tg = np.where(d[..., 2] < -1e-4, -(e[2] - .3) / np.minimum(d[..., 2], -1e-4), 1e9); g = e[None, None] + d * tg[..., None]
        q = np.clip(1 - np.hypot(g[..., 0], g[..., 1]) / R, 0, 1); a = q * q * (3 - 2 * q) * .32 * (1 - mask)
        # the plane through the middle that faces the eye: haze at the foot and the beam out of the tip
        nrm = unit(np.array([e[0], e[1], 0.])); tp = (-(e @ nrm)) / np.minimum((d @ nrm), -1e-6); hp = e[None, None] + d * tp[..., None]; side = hp @ np.array([-nrm[1], nrm[0], 0]); zz = hp[..., 2]
        q = np.clip(1 - np.hypot(side / (R * 1.05), (zz - H * .26) / (H * .26)), 0, 1); a2 = q * q * (3 - 2 * q) * .30 * (1 - .6 * mask)
        z0, z1 = H * .80, H + 320.; k = np.clip((zz - z0) / (z1 - z0), 0, 1); wide = 7 + 26 * k; along = np.interp(k, [0, .07, .16, .4, 1.], [0, .50, .42, .16, 0.])
        q = np.clip(1 - np.abs(side) / wide, 0, 1); a3 = q * q * (3 - 2 * q) * along * (1 - .5 * mask) * (zz > z0)
        for al in (a, a2, a3): img = img * (1 - al * .45)[..., None] + np.minimum(glow * 1.0 * al[..., None], 1.2) * .5
        img = np.clip(img, 0, 1) ** (1 / 2.2)
    return np.clip(img, 0, 1)

def save(arr, path):
    Hh, W = arr.shape[:2]; im = bpy.data.images.new('out', W, Hh); px = np.ones((Hh, W, 4), np.float32); px[..., :3] = arr[::-1]; im.pixels.foreach_set(px.ravel())
    im.filepath_raw = path; im.file_format = 'PNG'; im.save(); bpy.data.images.remove(im)

def sheet_proof(all_res, folder, names):
    """day and night side by side: each landmark from 2.1 times its height away at eye height (what the game's sight pictures
    show), and from 45 m outside its foot"""
    rows = []; rows2 = []
    for n in names:
        H, rx, ry = SPEC[n]; d = H * 2.1; eye = (d * .34, -d * .94, 1.7); to = (0, 0, H * .50)
        rows.append(np.concatenate([shot(n, all_res[n], m, eye, to, (800, 450)) for m in ('day', 'night')], 1))
        d = 45 + ry; eye = (d * .5, -d, 1.7); to = (0, 0, H * .22)
        rows2.append(np.concatenate([shot(n, all_res[n], m, eye, to, (800, 450), man=(rx * .5, -ry - 8)) for m in ('day', 'night')], 1))
    for k in range(0, len(names), 4): save(np.concatenate(rows[k:k + 4], 0), os.path.join(folder, 'proof_far_%d.png' % (k // 4 + 1)))
    for k in range(0, len(names), 4): save(np.concatenate(rows2[k:k + 4], 0), os.path.join(folder, 'proof_near_%d.png' % (k // 4 + 1)))


if __name__ == '__main__':
    a = sys.argv[sys.argv.index('--') + 1:]; out, pv = a[0], a[1]; flags = [x for x in a[2:] if x.startswith('+')]; names = [x for x in a[2:] if not x.startswith('+')] or list(ORDER)
    all_res = {}
    for n in names:
        res = build(n, '+nobake' not in flags); all_res[n] = res; check(n, res)
        if out != '-':
            os.makedirs(out, exist_ok=True); p = os.path.join(out, 'landmark_' + n + '.bytes'); kitlib.write(p, res); print('KIT landmark_' + n, 'kb', round(os.path.getsize(p) / 1024., 1), flush=True)
    if pv != '-' and '+proof' in flags:
        os.makedirs(pv, exist_ok=True); sheet_proof(all_res, pv, names)
    if pv != '-' and '+sheets' in flags and len(all_res) == 7:
        os.makedirs(pv, exist_ok=True); sheet_far(all_res, pv, 'day'); sheet_far(all_res, pv, 'black')
