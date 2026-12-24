"""Look Revamp: what mastery and the core add to a crystal gauntlet, after the owner's pictures 20 and 26 (built by arm_forms.py).

arm_<ember|storm|void|glass>_rank_2 to _rank_5: 2 over bracer and wrist, 3 at the elbow (both on the forearm), 4 on the upper arm,
5 on the shoulder (both on the upper arm bone). Upper arm: the same axes as the forearm with the shoulder at 0 and the elbow at
ARM. arm_core_gem covers the stone of the bracer; arm_core_shard is one small crystal the game sets around it, one for each core
level: it stands on its own pivot and points along +y (ahead in the game).
"""
import math
import numpy as np
from arm_forms import A, U, L, PI, surf, frame, LEAF, THORN, PRISM, CHUNK

ARM = .2987


def sleeve(x, a, out=0.):
    """a point on the upper arm and the way out of it; the first third is under the thick shoulder cape, below 0 its top closes"""
    X, R = (-.062, -.034, 0, .05, .10, .135, .17, .30), (.026, .062, .080, .088, .084, .068, .062, .060); r = np.interp(x, X, R); k = (np.interp(x + .006, X, R) - np.interp(x - .006, X, R)) / .012; o = A(0, math.cos(a), math.sin(a)); n = U(o - A(k, 0, 0)); return A(x, 0, 0) + o * r + n * out, n


def crystal(s, fam, p, d, up, h, big=False, keep=1):
    """one grown crystal of a family, h long: ember a leaf with fire at its foot, storm a tuft of prisms, void a black block on violet, glass a clear point"""
    g = s.g; d = U(d); u, v = frame(d)
    if fam == 'ember':
        s.shard('ember', p, d, up, h * .185, h * .105, h, LEAF, 5 if big else 4, keep, .10)
        if big: s.shard('hot', p + u * h * .02, d + np.asarray(up) * .30, up, h * .120, h * .085, h * .62, THORN, 4, 0, .05); s.shard('hot', p - d * h * .02, d - np.asarray(up) * .16, up, h * .200, h * .100, h * .40, LEAF, 4, 1, .0)
    elif fam == 'storm':
        s.shard('storm', p, d, up, h * .088, h * .080, h, PRISM, 6, keep)
        for k in range(2 if big else 1 if h > .072 else 0): a = g.uniform(0, 3.14) + k * PI; o = u * math.cos(a) + v * math.sin(a); s.shard('storm', p + o * h * .05, d + o * g.uniform(.34, .62), up, h * .058, h * .053, h * g.uniform(.42, .68), PRISM, 5, 0)
        if big: s.shard('spark', p, d + u * .5, up, h * .035, h * .035, h * .34, PRISM, 4, 0)
    elif fam == 'void':
        s.shard('void', p, d, up, h * .270, h * .190, h * .88, CHUNK, 6 if big else 5, keep, .05, .16)
        if big: s.shard('voidlit', p - d * h * .04, d + np.asarray(up) * .34, up, h * .210, h * .130, h * .56, CHUNK, 5, 1, 0, .14); s.shard('voidlit', p, d - np.asarray(up) * .30, up, h * .200, h * .120, h * .46, CHUNK, 5, 0, 0, .14)
    else:
        s.shard('glass', p, d, up, h * .130, h * .112, h, PRISM, 6, keep)
        if big or h > .075: s.shard('ice', p, d, up, h * .072, h * .062, h * .74, PRISM, 4, 0)
        if big: s.prism('crack', p + d * h * .02, p + d * h * .80, h * .013, 3, (.1, .1), 1); [s.shard('ice', p + (u * math.cos(a) + v * math.sin(a)) * h * .06, d + (u * math.cos(a) + v * math.sin(a)) * .75, up, h * .052, h * .046, h * g.uniform(.34, .52), THORN, 5, 0) for a in (g.uniform(0, 2), g.uniform(3, 5))]


COUNT = {'ember': (34, 22, 32, 11), 'storm': (22, 14, 20, 9), 'void': (26, 17, 24, 9), 'glass': (20, 13, 18, 9)}


def rank(fam, k):
    slim = {'ember': 1., 'storm': 1.10, 'void': .92, 'glass': 1.05}[fam]

    def f(s):
        g = s.g; n = COUNT[fam][k - 2]
        for i in range(n):
            f = (i + .5) / n; ang = (i * 2.39996) % 6.283 / 6.283; big = i % 3 == 0; keep = 2 if i % 2 == 0 else 1
            if k == 2:                  # scales over bracer and wrist, longest on the outside and behind
                x = L * (.98 - .66 * f); a = .05 + ang * 3.75; far = math.hypot(x - L * .55, (a - PI / 2) * .062)
                if far < .046: g.uniform(0, 1, 12); continue
                p, q = surf(x, a, -.004); h = (.062 + .030 * f) * (.85 + .35 * math.sin(max(0, a - .7) / 2.6 * PI) ** 2) * g.uniform(.88, 1.18); crystal(s, fam, p, A(-1, 0, 0) + q * g.uniform(.50, .72) + np.cross(q, (1, 0, 0)) * g.normal(0, .12), q, h * slim, big, keep)
            elif k == 3:                # the spikes of the elbow
                x = .080 - .085 * f; a = PI * (.42 + 1.02 * ang); p, q = surf(max(x, 0), a, -.004); mid = 1 - abs(a / PI - .88) / .56; h = (.070 + .085 * max(0, mid) * (.35 + .65 * f)) * g.uniform(.86, 1.16); crystal(s, fam, p + A(min(x, 0), 0, 0), A(-1, 0, 0) + q * (.55 + .30 * f) + np.cross(q, (1, 0, 0)) * g.normal(0, .14), q, h * slim, big, keep)
            elif k == 4:                # scales up the upper arm, over the hem of the cape
                x = ARM * (.90 - .56 * f); a = PI * (.16 + 1.14 * ang); p, q = sleeve(x, a, -.006); h = (.066 + .028 * f) * (.85 + .35 * math.sin(a * .8) ** 2) * g.uniform(.88, 1.18); crystal(s, fam, p, A(-1, 0, 0) + q * g.uniform(.55, .80) + np.cross(q, (1, 0, 0)) * g.normal(0, .12), q, h * slim, big, keep)
            else:                       # the crown of the shoulder: great points up, out and back
                r = 0 if i == 0 else .030 + .020 * (i % 2); w = i * 2 * PI / (n - 1); x, a = .004 + r * math.cos(w) * .9, PI * .56 + r * math.sin(w) / .070; p, q = sleeve(x, a, -.010); d = q + A(-.62, 0, 0) + (A(math.cos(w), 0, 0) + np.cross(q, (1, 0, 0)) * math.sin(w)) * (.0 if i == 0 else .42 + .14 * (i % 2)); h = (.205 if i == 0 else .158 if i % 2 else .112) * g.uniform(.94, 1.08); crystal(s, fam, p, d, q, h * slim, True, 2 if i < 7 else 1)
        if k == 5:                      # and a skirt of small ones around it
            m = {'ember': 16, 'storm': 9, 'void': 13, 'glass': 8}[fam]
            for i in range(m): w = i * 2 * PI / m + .2; x, a = .012 + .066 * math.cos(w), PI * .56 + .068 * math.sin(w) / .080; p, q = sleeve(x, a, -.006); crystal(s, fam, p, q * .55 + A(math.cos(w), 0, 0) * .9 + np.cross(q, (1, 0, 0)) * math.sin(w) * -.9 + A(-.25, 0, 0), q, .066 * g.uniform(.85, 1.25) * slim, i % 5 == 0, 1 if i % 2 else 0)
    return f


# ---------------------------------------------------------------- the core

GEM = surf(L * .55, PI / 2, .012)[0]


def core_gem(s):
    """a round cut stone, 3 cm wide, in a setting of steel and gold that closes over the stone of the bracer"""
    k = (20, 12, 6)[s.lod]; c = s.piv; ring = lambda r, z, n=k, t=0.: [c + A(math.cos(a + t) * r, math.sin(a + t) * r, z) for a in np.arange(n) * 2 * PI / n]

    def turned(slot, prof, smooth=True, n=k):
        V = np.array([q for r, z in prof for q in ring(r, z, n)]); F = [(i * n + j, i * n + (j + 1) % n, (i + 1) * n + (j + 1) % n, (i + 1) * n + j) for i in range(len(prof) - 1) for j in range(n)]; s.put(slot, V, F, smooth, centre=(c - A(0, 0, .002), c + A(0, 0, .008)))
    turned('steel', ((.0285, -.012), (.0275, .004), (.0240, .0095), (.0205, .0100)) if s.lod == 0 else ((.0285, -.010), (.0265, .006), (.0205, .0100))); turned('gold', ((.0225, .0085), (.0215, .0130), (.0180, .0150), (.0160, .0130)) if s.lod == 0 else ((.0225, .0085), (.0200, .0150), (.0160, .0130)))
    n = (8, 8, 6)[s.lod]; girdle, mid, table = ring(.0165, .0130, n), ring(.0128, .0195, n, PI / n), ring(.0082, .0225, n)          # the cut: eight kites and a table
    V = np.array(girdle + mid + table); F = [(j, (j + 1) % n, n + j) for j in range(n)] + [((j + 1) % n, n + (j + 1) % n, n + j) for j in range(n)] + [(n + j, n + (j + 1) % n, 2 * n + (j + 1) % n) for j in range(n)] + [(2 * n + j, n + j, 2 * n + (j + 1) % n) for j in range(n)] + [tuple(range(2 * n, 3 * n))]; s.put('core', V, F, centre=(c, c))
    if s.lod == 0:
        for i in range(4): a = i * PI / 2 + PI / 4; o = A(math.cos(a), math.sin(a), 0); s.shard('gold', c + o * .0200 + A(0, 0, .0125), -o * .75 + A(0, 0, .65), (0, 0, 1), .0032, .0024, .0092, THORN, 4, 0)          # claws that hold it
        for i in range(8): a = i * PI / 4; o = A(math.cos(a), math.sin(a), 0); s.shard('gold', c + o * .0262 + A(0, 0, .0030), o * .5 + A(0, 0, 1), o, .0026, .0026, .0060, PRISM, 4, 0)


def core_shard(s): s.shard('core', A(0, -.004, 0), A(0, 1, 0), (0, 0, 1), .0058, .0050, .030, PRISM, 6, 2); s.shard('gold', A(0, -.004, 0), A(0, 1, 0), (0, 0, 1), .0078, .0070, .0090, CHUNK, 6, 0)


FAMILIES = ('ember', 'storm', 'void', 'glass')
PIVOT = {**{'arm_%s_rank_%d' % (f, k): p for f in FAMILIES for k, p in ((2, A(L * .60, 0, .02)), (3, A(.020, -.030, .020)), (4, A(ARM * .60, 0, .02)), (5, A(.004, 0, .050)))}, 'arm_core_gem': GEM}
PARTS = {**{'arm_%s_rank_%d' % (f, k): rank(f, k) for f in FAMILIES for k in (2, 3, 4, 5)}, 'arm_core_gem': core_gem, 'arm_core_shard': core_shard}
GROUPS = {'ranks': tuple('arm_%s_rank_' % f for f in FAMILIES), 'core': 'arm_core_'}
UPPER = {n for n in PIVOT if n.endswith(('rank_4', 'rank_5'))}
