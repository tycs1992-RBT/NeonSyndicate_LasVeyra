"""The seven giant crystal landmarks, one for every land: Dawnneedle, Emberbloom, Hollow Tusk, Stormcomb, Prism Gate,
Skyroot and Rime Crown. Run inside Blender:
  blender -b --factory-startup -t 4 -P kit_landmarks.py -- <Resources/Look/Kit> <picture folder or -> [name ...] [+nobake] [+sheets]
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
SPEC = {'dawnneedle': (140., 16., 16.), 'emberbloom': (90., 17., 17.), 'hollow_tusk': (120., 36., 14.), 'stormcomb': (110., 15., 12.),
        'prism_gate': (100., 24., 12.), 'skyroot': (100., 13., 13.), 'rime_crown': (130., 36., 36.)}
SINK = 3.0      # the rock goes this far under the ground, so uneven ground never shows its lower rim
EDGE = 0.55     # width of the bright bevel on a facet, metres


def unit(v):
    v = np.asarray(v, float); return v / max(np.linalg.norm(v), 1e-9)


class B:
    """One level of detail of one landmark."""
    def __init__(s, lod, seed):
        s.lod = lod; s.g = np.random.default_rng(seed); s.V = []; s.T = []; s.C = []; s.sm = []; s.sl = []; s.n = 0; s.slots = ['crystal', 'rock']

    def add(s, V, T, g, a, rnd, slot, smooth=False, arc=False):
        V = np.asarray(V, float); T = np.asarray(T, int); n = len(V)
        if slot == 'crystal' and not arc: a = .75 + .25 * np.clip(a, 0, 1)
        C = np.stack([np.ones(n), np.broadcast_to(g, (n,)), np.broadcast_to(rnd, (n,)), np.broadcast_to(a, (n,))], 1)
        s.V.append(V); s.T.append(T + s.n); s.C.append(C); s.sm.append(np.full(len(T), smooth)); s.sl.append(np.full(len(T), s.slots.index(slot))); s.n += n

    def facet(s, P, a, rnd, inside, slot='crystal'):
        """a flat face of 3 or 4 corners, turned away from the point `inside`; near crystal faces get a bright bevel"""
        P = np.asarray(P, float); a = np.broadcast_to(np.asarray(a, float), (len(P),)).copy(); k = len(P); c = P.mean(0)
        if np.cross(P[1] - P[0], P[2] - P[0]) @ (c - inside) < 0: P = P[::-1]; a = a[::-1]
        fan = [(0, j, j + 1) for j in range(1, k - 1)]
        if s.lod == 0 and slot == 'crystal':
            size = np.linalg.norm(P - c, axis=1).mean(); f = 1 - min(.40, max(.07, EDGE / max(size, 1e-6)))
            Q = c + (P - c) * f; qa = a.mean() + (a - a.mean()) * f; T = []
            for j in range(k):
                m = (j + 1) % k; T += [(j, m, k + m), (j, k + m, k + j)]
            T += [(k + x, k + y, k + z) for x, y, z in fan]
            s.add(np.concatenate([P, Q]), T, np.concatenate([np.ones(k), np.full(k, .40)]), np.concatenate([a, qa]), rnd, slot)
        else:
            s.add(P, fan, .78 if slot == 'crystal' else .5, a, rnd, slot)

    def spar(s, path, rad, sides=6, wide=1., thin=1., rot=0., a0=.1, a1=1., tip=2.2, root=None, hint=(0, 1, 0), slot='crystal', keep=1, rnd=None):
        """a crystal that follows a path: flat sides, a pointed tip (tip = its length in radii, or a point), and a second point
        at the root when root is given. wide and thin stretch the cut along the hint direction and across it."""
        if s.lod > keep: return
        P = np.asarray(path, float); n = len(P); rad = np.broadcast_to(np.asarray(rad, float), (n,)).copy()
        if s.lod == 1:
            if n > 4: idx = sorted(set([0, n - 1] + list(range(2, n - 1, 2)))); P = P[idx]; rad = rad[idx]; n = len(P)
        T = np.gradient(P, axis=0); T /= np.linalg.norm(T, axis=1, keepdims=True) + 1e-9
        L = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))]); L = L / max(L[-1], 1e-9)
        h = np.array(hint, float); r0 = s.g.random() if rnd is None else rnd; an = rot + np.arange(sides) * 2 * math.pi / sides; R = []
        for i in range(n):
            A = h - T[i] * (h @ T[i])
            if np.linalg.norm(A) < 1e-3: A = np.array([1., 0, 0]) - T[i] * T[i][0]
            A = unit(A); Bn = np.cross(T[i], A)
            R.append(P[i] + rad[i] * (np.cos(an)[:, None] * A * wide + np.sin(an)[:, None] * Bn * thin))
        al = a0 + (a1 - a0) * L
        for i in range(n - 1):
            mid = (P[i] + P[i + 1]) / 2
            for j in range(sides):
                m = (j + 1) % sides
                s.facet([R[i][j], R[i][m], R[i + 1][m], R[i + 1][j]], [al[i], al[i], al[i + 1], al[i + 1]], (r0 + j * .137 + i * .051) % 1, mid, slot)
        ap = np.asarray(tip, float) if np.ndim(tip) else P[-1] + T[-1] * rad[-1] * tip
        for j in range(sides):
            m = (j + 1) % sides; s.facet([R[-1][j], R[-1][m], ap], [al[-1], al[-1], a1], (r0 + j * .137 + .5) % 1, P[-1], slot)
        if root is not None:
            ap = np.asarray(root, float) if np.ndim(root) else P[0] - T[0] * rad[0] * root
            for j in range(sides):
                m = (j + 1) % sides; s.facet([R[0][j], R[0][m], ap], [al[0], al[0], a0], (r0 + j * .137 + .8) % 1, P[0], slot)

    def shard(s, c, d, length, r, sides=5, wide=1., thin=1., a0=.35, a1=1., hint=(0, 1, 0), keep=1, slot='crystal'):
        """a loose crystal with a point at both ends"""
        c = np.asarray(c, float); d = unit(d)
        s.spar([c - d * length * .28, c + d * length * .22], [r, r * .9], sides, wide, thin, s.g.uniform(0, 6.3), a0, a1, tip=c + d * length * .5, root=c - d * length * .5, hint=hint, keep=keep, slot=slot)

    def cluster(s, cx, cy, rx, ry, n, h0, h1, z=1.5, lean=.55, r=.11, start=0.):
        """young crystals round the foot, leaning away from the middle"""
        for i in range(n):
            a = start + i * 2 * math.pi / n + s.g.uniform(-.25, .25); k = s.g.uniform(.72, 1.02); p = np.array([cx + math.cos(a) * rx * k, cy + math.sin(a) * ry * k, z])
            h = s.g.uniform(h0, h1); d = unit([math.cos(a) * lean * s.g.uniform(.5, 1.3), math.sin(a) * lean * s.g.uniform(.5, 1.3), 1.])
            s.spar([p - d * 3., p + d * h * .55, p + d * h * .8], [h * r, h * r * .92, h * r * .8], 5 if i % 2 else 6, rot=s.g.uniform(0, 6.3), a0=.0, a1=.8, tip=p + d * h, keep=0 if i % 3 else 1)

    def foot(s, rx, ry, top, lobes=5, cx=0., cy=0., nA=30):
        """the dark broken rock the landmark grows from: wider under the ground, with roots that run outwards"""
        nA = nA if s.lod == 0 else max(8, nA // 2 - 1); lv = [(-SINK, 1.20), (-.5, 1.06), (.30 * top, .84), (.62 * top, .62), (.86 * top, .40), (top, .16)] if s.lod == 0 else [(-SINK, 1.2), (.30 * top, .84), (.86 * top, .40), (top, .16)]
        A = np.arange(nA) * 2 * math.pi / nA; ph = s.g.uniform(0, 6.3); V = []
        for k, (z, m) in enumerate(lv):
            low = 1 - k / (len(lv) - 1.)
            for a in A:
                lobe = (.5 + .5 * math.cos(a * lobes + ph)) ** 2
                V.append([math.cos(a) * rx * m * (1 + .26 * lobe * low), math.sin(a) * ry * m * (1 + .26 * lobe * low), z])
        V = np.array(V); nz = fbm(V * [1, 1, 2.] + 31.7, .11, 3, 7); d = V.copy(); d[:, 2] = 0; d /= np.linalg.norm(d, axis=1, keepdims=True) + 1e-9
        V = V + d * (nz * .16 * max(rx, ry))[:, None]; V[:, 2] += np.where(V[:, 2] > 0, nz * top * .16, 0); V[:, 0] += cx; V[:, 1] += cy
        F = []
        for k in range(len(lv) - 1):
            for j in range(nA):
                m = (j + 1) % nA; q = (k * nA + j, k * nA + m, (k + 1) * nA + m, (k + 1) * nA + j); F += [(q[0], q[1], q[2]), (q[0], q[2], q[3])]
        c = len(V); V = np.concatenate([V, [[cx, cy, top * 1.04]]]); o = (len(lv) - 1) * nA
        F += [(o + j, o + (j + 1) % nA, c) for j in range(nA)]
        s.add(V, F, .5, 1., .5, 'rock', True)

    def boulders(s, rx, ry, n, r0=1.6, r1=3.6):
        if s.lod > 0: return
        for i in range(n):
            a = s.g.uniform(0, 6.3); k = s.g.uniform(1.0, 1.28); r = s.g.uniform(r0, r1)
            s.lump([math.cos(a) * rx * k, math.sin(a) * ry * k, -.3 * r], [r, r * s.g.uniform(.7, 1.), r * s.g.uniform(.9, 1.5)])

    def lump(s, c, size, slot='rock', a=1.):
        """a broken stone"""
        P = np.array([(1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0, 0, 1), (0, 0, -1)], float); F = [(0, 2, 4), (2, 1, 4), (1, 3, 4), (3, 0, 4), (2, 0, 5), (1, 2, 5), (3, 1, 5), (0, 3, 5)]
        V = list(P); T = []; mid = {}
        def m(i, j):
            key = (min(i, j), max(i, j))
            if key not in mid: mid[key] = len(V); V.append(unit(V[i] + V[j]))
            return mid[key]
        for x, y, z in F:
            p, q, r = m(x, y), m(y, z), m(z, x); T += [(x, p, r), (p, y, q), (r, q, z), (p, q, r)]
        V = np.array(V); V = V * (1 + .30 * (s.g.random(len(V)) - .5))[:, None] * np.asarray(size, float) + np.asarray(c, float)
        if slot == 'rock': s.add(V, T, .5, 1., s.g.random(), 'rock', True)
        else:
            for t in T: s.facet(V[list(t)], a, s.g.random(), np.asarray(c, float), slot)

    def arc(s, p, q, wild, rad, group):
        """one lightning arc between two tips (the crystal shader lets each of the three sets flash in turn)"""
        n = 9 if s.lod == 0 else 6; p = np.asarray(p, float); q = np.asarray(q, float); P = p + (q - p) * np.linspace(0, 1, n)[:, None]
        P[1:-1] += s.g.normal(0, wild, (n - 2, 3)); P[1:-1, 2] += wild * 1.2 * np.sin(np.linspace(0, math.pi, n)[1:-1])
        T = np.gradient(P, axis=0); T /= np.linalg.norm(T, axis=1, keepdims=True) + 1e-9; V = []
        for i in range(n):
            A = unit(np.cross(T[i], (0, 1, .3))); Bn = np.cross(T[i], A); r = rad * (.35 if i in (0, n - 1) else 1.)
            V += [P[i] + r * (math.cos(t) * A + math.sin(t) * Bn) for t in (0, 2.094, 4.189)]
        F = []
        for i in range(n - 1):
            for j in range(3):
                m = (j + 1) % 3; F += [(i * 3 + j, i * 3 + m, (i + 1) * 3 + m), (i * 3 + j, (i + 1) * 3 + m, (i + 1) * 3 + j)]
        s.add(V, F, .5, (.1, .3, .5)[group % 3], s.g.random(), 'crystal', True, True)

    def arrays(s):
        return np.concatenate(s.V), np.concatenate(s.T), np.concatenate(s.C), np.concatenate(s.sm), np.concatenate(s.sl)


# ---------------------------------------------------------------- the seven

def dawnneedle(b):
    """Core, Glass, 140 m: one needle with a split tip and a halo of six loose shards"""
    g = b.g; b.foot(16, 16, 11, 6); b.boulders(16, 16, 7)
    z = np.array([4., 24, 48, 72, 92, 106]); sway = np.stack([1.2 * np.sin(z * .03), .8 * np.cos(z * .025) - .8, z], 1)
    b.spar(sway, [7.4, 7.0, 6.4, 5.8, 5.4, 5.8], 6, rot=.3, a0=.0, a1=.55, tip=sway[-1] + [0, 0, 5.])
    top = sway[-1]
    b.spar([top + [1.2, 0, -8], top + [4.2, .6, 12], top + [6.4, 1., 24]], [3.9, 3.3, 2.2], 5, rot=.2, a0=.5, a1=1., tip=top + [8.0, 1.2, 34.])
    b.spar([top + [-1.4, 0, -8], top + [-4.4, -.6, 8], top + [-6.6, -1., 15]], [3.5, 2.9, 1.9], 5, rot=1.1, a0=.5, a1=1., tip=top + [-8.6, -1.4, 23.])
    for i in range(5):   # buttress crystals that lean on the shaft
        a = i * 1.257 + .4; h = (58, 34, 46, 26, 40)[i]; d = np.array([math.cos(a), math.sin(a), 0]); p = d * 9.5 + [0, 0, 3]
        b.spar([p, p * [.62, .62, 0] + [0, 0, h * .6], p * [.42, .42, 0] + [0, 0, h * .85]], [4.2, 3.6, 2.6], 6 if i % 2 else 5, rot=a, a0=.0, a1=.8, tip=p * [.34, .34, 0] + [0, 0, h])
    for i in range(6):   # the halo
        a = i * 1.047 + .5; R = 21 + 3 * (i % 2); zz = 92 + (6, -5, 2, -8, 9, -2)[i]; L = (17, 13, 19, 12, 16, 14)[i]
        b.shard([math.cos(a) * R, math.sin(a) * R, zz], [math.cos(a) * .22, math.sin(a) * .22, 1.], L, 2.3, 5, a0=.45)
    b.cluster(0, 0, 14, 14, 9, 7, 17, lean=.75)

def emberbloom(b):
    """Mirage Strip, Ember, 90 m: an open flower of seven curved petals round a low heart"""
    g = b.g; b.foot(17, 17, 9, 7); b.boulders(17, 17, 6)
    for i in range(7):
        a = i * 2 * math.pi / 7 + .2; k = (1., .86, .93, .80, .97, .84, .90)[i]; d = np.array([math.cos(a), math.sin(a), 0]); t = np.array([-d[1], d[0], 0])
        u = np.linspace(0, 1, 8); r = 5.5 + 37 * np.sin(u * 1.85) * k ** .5; z = 4 + 84 * k * u ** 1.55
        P = d * r[:, None] + np.array([0, 0, 1.]) * z[:, None]; w = (2.4 + 8.2 * np.sin(math.pi * u ** .75))[:-1]
        b.spar(P[:-1], w, 6, wide=1., thin=.30, rot=0., a0=.0, a1=.85, tip=P[-1], hint=t)
    for i in range(5):   # the heart: stout crystals in the bowl
        a = i * 1.257 + .9; h = (30, 22, 26, 18, 24)[i]; d = unit([math.cos(a) * .35, math.sin(a) * .35, 1.]); p = np.array([math.cos(a) * 3.5, math.sin(a) * 3.5, 5.])
        b.spar([p, p + d * h * .7], [h * .15, h * .13], 6, rot=a, a0=.2, a1=1., tip=p + d * h)
    b.cluster(0, 0, 15, 15, 8, 6, 14, lean=.9)

def hollow_tusk(b):
    """Redspire Badlands, Void, 120 m: two horns bent to each other, rubble hanging in the gap"""
    g = b.g; b.foot(36, 14, 12, 4); b.boulders(36, 14, 9, 2., 4.5)
    tips = []
    for sd, tall, base in ((-1, 118., 27.), (1, 103., 25.)):
        u = np.linspace(0, 1, 11); x = sd * (base + 17 * np.sin(math.pi * u * .92) - (base - 4.5) * u ** 2.0); z = 3 + (tall - 3) * np.sin(u * math.pi / 2) ** .92
        P = np.stack([x, sd * -3.5 * u, z], 1); r = 11.5 * (1 - u) ** .62 + .9
        b.spar(P[:-1], r[:-1], 6, wide=1., thin=.78, rot=.5, a0=.0, a1=.7, tip=P[-1], hint=(0, 1, 0)); tips.append(P[-1])
        for i in range(5):   # thorns on the back of the horn
            j = 1 + i * 2; p = P[j]; out = unit([sd * 1., .25 * (-1) ** i, .75]); h = (15, 13, 11, 8, 6)[i]
            b.spar([p, p + out * h * .6], [h * .17, h * .13], 5, rot=i, a0=.2, a1=.9, tip=p + out * h, keep=0 if i % 2 else 1)
    for i in range(11):   # what hangs in the gap
        p = np.array([g.uniform(-11, 11), g.uniform(-3, 3), g.uniform(44, 96)]); r = g.uniform(1.6, 4.2)
        if i % 3 == 0: b.shard(p, [g.uniform(-.4, .4), g.uniform(-.3, .3), 1.], r * 3.4, r * .55, 5, a0=.3)
        elif b.lod == 0 or i % 2: b.lump(p, [r, r * .8, r * g.uniform(.8, 1.4)], 'crystal', .78)
    b.cluster(-24, 0, 12, 11, 6, 6, 15, lean=.8); b.cluster(24, 0, 12, 11, 6, 6, 15, lean=.8, start=1.)

def stormcomb(b):
    """Whispering Dune Sea, Storm, 110 m: a leaning fan of thin spines"""
    g = b.g; b.foot(15, 12, 9, 6); b.boulders(15, 12, 6)
    lean = math.radians(15); n = 9; tips = []
    for i in range(n):
        f = i / (n - 1.) * 2 - 1; th = lean + math.radians(41) * f; L = (.62, .80, .93, 1.0, .88, .97, .78, .86, .58)[i] * 107
        d = unit([math.sin(th), .10 * math.sin(i * 2.3), math.cos(th)]); p = np.array([math.sin(th) * 5.5, 0, 4.])
        P = [p - d * 4, p + d * L * .3, p + d * L * .62, p + d * L * .84]; r0 = 3.3 if abs(f) < .6 else 2.7
        b.spar(P, [r0, r0 * .86, r0 * .66, r0 * .44], 5, rot=i * .7, a0=.0, a1=.9, tip=p + d * L); tips.append(p + d * L)
        side = unit(np.cross(d, (0, 1, 0)))
        for k in range(4):   # whorls of small crystals up the spine
            q = p + d * L * (.26 + .15 * k); o = unit(d * .75 + side * (1 if k % 2 else -1) * .8 + np.array([0, .5 * (-1) ** (k // 2), 0])); h = L * (.10 - .012 * k)
            b.spar([q, q + o * h * .6], [h * .15, h * .12], 4, rot=k, a0=.3, a1=1., tip=q + o * h, keep=0)
    for i in range(6): b.arc(tips[i + 1], tips[i + 2], 2.0, .30 if b.lod == 0 else .75, i)
    b.cluster(0, 0, 12, 10, 8, 6, 13, lean=.7)

def prism_gate(b):
    """Glasslight Barrens, Glass, 100 m: a ring standing on its edge"""
    g = b.g; b.foot(24, 12, 12, 4); b.boulders(24, 12, 8)
    cz, R, n = 50.5, 38.0, 16
    for i in range(n):
        a0 = -math.pi / 2 + i * 2 * math.pi / n; over = .62 if i % 2 else .50; r = (6.6, 5.6, 7.2, 6.0)[i % 4]; rr = R + (0, 1.6, -1.2, .8)[i % 4]
        A = a0 + np.linspace(0, 2 * math.pi / n, 3); P = np.stack([np.cos(A) * rr, np.full(3, (.9, -.9, .4, -.5)[i % 4]), cz + np.sin(A) * rr], 1)
        ae = A[-1] + over * 2 * math.pi / n; tip = np.array([math.cos(ae) * (rr + 4.5), P[0][1], cz + math.sin(ae) * (rr + 4.5)])
        b.spar(P, [r * .9, r, r * .82], 6, wide=1., thin=1.05, rot=.52, a0=.15 + .5 * (P[1][2] / 100.), a1=.35 + .6 * (P[1][2] / 100.), tip=tip, hint=(0, 1, 0))
    for i in range(7):   # shards that stand out from the crown of the ring
        a = math.radians((38, 62, 84, 101, 122, 147, 20)[i]); h = (7, 9, 8, 10, 8, 9, 6)[i]; d = np.array([math.cos(a), .12 * (-1) ** i, math.sin(a)]); p = np.array([math.cos(a) * (R + 3), 0, cz + math.sin(a) * (R + 3)])
        b.spar([p, p + d * h * .6], [h * .16, h * .13], 5, rot=i, a0=.5, a1=1., tip=p + d * h, keep=0 if i % 2 else 1)
    b.cluster(-15, 0, 9, 9, 6, 8, 20, lean=.6); b.cluster(15, 0, 9, 9, 6, 8, 20, lean=.6, start=.5)

def skyroot(b):
    """Saltbrush Steppe, Ember, 100 m: a thin trunk under a wide crown of slabs that drift apart"""
    g = b.g; b.foot(13, 13, 8, 5); b.boulders(13, 13, 6)
    z = np.array([3., 14, 26, 38, 50, 61]); P = np.stack([2.2 * np.sin(z * .05), 1.2 * np.sin(z * .04 + 1), z], 1)
    b.spar(P, [4.6, 3.9, 3.4, 3.1, 2.9, 3.3], 6, rot=.4, a0=.0, a1=.5, tip=P[-1] + [0, 0, 6.]); top = P[-1]
    for i in range(5):   # roots
        a = i * 1.257 + .2; d = np.array([math.cos(a), math.sin(a), 0])
        b.spar([d * 2 + [0, 0, 16], d * 8 + [0, 0, 8], d * 13 + [0, 0, 2.5]], [2.6, 2.3, 1.7], 5, rot=a, a0=.2, a1=.0, tip=d * 17 + [0, 0, -1.5], hint=(0, 0, 1))
    tiers = ((67, 5, 16, 36, 30, .16, .0), (80, 4, 10, 28, 25, .24, .7), (91, 3, 5, 17, 18, .34, .3))
    for zz, n, r0, r1, L, rise, ph in tiers:
        for i in range(n):
            a = ph + i * 2 * math.pi / n + g.uniform(-.2, .2); d = np.array([math.cos(a), math.sin(a), 0]); t = np.array([-d[1], d[0], 0]); k = g.uniform(.85, 1.1)
            c = top * [1, 1, 0] + d * (r0 + r1) * .5 * k + [0, 0, zz + g.uniform(-3, 3)]; ax = unit(d + np.array([0, 0, rise]))
            b.spar([c - ax * L * .25, c + ax * L * .2], [L * .30, L * .27], 6, wide=1., thin=.34, rot=0., a0=.35, a1=.95, tip=c + ax * L * .52 * k, root=c - ax * L * .5, hint=t)
    b.spar([top + [0, 0, 22], top + [.5, 0, 31]], [3.0, 2.4], 5, a0=.5, a1=1., tip=top + [1., 0, 39.], root=top + [0, 0, 15.])
    for i in range(9):   # splinters drifting off the crown
        a = g.uniform(0, 6.3); R = g.uniform(38, 47); zz = g.uniform(64, 96)
        b.shard([top[0] + math.cos(a) * R, top[1] + math.sin(a) * R, zz], [math.cos(a), math.sin(a), g.uniform(-.2, .5)], g.uniform(6, 11), g.uniform(1.4, 2.2), 4, wide=1., thin=.4, hint=(0, 0, 1), keep=0 if i % 2 else 1)
    b.cluster(0, 0, 11, 11, 6, 5, 11, lean=.9)

def rime_crown(b):
    """Rimewood, frosted Glass, 130 m: a crown of five blades round an empty middle"""
    g = b.g
    for i in range(5):   # a ring of rock: low mounds between the blades, the middle stays open ground
        a = math.pi / 2 + i * 2 * math.pi / 5 + math.pi / 5; b.foot(14, 9, 6, 3, math.cos(a) * 23, math.sin(a) * 23, 12)
    for i in range(5):
        a = math.pi / 2 + i * 2 * math.pi / 5; H = (130., 112., 121., 104., 117.)[i]; d = np.array([math.cos(a), math.sin(a), 0]); t = np.array([-d[1], d[0], 0])
        b.foot(12, 11, 10, 4, d[0] * 26, d[1] * 26, 14)
        u = np.linspace(0, 1, 8); r = 25 + 13 * np.sin(u * 2.2) ** 1.2 - 3.5 * u ** 3; z = 3 + (H - 3) * u
        P = d * r[:, None] + np.array([0, 0, 1.]) * z[:, None]; w = (6.4 * (1 - u) ** .55 + 1.5)[:-1]
        b.spar(P[:-1], w, 6, wide=1., thin=.34, rot=0., a0=.0, a1=.9, tip=P[-1], hint=t)
        for k in range(3):   # frost spikes on the outer side
            q = P[1 + k * 2]; o = unit(d * 1. + np.array([0, 0, .55]) + t * .3 * (-1) ** k); h = (13, 10, 7)[k]
            b.spar([q, q + o * h * .6], [h * .15, h * .12], 5, rot=k, a0=.4, a1=1., tip=q + o * h, keep=0)
    for i in range(15):   # the circlet between the blades
        a = math.pi / 2 + i * 2 * math.pi / 15 + .1; h = g.uniform(8, 17) if i % 3 else g.uniform(5, 8); d = np.array([math.cos(a), math.sin(a), 0]); p = d * 26. + [0, 0, 2.]
        up = unit(d * .22 + np.array([0, 0, 1.]))
        b.spar([p - up * 3, p + up * h * .6], [h * .14 + .9, h * .12 + .7], 5 if i % 2 else 6, rot=a, a0=.0, a1=.8, tip=p + up * h, keep=0 if i % 2 else 1)
    b.boulders(35, 35, 9)

MAKE = {'dawnneedle': dawnneedle, 'emberbloom': emberbloom, 'hollow_tusk': hollow_tusk, 'stormcomb': stormcomb, 'prism_gate': prism_gate, 'skyroot': skyroot, 'rime_crown': rime_crown}
ORDER = ('dawnneedle', 'emberbloom', 'hollow_tusk', 'stormcomb', 'prism_gate', 'skyroot', 'rime_crown')
# the colours the game gives them (LookLandmarks.Crystal), for the pictures only
BODY = {'dawnneedle': (.13, .34, .62), 'emberbloom': (.44, .04, .02), 'hollow_tusk': (.07, .03, .14), 'stormcomb': (.04, .40, .40), 'prism_gate': (.24, .26, .66), 'skyroot': (.52, .22, .03), 'rime_crown': (.16, .40, .56)}
ROCK = {'dawnneedle': (.34, .33, .33), 'emberbloom': (.36, .31, .27), 'hollow_tusk': (.40, .24, .18), 'stormcomb': (.44, .38, .30), 'prism_gate': (.33, .33, .37), 'skyroot': (.36, .33, .28), 'rime_crown': (.50, .53, .58)}


def build(name, bake=True):
    H = SPEC[name][0]; res = []
    for lod in (0, 1):
        b = B(lod, sum(map(ord, name))); MAKE[name](b); V, T, C, sm, sl = b.arrays()
        e = np.cross(V[T[:, 1]] - V[T[:, 0]], V[T[:, 2]] - V[T[:, 0]]); ok = np.linalg.norm(e, axis=1) > 1e-7; T, sm, sl = T[ok], sm[ok], sl[ok]
        N, fn = kitlib._corner(V, T, sm); Cc = C[T].copy(); arcs = Cc[..., 3] < .7
        if bake:
            ao, _ = kitlib.bake(V, T, N, H * .10, 20 if lod == 0 else 12, True)
            Cc[..., 0] = np.where(arcs, 1., .30 + .70 * ao)
        # the lower a crystal face stands, the more of the rock's shade it keeps
        Cc[..., 0] *= np.where(sl[:, None] == 0, np.clip(.72 + .28 * V[T][..., 2] / (H * .35), .72, 1.), 1.)
        res.append((V / H, T, N, Cc, sl, b.slots, np.zeros((len(V), 2))))
    return res


def check(name, res):
    """numbers of one landmark and its outline, to compare the seven"""
    H = SPEC[name][0]; out = []
    for V, T, N, C, sl, names, uv in res:
        out.append('%d (%d crystal, %d rock)' % (len(T), (sl == 0).sum(), (sl == 1).sum()))
    V = res[0][0] * H; print('LANDMARK', name, 'tris', ' / '.join(out), 'lo', V.min(0).round(1), 'hi', V.max(0).round(1), flush=True)


# ---------------------------------------------------------------- pictures

def mesh_of(name, res, lod, mode, at=(0, 0, 0), yaw=0.):
    V, T, N, C, sl, names, uv = res[lod]; H = SPEC[name][0]; c, s = math.cos(yaw), math.sin(yaw)
    P = V * H; P = np.stack([P[:, 0] * c - P[:, 1] * s, P[:, 0] * s + P[:, 1] * c, P[:, 2]], 1) + np.asarray(at, float)
    me = bpy.data.meshes.new(name); me.from_pydata(P.tolist(), [], T.tolist()); me.update()
    col = np.ones((len(T) * 3, 4)); cc = C.reshape(-1, 4); cry = np.repeat(sl == 0, 3)
    if mode == 'black': col[:, :3] = 0
    else:
        # a plain stand-in for LookCrystal by day: dark saturated body, brighter towards the tip, a bright bevel on the edges
        body = np.array(BODY[name]); rock = np.array(ROCK[name]); tip = np.clip(cc[:, 3] * 4 - 3, 0, 1) * .72 + np.clip(P[T].reshape(-1, 3)[:, 2] / H, 0, 1) * .28
        edge = np.clip((cc[:, 1] - .56) * 2.6, 0, 1); shade = .55 + .45 * cc[:, 0]
        k = (.55 + .9 * tip) * (.86 + .28 * cc[:, 2]); cr = (body[None] * k[:, None] + edge[:, None] * (.16 + body[None] * .9)) * shade[:, None]
        arc = cc[:, 3] < .7; cr[arc] = (.6, 1., 1.)
        col[:, :3] = np.where(cry[:, None], cr, rock[None] * (.35 + .65 * cc[:, :1]))
    a = me.color_attributes.new('Col', 'FLOAT_COLOR', 'CORNER'); a.data.foreach_set('color', col.astype(np.float32).ravel())
    o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o); return o

def scene(mode, sky):
    sc = bpy.context.scene
    for o in list(sc.objects): bpy.data.objects.remove(o)
    sc.render.engine = 'BLENDER_WORKBENCH'; sh = sc.display.shading; sh.color_type = 'VERTEX'; sh.light = 'FLAT' if mode == 'black' else 'STUDIO'
    sh.show_shadows = False; sh.show_cavity = False; sh.show_specular_highlight = mode != 'black'; sc.view_settings.view_transform = 'Standard'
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

def sheet_near(all_res, folder):
    """each landmark from 60 m outside its foot at eye height, as the player meets it"""
    for n in ORDER:
        sc, cam = scene('day', (.50, .66, .88)); H, rx, ry = SPEC[n]; ground((.55, .47, .36)); mesh_of(n, all_res[n], 0, 'day'); hero((rx * .2, -ry - 6))
        cam.data.type = 'PERSP'; cam.data.sensor_fit = 'VERTICAL'; cam.data.angle = math.radians(55); d = 60 + ry
        cam.location = (d * .35, -d, 1.7); look = np.array([0, 0, H * .36]) - np.array(cam.location)
        cam.rotation_euler = __import__('mathutils').Vector(-look).to_track_quat('Z', 'Y').to_euler()
        sc.render.resolution_x = 960; sc.render.resolution_y = 540; sc.render.filepath = os.path.join(folder, 'near_60m_' + n + '.png'); bpy.ops.render.render(write_still=True)

def sheet_turn(all_res, folder):
    """the near level of all seven, large, from two sides"""
    sc, cam = scene('day', (.50, .66, .88)); gap = 200.
    for i, n in enumerate(ORDER):
        for j, y in enumerate((0, 60)): mesh_of(n, all_res[n], 0, 'day', (i * gap, j * 600., -j * 160.), math.radians(y))
    cam.data.type = 'ORTHO'; sc.render.resolution_x = 2800; sc.render.resolution_y = 640; cam.data.ortho_scale = gap * 7
    cam.location = (gap * 3, -3000, -80 + 70); cam.rotation_euler = (math.pi / 2, 0, 0)
    sc.render.filepath = os.path.join(folder, 'turn_near_level.png'); bpy.ops.render.render(write_still=True)


if __name__ == '__main__':
    a = sys.argv[sys.argv.index('--') + 1:]; out, pv = a[0], a[1]; flags = [x for x in a[2:] if x.startswith('+')]; names = [x for x in a[2:] if not x.startswith('+')] or list(ORDER)
    all_res = {}
    for n in names:
        res = build(n, '+nobake' not in flags); all_res[n] = res; check(n, res)
        if out != '-':
            os.makedirs(out, exist_ok=True); p = os.path.join(out, 'landmark_' + n + '.bytes'); kitlib.write(p, res); print('KIT landmark_' + n, 'kb', round(os.path.getsize(p) / 1024., 1), flush=True)
    if pv != '-' and '+sheets' in flags and len(all_res) == 7:
        os.makedirs(pv, exist_ok=True); sheet_far(all_res, pv, 'day'); sheet_far(all_res, pv, 'black'); sheet_far(all_res, pv, 'black', 0, 'sheet_800m_near_level'); sheet_turn(all_res, pv); sheet_near(all_res, pv)
