"""The own parts of the loading pictures (Look Revamp, sprint F4): a crystal gauntlet, Glint asleep, his crystal bed and a
breach tear. Read in the game by Core/LoadingStages*.cs. Everything is laid out by the numbers below; nothing is copied.
blender -b --factory-startup -t 4 -P kit_stages.py -- <out folder> <picture folder or -> [part ...]
Space while modelling: x right, y depth (front = -y, the side the loading camera looks at), z up, metres.
Slots: crystal (the family crystal of the stage), rock, iron, gild, and the stage's own: hot (the lit heart gem), pearl (Glint's
hide), membrane (his wing), heart (his lit crystals), lid (his closed eye), rift (the tear), riftcore (its hot middle line)."""
import sys, os, math
import numpy as np
sys.dont_write_bytecode = True
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
import kitlib

PI = math.pi


def U(v): v = np.asarray(v, float); return v / max(np.linalg.norm(v), 1e-9)


def frame(d):
    """two directions square to d"""
    d = U(d); a = np.array([0, 0, 1.]) if abs(d[2]) < .9 else np.array([1., 0, 0]); u = U(np.cross(a, d)); return u, np.cross(d, u)


def out(k, V, F, slot, rnd=None, centre=None, smooth=False):
    """adds triangles of a rounded shape so that every face looks away from its middle (the game draws one side only)"""
    V = np.asarray(V, float); F = np.asarray(F, int); c = V.mean(0) if centre is None else np.asarray(centre, float)
    n = np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]]); bad = (n * (V[F].mean(1) - c)).sum(1) < 0; F = F.copy(); F[bad] = F[bad][:, ::-1]
    if smooth: k.add(V, F, rnd, True, slot)
    else: k.add(V[F].reshape(-1, 3), np.arange(len(F) * 3).reshape(-1, 3), rnd, False, slot)


def shard(k, p, d, L, r, n=6, slot='crystal', tip=.32, foot=.6, twist=0., rnd=None, flat=1., lean=0.):
    """a cut crystal: a prism that widens a little, then a point. flat squeezes it to a blade."""
    p = np.asarray(p, float); d = U(d); u, w = frame(d); a = np.arange(n) * 2 * PI / n + twist
    ring = lambda r_: np.cos(a)[:, None] * u * r_ + np.sin(a)[:, None] * w * r_ * flat
    top = p + d * L + (u * lean * L)
    V = np.concatenate([p + ring(r * foot), p + d * L * (1 - tip) + ring(r), [top], [p]])
    F = []
    for i in range(n):
        j = (i + 1) % n; F += [(i, j, n + j), (i, n + j, n + i), (n + i, n + j, 2 * n), (j, i, 2 * n + 1)]
    out(k, V, F, slot, k.rng.random() if rnd is None else rnd, p + d * L * .45)


def gem(k, p, d, L, r, slot, n=6, rnd=.5):
    """a cut stone with two points"""
    p = np.asarray(p, float); d = U(d); u, w = frame(d); a = np.arange(n) * 2 * PI / n
    ring = np.cos(a)[:, None] * u * r + np.sin(a)[:, None] * w * r
    V = np.concatenate([p + ring, [p + d * L * .5], [p - d * L * .5]]); F = []
    for i in range(n): j = (i + 1) % n; F += [(i, j, n), (j, i, n + 1)]
    out(k, V, F, slot, rnd, p)


def limb(k, path, rad, seg, slot, sq=1., up=(0, 0, 1), rnd=None, amt=0.):
    """a soft tube; sq squeezes it along up (a flat belly, a flat head)"""
    first = len(k.V); P = np.asarray(path, float); k.tube(P, rad, seg, slot, True, True, rnd, amt)
    if sq != 1.:
        up = U(up)
        for i in range(first, len(k.V)):
            V = k.V[i]; t = ((V[:, None] - P[None]) ** 2).sum(2).argmin(1); c = P[t]; h = ((V - c) * up).sum(1); k.V[i] = V - up * (h * (1 - sq))[:, None]


# ------------------------------------------------------------------ the gauntlet

def gauntlet(k):
    """An ember gauntlet standing on its cuff: iron vambrace with a gilded rim, the hand grown over with cut crystal, long
    shards off the back of the forearm and a lit heart gem on the back of the hand. The back of the hand looks at -y.
    The arm runs up z: cuff 0, wrist 0.31, finger tips about 0.60."""
    rng = k.rng
    # the vambrace: a little oval, wider at the elbow
    prof = [(.074, .0), (.078, .012), (.072, .03), (.066, .10), (.058, .20), (.052, .27), (.056, .285), (.050, .30)]
    first = len(k.V); k.lathe(0, 0, prof, 18, 'iron', .002)
    for i in range(first, len(k.V)): k.V[i][:, 1] *= .86
    for z, r in ((.012, .080), (.285, .058)):
        first = len(k.V); k.lathe(0, 0, [(r - .004, z - .010), (r + .004, z - .006), (r + .004, z + .006), (r - .004, z + .010)], 18, 'gild', .001)
        for i in range(first, len(k.V)): k.V[i][:, 1] *= .86
    for z in (.085, .19):      # two straps with a rivet each side
        r = .0705 - z * .058
        first = len(k.V); k.lathe(0, 0, [(r, z - .011), (r + .005, z - .008), (r + .005, z + .008), (r, z + .011)], 18, 'iron', .001)
        for i in range(first, len(k.V)): k.V[i][:, 1] *= .86
        for sx in (-1, 1): gem(k, (sx * (r + .004), 0, z), (sx, 0, 0), .012, .008, 'gild', 6)
    # crystal grows up the back of the forearm in a narrow strip of cut scales, their points towards the hand; iron shows beside it
    for row in range(9):
        z = .040 + row * .029; r = .0745 - z * .075; cnt = 3 + (row + 1) % 2
        for i in range(cnt):
            a = -PI / 2 + (i - (cnt - 1) / 2) * (.36 + .012 * row) + rng.normal(0, .02)
            p = np.array([math.cos(a) * r, math.sin(a) * r * .86, z]); nrm = U([math.cos(a), math.sin(a), 0])
            shard(k, p - nrm * .004, U(np.array([0, 0, 1.]) + nrm * .30), .052 + rng.random() * .014, .0185, 4, 'crystal', .55, .55, PI / 4, flat=.55)
    # a fin of long shards down the outer edge of the forearm (his right), fanned up and outward: the blade the gauntlet grows
    for a, tilt, L, r, z in ((-.25, .62, .16, .017, .035), (-.10, .46, .24, .022, .065), (-.35, .36, .31, .026, .10), (-.05, .30, .26, .022, .15), (-.40, .26, .20, .019, .20), (.25, .5, .13, .015, .05), (-.75, .5, .14, .015, .06)):
        rr = .0745 - z * .075; p = np.array([math.cos(a) * rr * .9, math.sin(a) * rr * .8, z]); d = U([math.cos(a) * tilt, math.sin(a) * tilt, 1.])
        shard(k, p, d, L, r, 6, 'crystal', .40, .7, rng.random(), flat=.7)
    # the hand: a broad wedge of the palm, the back of it under crystal plates
    w0, w1, t0, t1, z0, z1 = .050, .064, .027, .021, .30, .425
    V = np.array([(sx * (w0 if z == z0 else w1), sy * (t0 if z == z0 else t1), z) for z in (z0, z1) for sx in (-1, 1) for sy in (-1, 1)])
    F = [(0, 1, 3), (0, 3, 2), (4, 6, 7), (4, 7, 5), (0, 4, 5), (0, 5, 1), (2, 3, 7), (2, 7, 6), (0, 2, 6), (0, 6, 4), (1, 5, 7), (1, 7, 3)]
    out(k, V, F, 'crystal', .4)
    for row in range(4):
        z = .306 + row * .030; cnt = 4 - row % 2
        for i in range(cnt):
            x = (i - (cnt - 1) / 2) * .031
            if abs(x) < .02 and row in (1, 2): continue        # room for the heart gem
            shard(k, (x, -.024, z), U([x * 1.5, -.34, 1.]), .046, .017, 4, 'crystal', .55, .55, PI / 4, flat=.55)
    # the heart gem in a gilded seat
    gem(k, (0, -.040, .362), (0, -1, 0), .036, .027, 'hot', 8)
    for i in range(8):
        a = i * PI / 4; gem(k, (math.cos(a) * .031, -.034, .362 + math.sin(a) * .031), (0, -1, 0), .012, .0075, 'gild', 5)
    # four strong fingers of three cut joints each, spread, a little curled away from the eye, each ending in a claw; and the thumb
    for i, (x, L, spread) in enumerate(((-.049, .128, -.27), (-.017, .150, -.085), (.017, .142, .085), (.049, .116, .28))):
        p = np.array([x, 0., z1 - .006]); curl = .10
        for j, (f, r) in enumerate(((.40, .0180), (.31, .0160), (.36, .0140))):
            d = U([math.sin(spread), math.sin(curl), math.cos(spread) * math.cos(curl)])
            shard(k, p - d * .005, d, L * f + .005, r, 6, 'crystal', .20 if j < 2 else .66, .94, rnd=.25 + .2 * j)
            if j < 2: shard(k, p + d * L * f * .25 + np.array([0, -r * .7, 0]), U(d + np.array([0, -.55, 0])), .032, .0105, 4, 'crystal', .6, .6, flat=.6)
            p = p + d * L * f; curl += .24
    p = np.array([.058, -.004, .330]); d0 = U([.82, -.22, .52])
    for j, (L, r) in enumerate(((.066, .0185), (.058, .0155))):
        d = U(d0 + np.array([-.28 * j, 0, .55 * j])); shard(k, p - d * .005, d, L + .005, r, 6, 'crystal', .22 if j == 0 else .66, .94); p = p + d * L
    # a few splinters that broke off, lying at the foot
    for i in range(6):
        a = rng.random() * 2 * PI; R = .11 + rng.random() * .07
        shard(k, (math.cos(a) * R, math.sin(a) * R * .8, .006), U([math.cos(a + 1.2), math.sin(a + 1.2), .12]), .03 + rng.random() * .035, .008, 5, 'crystal', .5, .6)


# ------------------------------------------------------------------ Glint asleep

R_BODY = .27


def _ring(deg, R=R_BODY, z=0.):
    a = math.radians(deg); return np.array([math.cos(a) * R, math.sin(a) * R, z])


def glint(k):
    """The small quartz drakeling asleep, curled up tight, about 0.95 m across: the big head lies at the front on the tail
    and a forepaw, the back arches round the far side, the tail comes round the front under the chin, and one wing is
    spread over him like a blanket. Lit crystals stand on the head and along the spine; the chest glows. The stage lets
    the whole body rise and sink a little: his breath."""
    rng = k.rng
    # the body from the neck round the back to the hips, then the tail coming round the front, outside the head
    stops = [(226, .082, 1.12), (210, .100, 1.04), (192, .124, 1.), (172, .142, 1.), (148, .154, 1.), (120, .160, 1.), (92, .160, 1.), (64, .154, 1.), (38, .142, 1.), (14, .124, 1.02),
             (-8, .100, 1.08), (-28, .080, 1.18), (-48, .064, 1.30), (-68, .052, 1.42), (-88, .042, 1.52), (-106, .034, 1.58), (-122, .026, 1.60), (-136, .019, 1.58), (-148, .013, 1.52)]
    P = np.array([_ring(a, R_BODY * s, r * .88) for a, r, s in stops]); rad = np.array([r for _, r, _ in stops])
    limb(k, P, rad, 18, 'pearl', .88, rnd=.5, amt=.005)
    # the spine carries lit crystals, big over the shoulders, small down the tail
    for i in range(1, len(stops) - 1):
        a, r, s = stops[i]; c = _ring(a, R_BODY * s, r * .88); outw = U([c[0], c[1], 0]); top = c + np.array([0, 0, r * .84]) + outw * r * .30
        size = (.80 if 60 < a < 200 else .62) * r + .014
        for j in (-1, 0, 1):
            q = top + _ring(a + j * 7., R_BODY * s, 0) - _ring(a, R_BODY * s, 0); L = size * (1.2 if j == 0 else .72) * (.8 + .4 * rng.random())
            shard(k, q - np.array([0, 0, .012]), U(np.array([0, 0, 1.]) + outw * .45 + U(_ring(a + 90, 1.)) * .35 * (rng.random() - .2)), L, L * .23, 5, 'heart', .42, .6, rng.random())
    tip = P[-1]
    for i in range(7):
        a = i * 2 * PI / 7; shard(k, tip, U([math.cos(a) * .8 - .6, math.sin(a) * .8 - .2, .35 + .3 * (i % 2)]), .060 + .035 * rng.random(), .012, 5, 'heart', .45, .5)
    # the head: big for his body, lying on the tail, nose towards the right and a little to the front
    hd = U([.95, -.30, 0]); h0 = _ring(244, R_BODY * 1.22, .128); side = np.array([-hd[1], hd[0], 0])
    prof = [(-.165, .066), (-.115, .104), (-.055, .124), (.000, .128), (.055, .116), (.105, .092), (.150, .074), (.195, .066), (.232, .054), (.256, .032)]
    limb(k, [h0 + hd * t + np.array([0, 0, -.022 * max(0, t) / .24]) for t, _ in prof], [r for _, r in prof], 16, 'pearl', .80, rnd=.62, amt=.004)
    for sd in (-1, 1):
        # brow ridge, the closed eye lid under it, a nostril bump, a back horn
        limb(k, [h0 + hd * t + side * sd * (.088 - .016 * abs(t - .045) / .06) + np.array([0, 0, .052]) for t in (-.02, .045, .105)], [.012, .021, .011], 8, 'pearl', 1., rnd=.7)
        limb(k, [h0 + hd * t + side * sd * (.112 - 3.2 * (t - .05) ** 2) + np.array([0, 0, .026 - 7. * (t - .05) ** 2]) for t in (.002, .05, .098)], [.006, .016, .006], 6, 'lid', .55, rnd=.1)
        limb(k, [h0 + hd * .222 + side * sd * .024 + np.array([0, 0, .022]), h0 + hd * .238 + side * sd * .026 + np.array([0, 0, .028])], [.011, .007], 6, 'pearl', 1., rnd=.7)
        shard(k, h0 + hd * -.10 + side * sd * .070 + np.array([0, 0, .050]), U(-hd * 1.0 + side * sd * .55 + np.array([0, 0, .62])), .25, .032, 5, 'heart', .5, .75)
        for j in range(3): shard(k, h0 + hd * (-.075 + j * .030) + side * sd * .098 + np.array([0, 0, .000]), U(-hd * .7 + side * sd * 1. + np.array([0, 0, .15 * j])), .10 - .016 * j, .017, 4, 'membrane', .6, .7, flat=.4, rnd=.8)
    for j, (t, L) in enumerate(((.070, .075), (.025, .12), (-.025, .165), (-.075, .140), (-.118, .100))):   # the crest
        shard(k, h0 + hd * t + np.array([0, 0, .078]), U(-hd * (.35 + .15 * j) + np.array([0, 0, 1.])), L, L * .21, 6, 'heart', .45, .6)
    # the forepaw under the chin, toes out front; the hind foot beside the hip
    sh = _ring(202, R_BODY * 1.0, .09); paw = h0 + hd * .20 + side * -.105 + np.array([0, 0, -.092])
    limb(k, [sh, sh + np.array([.02, -.10, -.03]), h0 + hd * .04 + side * -.09 + np.array([0, 0, -.085]), paw], [.075, .058, .042, .038], 10, 'pearl', .85, rnd=.45)
    for j in (-1, 0, 1):
        d = U(hd + side * j * .40); limb(k, [paw + side * j * .022, paw + d * .060 + side * j * .022 + np.array([0, 0, -.008])], [.019, .015], 7, 'pearl', .8, rnd=.5)
        shard(k, paw + d * .058 + side * j * .022, U(d + np.array([0, 0, -.25])), .040, .010, 4, 'heart', .7, .8)
    hip = _ring(6, R_BODY * 1.06, .10); foot = hip + np.array([.06, -.27, -.062])
    limb(k, [hip + np.array([-.03, .03, .04]), hip + np.array([.07, -.07, .03]), hip + np.array([.10, -.17, -.03]), foot], [.105, .095, .060, .040], 10, 'pearl', .85, rnd=.45)
    for j in (-1, 0, 1):
        d = U([-.55, -1., 0]) ; s2 = np.array([1., -.55, 0]) * .022 * j; limb(k, [foot + s2, foot + d * .06 + s2 + np.array([0, 0, -.006])], [.020, .015], 7, 'pearl', .8, rnd=.5)
        shard(k, foot + d * .058 + s2, U(d + np.array([0, 0, -.2])), .040, .010, 4, 'heart', .7, .8)
    # the wing spread over him like a blanket: arm bone up from the far shoulder, three finger spars fanning to the front
    root = _ring(168, R_BODY * 1.0, .27); elbow = _ring(128, R_BODY * 1.12, .36); wrist = _ring(98, R_BODY * .62, .335)
    bones = np.array([root, (root + elbow) / 2 + np.array([0, 0, .03]), elbow]); limb(k, bones, [.026, .021, .017], 8, 'pearl', 1., rnd=.55); limb(k, [elbow, wrist], [.017, .013], 8, 'pearl', 1., rnd=.55)
    shard(k, elbow, U(elbow * [1, 1, 0] + np.array([0, 0, .9])), .085, .013, 4, 'heart', .6, .8)
    tips = [_ring(40, R_BODY * 1.62, .15), _ring(2, R_BODY * 1.06, .225), _ring(-52, R_BODY * .66, .200), _ring(-120, R_BODY * .34, .215)]
    spars = [np.array([wrist, (wrist + t) / 2 + np.array([0, 0, .040]), t]) for t in tips]
    for s_ in spars: limb(k, s_, [.012, .009, .005], 6, 'pearl', 1., rnd=.55)
    curve = lambda s_: np.array([s_[0] * (1 - t) ** 2 + 2 * s_[1] * t * (1 - t) + s_[2] * t * t for t in np.linspace(0, 1, 5)])
    seam = np.array([_ring(170 - 18 * t, R_BODY * (1.0 + .12 * t), .25 - .02 * t) for t in np.linspace(0, 1, 5)]); seam[-1] = _ring(96, R_BODY * 1.58, .15)
    rows = [curve(s_) for s_ in spars[::-1]] + [seam]
    for a_, b_ in zip(rows[:-1], rows[1:]):
        mid = (a_ + b_) / 2; sag = np.linspace(0, 1, 5)[:, None]; mid = mid - np.array([0, 0, .030]) * sag      # the skin sags between two spars
        V = np.concatenate([a_, mid, b_]); F = [(i * 5 + j, i * 5 + j + 1, (i + 1) * 5 + j + 1, (i + 1) * 5 + j) for i in range(2) for j in range(4)]
        T = np.array([(q[0], q[1], q[2]) for q in F] + [(q[0], q[2], q[3]) for q in F]); n = np.cross(V[T[:, 1]] - V[T[:, 0]], V[T[:, 2]] - V[T[:, 0]]); bad = n[:, 2] < 0; T[bad] = T[bad][:, ::-1]
        k.add(V, T, .5, True, 'membrane')
    # the chest: a knot of lit crystal between the forelegs, in the hollow of the curl
    ch = _ring(214, R_BODY * .78, .075)
    for i in range(6):
        a = i * 2 * PI / 6; shard(k, ch, U([.55 + math.cos(a) * .5, -.45 + math.sin(a) * .5, .40 + .25 * (i % 2)]), .070 + .03 * rng.random(), .016, 5, 'heart', .45, .5)


def bed(k):
    """The crystal he sleeps on: a broad cut table 1.5 m across and 0.42 m high with a hollow worn into its top, smaller
    crystals standing round its foot, on a rim of broken rock. Its top is at z = 0, the ground at -0.42."""
    rng = k.rng; n = 9; a = np.arange(n) * 2 * PI / n + .2; rr = .76 * (1 + .10 * np.sin(a * 3 + 1.))
    ring = lambda r, z: np.stack([np.cos(a) * rr * r, np.sin(a) * rr * r * .88, np.full(n, z)], 1)
    V = np.concatenate([ring(1.06, -.42), ring(1.12, -.20), ring(1.0, -.035), ring(.86, 0.), [[0, 0, -.012]]]); F = []
    for l in range(3):
        for i in range(n): j = (i + 1) % n; F += [(l * n + i, l * n + j, (l + 1) * n + j), (l * n + i, (l + 1) * n + j, (l + 1) * n + i)]
    for i in range(n): F.append((3 * n + i, 3 * n + (i + 1) % n, 4 * n))
    out(k, V, F, 'crystal', .5, (0, 0, -.2))
    for i in range(15):
        t = i * 2 * PI / 15 + rng.normal(0, .08); R = .86 + rng.random() * .16; L = .20 + rng.random() * (.55 if i % 4 == 0 else .25)
        shard(k, (math.cos(t) * R, math.sin(t) * R * .88, -.44), U([math.cos(t) * (.25 + rng.random() * .35), math.sin(t) * (.25 + rng.random() * .35), 1.]), L, L * (.16 + .08 * rng.random()), 6, 'crystal', .36, .7)
    for i in range(11):
        t = i * 2 * PI / 11 + .3; R = 1.08 + rng.random() * .16; s = .10 + rng.random() * .10
        V = np.array([(math.cos(t) * R + sx * s * (1 + .3 * rng.random()), math.sin(t) * R * .9 + sy * s, -.44 + z * s * 1.3 * (1 + .4 * rng.random())) for z in (0, 1) for sx in (-1, 1) for sy in (-1, 1)])
        V[4:] = (V[4:] - V[4:].mean(0)) * .62 + V[4:].mean(0)
        F = [(0, 1, 3), (0, 3, 2), (4, 6, 7), (4, 7, 5), (0, 4, 5), (0, 5, 1), (2, 3, 7), (2, 7, 6), (0, 2, 6), (0, 6, 4), (1, 5, 7), (1, 7, 3)]
        out(k, V, F, 'rock', rng.random())


# ------------------------------------------------------------------ the breach tear

def _bolt(rng, h, w, n, seed_shift=0.):
    """the broken middle line of the tear from the ground up: n points that jump left and right"""
    z = np.linspace(0, h, n); x = np.zeros(n)
    for i in range(1, n - 1): x[i] = (rng.random() - .5) * w * (1. if i % 2 else .55) + seed_shift
    return x, z


def tear(k):
    """A wound in the air 4.6 m high: a broken lens of light, widest at a third of its height, with a hot middle line,
    thin cracks running out of it and dark shards torn loose around it. It is flat and looks at -y."""
    rng = k.rng; h = 4.6; n = 13; cx, cz = _bolt(rng, h, .26, n)
    half = np.array([.02 + .58 * math.sin(PI * (t ** .62)) ** 1.25 for t in np.linspace(0, 1, n)])
    jag = 1 + .38 * (rng.random((2, n)) - .5); L = np.stack([cx - half * jag[0], np.zeros(n), cz + (rng.random(n) - .5) * .10], 1); Rr = np.stack([cx + half * jag[1], np.zeros(n), cz + (rng.random(n) - .5) * .10], 1); M = np.stack([cx, np.full(n, -.03), cz], 1)
    # the lens: two bands of light from the edges to the middle line (which stands a little out, so it catches no shade)
    V = np.concatenate([L, M, Rr]); F = []
    for i in range(n - 1): F += [(i, i + 1, n + i + 1), (i, n + i + 1, n + i), (n + i, n + i + 1, 2 * n + i + 1), (n + i, 2 * n + i + 1, 2 * n + i)]
    T = np.array(F); nn = np.cross(V[T[:, 1]] - V[T[:, 0]], V[T[:, 2]] - V[T[:, 0]]); T[nn[:, 1] > 0] = T[nn[:, 1] > 0][:, ::-1]
    k.add(V[T].reshape(-1, 3), np.arange(len(T) * 3).reshape(-1, 3), .5, False, 'rift')
    # the hot middle line, a thin broken blade in front of the lens
    for i in range(n - 1):
        a, b = M[i] + [0, -.03, 0], M[i + 1] + [0, -.03, 0]; wv = .030 + .075 * math.sin(PI * (i + .5) / (n - 1))
        V = np.array([a - [wv * .15, 0, 0], a + [wv * .15, 0, 0], (a + b) / 2 + [wv, -.01, 0], (a + b) / 2 - [wv, .01, 0], b]); k.add(V[[0, 3, 2, 0, 2, 1, 3, 4, 2]], [(0, 2, 1), (3, 5, 4), (6, 8, 7)], .5, False, 'riftcore')
    # cracks run out of the edges into the air, each a thin tapering sliver that forks once
    def sliver(p, d, Ln, wd, fork=True):
        d = U(d); s = np.array([-d[2], 0, d[0]]); q = p + d * Ln * .55 + s * Ln * .10 * (rng.random() - .5); e = q + U(d + s * (rng.random() - .5) * 1.2) * Ln * .45
        V = np.array([p - s * wd, p + s * wd, q + s * wd * .5, q - s * wd * .5, e]); T = np.array([(0, 1, 2), (0, 2, 3), (3, 2, 4)]); nn = np.cross(V[T[:, 1]] - V[T[:, 0]], V[T[:, 2]] - V[T[:, 0]]); T[nn[:, 1] > 0] = T[nn[:, 1] > 0][:, ::-1]
        k.add(V[T].reshape(-1, 3) + [0, -.012, 0], np.arange(9).reshape(-1, 3), .5, False, 'rift')
        if fork and Ln > .5: sliver(q, d + s * (1.1 if rng.random() < .5 else -1.1), Ln * .5, wd * .55, False)
    for i in range(1, n - 1):
        for side, E in ((-1, L), (1, Rr)):
            if rng.random() < .25: continue
            up = (i / (n - 1) - .42) * 1.5; sliver(E[i], [side, 0, up + (rng.random() - .5) * .6], .45 + rng.random() * 1.15, .020 + .018 * rng.random())
    sliver(M[-1], [.15, 0, 1], 1.0, .03); sliver(M[0] + [0, 0, .05], [-.6, 0, .25], .8, .03); sliver(M[0] + [0, 0, .05], [.7, 0, .2], .9, .03)
    # shards of the torn world hang round it, bigger and closer to the eye near the middle, all pointing away from the wound
    for i in range(46):
        t = rng.random(); z = .25 + t * (h + .5); a = rng.random() * 2 * PI; side = 1 if math.cos(a) > 0 else -1
        wd = .30 + .60 * math.sin(PI * min(1, t * 1.02) ** .62); x = np.interp(z, cz, cx) + side * (wd + .12 + rng.random() ** 1.6 * 1.5); y = -.15 - rng.random() * .8 if rng.random() < .7 else .15 + rng.random() * .5
        d = U([side * (.7 + rng.random()), (rng.random() - .5) * .5, (z - h * .42) / h * 1.6 + (rng.random() - .5) * .5]); Ln = (.16 + rng.random() ** 2 * .62) * (1.25 - abs(t - .4))
        shard(k, np.array([x, y, z]) - d * Ln * .5, d, Ln, Ln * (.13 + .10 * rng.random()), 5, 'crystal', .45, .35, rng.random(), flat=.55 + .4 * rng.random())
    # the ground it broke: a low crown of dark crystal teeth leaning away from its foot
    for i in range(16):
        a = i * 2 * PI / 16 + rng.normal(0, .1); R = .55 + rng.random() * .75; Ln = .25 + rng.random() * .75 * (1.2 - R * .5)
        shard(k, (math.cos(a) * R, math.sin(a) * R * .55, -.05), U([math.cos(a) * .55, math.sin(a) * .35, 1.]), Ln, Ln * .17, 6, 'crystal', .4, .7)


PARTS = {'stage_gauntlet': (gauntlet, 11), 'stage_glint': (glint, 23), 'stage_bed': (bed, 31), 'stage_tear': (tear, 47)}

if __name__ == '__main__':
    a = sys.argv[sys.argv.index('--') + 1:]; folder = a[0]; pictures = None if len(a) < 2 or a[1] == '-' else a[1]
    for name in a[2:] or list(PARTS):
        fn, seed = PARTS[name]; kitlib.make(name, fn, folder, seed, lods=1, ao=.5 if name != 'stage_tear' else .3, samples=18, ground=name != 'stage_tear', preview=pictures)
