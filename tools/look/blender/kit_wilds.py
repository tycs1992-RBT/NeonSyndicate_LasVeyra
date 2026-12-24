"""Small things for the empty lands (F4, maker night_ground): crystal sprouts in the four family shapes, cracked clay
plates, animal tracks, and what is left of the old kingdom: fallen and standing columns, a stone hand, a stone head.
Run inside Blender:
  blender -b --factory-startup -t 4 -P kit_wilds.py -- <Resources/Look/Kit> <preview folder or -> [part ...]
Writes wild_*.bytes (LKM1, see kitlib.write). Modelled with x along, y depth (front = -y), z up; the ground is z = 0 and
everything below it stays hidden in the sand.
  wild_sprout_1..4   one unit tall, half a unit wide, crystal only: Ember rough plates, Storm forks and thin spikes, Void
                     slabs that fold inwards, Glass thin blades in a fan. Vertex alpha .75 at the foot to 1 at the tip.
  wild_clay_1..2     a patch of dry clay plates 3 m across, edges curled up, 3 cm high (slot rock).
  wild_track_1       a line of paw prints 3.4 m long, flat dark pads 4 mm over the ground (slot slate).
  wild_column_1      a fluted column fallen in three drums with its capital, a third of it in the sand (slot stone).
  wild_column_2      a broken column still standing on its plinth, 2 m tall (slot stone).
  wild_hand_1        a stone hand 2.3 m tall reaching out of the sand, one finger broken (slot stone).
  wild_head_1        a stone head 2 m across lying on its cheek, half buried (slot stone).
Every face looks outward: each piece is turned against a point inside it (out()), and check() counts what is left."""
import sys, os, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import numpy as np
import kitlib
from kitlib import make, fbm, noise
import kit_nature
from kit_nature import gem, needle


def out(k, V, F, inside, rnd=None, smooth=True, slot=None, **kw):
    """Adds a piece with every triangle turned away from `inside` (one point, or one point per vertex)."""
    V = np.asarray(V, float); F = np.asarray(F, int)
    if F.shape[1] == 4: F = np.concatenate([F[:, [0, 1, 2]], F[:, [0, 2, 3]]])
    C = np.broadcast_to(np.asarray(inside, float), V.shape)
    n = np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]])
    away = V[F].mean(1) - C[F].mean(1)
    flip = (n * away).sum(1) < 0
    F = np.where(flip[:, None], F[:, ::-1], F)
    k.add(V, F, rnd, smooth, slot, **kw)


def turn(V, yaw=0., pitch=0., roll=0., move=(0, 0, 0)):
    """yaw round z, then pitch round x, then roll round y, then a shift"""
    V = np.asarray(V, float)
    for ax, a in ((2, yaw), (0, pitch), (1, roll)):
        c, s = math.cos(a), math.sin(a); i, j = [(1, 2), (2, 0), (0, 1)][ax]
        V = V.copy(); x, y = V[:, i].copy(), V[:, j].copy(); V[:, i], V[:, j] = x * c - y * s, x * s + y * c
    return V + np.asarray(move, float)


# ------------------------------------------------------------------ sprouts
def sprout_ember(seed):
    def fn(k):
        g = np.random.default_rng(seed)
        for i in range(8):
            if k.lod and i >= 5: continue
            a = i * 2.4 + g.uniform(-.3, .3); R = (0, .15, .21, .27, .18, .30, .24, .12)[i]; l = g.uniform(.35, .95) if i else .06
            gem(k, (math.cos(a) * R, math.sin(a) * R, -.03), (math.cos(a) * l, math.sin(a) * l, 1), g.uniform(.070, .100) * (1.5 if i == 0 else 1),
                (1.0, .62, .48, .40, .70, .34, .52, .80)[i], np.random.default_rng(seed * 31 + i), 6 if k.lod == 0 else 5, (.8, 1.4), .24, 3)
    return fn


def sprout_storm(seed):
    def fn(k):
        g = np.random.default_rng(seed)
        for i in range(4):
            a = i * 1.9 + g.uniform(-.3, .3); R = 0 if i == 0 else g.uniform(.12, .24); l = .06 if i == 0 else g.uniform(.25, .6)
            p = np.array([math.cos(a) * R, math.sin(a) * R, -.02]); d = np.array([math.cos(a) * l, math.sin(a) * l, 1.]); d /= np.linalg.norm(d)
            h = 1.0 if i == 0 else g.uniform(.5, .8)
            needle(k, p, d, .034, h, g.random(), 5 if k.lod == 0 else 4)
            for w in range(2 if k.lod == 0 else 1):       # forks: a whorl of thin spikes leaves the stem at a steep angle
                t = (.38, .66)[w]; a0 = g.uniform(0, 6.3)
                for j in range(3):
                    b = a0 + j * 2.094 + g.uniform(-.3, .3); o = np.array([math.cos(b), math.sin(b), .75])
                    needle(k, p + d * h * t, o, .016, h * (.46 - .14 * w) * g.uniform(.8, 1.15), g.random(), 4 if k.lod == 0 else 3)
    return fn


def sprout_void(seed):
    def fn(k):
        g = np.random.default_rng(seed); t0 = g.uniform(0, 6.3)
        for i in range(5):
            if k.lod and i == 4: continue
            a = t0 + i * 1.2566 + g.uniform(-.15, .15); R = g.uniform(.20, .27); l = g.uniform(.22, .40)
            # slabs stand on a ring and lean over its middle: they fold inwards like a closing hand
            gem(k, (math.cos(a) * R, math.sin(a) * R, -.03), (-math.cos(a) * l, -math.sin(a) * l, 1), g.uniform(.085, .115),
                (1.0, .72, .86, .6, .78)[i], np.random.default_rng(seed * 37 + i), 4 if i % 2 else 5, (.45, .75), .14, 3, a + .4)
    return fn


def sprout_glass(seed):
    def fn(k):
        g = np.random.default_rng(seed)
        for i in range(6):
            if k.lod and i == 5: continue
            f = (-.9, -.5, -.12, .2, .55, .95)[i] + g.uniform(-.06, .06)          # a fan in the x z plane
            h = (.55, .8, 1.0, .9, .7, .45)[i]; y = g.uniform(-.05, .05)
            gem(k, (f * .16, y / .34, -.03), (math.sin(f) * .9, g.uniform(-.25, .25), math.cos(f)), .085, h / max(math.cos(f), .5) * .98,
                np.random.default_rng(seed * 41 + i), 6, (1.5, 2.1), .05, 1, None, (1, .34, 1))
    return fn


# ------------------------------------------------------------------ clay and tracks
def clip(poly, n, d):
    """keeps the part of a flat polygon with n.p <= d"""
    res = []
    for i in range(len(poly)):
        a, b = poly[i], poly[(i + 1) % len(poly)]; da, db = a @ n - d, b @ n - d
        if da <= 0: res.append(a)
        if (da < 0) != (db < 0) and abs(da - db) > 1e-12: res.append(a + (b - a) * (da / (da - db)))
    return res


def clay(seed, size=3.0, plates=15):
    def fn(k):
        g = np.random.default_rng(seed); R = size / 2
        S = np.array([(math.cos(a) * r, math.sin(a) * r) for a, r in ((i * 2.4 + g.uniform(-.4, .4), R * math.sqrt((i + .6) / plates) * g.uniform(.85, 1.1)) for i in range(plates))])
        for i, s in enumerate(S):
            poly = [s + R * 1.1 * np.array([math.cos(a), math.sin(a)]) for a in np.arange(10) * .6283]
            for j, t in enumerate(S):
                if i == j: continue
                n = t - s; l = np.linalg.norm(n); n = n / l
                poly = clip(poly, n, (s @ n) + l / 2 - g.uniform(.012, .028))      # the crack between two plates
                if len(poly) < 3: break
            # the patch ends in a ragged round edge
            poly = [p for p in poly]
            for a in np.arange(12) * .5236: poly = clip(poly, np.array([math.cos(a), math.sin(a)]), R * (0.93 + .09 * math.sin(a * 3 + seed))) if len(poly) >= 3 else poly
            if len(poly) < 3: continue
            P = np.array(poly); c = P.mean(0); far = np.linalg.norm(P - c, axis=1).max()
            if far < .09: continue
            lift = g.uniform(.018, .034); curl = g.uniform(.006, .020) * min(1, far / .4)
            top = np.concatenate([np.column_stack([P, np.full(len(P), lift + curl)]), [[c[0], c[1], lift]]])
            m = len(P); F = [(j, (j + 1) % m, m) for j in range(m)]
            out(k, top, F, (c[0], c[1], -1.), None, False, 'rock')
            if k.lod == 0:
                side = np.concatenate([top[:m], np.column_stack([c + (P - c) * 1.04, np.full(m, -.02)])])
                out(k, side, [(j, (j + 1) % m, m + (j + 1) % m, m + j) for j in range(m)], (c[0], c[1], 0.), None, False, 'rock')
    return fn


def track(seed):
    def fn(k):
        g = np.random.default_rng(seed); n = 9; z = .004
        def pad(cx, cy, rx, ry, yaw, seg):
            a = np.arange(seg) * 2 * math.pi / seg; V = np.column_stack([np.cos(a) * rx, np.sin(a) * ry, np.zeros(seg)]); V = turn(V, yaw, move=(cx, cy, z))
            V = np.concatenate([V, [[cx, cy, z]]]); out(k, V, [(j, (j + 1) % seg, seg) for j in range(seg)], (cx, cy, -1.), .2, False, 'slate', occ=np.full(len(V), .35))
        for i in range(n):
            x = -1.7 + i * .42 + g.uniform(-.03, .03); y = (.09 if i % 2 else -.09) + .10 * math.sin(i * .7) + g.uniform(-.015, .015); yaw = .25 * math.cos(i * .7) + g.uniform(-.15, .15)
            c, s = math.cos(yaw), math.sin(yaw); pad(x, y, .050, .042, yaw, 8 if k.lod == 0 else 5)
            for j in (-1, 0, 1):
                if k.lod and j: continue
                tx, ty = .070 - abs(j) * .012, j * .038; pad(x + tx * c - ty * s, y + tx * s + ty * c, .022, .017, yaw + j * .4, 6 if k.lod == 0 else 4)
    return fn


# ------------------------------------------------------------------ the old kingdom
def shaft(k, a, b, r, seg=24, rings=5, flutes=True, broken=(0., 0.), rnd=None, taper=1.0, tilt=(0., 0.)):
    """A fluted column drum from point a to point b. broken: how ragged each end is; tilt: how slanted each end is cut."""
    g = k.rng; a = np.array(a, float); b = np.array(b, float); d = b - a; L = np.linalg.norm(d); d = d / L
    u = np.cross(d, [0, 0, 1.] if abs(d[2]) < .9 else [1., 0, 0]); u /= np.linalg.norm(u); w = np.cross(d, u)
    if k.lod == 1: seg = 12; rings = 3
    if k.lod == 2: seg = 8; rings = 2; flutes = False
    an = np.arange(seg) * 2 * math.pi / seg; off = g.random(3) * 40; V = []; C = []
    for i in range(rings):
        t = i / (rings - 1); rr = r * (1 + (taper - 1) * t) * (np.where(np.arange(seg) % 2 == 0, 1.0, .925) if flutes and seg >= 12 else np.ones(seg))
        ring = a + d * (L * t) + rr[:, None] * (np.cos(an)[:, None] * u + np.sin(an)[:, None] * w)
        e = 0 if 0 < i < rings - 1 else (-1 if i == 0 else 1)
        if e:
            q = broken[0 if e < 0 else 1]; s = tilt[0 if e < 0 else 1]
            ring = ring + d * ((np.cos(an + 1.3 * e) * s * r + (fbm(ring + off, 2.2, 3) * q * r * 1.6 if q else 0)) * 1.0)[:, None]
        V.append(ring); C.append(np.repeat((a + d * (L * t))[None], seg, 0))
    V = np.concatenate(V); C = np.concatenate(C)
    if k.lod == 0: V = V + (fbm(V + off, 1.7, 3) * .012 * r / .4)[:, None] * (V - C) / r
    F = [(i * seg + j, i * seg + (j + 1) % seg, (i + 1) * seg + (j + 1) % seg, (i + 1) * seg + j) for i in range(rings - 1) for j in range(seg)]
    rnd = g.random() if rnd is None else rnd
    out(k, V, F, C, rnd, True, 'stone')
    for e, i in ((-1, 0), (1, rings - 1)):
        ring = V[i * seg:(i + 1) * seg]; c = ring.mean(0) - d * e * (.10 * r if broken[0 if e < 0 else 1] else 0)
        out(k, np.concatenate([ring, [c]]), [(j, (j + 1) % seg, seg) for j in range(seg)], a + d * L * .5, rnd, True, 'stone')


def slab(k, c, size, yaw=0., pitch=0., roll=0., r=.03):
    """a squared block, weathered by kitlib, set at an angle"""
    h = np.array(size, float) / 2
    k.block(-h, h, cell=.3, r=r, amt=.016, chip=1.2, warp=lambda V: turn(V, yaw, pitch, roll, c))


def column_fallen(seed):
    def fn(k):
        k.rng = np.random.default_rng(seed + k.lod * 0)
        z = .16                                              # the axis lies this high: about a third of the drum is in the sand
        shaft(k, (-2.15, .05, z - .06), (-.85, .0, z), .43, broken=(.10, .03), tilt=(.25, .04))
        shaft(k, (-.72, -.03, z + .01), (.62, .10, z - .03), .42, broken=(.03, .04), tilt=(.03, .05))
        shaft(k, (.95, .34, z - .10), (2.0, .78, z + .03), .41, broken=(.05, .16), tilt=(.05, .35), taper=.97)
        # the capital rolled a little further and lies on its corner
        slab(k, (2.55, -.55, .16), (1.15, 1.15, .26), .5, .32, .18)
        if k.lod < 2: shaft(k, (2.47, -.50, .22), (2.33, -.42, .56), .50, seg=16, rings=3, flutes=False, taper=.80)
    return fn


def column_stump(seed):
    def fn(k):
        k.rng = np.random.default_rng(seed)
        slab(k, (0, 0, .10), (1.34, 1.34, .34), .12, .02, -.03)
        if k.lod < 2: k.lathe(.01, .0, [(.60, .26), (.62, .32), (.55, .38), (.58, .44), (.50, .50)], 16, amt=.006)
        shaft(k, (.0, .0, .46), (.10, -.05, 2.05), .44, rings=6, broken=(0., .22), tilt=(0., .42), taper=.95)
        # a drum that broke off lies beside it
        shaft(k, (.95, .65, .12), (1.55, .20, .16), .42, rings=3, broken=(.12, .10), tilt=(.2, .1))
    return fn


def limb(k, P, R, seg=8, rnd=.4, flat_end=False, up=(0, 1., 0)):
    """A finger, a wrist or a palm: a bent tube closed at both ends. R: one radius a ring, or (wide, thin) a ring; thin lies along up."""
    P = np.array(P, float); n = len(P); R = np.asarray(R, float)
    R = np.column_stack([R, R * .86]) if R.ndim == 1 else R
    if k.lod == 2: seg = max(5, seg // 2)
    elif k.lod == 1: seg = max(6, seg * 3 // 4)
    T = np.gradient(P, axis=0); T /= np.linalg.norm(T, axis=1, keepdims=True); up = np.array(up, float); V = []; C = []
    an = np.arange(seg) * 2 * math.pi / seg
    for p, t, r in zip(P, T, R):
        up = up - t * (up @ t); up /= np.linalg.norm(up); b = np.cross(t, up)
        V.append(p + np.cos(an)[:, None] * up * r[1] + np.sin(an)[:, None] * b * r[0]); C.append(np.repeat(p[None], seg, 0))
    V = np.concatenate(V); C = np.concatenate(C)
    if k.lod == 0: V = V + (fbm(V + 7.7, 2.4, 3) * .012)[:, None] * (V - C) / np.maximum(np.linalg.norm(V - C, axis=1, keepdims=True), 1e-6)
    out(k, V, [(i * seg + j, i * seg + (j + 1) % seg, (i + 1) * seg + (j + 1) % seg, (i + 1) * seg + j) for i in range(n - 1) for j in range(seg)], C, rnd, True, 'stone')
    for e, i in ((-1, 0), (1, n - 1)):
        ring = V[i * seg:(i + 1) * seg]; c = P[i] + T[i] * e * (0 if (flat_end and e > 0) else R[i].min() * .55)
        out(k, np.concatenate([ring, [c]]), [(j, (j + 1) % seg, seg) for j in range(seg)], P[i] - T[i] * e * R[i].min(), rnd, not (flat_end and e > 0), 'stone')


def hand(seed):
    def fn(k):
        k.rng = np.random.default_rng(seed)
        lean = lambda V: turn(V, .25, -.16, .12, (0, 0, -.22))          # the whole hand leans back and to one side
        # forearm, wrist and palm in one piece: round at the arm, wide and flat at the knuckles (the palm side is -y)
        Z = (-.55, .05, .40, .62, .88, 1.14, 1.27)
        limb(k, lean(np.array([(0, .01 * i, z) for i, z in enumerate(Z)])), [(.30, .24), (.27, .21), (.25, .18), (.36, .17), (.46, .16), (.48, .15), (.45, .13)], seg=14, rnd=.5)
        # four fingers, a little spread, curling forward more toward the small one; the third is broken off at the first joint
        for i, (x, L, curl) in enumerate(((-.36, .80, .26), (-.125, .96, .20), (.115, .34, .1), (.345, .72, .34))):
            a = (x / .36) * .15; P = []; p = np.array([x, -.01, 1.20]); d = np.array([math.sin(a), -.05, math.cos(a)]); d /= np.linalg.norm(d); P.append(p.copy()); joints = 3 if i != 2 else 1
            for j in range(joints):
                step = L * (.42, .33, .25)[j]
                for h in range(2):
                    p = p + d * step / 2; P.append(p.copy())
                c, q = math.cos(curl), math.sin(curl); d = np.array([d[0], d[1] * c - d[2] * q, d[1] * q + d[2] * c])
            r0 = (.112, .122, .120, .100)[i]; R = np.linspace(r0, r0 * (.74 if i != 2 else .97), len(P))
            R = R * (1 + .07 * (np.arange(len(P)) % 2 == 0))            # knuckles
            limb(k, lean(np.array(P)), R, seg=8, rnd=.3 + i * .1, flat_end=i == 2)
        # the thumb leaves the side of the palm low down and points up and a little forward
        P = np.array([(.36, -.04, .52), (.56, -.12, .70), (.70, -.20, .92), (.76, -.26, 1.14), (.77, -.30, 1.30)])
        limb(k, lean(P), (.150, .145, .125, .112, .090), seg=8, rnd=.75)
    return fn


def head(seed):
    def fn(k):
        g = np.random.default_rng(seed); na, nh = [(64, 44), (32, 22), (16, 11)][k.lod]
        th = np.linspace(-math.pi / 2, math.pi / 2, nh); a = np.arange(na) * 2 * math.pi / na; A, Hh = np.meshgrid(a, th)
        D = np.stack([np.cos(A) * np.cos(Hh), np.sin(A) * np.cos(Hh), np.sin(Hh)], 2).reshape(-1, 3)        # the face looks along -y
        f = np.clip(-D[:, 1], 0, 1); x = D[:, 0]; z = D[:, 2]; r = np.ones(len(D)); front = np.clip((f - .15) * 4, 0, 1)
        bump = lambda cx, cz, sx, sz: np.exp(-((x - cx) / sx) ** 2 - ((z - cz) / sz) ** 2) * front
        r += .30 * bump(0, -.06, .070, .20) * (1 + .6 * np.clip(-(z - .10) * 3, 0, 1)) + .10 * bump(0, .16, .06, .12)   # the nose and its bridge
        r += .13 * bump(0, .31, .60, .075)                                                   # the brow, one heavy ridge
        r -= .17 * (bump(-.29, .15, .14, .075) + bump(.29, .15, .14, .075))                   # the eye hollows
        r += .07 * (bump(-.29, .135, .095, .035) + bump(.29, .135, .095, .035))               # closed lids
        r += .08 * (bump(-.42, -.14, .17, .15) + bump(.42, -.14, .17, .15))                   # cheek bones
        r += .09 * bump(0, -.37, .20, .050) - .08 * bump(0, -.43, .25, .020) + .08 * bump(0, -.50, .17, .045)    # lips with the line between
        r += .12 * bump(0, -.72, .22, .15)                                                   # the chin
        r += .09 * np.exp(-((z - .56) / .06) ** 2)                                           # a band round the brow: a plain crown
        r *= 1 - .16 * np.clip(-z - .50, 0, 1)                                               # the jaw narrows
        V = D * r[:, None] * np.array([.78, .92, 1.0])
        V[:, 2] = np.maximum(V[:, 2], -.93)                                                  # the neck was cut flat
        if k.lod == 0: V = V * (1 + fbm(V + g.random(3) * 30, 1.6, 3) * .010)[:, None]
        # an old break: a corner of the crown is gone
        n = np.array([.60, .30, .74]); n /= np.linalg.norm(n); over = V @ n - .88; V = V - n * np.clip(over, 0, None)[:, None] * .92
        V = turn(V, .0, -.95, .45, (0, 0, .34))                                              # on its back and one cheek, the face to the sky, a third in the sand
        F = [(i * na + j, i * na + (j + 1) % na, (i + 1) * na + (j + 1) % na, (i + 1) * na + j) for i in range(nh - 1) for j in range(na)]
        out(k, V, F, (0, 0, .34), .5, True, 'stone')
    return fn


P = {'wild_sprout_1': (sprout_ember(11), dict(lods=2, ao=.5)), 'wild_sprout_2': (sprout_storm(12), dict(lods=2, ao=.5)), 'wild_sprout_3': (sprout_void(13), dict(lods=2, ao=.5)),
     'wild_sprout_4': (sprout_glass(14), dict(lods=2, ao=.5)), 'wild_clay_1': (clay(21), dict(lods=2, ao=.25)), 'wild_clay_2': (clay(22, 2.4, 11), dict(lods=2, ao=.25)),
     'wild_track_1': (track(31), dict(lods=2, ao=.2)), 'wild_column_1': (column_fallen(41), dict(ao=1.0)), 'wild_column_2': (column_stump(42), dict(ao=1.0)),
     'wild_hand_1': (hand(51), dict(ao=1.0)), 'wild_head_1': (head(61), dict(ao=1.0))}


def check(name, res):
    """Counts faces that look the wrong way: the tops of flat parts must look up, and no face of a part may look down
    from above the ground at a point right under it (a cheap test for a piece turned inside out)."""
    V, T, N, C, sl, names, uv = res[0]
    n = np.cross(V[T[:, 1]] - V[T[:, 0]], V[T[:, 2]] - V[T[:, 0]]); n /= np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-12)
    c = V[T].mean(1); mid = V.mean(0); flat = name.startswith(('wild_clay', 'wild_track'))
    bad = (n[:, 2] < -.2) & (c[:, 2] > .012) if flat else ((n * (c - mid)).sum(1) < -.35 * np.linalg.norm(c - mid, axis=1)) & (c[:, 2] > .05)
    print('CHECK', name, 'faces', len(T), 'looking inward or down', int(bad.sum()), 'size', (V.max(0) - V.min(0)).round(2), flush=True)


if __name__ == '__main__':
    a = sys.argv[sys.argv.index('--') + 1:]; folder, pv = a[0], a[1]
    for n in (a[2:] or sorted(P)):
        fn, kw = P[n]
        res = make(n, fn, folder, seed=sum(map(ord, n)), preview=None if pv == '-' else pv, **kw)
        check(n, res)
