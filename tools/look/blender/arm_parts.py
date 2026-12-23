"""Look Revamp: the four arm weapons as game parts (Ember blade, Storm cannon, Void fist, Glass shield), after the owner's
pictures 26 to 31. arms.py paints the studio pictures; this file writes what the game wears.

blender -b --factory-startup -t 4 -P arm_parts.py -- <folder for .bytes> <folder for pictures or -> [+lib=<folder of kitlib.py>] [ember storm void glass]

Shapes are laid out along an arm that points along +x (elbow at 0, wrist at L), +y is the thumb side and +z the back of the
hand. The files are turned so that they hang on the game's forearm and hand bones: in Unity the arm points along -y, +x is
the back of the right hand and +z the thumb. Every file has its own pivot (PIVOT, the same numbers as LookArms.cs), so the
part can grow out of that point.
"""
import sys
sys.dont_write_bytecode = True
import bpy, os, math
import numpy as np
from mathutils import Vector
from mathutils.geometry import delaunay_2d_cdt
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
for q in sys.argv:
    if q.startswith('+lib='): sys.path.insert(0, q[5:])
import kitlib

L = .268
A = lambda *v: np.array(v, float)
U = lambda v: np.asarray(v, float) / max(1e-9, np.linalg.norm(v))
SCALE = 10.
FIST = A(L + .062, 0, 0)
# where every part starts to grow, in arm axes; None = the shield, which stands in its own axes
PIVOT = {'arm_ember_roots': A(L * .55, 0, .05), 'arm_ember_blade': A(L * .72, 0, .078), 'arm_ember_shards': A(L * .60, 0, .05),
         'arm_storm_roots': A(L * .55, 0, .05), 'arm_storm_crown_a': A(L * .62, 0, 0), 'arm_storm_crown_b': A(L * .70, 0, 0), 'arm_storm_ring': A(L + .16, 0, 0),
         'arm_void_spikes': A(L * .60, 0, .03), 'arm_void_fist': FIST, 'arm_void_stones': FIST, 'arm_glass_grip': A(L * .5, 0, .05)}


def surf(x, a, out=0.):
    """a point on the sleeve or the fist, and the way out from there"""
    ry = np.interp(x, [0, .10, .20, L, L + .03, L + .09, L + .125], [.068, .066, .060, .052, .050, .052, .036]); rz = np.interp(x, [0, .10, .20, L, L + .03, L + .09, L + .125], [.068, .066, .058, .046, .040, .040, .028])
    c, s = math.cos(a), math.sin(a); n = U(A(0, c / ry, s / rz)); return A(x, ry * c, rz * s) + n * out, n


def frame(d): u = U(np.cross(d, (0, 0, 1) if abs(d[2]) < .9 else (0, 1, 0))); return u, np.cross(d, u)


def curve(P, m):
    """a smooth line through points"""
    P = np.asarray(P, float); Q = np.vstack([P[0] * 2 - P[1], P, P[-1] * 2 - P[-2]]); o = []
    for f in np.linspace(0, len(P) - 1 - 1e-6, m): i = int(f); t = f - i; a, b, c, d = Q[i:i + 4]; o.append(.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    return np.array(o)


class Part:
    """collects shapes for one file; every level draws the same random numbers, so far and near look alike"""
    def __init__(s, k, name): s.k = k; s.lod = k.lod; s.g = np.random.default_rng(sum(map(ord, name))); s.piv = PIVOT.get(name); s.name = name
    def put(s, slot, V, F, smooth=False, want=None, centre=None):
        """want: which way each face should look; centre: or away from there"""
        V = np.asarray(V, float); T = []
        for f in F: T += [(f[0], f[i], f[i + 1]) for i in range(1, len(f) - 1)]
        T = np.array(T); n = np.cross(V[T[:, 1]] - V[T[:, 0]], V[T[:, 2]] - V[T[:, 0]]); m = V[T].mean(1)
        if centre is not None: a, b = centre; d = b - a; t = np.clip(((m - a) @ d) / max(1e-9, d @ d), 0, 1); w = m - (a + t[:, None] * d)
        else: w = np.asarray(want, float)[np.repeat(np.arange(len(F)), [len(f) - 2 for f in F])]
        T[(n * w).sum(1) < 0] = T[(n * w).sum(1) < 0][:, ::-1]
        if s.piv is not None: V = V - s.piv; V = np.stack([V[:, 2], V[:, 1], -V[:, 0]], 1)
        s.k.add(V, T, None, smooth, slot)
    def gem(s, slot, p, d, r, h, sides=6, sharp=(.28, .5), jag=.14, small=False):
        """a cut crystal standing on p along d"""
        g = s.g; d = U(d); u, v = frame(d); t = g.uniform(*sharp); a0 = g.uniform(0, 6.283); kk = 1 + g.uniform(-jag, jag, 8); h1 = g.uniform(-.05, .05, 8); h2 = g.uniform(-.09, .09, 8); tilt = g.normal(0, .28, 2)
        if s.lod and small: return
        n = (sides, 4, 3)[s.lod]; an = a0 + np.arange(n) * 2 * math.pi / n; ring = np.cos(an)[:, None] * u + np.sin(an)[:, None] * v; at = lambda q, z: p + ring * (r * q * kk[:n])[:, None] + d * (h * (z + (h1 if z < .5 else h2)[:n]))[:, None]; R = [at(.72, -.12), at(1., .24), at(.90, 1 - t)] if s.lod == 0 else [at(.8, -.1), at(.95, 1 - t)]; V = np.vstack(R + [p + d * h + (u * tilt[0] + v * tilt[1]) * r])
        F = [(i * n + j, i * n + (j + 1) % n, (i + 1) * n + (j + 1) % n, (i + 1) * n + j) for i in range(len(R) - 1) for j in range(n)] + [((len(R) - 1) * n + j, (len(R) - 1) * n + (j + 1) % n, len(V) - 1) for j in range(n)]
        s.put(slot, V, F, centre=(p, p + d * h * .75))
    def blade(s, slot, a, b, w, t, up, n=18, wob=.10, full=.24):
        """a long flat crystal with a point, cut in many faces"""
        a, b, up = A(*a), A(*b), U(up); d = U(b - a); y = np.cross(up, d); ks = 1 + s.g.normal(0, wob, (n, 6)); sl = s.g.normal(0, .008, (n, 6)); rows = np.arange(n) if s.lod == 0 else np.unique(np.linspace(0, n - 1, max(4, n // (1 + 2 * s.lod))).astype(int)); V = []
        for i in rows:
            f = i / (n - 1); k = math.sin(min(1, .35 + f / full * .65) * math.pi / 2) * max(0, 1 - f ** 3.2) + .006
            for q in range(6): c = q * math.pi / 3; V.append(a + (b - a) * f + (y * math.cos(c) * w + up * math.sin(c) * t) * k * ks[i, q] + d * sl[i, q] * (0 < i < n - 1))
        F = []; m = len(rows)
        for i in range(m - 1):
            for q in range(6): o, p = i * 6 + q, i * 6 + (q + 1) % 6; F += [(o, p, p + 6), (o, p + 6, o + 6)] if (i + q) % 2 else [(o, p, o + 6), (p, p + 6, o + 6)]
        s.put(slot, V, F, centre=(a, b))
    def cord(s, slot, P, r, seg=7, m=12, flat=False, straight=False):
        """a root or tendril through points; r at both ends or along the way"""
        if s.lod: seg, m = 5 - s.lod, max(4, m // (2 * s.lod))
        P = np.asarray(P, float) if straight else curve(P, m); m = len(P); r = np.interp(np.linspace(0, 1, m), np.linspace(0, 1, len(r)), r); T = np.gradient(P, axis=0); u = None; V = []
        for p, t, q in zip(P, T, r):
            t = U(t); u = frame(t)[0] if u is None else U(u - t * (u @ t)); v = np.cross(t, u); V += [p + (u * math.cos(c) + v * math.sin(c)) * q for c in np.arange(seg) * 2 * math.pi / seg]
        V = np.array(V); F = [(i * seg + j, i * seg + (j + 1) % seg, (i + 1) * seg + (j + 1) % seg, (i + 1) * seg + j) for i in range(m - 1) for j in range(seg)]; W = [V[list(f)].mean(0) - P[i // seg:i // seg + 2].mean(0) for i, f in enumerate(F)]; s.put(slot, V, F, not flat, want=W)
    def root(s, slot, pts, r0, r1, out=.008, m=12): s.cord(slot, [surf(min(x, L + .115), a, out)[0] + A(max(0, x - L - .115), 0, 0) for x, a in pts], (r0, r0 * .92, r0 * .7, r1), m=m)
    def band(s, slot, x, out, r, low=-.5):
        """a hoop over the back of the arm"""
        s.cord(slot, [surf(x, a, out)[0] for a in np.linspace(math.asin(low), math.pi - math.asin(low), 9)], (r, r), 6, 20)
    def scales(s, slot, x0, x1, count, r, h, lean=.45, back=-1, out=.004, arc=(0, 6.283), jit=.12, sides=5):
        for i in range(count):
            f = (i + .5) / count; x = x0 + (x1 - x0) * f; a = arc[0] + (i * 2.39996 % 6.283) / 6.283 * (arc[1] - arc[0]); p, n = surf(min(x, L + .115), a, out - .006); s.gem(slot, p, A(back * (1 - lean * .4), 0, 0) + n * lean + s.g.normal(0, jit, 3), r * s.g.uniform(.75, 1.3), h * s.g.uniform(.7, 1.3), sides, (.45, .7), small=i % 3 == 2)
    def bracer(s, stone):
        """the steel bracer with the stone everything grows out of"""
        for x in (.36, .74): s.band('steel', L * x, .004, .0062)
        V = []; F = []; n = 11; xs = (.37, .46, .55, .64, .73)
        for x in xs:
            for a in np.linspace(.25, math.pi - .25, n): V.append(surf(L * x, a, .0065 + .004 * math.sin((x - .37) / .36 * math.pi))[0])
        for i in range(len(xs) - 1): F += [(i * n + j, i * n + j + 1, (i + 1) * n + j + 1, (i + 1) * n + j) for j in range(n - 1)]
        V = np.array(V); s.put('steel', V, F, True, want=[V[list(f)].mean(0) * [0, 1, 1] for f in F]); p, n = surf(L * .55, math.pi / 2, .010)
        for a in np.arange(6) * math.pi / 3: s.gem('steel', p + A(math.cos(a) * .026, math.sin(a) * .019, -.004), A(math.cos(a) * .3, math.sin(a) * .3, 1), .0062, .013, 5, small=True)
        s.gem(stone, p + A(0, 0, -.004), n, .021, .026, 6, (.42, .46), .06)


# ---------------------------------------------------------------- the weapons

def ember_roots(s):
    s.bracer('hot'); g = s.g; q = A(L * .98, 0, .080)
    for i in range(12):
        a = .30 + i * .235; p = surf(L * g.uniform(.12, .62), a, .006)[0]; mid = (p + q) / 2 + A(0, math.cos(a) * .034, .022 + .012 * math.sin(i * 2.2)); e = q + A(.10 + .05 * (i % 4), math.cos(i * 1.9) * .034, math.sin(i * 1.9) * .022)
        s.cord('ember' if i % 3 else 'hot', [p, p * .6 + mid * .4 + A(0, 0, .010), mid, mid * .4 + q * .6 + A(0, math.sin(i * 2.4) * .032, math.cos(i * 1.7) * .018), e], (.0045, .0090, .0110, .0095, .0040), 7, 14)
    for i in range(9): s.root('ember', [(L * .72 + f * (.11 + .05 * g.random()), .4 + i * .29 + math.sin(f * 5 + i) * .3) for f in np.linspace(0, 1, 5)], .0052, .0012, .003, 9)
    for i in range(6): s.root('ember', [(L * .50 - f * L * .52, .55 + i * .42 + math.sin(f * 6 + i) * .25) for f in np.linspace(0, 1, 5)], .0056, .0012, .005, 9)


def ember_blade(s):
    s.blade('hot', (L * .70, 0, .078), (L + .70, 0, .046), .068, .037, (0, 0, 1), 20, .10, .30); s.blade('ember', (L * .66, .022, .092), (L + .46, .034, .080), .036, .025, (.0, .25, 1), 14, .14); s.blade('ember', (L * .66, -.024, .088), (L + .36, -.042, .072), .034, .023, (0, -.3, 1), 12, .14)
    g = s.g
    for i in range(18): f = i / 18; x = L * .80 + (.60 * f); side = 1 if i % 2 else -1; w = .064 * (1 - f * .62); s.gem('ember' if i % 3 else 'hot', A(x, side * w * .72, .078 - .034 * f + g.normal(0, .010)), A(1, side * .34, g.normal(0, .22)), .0105 * (1.15 - f * .5), .060 * (1.2 - f * .5), 5, (.5, .75), small=i % 3 == 0)


def ember_shards(s):
    s.scales('ember', L * .02, L * .98, 46, .0125, .062, .42, -1, .006, (.1, 3.04)); s.scales('hot', L * .55, L + .05, 14, .011, .050, .95, 1, .006, (.5, 2.6))


def storm_roots(s):
    s.bracer('storm'); g = s.g
    for i in range(10): a = 1.57 + (i - 4.5) * .16; e = 1.57 + (i - 4.5) * .56; s.root('storm', [(-.03 + (L * .98 + .03) * f, e + (a - e) * (.2 + .8 * abs(f - .55)) + math.sin(f * 7 + i * 1.9) * .55 * (1 - abs(f - .5))) for f in np.linspace(0, 1, 7)], .0074, .0040, .005, 14)
    s.scales('storm', L * .10, L * .78, 26, .0115, .052, .75, 1, .006)


def storm_crown(s, n, r, h, lean, x, turn):
    for i in range(n):
        a = i * 2 * math.pi / n + turn; p, o = surf(L * x, a, .004); f = s.g.uniform(.82, 1.16); s.gem('storm', p, A(1, 0, 0) + o * (lean * s.g.uniform(.85, 1.15)), r * s.g.uniform(.85, 1.15), h * f, 6, (.26, .40), .10)


def storm_ring(s):
    for i in range(9): a = i * 2 * math.pi / 9; o = A(0, math.cos(a), math.sin(a)); s.gem('spark' if i % 3 == 0 else 'storm', s.piv + o * .150, U(A(1.0, 0, 0) + np.cross(A(1, 0, 0), o) * .5), .0120, .072, 5, (.5, .6))


def void_spikes(s):
    s.scales('void', L * .92, -.02, 60, .024, .105, .50, -1, .002, jit=.14); s.scales('voidlit', L * .90, L * .15, 16, .020, .060, .95, -1, .004, jit=.3); g = s.g
    for i in range(9): x = L * (.10 + .10 * i); a = 1.57 + math.sin(i * 2.2) * .95; p, n = surf(x, a, 0); s.gem('void', p, A(-.85, 0, 0) + n * .85, .026, .165 * g.uniform(.8, 1.15), 5, (.5, .7))


def void_fist(s):
    g = s.g; c = s.piv
    for i in range(64):
        z = 1 - 2 * (i + .5) / 64; a = i * 2.39996; d = A(z, math.sqrt(1 - z * z) * math.cos(a), math.sqrt(1 - z * z) * math.sin(a)); at = c + d * [.094, .104, .090]; back = d[0] < -.35; s.gem('voidlit' if i % 6 == 4 else 'void', at, d + A(-.55 if back else .12, 0, 0) + g.normal(0, .16, 3), .047 * g.uniform(.75, 1.25), (.125 if back else .078) * g.uniform(.75, 1.3), 5 if i % 2 else 6, (.30, .55), .2, small=i % 4 == 3)
    for i in range(4): s.gem('void', c + A(.100, (i - 1.5) * .054, .030), A(1, (i - 1.5) * .10, .14), .042, .112, 6, (.24, .34), .12)          # knuckles
    s.gem('spark', c + A(.050, 0, .096), A(.35, 0, 1), .034, .058, 6, (.4, .5), .08)          # the one light
    # a dark stone around the hand, so no skin shows between the blocks
    m, n = (7, 9) if s.lod == 0 else (5, 7) if s.lod == 1 else (4, 5); V = [c + A(math.cos(u) * .090, math.sin(u) * math.cos(w) * .099, math.sin(u) * math.sin(w) * .086) for u in np.linspace(.12, math.pi - .12, m) for w in np.arange(n) * 2 * math.pi / n]
    s.put('void', V, [(i * n + j, i * n + (j + 1) % n, (i + 1) * n + (j + 1) % n, (i + 1) * n + j) for i in range(m - 1) for j in range(n)] + [tuple(range(n)), tuple(range((m - 1) * n, m * n))], centre=(c, c))


def void_stones(s):
    g = s.g
    for i in range(18): d = U(g.normal(0, 1, 3) + A(.25, 0, .2)); s.gem('voidlit' if i % 3 == 0 else 'void', s.piv + d * g.uniform(.27, .42), g.normal(0, 1, 3), g.uniform(.010, .022), g.uniform(.030, .064), 5, small=i % 2 == 1)


def glass_grip(s):
    s.bracer('glass'); g = s.g
    for i in range(20): p, n = surf(L * g.uniform(.0, 1.0), 1.57 + g.uniform(-1.4, 1.4), .003); s.gem('ice', p, n + A(g.normal(0, .5), 0, .3), g.uniform(.009, .017), g.uniform(.055, .105), 5, (.5, .7), small=i % 3 == 0)
    for i in range(7): s.root('ice', [(L * f, .35 + i * .40 + math.sin(f * 6 + i) * .35) for f in np.linspace(.0, 1.05, 6)], .0070, .0024, .004, 11)


# ---------------------------------------------------------------- the shield: x right, y up, front towards +z; written as (x, front, up)

RIM = A(*[c for p in ((-.36, -.02), (-.33, .17), (-.16, .235), (.08, .245), (.30, .215), (.50, .12), (.565, -.03), (.47, -.17), (.24, -.225), (-.02, -.235), (-.25, -.185)) for c in p]).reshape(-1, 2)
RIM = np.stack([RIM[:, 1] * 1.66, (RIM[:, 0] - .10) * 1.36], 1); RIM = RIM[np.argsort(np.arctan2(RIM[:, 1], RIM[:, 0]))]
CORE = np.array([(math.cos(a) * .165 * k, math.sin(a) * .245 * k) for a, k in zip(np.arange(8) * math.pi / 4 + .2, (1.05, .92, 1.1, .96, 1.04, .9, 1.08, .97))])
BOW = lambda p: -(.15 * (p[..., 0] / .40) ** 2 + .09 * (p[..., 1] / .64) ** 2)


def inside(p, Q): x, y = p; r = False; j = len(Q) - 1; return sum(((Q[i][1] > y) != (Q[j - len(Q) + 1 + i - 1 if False else i - 1][1] > y)) and x < (Q[i - 1][0] - Q[i][0]) * (y - Q[i][1]) / (Q[i - 1][1] - Q[i][1] + 1e-12) + Q[i][0] for i in range(len(Q))) % 2 == 1


def slab(s, slot, Q, thick, inset, dots, bow=BOW, lie=False, edge=.0030, facet=.021):
    """a pane of ice with cut faces: thick, bevelled, bright at its edge"""
    Q = np.asarray(Q, float); n = len(Q); c = Q.mean(0); D = Q - c; I = c + D * (1 - inset / np.linalg.norm(D, axis=1))[:, None]; lo, hi = I.min(0), I.max(0); P = [p for p in s.g.uniform(lo, hi, (dots * 4, 2)) if inside(p, I) and np.linalg.norm(I - p, axis=1).min() > .02][:dots if s.lod == 0 else dots // 3]
    r = delaunay_2d_cdt([Vector(p) for p in I] + [Vector(p) for p in P], [(i, (i + 1) % n) for i in range(n)], [], 1, 1e-6); W = np.array([tuple(p) for p in r[0]]); F = [tuple(f) for f in r[2]]; m = len(W); j = s.g.normal(0, 1, (2, 400))[:, :m]; mid = np.arange(m) >= n; z = bow(W)
    front = np.c_[W, z + thick * .5 + j[0] * facet * np.where(mid, 1, .3)]; back = np.c_[W, z - thick * .5 + j[1] * facet * .7 * np.where(mid, 1, .3)]; out = np.c_[Q, bow(Q)]; V = np.vstack([front, back, out]); o = 2 * m; ic = np.c_[I, bow(I)]
    idx = [int(np.argmin(np.linalg.norm(W - p, axis=1))) for p in I]; Fs = list(F) + [tuple(i + m for i in f) for f in F]; want = [(0, 0, 1)] * len(F) + [(0, 0, -1)] * len(F)
    for i in range(n): k = (i + 1) % n; e = Q[(i, k), :].mean(0) - c; e = U(e); Fs += [(idx[i], idx[k], o + k, o + i), (idx[i] + m, idx[k] + m, o + k, o + i)]; want += [(e[0], e[1], .7), (e[0], e[1], -.7)]
    M = (lambda v: v) if lie else (lambda v: np.stack([v[:, 0], v[:, 2], v[:, 1]], 1)); s.put(slot, M(V), Fs, want=M(np.array(want, float)))
    if edge: s.cord('crack', M(np.vstack([out, out[:1]])), (edge, edge), 4, straight=True)


def petal(i):
    def f(s):
        a = np.arctan2(CORE[:, 1], CORE[:, 0]); t = np.arctan2(RIM[:, 1], RIM[:, 0]); cut = np.linspace(-math.pi, math.pi, 7) + .35; ray = lambda P, w: next(P[k] + (P[(k + 1) % len(P)] - P[k]) * u for k in range(len(P)) for u in [np.cross(P[k], (math.cos(w), math.sin(w))) / (np.cross(P[k], (math.cos(w), math.sin(w))) - np.cross(P[(k + 1) % len(P)], (math.cos(w), math.sin(w))) + 1e-12)] if 0 <= u <= 1 and (P[k] + (P[(k + 1) % len(P)] - P[k]) * u) @ (math.cos(w), math.sin(w)) > 0)
        w0, w1 = cut[i], cut[i + 1]; mod = lambda x: (x - w0) % (2 * math.pi); outer = sorted([(mod(x), tuple(p)) for x, p in zip(t, RIM) if .06 < mod(x) < w1 - w0 - .06]); inner = sorted([(mod(x), tuple(p)) for x, p in zip(a, CORE) if .06 < mod(x) < w1 - w0 - .06], reverse=True)
        Q = [ray(RIM, w0)] + [A(*p) for _, p in outer] + [ray(RIM, w1), ray(CORE, w1)] + [A(*p) for _, p in inner] + [ray(CORE, w0)]; Q = np.array(Q); c = Q.mean(0); Q = c + (Q - c) * .975; slab(s, 'glass', Q, .056, .026, 13)
    return f


def glass_core(s): slab(s, 'glass', CORE * .97, .070, .030, 12)


def glass_cracks(s):
    g = s.g; z = lambda p: A(p[0], BOW(A(*p)) + .046, p[1])
    for i in range(15):
        a = i * .4189 + g.uniform(-.12, .12); e = g.uniform(.20, .46); q = []; w = a
        for f in np.linspace(0, 1, 6): w += g.normal(0, .10); q.append(z((math.cos(w) * e * f * .80, math.sin(w) * e * f * 1.25)))
        s.cord('crack', q, (.0036, .0026, .0008), 4, 9)
    for k in (.055, .12, .21): q = [z((math.cos(a) * k * u, math.sin(a) * k * 1.3 * u)) for a, u in zip(np.linspace(0, 6.283, 13), g.uniform(.84, 1.16, 13))]; q[-1] = q[0]; s.cord('crack', q, (.0018, .0018), 4, 26)


def glass_disc(s):
    Q = np.array([(math.cos(a) * r, math.sin(a) * r) for a, r in zip(np.arange(14) * math.pi / 7, .40 + s.g.uniform(-.035, .035, 14))]); slab(s, 'glass', Q, .070, .075, 26, lambda p: p[..., 0] * 0, True, .0042, .010)
    for i in range(7): a = i * .8976 + .2; s.gem('ice', A(math.cos(a) * .35, math.sin(a) * .35, 0), A(math.cos(a + .9), math.sin(a + .9), 0), .024, .150, 5, (.5, .7))


PARTS = {'arm_ember_roots': ember_roots, 'arm_ember_blade': ember_blade, 'arm_ember_shards': ember_shards, 'arm_storm_roots': storm_roots,
         'arm_storm_crown_a': lambda s: storm_crown(s, 12, .0205, .300, .30, .74, .0), 'arm_storm_crown_b': lambda s: storm_crown(s, 13, .0170, .225, .66, .80, .24), 'arm_storm_ring': storm_ring,
         'arm_void_spikes': void_spikes, 'arm_void_fist': void_fist, 'arm_void_stones': void_stones, 'arm_glass_grip': glass_grip, 'arm_glass_core': glass_core, 'arm_glass_cracks': glass_cracks, 'arm_glass_disc': glass_disc}
PARTS.update({'arm_glass_petal_%d' % i: petal(i) for i in range(6)})


def make(name, folder, lods=3, reach=.09, samples=18):
    """lays out every level, bakes shade and edge wear at ten times the size and writes the LKM1 file"""
    res = []
    for lod in range(lods):
        k = kitlib.Kit(3, lod); PARTS[name](Part(k, name)); V, T, rnd, sm, sl, uv, pc = k.arrays(); e = np.cross(V[T[:, 1]] - V[T[:, 0]], V[T[:, 2]] - V[T[:, 0]]); ok = np.linalg.norm(e, axis=1) > 1e-12; T, sm, sl, pc = T[ok], sm[ok], sl[ok], pc[ok]
        N, _ = kitlib._corner(V * SCALE, T, sm); a, w = kitlib.bake(V * SCALE, T, N, reach * SCALE, samples if lod == 0 else 8, False, pc); C = np.ones((len(T), 3, 4)); C[..., 0] = a ** 1.1 if lod == 0 else .3 + .7 * a; C[..., 1] = w if lod == 0 else .5 + (w - .5) * .4; C[..., 2] = rnd[T]; res.append((V, T, N, C, sl, k.slots, uv))
    p = os.path.join(folder, name + '.bytes'); kitlib.write(p, res); b = open(p, 'rb').read(); print('KIT', name, 'points', int.from_bytes(b[8:12], 'little'), 'tris', [len(r[1]) for r in res], 'kb', len(b) // 1024, 'slots', res[0][5], 'lo', res[0][0].min(0).round(3), 'hi', res[0][0].max(0).round(3), flush=True); return res[0]


# ---------------------------------------------------------------- pictures

SKIN = {'ember': ((.45, .02, .015), .12, (1, .10, .02), .55), 'hot': ((.6, .10, .02), .15, (1, .34, .05), 1.5), 'storm': ((.10, .62, .60), .08, (.02, .55, .55), .35), 'spark': ((.9, .95, 1), .2, (.7, .8, 1), 5.), 'void': ((.014, .011, .020), .22, (.2, .05, .5), .02), 'voidlit': ((.05, .02, .10), .2, (.42, .10, 1), 1.3), 'glass': ((.62, .84, .95), .04, (.2, .5, .7), .06), 'ice': ((.62, .84, .95), .08, (.2, .5, .7), .10), 'crack': ((.9, 1, 1), .3, (.65, .92, 1), 2.2), 'steel': ((.34, .34, .35), .32, None, 0), 'sleeve': ((.055, .045, .042), .7, None, 0), 'hand': ((.42, .27, .20), .5, None, 0)}


def picture(kind, res, folder):
    sc = bpy.context.scene; mats = {}
    for o in list(bpy.data.objects): bpy.data.objects.remove(o, do_unlink=True)
    def mat(n):
        if n in mats: return mats[n]
        c, r, e, p = SKIN[n]; m = bpy.data.materials.new(n); m.use_nodes = True; I = m.node_tree.nodes['Principled BSDF'].inputs; I['Base Color'].default_value = (*c, 1); I['Roughness'].default_value = r; I['Metallic'].default_value = 1. if n == 'steel' else 0.; I['Coat Weight'].default_value = .5 if n not in ('steel', 'sleeve', 'hand') else 0
        if e: I['Emission Color'].default_value = (*e, 1); I['Emission Strength'].default_value = p
        if n in ('glass', 'ice'): I['Alpha'].default_value = .42
        mats[n] = m; return m
    def show(r, at, stand):
        V, T, N, C, sl, names, uv = r; me = bpy.data.meshes.new('m'); me.from_pydata((V + at).tolist(), [], T.tolist()); me.update(); [me.materials.append(mat(n)) for n in names]; me.polygons.foreach_set('material_index', sl.astype(np.int32)); me.polygons.foreach_set('use_smooth', [True] * len(T)); me.normals_split_custom_set(N.reshape(-1, 3).tolist()); o = bpy.data.objects.new('o', me); sc.collection.objects.link(o)
    arm = kitlib.Kit(1, 0); arm.lathe(0, 0, [(.045, -L), (.052, -L + .02), (.060, -.20), (.066, -.10), (.068, .0), (.062, .10), (.03, .16)], 22, 'sleeve', 0); arm.lathe(0, 0, [(.022, -L - .118), (.040, -L - .10), (.043, -L - .05), (.034, -L)], 16, 'hand', 0); V, T, rnd, sm, sl, uv, pc = arm.arrays(); N, _ = kitlib._corner(V, T, sm); turn = lambda p: A(p[2], p[1], -p[0])
    show((V, T, N, None, sl, arm.slots, uv), A(0, 0, 0), False); size = .85; look = A(.03, 0, -.33)
    for n, r in res.items():
        if n == 'arm_glass_disc': show(r, A(1.05, .1, .05), True)
        elif PIVOT.get(n) is None: show(r, A(.22, 0, -.14), True); size, look = 1.75, A(.42, 0, -.12)
        else: show(r, turn(PIVOT[n]), False)
    wo = bpy.data.worlds.new('w'); sc.world = wo; wo.use_nodes = True; wo.node_tree.nodes['Background'].inputs[0].default_value = (.13, .14, .16, 1)
    for loc, e, sz in (((1.6, 1.8, 1.6), 34, .8), ((-2.0, 1.4, .8), 14, 1.4), ((.4, -2.2, 1.8), 30, 1.)): l = bpy.data.lights.new('l', 'AREA'); l.energy = e * size * size; l.size = sz * size; q = bpy.data.objects.new('l', l); q.location = Vector(loc) * size + Vector(look); q.rotation_euler = (Vector(look) - q.location).to_track_quat('-Z', 'Y').to_euler(); sc.collection.objects.link(q)
    for i, d in enumerate(((1.4, .9, .35), (.55, 1.5, .10)) if kind != 'glass' else ((.5, 1.5, .25), (-1.1, -1.3, .30))):
        cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.lens = 62; cam.location = Vector(look) + Vector(d).normalized() * size * 2.0; cam.rotation_euler = (Vector(look) - cam.location).to_track_quat('-Z', 'Y').to_euler(); sc.render.engine = 'CYCLES'; sc.cycles.device = 'CPU'; sc.cycles.samples = 20; sc.cycles.use_denoising = True; sc.render.threads_mode = 'FIXED'; sc.render.threads = 4; sc.cycles.max_bounces = 6; sc.cycles.transparent_max_bounces = 12; sc.render.resolution_x, sc.render.resolution_y = 620, 620; sc.view_settings.view_transform = 'Standard'; sc.render.image_settings.file_format = 'JPEG'; sc.render.image_settings.quality = 90; sc.render.filepath = os.path.join(folder, 'part_%s_%d.jpg' % (kind, i)); bpy.ops.render.render(write_still=True)


if __name__ == '__main__':
    a = [x for x in sys.argv[sys.argv.index('--') + 1:] if not x.startswith('+')]; os.makedirs(a[0], exist_ok=True)
    for kind in a[2:] or ('ember', 'storm', 'void', 'glass'):
        res = {n: make(n, a[0]) for n in PARTS if n.startswith('arm_' + kind)}
        if a[1] != '-': os.makedirs(a[1], exist_ok=True); picture(kind, res, a[1])
        print('DONE', kind, flush=True)
