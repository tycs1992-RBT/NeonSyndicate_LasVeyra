"""Look Revamp: the later forms of the crystal gauntlets as game parts, after the owner's pictures 26 to 31: Ember claws, Storm
whip, Void scythe, Glass bow. arm_parts.py made the first four; axes, slots, levels and file format are the same.

blender -b --factory-startup -t 4 -P arm_forms.py -- <folder for .bytes> <folder for pictures or -> [+lib=<folder of kitlib.py>] [+wear=<Look/Wardrobe>] [+views=close,play] [+pair=scythe:fans:0.55] [names]
names: claws whip scythe bow, ranks, core, glint hob skein, maul spear hook fans, crew (or the start of a part's name)

Everything on an arm is laid out along an arm that points along +x (elbow at 0, wrist at L), +y is the thumb side and +z the
back of the hand. In the game the arm points along -y, +x is the back of the right hand and +z the thumb. The upper arm uses
the same axes with the shoulder at 0. A part grows out of its pivot (PIVOT below, the same numbers as LookArmRules.Forms.cs).
Loose parts (LOOSE) are placed by the game: they point along +y here, which is +z (ahead) in the game.
"""
import sys
sys.dont_write_bytecode = True
import os, math
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import arm_parts as ap
from arm_parts import A, U, L, FIST, surf, frame, curve

PI = math.pi
SEC = {'blade': ((1, 0), (.46, .92), (-.46, .92), (-1, 0), (-.46, -.92), (.46, -.92)), 'claw': ((0, 1), (.82, .36), (.60, -.42), (0, -1), (-.60, -.42), (-.82, .36)),
       'dia': ((1, 0), (0, 1), (-1, 0), (0, -1)), 'slab': ((1, -.7), (.84, .62), (0, 1.1), (-.84, .62), (-1, -.7)), 'tri': ((0, 1), (.87, -.5), (-.87, -.5)), 'hex': tuple((math.cos(a), math.sin(a)) for a in np.arange(6) * PI / 3)}
LEAF = ((-.10, .55), (.20, 1.), (.56, .74))          # a scale: broad low down, long point
THORN = ((-.08, .80), (.12, 1.), (.50, .55))         # a thorn: thin all the way
PRISM = ((-.10, .86), (.10, 1.), (.72, .92))         # a grown crystal: straight sides, short point
CHUNK = ((-.12, .72), (.30, 1.), (.66, .82))         # a heavy black block


class Form(ap.Part):
    """the shapes of arm_parts with cleaner cuts for long things; keep = the coarsest level that still has the piece"""

    def put(s, slot, V, F, smooth=False, want=None, centre=None):
        """s.fix = (matrix, origin) turns or scales everything a part draws, before its pivot is taken off"""
        fix = getattr(s, 'fix', None)
        if fix is not None: M, o = fix; V = (np.asarray(V, float) - o) @ M.T; centre = None if centre is None else ((np.asarray(centre[0], float) - o) @ M.T, (np.asarray(centre[1], float) - o) @ M.T); want = None if want is None else np.asarray(want, float) @ M.T
        super().put(slot, V, F, smooth, want, centre)

    def shard(s, slot, p, d, up, w, t, h, prof=LEAF, sides=4, keep=1, bend=0., jag=.10):
        """a cut crystal on p along d: w wide, t thick towards up, h long; bend moves its point towards up"""
        g = s.g; d = U(d); up = np.asarray(up, float); up = U(up - d * (up @ d)) if np.linalg.norm(np.cross(up, d)) > 1e-3 else frame(d)[0]; sd = np.cross(d, up); k = 1 + g.uniform(-jag, jag, (4, 8)); z = g.uniform(-.045, .045, (4, 8)); tip = g.normal(0, .16, 2); off = g.uniform(-.25, .25)
        if s.lod > keep: return
        n = sides if s.lod == 0 else 4 if s.lod == 1 else 3; prof = prof if s.lod == 0 else (prof[0], prof[-1]) if s.lod == 1 else ((prof[1][0] * .5, 1.12),); an = np.arange(n) * 2 * PI / n + (off if n > 4 else 0); V = []
        for i, (f, q) in enumerate(prof):
            for j, a in enumerate(an): V.append(p + (sd * math.cos(a) * w + up * math.sin(a) * t) * q * k[i, j] + d * h * (f + (z[i, j] if 0 < i or s.lod == 0 else 0)) + up * bend * h * max(0, f) ** 2)
        m = len(prof); V.append(p + d * h + sd * tip[0] * w + up * (tip[1] * t + bend * h)); F = [(i * n + j, i * n + (j + 1) % n, (i + 1) * n + (j + 1) % n, (i + 1) * n + j) for i in range(m - 1) for j in range(n)] + [((m - 1) * n + j, (m - 1) * n + (j + 1) % n, m * n) for j in range(n)]
        s.put(slot, np.array(V), F, centre=(p, p + d * h * .7 + up * bend * h * .4))

    def prism(s, slot, a, b, r, sides=6, end=(.17, .17), keep=2, jag=.08):
        """a crystal with a point at both ends"""
        g = s.g; a, b = np.asarray(a, float), np.asarray(b, float); d = U(b - a); u, v = frame(d); h = np.linalg.norm(b - a); k = 1 + g.uniform(-jag, jag, (2, 8)); z = g.uniform(-.03, .03, (2, 8)); a0 = g.uniform(0, 6.283)
        if s.lod > keep: return
        n = (sides, 4, 3)[s.lod]; an = np.arange(n) * 2 * PI / n + a0; ring = np.cos(an)[:, None] * u + np.sin(an)[:, None] * v; at = lambda f, i: a + ring * (r * k[i, :n])[:, None] + d * (h * (f + z[i, :n]))[:, None]
        if s.lod == 2: V = np.vstack([at(.45, 0), a[None], b[None]]); F = [(j, (j + 1) % n, n) for j in range(n)] + [(j, (j + 1) % n, n + 1) for j in range(n)]
        else: V = np.vstack([at(end[0], 0), at(1 - end[1], 1), a[None], b[None]]); F = [(j, (j + 1) % n, 2 * n) for j in range(n)] + [(j, (j + 1) % n, n + (j + 1) % n, n + j) for j in range(n)] + [(n + j, n + (j + 1) % n, 2 * n + 1) for j in range(n)]
        s.put(slot, V, F, centre=(a + d * h * .1, b - d * h * .1))

    def loft(s, slot, path, up, w, t, sec='blade', n=14, wob=.07, slip=.004, span=(0., 1.), skew=(0., 0.), keep=2, cap=True, m=40):
        """a long crystal along a bent line. w and t: half width (across) and half thickness (towards up) along the way; span: which part of
        the line; skew: how slanted its two ends are cut. Returns points and directions along the line for things that grow on it."""
        g = s.g; C = curve(path, m) if len(path) > 2 else np.linspace(path[0], path[-1], m); Q = np.array(SEC[sec], float); kk = 1 + g.normal(0, wob, (n, len(Q))); sl = g.normal(0, slip, (n, len(Q)))
        if s.lod > keep: return
        idx = np.arange(n) if s.lod == 0 else np.unique(np.round(np.linspace(0, n - 1, max(3, int(n * (.5 if s.lod == 1 else .26))))).astype(int)); pick = np.arange(len(Q)) if s.lod == 0 or len(Q) < 5 else np.array([0, 1, 3, 4] if s.lod == 1 else [0, 2, 4]); V = []; O = []
        for i in idx:
            f = i / (n - 1); q = span[0] + (span[1] - span[0]) * f; p, T, up1, sd = s.at(C, q, up); a, b = np.interp(q, np.linspace(0, 1, len(w)), w), np.interp(q, np.linspace(0, 1, len(t)), t); cut = skew[0] * (1 - f) ** 4 + skew[1] * f ** 4; O.append(p)
            for j in pick: V.append(p + (sd * Q[j, 0] * a + up1 * Q[j, 1] * b) * kk[i, j] + T * (sl[i, j] * (0 < i < n - 1) + cut * Q[j, 0] * a))
        V = np.array(V); O = np.array(O); k = len(pick); F = []; W = []
        for i in range(len(idx) - 1):
            for j in range(k): o, p = i * k + j, i * k + (j + 1) % k; F += [(o, p, p + k), (o, p + k, o + k)] if (i + j) % 2 else [(o, p, o + k), (p, p + k, o + k)]; c = (O[i] + O[i + 1]) / 2; W += [V[[o, p, o + k, p + k]].mean(0) - c] * 2
        if cap:
            for e, sg in ((0, -1), (len(idx) - 1, 1)): F.append(tuple(e * k + j for j in range(k))); W.append((O[-1] - O[-2] if sg > 0 else O[0] - O[1]))
        s.put(slot, V, F, want=W)

    def at(s, C, q, up):
        """point, direction, up and side on a line at q (0 to 1); up may be a rule that gives the way out of a round body"""
        m = len(C); x = min(max(q, 0), 1) * (m - 1); i = min(int(x), m - 2); p = C[i] + (C[i + 1] - C[i]) * (x - i); a, b = max(0, i - 1), min(m - 1, i + 2); T = U(C[b] - C[a]); u = np.asarray(up(p) if callable(up) else up, float); u = U(u - T * (u @ T)); return p, T, u, np.cross(T, u)

    def cord(s, slot, P, r, seg=7, m=12, flat=False, straight=False, keep=2):
        """roots thin out with distance: every second one is gone on the coarsest level when keep is 1"""
        if s.lod > keep: return
        if s.lod == 2: P = np.asarray(P, float); P = P[np.unique(np.round(np.linspace(0, len(P) - 1, 3)).astype(int))] if straight and len(P) > 6 and np.linalg.norm(P[0] - P[-1]) > 1e-6 else P; m = min(m, 7)
        super().cord(slot, P, r, seg, m, flat, straight)

    def root(s, slot, pts, r0, r1, out=.008, m=12, seg=7, keep=2): s.cord(slot, [surf(min(x, L + .115), a, out)[0] + A(max(0, x - L - .115), 0, 0) for x, a in pts], (r0, r0 * .92, r0 * .7, r1), seg, m, keep=keep)

    def bracer(s, stone):
        """the same steel bracer and stone as on the first four forms, with cheaper far levels"""
        if s.lod == 0: super().bracer(stone); return
        n, xs = ((6, (.37, .55, .73)), (4, (.37, .73)))[s.lod - 1]; V = np.array([surf(L * x, a, .0090)[0] for x in xs for a in np.linspace(.25, PI - .25, n)]); F = [(i * n + j, i * n + j + 1, (i + 1) * n + j + 1, (i + 1) * n + j) for i in range(len(xs) - 1) for j in range(n - 1)]; s.put('steel', V, F, True, want=[V[list(f)].mean(0) * [0, 1, 1] for f in F]); p, q = surf(L * .55, PI / 2, .010)
        if s.lod == 1: [s.cord('steel', [surf(L * x, a, .004)[0] for a in np.linspace(-.5, PI + .5, 7)], (.0062, .0062), 5, 14, straight=False) for x in (.36, .74)]
        ap.Part.gem(s, stone, p + A(0, 0, -.004), q, .021, .026, 6, (.42, .46), .06)

    def scale(s, slot, x, a, w, h, lean=.45, back=-1, t=.55, out=.0, prof=LEAF, keep=1, bend=.10, sides=4, twist=0.):
        """one scale on the sleeve at x and angle a (a quarter turn = the back of the hand), leaning out of the skin by lean"""
        p, n = surf(min(x, L + .115), a, out - .004); u = np.cross(n, (1, 0, 0)); s.shard(slot, p, A(back, 0, 0) + n * lean + u * twist, n, w, w * t, h, prof, sides, keep, bend)


free = lambda x, a, r=.036: math.hypot(x - L * .55, (a - PI / 2) * .062) > r          # the place of the stone and the core stays open


def cover(s, slot, x0, x1, n, w, h, lean, arc=(0., 6.283), back=-1, t=.55, prof=LEAF, sides=4, jit=.14, keep=lambda i: 1 if i % 3 else 2, grow=lambda x, a: 1., bend=.10, seed=0, open_=.036):
    """scales spread evenly over the sleeve, overlapping like the scales of a cone"""
    g = s.g
    for i in range(n):
        f = (i + .5) / n; x = x0 + (x1 - x0) * f + g.normal(0, .004); a = arc[0] + ((i + seed) * 2.39996 % 6.283) / 6.283 * (arc[1] - arc[0]); k = g.uniform(.78, 1.24); q = grow(x, a); tw = g.normal(0, jit); ln = lean * g.uniform(.8, 1.25)
        if free(x, a, open_) and q > 0: s.scale(slot, x, a, w * k * q ** .5, h * k * q, ln, back, t, 0, prof, keep(i), bend, sides, tw)
        else: g.uniform(0, 1, 20)


# ---------------------------------------------------------------- Ember claws

def claws_roots(s):
    s.bracer('hot'); g = s.g
    for i in range(3):          # tendons from the stone to the roots of the claws
        a = PI / 2 - (i - 1) * .62; s.root('hot' if i == 1 else 'ember', [(L * .60, PI / 2 - (i - 1) * .30), (L * .74, PI / 2 - (i - 1) * .75), (L * .90, a - (i - 1) * .12), (L + .02, a), (L + .055, a + .04)], .0088, .0060, .006, 13)
    for i in range(5):          # veins that feed on the arm behind the stone
        b = (i - 2) * .46; s.root('ember' if i % 3 else 'hot', [(L * .52 - f * L * (.44 + .06 * (i % 3)), PI / 2 + b * (.45 + f * 1.25) + math.sin(f * 7 + i * 2.1) * .16) for f in np.linspace(0, 1, 6)], .0070, .0016, .004, 11, 6, 1)
    for i in range(4):          # and the finer ones over the back of the hand
        a = .65 + i * .60; s.root('ember', [(L * .80 + f * (.095 + .02 * (i % 2)), a + math.sin(f * 6 + i * 1.7) * .22) for f in np.linspace(0, 1, 5)], .0046, .0012, .002, 8, 5, 0)
    cover(s, 'ember', L * .02, L * .40, 9, .0200, .074, .40, (.05, 3.09), jit=.12); cover(s, 'hot', L * .06, L * .36, 3, .0100, .050, .62, (.3, 2.8), prof=THORN, keep=lambda i: 0)


def claws_spikes(s):
    g = s.g
    for row, (x, n, w, h, lean, sl) in enumerate(((L * .80, 11, .0165, .098, .62, 'ember'), (L * .93, 11, .0150, .080, .86, 'ember'), (L * .87, 9, .0085, .066, .98, 'hot'))):
        for i in range(n):
            a = (i + .5 * (row % 2)) * 2 * PI / n + .28 * row; q = .52 + .48 * max(0, math.sin(a) * .75 + .25 + .45 * abs(math.cos(a))); k = g.uniform(.84, 1.20); s.scale(sl, x + g.normal(0, .003), a, w * k * (.8 + .2 * q), h * k * q, lean * g.uniform(.85, 1.15), -1, .58, .002, THORN if row == 2 else LEAF, 0 if row == 2 else 2 if i % 2 else 1, .12, 5 if row < 2 else 4, g.normal(0, .16))
    for i in range(13):         # knuckle plates around the feet of the claws
        y = (i % 5 - 2) * .0165 + g.normal(0, .002); x = L + .012 + .024 * (i // 5) + g.normal(0, .003); a = PI / 2 - y / .052; s.scale('ember' if i % 4 else 'hot', x, a, .0135, .040 * g.uniform(.85, 1.2), .55, 1, .6, .002, LEAF, 1 if i % 2 else 0, .1)


CLAW = lambda q, k=1.: [A(L + .004, q * .032, .022), A(L + .052, q * .050, .060), A(L + .134 * k, q * .072, .094), A(L + .240 * k, q * .094, .104), A(L + .348 * k, q * .110, .080), A(L + .446 * k, q * .118, .022), A(L + .508 * k, q * .120, -.044)]


def claw(i):
    def f(s):
        q = i - 1; k = 1.07 if q == 0 else .97; P = CLAW(q, k); g = s.g; C = curve(P, 40); up0 = (0, 0, 1); dep = (.0170, .0320, .0365, .0325, .0250, .0145, .0004); thk = (.0125, .0205, .0205, .0165, .0120, .0065, .0003); D = lambda u: np.interp(u, np.linspace(0, 1, 7), dep); W = lambda u: np.interp(u, np.linspace(0, 1, 7), thk)
        s.loft('hot', P, up0, thk, dep, 'claw', 12, .09, .007)
        for j in range(5):      # five great scales over the back; the light shows between them and along the inner edge
            u = -.02 + j * .128; p, T, up, sd = s.at(C, u, up0); s.shard('ember', p + up * D(max(u, .05)) * .52, T + up * (.24 - .10 * u), up, W(max(u, .1)) * 1.06, D(max(u, .1)) * .46, .138 * (1.10 - .62 * u) * g.uniform(.94, 1.08), LEAF, 5, 2 if j in (0, 2) else 1, .0)
        for j in range(6):
            u = .03 + (j // 2) * .175 + .07 * (j % 2); sg = 1 if j % 2 else -1; p, T, up, sd = s.at(C, u, up0); s.shard('ember', p + sd * sg * W(u) * .55 - up * D(u) * .02, T + sd * sg * .02 + up * .06, sd * sg, D(u) * .60, W(u) * .40, .132 * (1.05 - .50 * u) * g.uniform(.92, 1.10), LEAF, 5, 1 if j in (0, 3, 4) else 0, .0)
    return f


# ---------------------------------------------------------------- Storm whip

def helix(x, out=.012):
    """the line the chain winds around the sleeve on; it passes beside the stone"""
    a = PI / 2 + (x - .100) / .090 * 2 * PI; lift = .009 * math.exp(-((x - .147) / .052) ** 4); return surf(min(x, L + .1), a, out + lift)[0]


def whip_roots(s):
    s.bracer('storm'); g = s.g
    for i in range(6): a = PI / 2 + (i - 2.5) * .52; s.root('storm', [(-.015 + (L * 1.02 + .015) * f, a + math.sin(f * 6.5 + i * 1.9) * .42 * (1 - .6 * abs(f - .5))) for f in np.linspace(0, 1, 7)], .0068, .0036, .004, 13, 6, 2 if i % 2 else 1)
    cover(s, 'storm', L * .04, L * .98, 24, .0082, .050, .85, (-.4, 3.54), back=1, t=1., prof=PRISM, sides=6, jit=.2, keep=lambda i: 1 if i % 2 else 0)


def whip_coil(s):
    n = 19; xs = np.linspace(.004, .276, n + 1)
    for i in range(n):
        a, b = helix(xs[i]), helix(xs[i + 1]); d = b - a; mid = (a + b) / 2; o = U(mid * [0, 1, 1]); s.prism('storm', a + d * .04 + o * .003, b - d * .04 + o * .003, .0135 if i % 3 else .0160, 6, (.22, .22), 2 if i % 2 else 1)
        if i % 2 == 0: s.shard('storm', mid + o * .008, o + U(d) * .55, U(d), .0062, .0062, .034, PRISM, 5, 0)
        s.prism('spark', a - d * .05 + o * .003, a + d * .05 + o * .003, .0058, 4, (.45, .45), 0)
    s.cord('steel', [helix(x) for x in np.linspace(xs[0], xs[-1], 40)], (.0042, .0042), 5, 52, keep=1)


def whip_cage(s):
    """prisms that close around the fist and hold the light the chain hangs on"""
    g = s.g; n = 8; tip = A(L + .215, 0, 0)
    for i in range(n):
        a = i * 2 * PI / n + .2; o = A(0, math.cos(a), math.sin(a)); side = A(0, -math.sin(a), math.cos(a)); belly = A(L + .088 + .012 * (i % 2), 0, 0) + o * .092; foot = surf(L * .90, a, -.002)[0]
        s.prism('storm', foot, belly + A(.026, 0, 0) + o * .004, .0145, 6, (.10, .20)); s.prism('storm', belly - A(.030, 0, 0) + o * .002, tip - A(.022, 0, 0) + o * .018, .0125, 6, (.20, .14)); s.shard('storm', belly - A(.006, 0, 0), o + A(-.30, 0, 0), side, .0100, .0100, .052 * g.uniform(.85, 1.25), PRISM, 6, 1 if i % 2 else 0)
        s.shard('storm', surf(L * .96, a + .39, .002)[0], A(.55, 0, 0) + (o + side * .4) * .8, o, .0085, .0085, .058 * g.uniform(.8, 1.25), PRISM, 6, 1 if i % 2 else 0)
    s.prism('spark', tip - A(.045, 0, 0), tip + A(.030, 0, 0), .0165, 6, (.42, .42)); s.prism('steel', tip - A(.016, 0, 0), tip + A(.014, 0, 0), .0225, 8, (.2, .2), 1)


def whip_ring(s):
    n = 8
    for i in range(n): a = i * 2 * PI / n; o = A(0, math.cos(a), math.sin(a)); q = np.cross(A(1, 0, 0), o); c = s.piv + o * .078; s.prism('storm', c - q * .034, c + q * .034, .0098, 6, (.26, .26), 2 if i % 2 else 1); s.shard('spark' if i % 2 else 'storm', c + o * .004, o + A(-.7, 0, 0), q, .0060, .0060, .036, PRISM, 4, 0)


def whip_link(s):
    """one charged bundle of the chain: 16 cm, pointing ahead, turned around its middle"""
    s.fix = (np.diag([1.5, 1., 1.5]), A(0, 0, 0))
    s.prism('storm', A(-.003, -.078, 0), A(.003, .084, 0), .0205, 6, (.20, .34))
    for i, (a, y0, y1, r) in enumerate(((.5, -.062, .040, .0118), (2.6, -.034, .066, .0108), (4.5, -.058, .018, .0128))): o = A(math.cos(a), 0, math.sin(a)); s.prism('storm', A(0, y0, 0) + o * .014, A(0, y1, 0) + o * .025, r, 6, (.18, .36), 1 if i < 2 else 0)
    for y in (-.086, .092): s.prism('spark', A(0, y - .014, 0), A(0, y + .014, 0), .0082, 4, (.45, .45), 1)


def whip_tip(s):
    """the hooked end; its pivot is where the last link holds it"""
    s.fix = (np.eye(3) * 1.45, A(0, 0, 0))
    P = [A(0, .0, 0), A(0, .085, .014), A(0, .195, .034), A(0, .300, .022), A(0, .368, -.042), A(0, .376, -.128), A(0, .330, -.196)]; dep = (.0170, .0330, .0410, .0360, .0260, .0145, .0003); thk = (.0130, .0205, .0205, .0165, .0115, .0065, .0003); C = curve(P, 40); D = lambda u: np.interp(u, np.linspace(0, 1, 7), dep); up0 = (0, 0, 1); s.loft('storm', P, up0, thk, dep, 'claw', 13, .07, .005)
    s.loft('storm', [A(0, .175, .040), A(0, .188, .088), A(0, .160, .134), A(0, .112, .160)], (0, 1, 0), (.0110, .0115, .0070, .0003), (.0190, .0180, .0100, .0003), 'claw', 8, .06, .003)
    for i in range(4): a = i * PI / 2 + .6; o = A(math.cos(a), 0, math.sin(a)); s.prism('storm', A(0, -.034, 0) + o * .012, A(0, .070 + .022 * (i % 2), 0) + o * .027, .0112, 6, (.18, .34), 1 if i % 2 else 0)
    for i in range(3): u = .50 + i * .13; p, T, up, sd = s.at(C, u, up0); s.shard('storm', p + up * D(u) * .60, up + T * -.50, T, .0085, .0115, .060 * (1.25 - .6 * u), THORN, 4, 0)
    s.prism('spark', A(0, -.040, 0), A(0, .030, 0), .0125, 6, (.4, .4), 1); s.cord('spark', [s.at(C, u, up0)[0] - s.at(C, u, up0)[2] * D(u) * .97 for u in np.linspace(.12, .97, 9)], (.0026, .0038, .0012), 4, 14, keep=1)


# ---------------------------------------------------------------- Void scythe

HAFT = A(L + .300, .0, .0)
ROLL = math.radians(18); YAW = math.radians(58)


def LEAN(p, o=None):
    """the blade sweeps out to the side of the arm, as on a real scythe: a plane that holds the arm is only an edge to the player behind him"""
    o = HAFT if o is None else o; x, y, z = np.asarray(p, float) - o; x, z = x * math.cos(YAW) - z * math.sin(YAW), x * math.sin(YAW) + z * math.cos(YAW); return o + A(x, y * math.cos(ROLL) - z * math.sin(ROLL), y * math.sin(ROLL) + z * math.cos(ROLL))


BLADE = [LEAN(p) for p in (A(.505, -.215, 0), A(.590, -.150, 0), A(.715, -.075, 0), A(.850, .045, 0), A(.935, .220, 0), A(.940, .420, 0), A(.860, .610, 0), A(.725, .745, 0))]


def scythe_spikes(s):
    s.bracer('voidlit'); g = s.g
    cover(s, 'void', L * .96, -.015, 44, .0230, .088, .46, (0, 6.283), t=.62, prof=CHUNK, sides=5, jit=.18, keep=lambda i: 2 if i % 4 == 0 else 1 if i % 4 < 3 else 0, grow=lambda x, a: .62 + .38 * max(0, math.sin(a)) ** .5, bend=.06); cover(s, 'voidlit', L * .92, L * .06, 7, .0080, .040, .95, (0, 6.283), t=.8, prof=THORN, sides=4, jit=.3, keep=lambda i: 1 if i % 3 == 0 else 0, seed=3)
    for i in range(6):          # a crest of small blades along the outside of the arm
        x = L * (.90 - .165 * i); p, n = surf(x, PI / 2 + (.34 if i in (2, 3) else .10) * (1 if i % 2 else -1), .002); h = .082 + .013 * i; s.loft('void', [p - n * .010, p + n * h * .40 - A(h * .24, 0, 0), p + n * h * .72 - A(h * .66, 0, 0), p + n * h * .80 - A(h * 1.18, 0, 0)], np.cross(n, (1, 0, 0)), (.0270, .0330, .0240, .0004), (.0175, .0180, .0120, .0003), 'blade', 6, .10, .004, keep=2)


def scythe_fist(s):
    g = s.g; c = s.piv; n = 40
    for i in range(n):
        z = 1 - 2 * (i + .5) / n; a = i * 2.39996; d = A(z, math.sqrt(1 - z * z) * math.cos(a), math.sqrt(1 - z * z) * math.sin(a)); at = c + d * [.070, .066, .056]; bk = d[0] < -.3; s.shard('voidlit' if i % 13 == 3 else 'void', at, d + A(-.7 if bk else .35, 0, 0) + g.normal(0, .14, 3), (1, 0, 0) if abs(d[0]) < .8 else (0, 0, 1), .0300 * g.uniform(.8, 1.2), .0270 * g.uniform(.8, 1.2), (.074 if bk else .056) * g.uniform(.8, 1.25), CHUNK, 5 + i % 2, 2 if i % 5 == 0 else 1 if i % 2 else 0, jag=.16)
    m, k = ((6, 8), (4, 6), (3, 4))[s.lod]; V = [c + A(math.cos(u) * .072, math.sin(u) * math.cos(w) * .068, math.sin(u) * math.sin(w) * .057) for u in np.linspace(.12, PI - .12, m) for w in np.arange(k) * 2 * PI / k]
    s.put('void', V, [(i * k + j, i * k + (j + 1) % k, (i + 1) * k + (j + 1) % k, (i + 1) * k + j) for i in range(m - 1) for j in range(k)] + [tuple(range(k)), tuple(range((m - 1) * k, m * k))], centre=(c, c)); s.shard('spark', c + A(.020, 0, .056), A(.3, 0, 1), (1, 0, 0), .0170, .0170, .030, CHUNK, 6, 1)


def scythe_haft(s):
    """three black crystals twisted around a violet core"""
    g = s.g; x0, x1 = L + .085, HAFT[0] + .035
    for k in range(3):
        P = [A(x0 + (x1 - x0) * f, math.cos(k * 2.094 + f * 3.1) * .0215 * (1.25 - .3 * f), math.sin(k * 2.094 + f * 3.1) * .0215 * (1.25 - .3 * f)) for f in np.linspace(0, 1, 6)]; s.loft('void', P, (0, 0, 1), (.0205, .0225, .0205, .0190, .0175), (.0185, .0205, .0190, .0175, .0160), 'hex', 8, .10, .006, keep=2)
    s.cord('voidlit', [A(x0, 0, 0), A(x1 - .02, 0, 0)], (.0245, .0210), 5, 4, flat=True, straight=True, keep=1)
    for i in range(9): f = (i + .5) / 9; a = i * 2.4; o = A(0, math.cos(a), math.sin(a)); s.shard('voidlit' if i % 4 == 1 else 'void', A(x0 + (x1 - x0) * f, 0, 0) + o * .028, A(-.9, 0, 0) + o * .55, o, .0165, .0135, .060 * g.uniform(.8, 1.2), CHUNK, 5, 1 if i % 2 else 0)


def scythe_blade(s):
    g = s.g; C = curve(BLADE, 60); up = LEAN(A(0, 0, 1), A(0, 0, 0)); wid = (.024, .070, .106, .112, .104, .086, .054, .0006); thk = (.0160, .0280, .0310, .0285, .0240, .0185, .0115, .0004); W = lambda u: np.interp(u, np.linspace(0, 1, 8), wid); T_ = lambda u: np.interp(u, np.linspace(0, 1, 8), thk)
    # the violet blade inside: a little narrower than the black one, but out over the hollow side, where it cuts
    IN = [s.at(C, u, up)[0] - s.at(C, u, up)[3] * W(u) * .21 for u in np.linspace(0, 1, 8)]; s.loft('voidlit', IN, up, [w * .82 for w in wid], [t * .50 for t in thk], 'blade', 18, .03, .003)
    cut = [0., .105, .225, .335, .455, .560, .670, .775, .885, 1.]          # black plates with slanted gaps
    for i in range(len(cut) - 1): a, b = cut[i] + (.006 if i else 0), cut[i + 1] - .006 * (i < len(cut) - 2); q = [g.uniform(.25, .60) * (1 if j % 2 else -1) for j in (i, i + 1)]; s.loft('void', [s.at(C, u, up)[0] + s.at(C, u, up)[3] * W(u) * .05 for u in np.linspace(0, 1, 12)], up, wid, thk, 'blade', 5, .055, .006, (a, b), (q[0] if i else 0, q[1] if i < len(cut) - 2 else 0))
    for i in range(9):          # a jagged back near the haft
        u = .05 + i * .072; p, T, n, sd = s.at(C, u, up); s.shard('void', p + sd * W(u) * .72, sd + T * (-.55 - .25 * (i % 2)), up, .0240 * (1.15 - .6 * u), .0140, (.098 if i % 2 else .066) * (1.2 - .75 * u) * g.uniform(.9, 1.15), CHUNK, 5, 2 if i % 3 == 0 else 1)
    for i in range(8): a = i * PI / 4; o = A(0, math.cos(a), math.sin(a)); s.shard('voidlit' if i % 4 == 2 else 'void', HAFT + A(.004, 0, 0) + o * .016, A(.55 if i % 2 else -.5, 0, 0) + o * .85, o, .0265, .0215, .082 * g.uniform(.85, 1.2), CHUNK, 5, 1 if i % 2 else 0)      # the knot that holds it
    for k in range(3):          # light in fine cracks across the plates, on both faces
        for sg in (1, -1): u0 = .18 + k * .24; q = [s.at(C, u0 + f * .15, up) for f in np.linspace(0, 1, 6)]; s.cord('voidlit', [p - sd * W(u0 + f * .15) * (-.45 + 1.05 * f + g.normal(0, .10)) + n * sg * T_(u0 + f * .15) * .96 for f, (p, T, n, sd) in zip(np.linspace(0, 1, 6), q)], (.0030, .0024, .0010), 4, 9, keep=0)


def scythe_stones(s):
    g = s.g
    for i in range(15): a = i * 2.39996; r = g.uniform(.150, .300); s.shard('voidlit' if i % 7 == 3 else 'void', s.piv + A(g.uniform(-.17, .20), math.cos(a) * r, math.sin(a) * r), g.normal(0, 1, 3), g.normal(0, 1, 3), g.uniform(.011, .021), g.uniform(.010, .018), g.uniform(.030, .058), CHUNK, 5, 2 if i % 4 == 0 else 1 if i % 2 else 0, jag=.2)


# ---------------------------------------------------------------- Glass bow

LIMB = lambda sg: [A(.205, sg * .018, .080), A(.262, sg * .118, .084), A(.292, sg * .250, .084), A(.270, sg * .390, .082), A(.205, sg * .510, .080), A(.158, sg * .588, .080), A(.166, sg * .652, .080)]


def bow_grip(s):
    s.bracer('glass'); g = s.g
    cover(s, 'ice', L * .02, L * .34, 15, .0125, .070, .95, (.1, 3.04), t=.8, prof=THORN, sides=5, jit=.35, keep=lambda i: 1 if i % 2 else 0); cover(s, 'ice', L * .78, L * 1.02, 13, .0110, .058, .9, (-.4, 3.54), back=1, t=.8, prof=THORN, sides=5, jit=.35, keep=lambda i: 1 if i % 2 else 0)
    for i in range(7): s.root('ice', [(L * f, PI / 2 + (i - 3) * .38 * (1.25 - f * .45) + math.sin(f * 6 + i) * .24) for f in np.linspace(.0, 1.04, 6)], .0068, .0026, .003, 10, 6, 1 if i % 2 else 2)
    for i in range(4): s.root('crack', [(L * (.62 + f * .20), PI / 2 + (i - 1.5) * .42 * (1 - f * .55) + g.normal(0, .06)) for f in np.linspace(0, 1, 5)], .0026, .0014, .013, 7, 4, 0)


def bow_heart(s):
    """the middle of the bow on the back of the wrist: a fan of ice around the light the arrow lies on"""
    g = s.g; c = s.piv
    for i in range(11): a = (i - 5) * .30; s.shard('ice' if i % 2 else 'glass', c + A(-.006, math.sin(a) * .016, -.016 + .003 * (i % 3)), A(math.cos(a) * 1., math.sin(a) * 1.15, .20 + .12 * (i % 2)), (0, 0, 1), .0165, .0130, (.088 if i % 2 else .112) * g.uniform(.88, 1.12), PRISM, 6, 2 if i % 4 == 1 else 1, .03)
    for i in range(6): a = i * PI / 3 + .3; s.shard('ice', c + A(math.cos(a) * .012 - .02, math.sin(a) * .014, -.020), A(-.7, math.sin(a) * .7, .75), (0, 0, 1), .0110, .0100, .050 * g.uniform(.85, 1.2), THORN, 5, 0)
    s.shard('crack', c + A(-.010, 0, -.004), A(1, 0, .12), (0, 0, 1), .0095, .0085, .058, PRISM, 6, 1)


def bow_limb(sg):
    def f(s):
        P = LIMB(sg); C = curve(P, 50); g = s.g; up = (0, 0, 1); wid = (.0260, .0330, .0300, .0245, .0185, .0130, .0008); thk = (.0400, .0520, .0500, .0420, .0320, .0210, .0008); W = lambda u: np.interp(u, np.linspace(0, 1, 7), wid); T_ = lambda u: np.interp(u, np.linspace(0, 1, 7), thk)
        s.loft('glass', P, up, wid, thk, 'blade', 16, .075, .006); s.loft('ice', P, up, [w * .50 for w in wid], [t * .55 for t in thk], 'dia', 12, .10, .004, (.0, .93), keep=1)
        for side in (1, -1): s.cord('crack', [s.at(C, u, up)[0] + s.at(C, u, up)[3] * side * W(u) * 1.01 for u in np.linspace(0, 1, 18)], (.0026, .0024, .0018, .0010), 4, 22, keep=2)
        q = [s.at(C, u, up) for u in np.linspace(.03, .97, 15)]; s.cord('crack', [p + sd * W(u) * .42 * (1 if j % 2 else -1) * g.uniform(.5, 1.1) + n * T_(u) * .72 for j, (u, (p, T, n, sd)) in enumerate(zip(np.linspace(.03, .97, 15), q))], (.0022, .0018, .0012), 4, 15, straight=True, keep=1)
        # thorns of frost on the outer side
        for j in range(8): u = .10 + j * .098; p, T, n, sd = s.at(C, u, up); o = sd * (1 if (sd @ A(1, 0, 0)) > 0 else -1); s.shard('ice', p + o * W(u) * .70, o * .62 + T * .95, up, .0135 * (1.15 - .5 * u), .0100 * (1.1 - .4 * u), (.092 if j % 2 else .064) * (1.15 - .55 * u) * g.uniform(.9, 1.12), THORN, 5, 2 if j % 3 == 1 else 1, .05)
        for j in range(6):
            for q in (1, -1): u = .08 + j * .15; p, T, n, sd = s.at(C, u, up); s.shard('ice' if j % 2 else 'glass', p + n * q * T_(u) * .80, n * q * .9 + T * .8, sd, .0120, .0085, (.085 if j % 2 else .060) * (1.1 - .5 * u), THORN, 4, 1 if j % 2 else 0, .04)          # frost on the faces, seen from behind
        p, T, n, sd = s.at(C, .885, up); s.shard('crack', p - T * .010, -A(1, 0, 0), up, .0075, .0075, .020, PRISM, 4, 1)          # the notch of the string
    return f


def bow_arrow(s):
    """pivot at the notch, pointing ahead, 78 cm"""
    g = s.g; s.prism('ice', A(0, -.004, 0), A(0, .640, 0), .0072, 6, (.03, .08)); s.cord('crack', [A(0, .02, 0), A(0, .62, 0)], (.0030, .0030), 4, 3, straight=True, keep=2)
    s.loft('glass', [A(0, .585, 0), A(0, .640, 0), A(0, .700, 0), A(0, .780, 0)], (0, 0, 1), (.0100, .0300, .0200, .0004), (.0080, .0125, .0090, .0004), 'blade', 9, .05, .002)
    s.cord('crack', [A(-.0100, .585, 0), A(-.0303, .640, 0), A(-.0203, .700, 0), A(0, .782, 0)], (.0020, .0016), 4, 9, keep=1); s.cord('crack', [A(.0100, .585, 0), A(.0303, .640, 0), A(.0203, .700, 0), A(0, .782, 0)], (.0020, .0016), 4, 9, keep=1)
    for i in range(6): a = i * PI / 3; o = A(math.cos(a), 0, math.sin(a)); s.shard('ice', A(0, .600 + .008 * (i % 2), 0) + o * .006, A(0, -.8, 0) + o * .55, o, .0062, .0055, .046 if i % 2 else .034, THORN, 4, 1 if i % 2 else 0)
    for i in range(3):
        a = i * 2 * PI / 3 + PI / 2; o = A(math.cos(a), 0, math.sin(a))
        for j in range(3): s.shard('ice', A(0, .115 - .030 * j, 0) + o * .004, A(0, -.85, 0) + o * .50, np.cross(o, (0, 1, 0)), .0100, .0022, .062 - .008 * j, LEAF, 4, 1 if j == 1 else 0)


# ---------------------------------------------------------------- tables

PIVOT = {'arm_claws_roots': A(L * .55, 0, .05), 'arm_claws_spikes': A(L * .86, 0, .03), 'arm_claws_claw_0': A(L + .020, -.026, .030), 'arm_claws_claw_1': A(L + .020, 0, .030), 'arm_claws_claw_2': A(L + .020, .026, .030),
         'arm_whip_roots': A(L * .55, 0, .05), 'arm_whip_coil': A(L * .50, 0, 0), 'arm_whip_cage': A(L * .95, 0, 0), 'arm_whip_ring': A(L + .165, 0, 0),
         'arm_scythe_spikes': A(L * .60, 0, .03), 'arm_scythe_fist': FIST, 'arm_scythe_haft': A(L + .085, 0, 0), 'arm_scythe_blade': HAFT, 'arm_scythe_stones': HAFT,
         'arm_bow_grip': A(L * .5, 0, .05), 'arm_bow_heart': A(.205, 0, .076), 'arm_bow_limb_a': A(.205, .018, .080), 'arm_bow_limb_b': A(.205, -.018, .080)}
PARTS = {'arm_claws_roots': claws_roots, 'arm_claws_spikes': claws_spikes, 'arm_claws_claw_0': claw(0), 'arm_claws_claw_1': claw(1), 'arm_claws_claw_2': claw(2),
         'arm_whip_roots': whip_roots, 'arm_whip_coil': whip_coil, 'arm_whip_cage': whip_cage, 'arm_whip_ring': whip_ring, 'arm_whip_link': whip_link, 'arm_whip_tip': whip_tip,
         'arm_scythe_spikes': scythe_spikes, 'arm_scythe_fist': scythe_fist, 'arm_scythe_haft': scythe_haft, 'arm_scythe_blade': scythe_blade, 'arm_scythe_stones': scythe_stones,
         'arm_bow_grip': bow_grip, 'arm_bow_heart': bow_heart, 'arm_bow_limb_a': bow_limb(1), 'arm_bow_limb_b': bow_limb(-1), 'arm_bow_arrow': bow_arrow}
GROUPS = {'claws': 'arm_claws_', 'whip': 'arm_whip_', 'scythe': 'arm_scythe_', 'bow': 'arm_bow_'}


def main():
    import arm_ranks, bond_parts, arm_more, crew_parts, arm_f1          # arm_f1 comes last: it redraws some parts of the files before it
    ap.Part = Form; ap.PARTS = {**PARTS, **arm_more.PARTS, **arm_ranks.PARTS, **bond_parts.PARTS, **crew_parts.PARTS, **arm_f1.PARTS}; ap.PIVOT.clear(); ap.PIVOT.update({**PIVOT, **arm_more.PIVOT, **arm_ranks.PIVOT, **bond_parts.PIVOT, **crew_parts.PIVOT, **arm_f1.PIVOT}); groups = {**GROUPS, **arm_more.GROUPS, **arm_ranks.GROUPS, **bond_parts.GROUPS, **crew_parts.GROUPS}
    a = [x for x in sys.argv[sys.argv.index('--') + 1:] if not x.startswith('+')]; os.makedirs(a[0], exist_ok=True); done = {}; wear = next((q[6:] for q in sys.argv if q.startswith('+wear=')), None)
    for kind in a[2:] or list(groups):
        res = {n: ap.make(n, a[0]) for n in ap.PARTS if n.startswith(groups.get(kind, kind))}; done[kind] = res; print('DONE', kind, 'near', sum(len(r[1]) for r in res.values()), flush=True)
    if a[1] != '-':
        import arm_show
        views = next((q[7:].split(',') for q in sys.argv if q.startswith('+views=')), None)
        for kind, res in done.items(): arm_show.picture(kind, res, ap.PIVOT, a[1], wear, kit=a[0], views=views)
        cs = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', '..', 'Assets', 'NeonSyndicate', 'Scripts', 'Runtime', 'Core', 'Look')
        for q in sys.argv:
            if q.startswith('+pair='): r, l, g = q[6:].split(':'); arm_show.pair(done, r, l, float(g), ap.PIVOT, a[1], wear, cs)


if __name__ == '__main__':
    import arm_forms                        # as a module, so that the other files share this one
    arm_forms.main()
